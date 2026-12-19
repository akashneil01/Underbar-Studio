using System;
using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Threading;

sealed class FpsPacket {
    public const int version=0x55424603;
    public const string pipe="Underbar.Frames.6.3";
    [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]
    static extern Microsoft.Win32.SafeHandles.SafePipeHandle CreateFileW(string path,uint access,uint share,IntPtr security,uint mode,uint flags,IntPtr template);
    public static NamedPipeClientStream Connect(string suffix){
        // Request data transfer rights only, with identification-level security on the local pipe.
        var h=CreateFileW(@"\\.\pipe\"+pipe+suffix,0x100003,0,IntPtr.Zero,3,0x40110000,IntPtr.Zero);
        if(h.IsInvalid){int error=System.Runtime.InteropServices.Marshal.GetLastWin32Error();h.Dispose();throw new System.ComponentModel.Win32Exception(error);}
        try{return new NamedPipeClientStream(PipeDirection.InOut,true,true,h);}catch{h.Dispose();throw;}
    }
    public int target,error,fps=-1,low=-1,tiny=-1,hitches=-1,tick;
    public double ms=-1;
    public bool pm,kernel,details,warm;
    public int token,stage;
    public string Problem(){
        string at=stage==1?"Trace start":stage==2?"Trace reader":stage==3?"DirectX":stage==4?"Windows graphics":"Windows trace";
        return at+(error==5?" denied (5)":" error "+error);
    }
    public void Send(BinaryWriter w){
        w.Write(version);w.Write(target);w.Write(error);w.Write(fps);w.Write(low);w.Write(tiny);
        w.Write(hitches);w.Write(ms);w.Write((byte)((kernel?2:pm?1:0)|(details?128:0)));
        if(details){w.Write(token);w.Write((byte)stage);w.Write(warm);}
        w.Flush();
    }
    public static FpsPacket Receive(BinaryReader r){
        if(r.ReadInt32()!=version)throw new InvalidDataException();
        var packet=new FpsPacket{target=r.ReadInt32(),error=r.ReadInt32(),fps=r.ReadInt32(),low=r.ReadInt32(),
            tiny=r.ReadInt32(),hitches=r.ReadInt32(),ms=r.ReadDouble(),tick=Environment.TickCount};
        byte mode=r.ReadByte();packet.details=(mode&128)!=0;
        if(packet.details){packet.token=r.ReadInt32();packet.stage=r.ReadByte();packet.warm=r.ReadBoolean();}
        mode&=127;packet.pm=mode==1;packet.kernel=mode==2;
        return packet;
    }
    public bool Fresh(int pid){return pid==target&&pid>0&&unchecked((uint)(Environment.TickCount-tick))<2000;}
    public bool Apply(int pid,Stats s){
        if(!Fresh(pid)||fps<=0||fps>5000||!(ms>0&&ms<10000))return false;
        s.fps=fps;s.low=low;s.pointOne=tiny;s.stutters=hitches;s.frameMS=ms;
        if(s.frames.Count>0)s.frames[s.frames.Count-1]=fps;
        return true;
    }
}
#if !FRAME_SERVICE
sealed class FpsClient:IDisposable{
    volatile FpsPacket latest;
    volatile int requested;
    volatile bool exiting,pm,verifyKernel;
    Thread worker;
    readonly AutoResetEvent wake=new AutoResetEvent(false);
    public volatile string status="Idle";
    public FpsPacket Request(int target,bool fallback,bool verify=false){
        verifyKernel=verify;
        pm=fallback;
        if(requested!=target){
            requested=target;latest=null;
            if(worker==null&&target>0){worker=new Thread(Loop){IsBackground=true,Name="Underbar FPS client"};worker.Start();}
            wake.Set();
        }
        var p=latest;
        return p!=null&&p.Fresh(target)?p:null;
    }
    void Loop(){
        while(!exiting){
            if(requested<=0){status="Idle";wake.WaitOne(1000);continue;}
            try{
                using(var channel=FpsPacket.Connect("")){
                    
                    var w=new BinaryWriter(channel);var r=new BinaryReader(channel);
                    while(!exiting&&requested>0){
                        int id=requested;
                        w.Write(FpsPacket.version);w.Write(id);w.Write((byte)(4|(pm?1:0)|(verifyKernel?2:0)));w.Flush();
                        FpsPacket response;
                        using(var guard=new Timer(_=>{try{channel.Dispose();}catch{}},null,4500,Timeout.Infinite))response=FpsPacket.Receive(r);
                        if(response.target!=id)throw new InvalidDataException();
                        if(requested==id){latest=response;status="Connected";}
                        wake.WaitOne(325);
                    }
                }
            }catch(Exception ex){
                var win=ex as System.ComponentModel.Win32Exception;
                status=win!=null?"FPS channel error "+win.NativeErrorCode:ex is EndOfStreamException?"FPS helper closed channel":"FPS channel "+ex.GetType().Name+" "+ex.HResult.ToString("X");
                wake.WaitOne(850);
            }
        }
    }
    public void Dispose(){exiting=true;wake.Set();if(worker==null||worker.Join(450))wake.Dispose();}
}
#endif