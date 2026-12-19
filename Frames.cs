// Windows x64. Only the requested game's presentation times are retained.
// The session is real time only. No trace file or game hooks.
using System;
using System.Linq;
using System.IO;
using System.Threading;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO.MemoryMappedFiles;

sealed class PresentTrace:IDisposable {
    [DllImport("advapi32.dll",CharSet=CharSet.Unicode)]static extern uint StartTraceW(out ulong trace,string name,IntPtr props);
    [DllImport("advapi32.dll",CharSet=CharSet.Unicode)]static extern uint ControlTraceW(ulong trace,string name,IntPtr props,uint op);
    [DllImport("advapi32.dll")]static extern uint EnableTraceEx2(ulong trace,ref Guid provider,uint enable,byte level,ulong any,ulong all,uint timeout,IntPtr opts);
    [DllImport("advapi32.dll",SetLastError=true)]static extern ulong OpenTraceW(IntPtr log);
    [DllImport("advapi32.dll")]static extern uint ProcessTrace(ulong[] trace,uint n,IntPtr from,IntPtr to);
    [DllImport("advapi32.dll")]static extern uint CloseTrace(ulong h);
    delegate void Callback(IntPtr rec);
    static Guid kernelId=new Guid("802ec45a-1e99-4b83-9920-87c98277ba9d");
    sealed class Selection {
        public int pid;public long after;
        public readonly PresentStream direct=new PresentStream(),kernel=new PresentStream();
    }
    volatile Selection selected;
    public int Target{get{return selected.pid;}}
    public bool Healthy{get{return started&&thread!=null&&thread.IsAlive;}}
    public int Stage{get;private set;}
    public readonly int Token=Guid.NewGuid().GetHashCode()|1;
    bool dxOn,d3dOn,kernelOn;
    
    public bool KernelStats(Stats s){return selected.kernel.samples.Apply(s);}
    public int EnableKernel(){
        int pid=Target;if(!started||pid<=0)return 6;
        // Only successful DxgKrnl Present events for the target process. No display refresh or DWM estimates.
        var f=Block(112);
        try{
            Marshal.WriteInt32(f,0,2);Marshal.WriteIntPtr(f,32,IntPtr.Add(f,56));Marshal.WriteInt32(f,40,2);
            Marshal.WriteIntPtr(f,56,IntPtr.Add(f,88));Marshal.WriteInt32(f,64,4);Marshal.WriteInt32(f,68,unchecked((int)0x80000004));
            Marshal.WriteInt32(f,88,pid);
            Marshal.WriteIntPtr(f,72,IntPtr.Add(f,96));Marshal.WriteInt32(f,80,6);Marshal.WriteInt32(f,84,unchecked((int)0x80000200));
            Marshal.WriteByte(f,96,1);Marshal.WriteInt16(f,98,1);Marshal.WriteInt16(f,100,184);
            int e=(int)EnableTraceEx2(session,ref kernelId,1,5,0x8000000,0,1000,f);kernelOn=e==0;return e;
        }finally{Marshal.FreeHGlobal(f);}
    }
    static Guid dxgi=new Guid("ca11c036-0102-4a2d-a6ad-f03cfed5d3c9");
    static Guid d3d=new Guid("783aca0a-790e-4d7f-8451-aa850511c6b9");
    static IntPtr Block(int n){var p=Marshal.AllocHGlobal(n);Marshal.Copy(new byte[n],0,p,n);return p;}
    readonly string name="Underbar.FrameTimes."+Guid.NewGuid().ToString("N");
    readonly int initial;
    sealed class PresentStream {
        readonly Dictionary<long,double> last=new Dictionary<long,double>();
        public readonly FrameSeries samples=new FrameSeries();
        public void Accept(long key,double t){
            double prev;
            if(last.TryGetValue(key,out prev)&&t>prev&&t-prev<3)samples.Add(key.ToString(),t,(t-prev)*1000);
            if(last.Count>=40&&!last.ContainsKey(key))last.Clear();
            last[key]=t;
        }
    }
    
