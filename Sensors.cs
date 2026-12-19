using System;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Text;
using System.Linq;
using System.Collections.Generic;

class Stats {
    public int cpu=-1,gpu=-1,ram=-1,ct=-1,gt=-1,power=-1,fps=-1,low=-1,vram=-1;
    public int hz=-1,cpuHz=-1,volt=-1,hotspot=-1,memTemp=-1,pointOne=-1,stutters=-1;
    public double vused,vtotal,frameMS=-1;
    public int[] cores=new int[0];
    public double used,total;
    public DateTime time=DateTime.Now;
    public List<int> frames=new List<int>(),loads=new List<int>(),cpus=new List<int>();
    public int remaining=1500,duration=1500;
    public string mode="FOCUS";
    public void Record(){
        Append(frames,fps);Append(loads,gpu);Append(cpus,cpu);
    }
    static void Append(List<int> list,int val){list.Add(val);if(list.Count>90)list.RemoveAt(0);}
}
class Sensors : IDisposable {
    [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out ulong idle,out ulong kernel,out ulong user);
    [DllImport("kernel32.dll")] static extern bool GlobalMemoryStatusEx([In,Out]ulong[] buffer);
    [StructLayout(LayoutKind.Sequential)] struct Util {public uint gpu,mem;}
    [StructLayout(LayoutKind.Sequential)] struct Memory {public ulong total,free,used;}
    const string lib=@"C:\Windows\System32\nvml.dll";
    [DllImport(lib)] static extern int nvmlInit_v2();
    [DllImport(lib)] static extern int nvmlShutdown();
    [DllImport(lib)] static extern int nvmlDeviceGetHandleByIndex_v2(uint index,out IntPtr handle);
    [DllImport(lib)] static extern int nvmlDeviceGetTemperature(IntPtr device,int sensor,out uint temp);
    [DllImport(lib)] static extern int nvmlDeviceGetPowerUsage(IntPtr device,out uint mw);
    [DllImport(lib)] static extern int nvmlDeviceGetUtilizationRates(IntPtr device,out Util util);
    [DllImport(lib)] static extern int nvmlDeviceGetMemoryInfo(IntPtr device,out Memory mem);
    [DllImport(lib)] static extern int nvmlDeviceGetClockInfo(IntPtr device,int type,out uint clock);
    [StructLayout(LayoutKind.Sequential)]struct Cpu {public long idle,kernel,user,dpc,interrupt;public uint count;}
    [DllImport("ntdll.dll")]static extern int NtQuerySystemInformation(int type,[Out]Cpu[] cpu,int n,out int read);
    Cpu[] last;
    void Cores(Stats s){
        var all=new Cpu[Environment.ProcessorCount];int n;
        if(NtQuerySystemInformation(8,all,all.Length*48,out n)!=0)return;
        if(last!=null){
            s.cores=new int[all.Length];
            for(int i=0;i<all.Length;i++){var a=all[i];var b=last[i];double d=(a.kernel-b.kernel)+(a.user-b.user);
                s.cores[i]=d<=0?0:(int)Math.Max(0,Math.Min(100,100-100*(a.idle-b.idle)/d));}
        }last=all;
    }
    ulong lastIdle,lastTotal;IntPtr gpu;bool init;
    public Sensors(){
        ulong k,u;
        GetSystemTimes(out lastIdle,out k,out u);lastTotal=k+u;
        try {init=nvmlInit_v2()==0;if(init&&nvmlDeviceGetHandleByIndex_v2(0,out gpu)!=0) gpu=IntPtr.Zero;} catch{gpu=IntPtr.Zero;}
    }
    public void Sample(Stats s) {
        s.time=DateTime.Now;try{Cores(s);}catch{}
        s.hz=s.cpuHz=s.volt=s.hotspot=s.memTemp=s.pointOne=s.stutters=-1;s.frameMS=-1;s.vused=s.vtotal=0;
        ulong idle,k,u;
        if(GetSystemTimes(out idle,out k,out u)&&k+u>lastTotal){
            s.cpu=(int)Math.Round(Math.Max(0,100-100.0*(idle-lastIdle)/(k+u-lastTotal)));
            lastIdle=idle;lastTotal=k+u;
        }
        ulong[] mem=new ulong[8];mem[0]=64;
        if(GlobalMemoryStatusEx(mem)&&mem[1]>0){
            s.ram=(int)(mem[0]>>32);s.total=mem[1]/1073741824.0;s.used=(mem[1]-mem[2])/1073741824.0;
        }
        s.gpu=s.gt=s.power=s.vram=s.ct=s.fps=s.low=-1;
        if(gpu!=IntPtr.Zero) try{
            uint v; Util util;Memory m;
            if(nvmlDeviceGetTemperature(gpu,0,out v)==0)s.gt=(int)v;
            if(nvmlDeviceGetPowerUsage(gpu,out v)==0)s.power=(int)Math.Round(v/1000.0);
            if(nvmlDeviceGetUtilizationRates(gpu,out util)==0)s.gpu=(int)util.gpu;
            if(nvmlDeviceGetMemoryInfo(gpu,out m)==0&&m.total>0){s.vram=(int)Math.Round(m.used*100.0/m.total);s.vused=m.used/1073741824.0;s.vtotal=m.total/1073741824.0;}
            if(nvmlDeviceGetClockInfo(gpu,0,out v)==0)s.hz=(int)v;
        }catch{}
        try{
            using(var map=MemoryMappedFile.OpenExisting("MAHMSharedMemory",MemoryMappedFileRights.Read))
            using(var view=map.CreateViewAccessor(0,0,MemoryMappedFileAccess.Read)) ReadAfterburner(s,view);
        } catch(System.IO.FileNotFoundException){} catch(UnauthorizedAccessException){} catch(System.IO.IOException){}
        s.Record();
    }
    // Read published monitoring values. No injection, control APIs or process hooks.
    internal static void ReadAfterburner(Stats s,MemoryMappedViewAccessor v){
        if(v.Capacity<32 || v.ReadUInt32(0)!=0x4d41484d || v.ReadUInt32(4)<0x20000)return;
        int start=v.ReadInt32(8),count=v.ReadInt32(12),size=v.ReadInt32(16);
        if(size<1324||start<32||count<1||count>4096||start+(long)size*count>v.Capacity)return;
        if(Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds()-v.ReadUInt32(20))>15)return;
        int core=-1;
        for(int i=0;i<count;i++){
            long pos=start+(long)i*size;
            float val=v.ReadSingle(pos+1300);int id=v.ReadInt32(pos+1320);
            if(!(val>=0&&val<10000)) continue;
            int x=(int)Math.Round(val);
            if(id==0x56&&x>0)s.pointOne=x;
            if(id==0xA0)s.cpuHz=Math.Max(x,s.cpuHz);
            if(id==0x20&&s.hz<0)s.hz=x;
            if(id==0x40&&val>0)s.volt=(int)(val<5?val*1000:val);
            if(id==2&&x>0&&x<150)s.memTemp=x;
            if(x>0&&x<150){
                byte[] raw=new byte[260];v.ReadArray(pos,raw,0,raw.Length);
                var sensor=Encoding.ASCII.GetString(raw).Split('\0')[0].ToLowerInvariant().Replace(" ","");
                if(sensor.Contains("hotspot"))s.hotspot=x;
                if(sensor.Contains("memoryjunction"))s.memTemp=x;
            }
            if(id==0x50&&x>0)s.fps=x;
            if(id==0x55&&x>0)s.low=x;
            if(id==0x80&&x>0&&x<130){
                byte[] b=new byte[260];v.ReadArray(pos,b,0,b.Length);
                string label=Encoding.ASCII.GetString(b).Split('\0')[0];
                if(label.Equals("CPU temperature",StringComparison.OrdinalIgnoreCase))s.ct=x;
                else core=Math.Max(core,x);
            }
            if(id==0&&s.gt<0&&x>0&&x<130)s.gt=x;
            if(id==0x30&&s.gpu<0&&x<=100)s.gpu=x;
        }
        if(s.ct<0)s.ct=core;
        if(s.fps<0)s.low=-1;
    }
    public void Dispose(){if(init)nvmlShutdown();}
}
