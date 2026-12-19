using System;
using System.IO;
using System.IO.Pipes;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Threading;
using Microsoft.Win32.SafeHandles;

sealed class FrameServer:ServiceBase{
    [DllImport("kernel32.dll")]static extern bool GetNamedPipeClientSessionId(SafePipeHandle handle,out uint session);
    [DllImport("kernel32.dll")]static extern bool ProcessIdToSessionId(uint pid,out uint session);
    [DllImport("kernel32.dll")]static extern uint WTSGetActiveConsoleSessionId();
    volatile bool stopping;
    volatile NamedPipeServerStream current;
    Thread listener;
    FrameServer(){ServiceName="UnderbarFrames6";CanStop=true;CanShutdown=true;AutoLog=false;}
    static PipeSecurity ACL(){
        var s=new PipeSecurity();
        s.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid,null),PipeAccessRights.FullControl,AccessControlType.Deny));
        s.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,AccessControlType.Allow));
        s.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.InteractiveSid,null),PipeAccessRights.ReadWrite|PipeAccessRights.Synchronize,AccessControlType.Allow));
        return s;
    }
    static NamedPipeServerStream Open(string postfix=""){ 
        return new NamedPipeServerStream(FpsPacket.pipe+postfix,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,512,512,postfix.Length==0?ACL():null);
    }
    protected override void OnStart(string[] args){
        stopping=false;current=Open();listener=new Thread(Loop){IsBackground=true};listener.Start();
    }
    protected override void OnStop(){
        stopping=true;var channel=current;
        try{if(channel!=null)channel.Dispose();}catch{}
        if(listener!=null)listener.Join(4000);
    }
    protected override void OnShutdown(){OnStop();}
    PresentTrace trace;
    int reserveError,reserveStage;
    void ReleaseTrace(){
        var t=trace;trace=null;
        if(t!=null)t.Dispose();
    }
    void EnsureReady(){
        if(trace!=null&&trace.Healthy)return;
        ReleaseTrace();
        trace=new PresentTrace(0);
        try{reserveError=trace.Reserve();}catch{reserveError=7003;}
        reserveStage=trace.Stage;
        if(reserveError!=0)ReleaseTrace();
    }
    void Idle(){
        if(trace!=null&&!trace.Pause())ReleaseTrace();
    }
    void Loop(){
        try{while(!stopping){
            try{
                using(var line=current??Open()){
                    current=line;if(stopping)return;
                    EnsureReady();
                    var waiting=line.BeginWaitForConnection(null,null);
                    using(var signal=waiting.AsyncWaitHandle){
                        while(!signal.WaitOne(15000)){if(stopping)return;EnsureReady();}
                        if(stopping)return;
                        line.EndWaitForConnection(waiting);
                    }
                    Serve(line);
                }
            }catch{if(!stopping)Thread.Sleep(120);}
            finally{current=null;Idle();}
        }}finally{ReleaseTrace();}
    }
    static bool InSession(int pid,uint session){
        if(pid<1||session==0||session==UInt32.MaxValue)return false;
        uint found;
        if(ProcessIdToSessionId((uint)pid,out found))return session==found;
        // A Local Service account may not open an interactive process for query access.
        // SessionId is also available in the Windows process snapshot without an open process handle.
        try{using(var target=Process.GetProcessById(pid))return target.SessionId==(int)session;}
        catch{return false;}
    }
    void Serve(NamedPipeServerStream line){
        uint session;
        if(!GetNamedPipeClientSessionId(line.SafePipeHandle,out session))session=0;
        var read=new BinaryReader(line);var write=new BinaryWriter(line);
        int target=0,error=0,kernelError=-1;bool warm=trace!=null&&trace.Healthy;
        var since=new Stopwatch();var checkedAt=new Stopwatch();
        using(var fallback=new GameFrames()){
            while(!stopping){
                int id;bool allow,verify,details;
                using(var t=new Timer(_=>{try{line.Dispose();}catch{}},null,4000,Timeout.Infinite)){
                    if(read.ReadInt32()!=FpsPacket.version)return;
                    id=read.ReadInt32();byte mode=read.ReadByte();allow=(mode&1)!=0;verify=(mode&2)!=0;details=(mode&4)!=0;
                }
                if(session==0||session!=WTSGetActiveConsoleSessionId()){
                    new FpsPacket{target=id,error=7001}.Send(write);return;
                }
                if(details&&id==0){
                    if(target!=0)Idle();
                    target=0;
                    new FpsPacket{target=0,details=true,token=trace==null?0:trace.Token,warm=warm,error=reserveError,stage=reserveStage}.Send(write);
                    continue;
                }
                if(id!=target||checkedAt.ElapsedMilliseconds>=2000){
                    if(!InSession(id,session)){new FpsPacket{target=id,error=7002}.Send(write);return;}
                    checkedAt.Restart();
                }
                var stats=new Stats();
                if(target!=id||trace!=null&&!trace.Healthy||trace==null&&since.Elapsed.TotalSeconds>=15){
                    Idle();EnsureReady();
                    fallback.Tick(0,stats,false);
                    target=id;kernelError=-1;since.Restart();
                    if(trace==null)error=reserveError;
                    else try{error=trace.Select(target);}catch{error=7003;}
                }
                bool good=trace!=null&&!verify&&trace.Apply(stats);
                bool kernel=false;
                if(!good&&trace!=null&&(verify||error!=0||since.Elapsed.TotalSeconds>=3)){
                    if(kernelError<0)try{kernelError=trace.EnableKernel();}catch{kernelError=7004;}
                    if(kernelError==0)good=kernel=trace.KernelStats(stats);
                }
                bool backup=!verify&&!good&&allow&&(trace==null||since.Elapsed.TotalSeconds>=8);
                fallback.Tick(target,stats,backup);
                int stage=trace==null?reserveStage:kernelError>0?4:trace.Stage;
                var response=new FpsPacket{target=id,error=kernelError>0?kernelError:error,details=details,token=trace==null?0:trace.Token,warm=warm,stage=stage,pm=backup,kernel=kernel,fps=stats.fps,low=stats.low,tiny=stats.pointOne,hitches=stats.stutters,ms=stats.frameMS};
                response.Send(write);
            }
        }
    }
    static int Main(string[] args){
        if(args.Length==1&&args[0]=="--check"){
            string postfix=Guid.NewGuid().ToString("N");using(var s=Open(postfix)){
                using(var cli=FpsPacket.Connect(postfix)){
                    var pending=s.BeginWaitForConnection(null,null);s.EndWaitForConnection(pending);
                    uint session,actual;
                    if(!GetNamedPipeClientSessionId(s.SafePipeHandle,out session)||!ProcessIdToSessionId((uint)Process.GetCurrentProcess().Id,out actual)||actual!=session)return 4;
                    new FpsPacket{target=47,fps=92,ms=10.87,low=80}.Send(new BinaryWriter(s));
                    var sample=FpsPacket.Receive(new BinaryReader(cli));
                    if(sample.target!=47||sample.fps!=92||sample.low!=80)return 5;
                }
            }
            return 0;
        }
        if(Environment.UserInteractive)return 2;
        ServiceBase.Run(new FrameServer());return 0;
    }
}