    readonly Callback cb;
    IntPtr info,logger,log;
    ulong session,reader=ulong.MaxValue;
    Thread thread;bool started;
    public PresentTrace(int target){initial=target;selected=new Selection{pid=target};cb=OnEvent;}
    internal void OnEvent(IntPtr record){
        var current=selected;
        if(current.pid<=0||Marshal.ReadInt32(record,12)!=current.pid||Marshal.ReadInt64(record,16)<current.after)return;
        int id=(ushort)Marshal.ReadInt16(record,40);
        int source=Marshal.ReadInt32(record,24);
        bool dx=(source==unchecked((int)0xca11c036)&&id==42);
        bool system=source==unchecked((int)0x802ec45a)&&id==184;
        if(!system&&!dx&&!(source==0x783aca0a&&id==1))return;
        int size=(ushort)Marshal.ReadInt16(record,86);
        int width=(Marshal.ReadInt16(record,4)&32)!=0?4:8;
        var data=Marshal.ReadIntPtr(record,96);
        if(data==IntPtr.Zero||size<width+4)return;
        double stamp=Marshal.ReadInt64(record,16)/10000000.0;
        if(system){
            // Present v1 is packed: uint context, HWND, source, interval, flags, NTSTATUS.
            if(Marshal.ReadByte(record,42)!=1||size<width+20||Marshal.ReadInt32(data,width+16)<0)return;
            long window=width==4?Marshal.ReadInt32(data,4):Marshal.ReadInt64(data,4);
            current.kernel.Accept(window,stamp);return;
        }
        if(dx&&(Marshal.ReadInt32(data,width)&1)!=0)return; // DXGI_PRESENT_TEST
        long key=width==4?Marshal.ReadInt32(data):Marshal.ReadInt64(data);
        current.direct.Accept(key,stamp);
    }
    // The service owns one idle session. No provider is enabled until a game is selected.
    public int Reserve(){
        if(started)return Healthy?0:6;
        Stage=1;
        if(IntPtr.Size!=8)return 50;
        info=Block(2048);Marshal.WriteInt32(info,0,2048);Marshal.WriteInt32(info,40,1);Marshal.WriteInt32(info,44,0x20000);
        Marshal.WriteInt32(info,48,32);Marshal.WriteInt32(info,64,0x100);Marshal.WriteInt32(info,68,1);Marshal.WriteInt32(info,116,120);
        uint rc=StartTraceW(out session,name,info);if(rc!=0)return (int)rc;
        started=true;
        Stage=2;
        log=Block(1024);logger=Marshal.StringToHGlobalUni(name);
        Marshal.WriteIntPtr(log,8,logger);Marshal.WriteInt32(log,28,0x10000100); // event records with standard 100 ns timestamps
        Marshal.WriteIntPtr(log,424,Marshal.GetFunctionPointerForDelegate(cb));
        reader=OpenTraceW(log);if(reader==ulong.MaxValue){int e=Marshal.GetLastWin32Error();return e==0?6:e;}
        thread=new Thread(()=>{ProcessTrace(new[]{reader},1,IntPtr.Zero,IntPtr.Zero);GC.KeepAlive(cb);}){IsBackground=true};
        thread.Start();Stage=0;return 0;
    }
    public int Start(){
        int e=Reserve();
        return e==0?Select(initial):e;
    }
    public int Select(int pid){
        Pause();
        if(!started||pid<=0)return 6;
        selected=new Selection{pid=pid,after=DateTime.UtcNow.ToFileTimeUtc()};
        var filter=Block(96);
        try{
            Marshal.WriteInt32(filter,0,2);Marshal.WriteIntPtr(filter,32,IntPtr.Add(filter,56));Marshal.WriteInt32(filter,40,1);
            Marshal.WriteIntPtr(filter,56,IntPtr.Add(filter,80));Marshal.WriteInt32(filter,64,4);
            Marshal.WriteInt32(filter,68,unchecked((int)0x80000004));Marshal.WriteInt32(filter,80,pid);
            Stage=3;
            int rc=(int)EnableTraceEx2(session,ref dxgi,1,5,0,0,1000,filter);
            dxOn=rc==0;
            d3dOn=EnableTraceEx2(session,ref d3d,1,5,0,0,1000,filter)==0;
            if(dxOn)Stage=0;
            return rc;
        }finally{Marshal.FreeHGlobal(filter);}
    }
    public bool Pause(){
        selected=new Selection();
        if(!started)return true;
        if(kernelOn)kernelOn=EnableTraceEx2(session,ref kernelId,0,0,0,0,1000,IntPtr.Zero)!=0;
        if(dxOn)dxOn=EnableTraceEx2(session,ref dxgi,0,0,0,0,1000,IntPtr.Zero)!=0;
        if(d3dOn)d3dOn=EnableTraceEx2(session,ref d3d,0,0,0,0,1000,IntPtr.Zero)!=0;
        return !(kernelOn||dxOn||d3dOn);
    }
    public bool Apply(Stats s){return selected.direct.samples.Apply(s);}
    public void Dispose(){
        selected=new Selection();if(started){ControlTraceW(session,name,info,1);started=false;}
        if(reader!=ulong.MaxValue)CloseTrace(reader);
        if(thread!=null)thread.Join();
        foreach(var p in new[]{logger,info,log})if(p!=IntPtr.Zero)Marshal.FreeHGlobal(p);
    }
}
// A dedicated helper can acquire Windows graphics event access after explicit UAC consent.
// A small shared record contains only PID, status, frame rate, 1% low and freshness data.
sealed class FrameLink:IDisposable {
    readonly MemoryMappedFile map;readonly MemoryMappedViewAccessor data;
    const string prefix=@"Local\UnderbarRate.";
    public FrameLink(string id,bool host){
        map=host?MemoryMappedFile.CreateNew(prefix+id,64):MemoryMappedFile.OpenExisting(prefix+id);
        data=map.CreateViewAccessor(0,64);
    }
    public bool fallback=false,usingPresentMon;
    public bool Apply(int pid,Stats s,out int status){
        data.Write(24,fallback?1:0);
        usingPresentMon=false;
        data.Write(0,pid);status=data.ReadInt32(4);
        if(pid<=0||pid!=data.ReadInt32(8)||unchecked((uint)(Environment.TickCount-data.ReadInt32(20)))>2300)return false;
        int fps=data.ReadInt32(12);if(fps<=0||fps>5000)return false;
        usingPresentMon=data.ReadInt32(28)==1;s.fps=fps;s.low=data.ReadInt32(16);s.pointOne=data.ReadInt32(32);s.stutters=data.ReadInt32(36);s.frameMS=data.ReadDouble(40);
        if(s.frames.Count>0)s.frames[s.frames.Count-1]=fps;return true;
    }
    public void Work(Process host,EventWaitHandle finish,EventWaitHandle ready){
        int target=0;PresentTrace trace=null;
        var result=new Stats();var backup=new GameFrames();
        DateTime since=DateTime.UtcNow;
        try{
            ready.Set();
            while(!finish.WaitOne(220)&&!host.HasExited){
                int n=data.ReadInt32(0);
                if(n!=target){
                    data.Write(8,0);data.Write(4,0);target=n;since=DateTime.UtcNow;
                    backup.Tick(0,result,false);
                    if(trace!=null){trace.Dispose();trace=null;}
                    if(target>0){
                        trace=new PresentTrace(target);int error=trace.Start();
                        data.Write(4,error);
                        if(error!=0){trace.Dispose();trace=null;}
                    }
                }
                if(target<=0)continue;
                result.fps=result.low=-1;
                bool ok=trace!=null&&trace.Apply(result);
                bool pm=!ok&&data.ReadInt32(24)==1&&(trace==null||(DateTime.UtcNow-since).TotalSeconds>=5);
                backup.Tick(target,result,pm);
                data.Write(28,pm?1:0);
                data.Write(12,result.fps);data.Write(16,result.low);
                data.Write(32,result.pointOne);data.Write(36,result.stutters);data.Write(40,result.frameMS);data.Write(20,Environment.TickCount);data.Write(8,target);
            }
        }finally{backup.Dispose();if(trace!=null)trace.Dispose();}
    }
    public void Dispose(){data.Dispose();map.Dispose();}
}
