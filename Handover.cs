using System;
using System.IO;
using System.Diagnostics;
using System.ServiceProcess;
using System.Threading;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Security.Principal;

// This helper only handles the two named L-Connect services. No startup changes.
interface IServicePair {
    bool Running(string name);
    void Stop(string name);
    void Restore(string name);
}
sealed class WindowsPair:IServicePair {
    public bool Running(string name){
        using(var svc=new ServiceController(name)){
            if(svc.Status==ServiceControllerStatus.Stopped)return false;
            if(svc.Status!=ServiceControllerStatus.Running||!svc.CanStop||svc.DependentServices.Length>0)
                throw new IOException(svc.DisplayName+" is changing state or has dependent services. Check Services first.");
            return true;
        }
    }
    public void Stop(string name){
        using(var svc=new ServiceController(name)){
            svc.Stop();
            svc.WaitForStatus(ServiceControllerStatus.Stopped,TimeSpan.FromSeconds(15));
        }
    }
    public void Restore(string name){
        using(var svc=new ServiceController(name)){
            if(svc.Status==ServiceControllerStatus.StopPending)
                svc.WaitForStatus(ServiceControllerStatus.Stopped,TimeSpan.FromSeconds(20));
            svc.Refresh();
            if(svc.Status==ServiceControllerStatus.Stopped)svc.Start();
            svc.WaitForStatus(ServiceControllerStatus.Running,TimeSpan.FromSeconds(25));
        }
    }
}
sealed class Handover : IDisposable {
    public const string MainService="LConnectService",Watcher="LConnectServiceWatcher";
    const string Prefix=@"Local\UnderbarUSB-";
    readonly string key=Guid.NewGuid().ToString("N");
    EventWaitHandle ready,release;
    Process worker;
    internal FrameLink frames;
    public static bool Active(){
        try{using(var s=new ServiceController(MainService))return s.Status==ServiceControllerStatus.Running;}catch{return false;}
    }
    public static bool GuiOpen(){
        try{
            // A process snapshot is enough. HasExited requires an extra access right on elevated processes.
            var apps=Process.GetProcessesByName("L-Connect 3");
            foreach(var p in apps)p.Dispose();
            return apps.Length!=0;
        }catch{return true;}
    }
    public static void During(IServicePair pair,Action work){
        List<string> initial=new List<string>();
        foreach(string name in new[]{Watcher,MainService})if(pair.Running(name))initial.Add(name);
        if(initial.Count==0)throw new IOException("Both L-Connect services are already stopped. Use Connect USB.");
        List<string> restore=new List<string>();
        try{
            foreach(string name in initial){restore.Insert(0,name);pair.Stop(name);}
            work();
        }finally{
            var failed=new List<string>();
            foreach(string name in restore)try{pair.Restore(name);}catch{failed.Add(name);}
            if(failed.Count>0)throw new IOException("Open Windows Services and restart "+String.Join(", ",failed)+".");
        }
    }
    public static void RunHelper(string[] args){
        int pid; Guid nonce;
        if(args.Length!=3||!Int32.TryParse(args[1],out pid)||!Guid.TryParseExact(args[2],"N",out nonce))return;
        try{
            if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))return;
            using(var host=Process.GetProcessById(pid))
            using(var signal=EventWaitHandle.OpenExisting(Prefix+nonce.ToString("N")+"-ready"))
            using(var finish=EventWaitHandle.OpenExisting(Prefix+nonce.ToString("N")+"-end")){
                if(host.SessionId!=Process.GetCurrentProcess().SessionId||
                   !String.Equals(host.MainModule.FileName,Application.ExecutablePath,StringComparison.OrdinalIgnoreCase))return;
                if(args[0]=="--fps"){
                    using(var bridge=new FrameLink(nonce.ToString("N"),false))bridge.Work(host,finish,signal);return;
                }
                if(GuiOpen())throw new IOException("Exit L-Connect 3 from the system tray before borrowing USB.");
                if(host.HasExited||finish.WaitOne(0))return;
                During(new WindowsPair(),delegate{
                    if(args[0]=="--handover-fps"){
                        using(var bridge=new FrameLink(nonce.ToString("N"),false))bridge.Work(host,finish,signal);return;
                    }
                    signal.Set();
                    while(!finish.WaitOne(500)&&!host.HasExited){}
                });
            }
        }catch(Exception e){MessageBox.Show(e.GetBaseException().Message,"Underbar  /  L-Connect services",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
    }
    public void Begin(bool fps=false,bool services=true){
        if(fps)frames=new FrameLink(key,true);
        string arg=services?(fps?"--handover-fps ":"--handover "):"--fps ";
        ready=new EventWaitHandle(false,EventResetMode.ManualReset,Prefix+key+"-ready");
        release=new EventWaitHandle(false,EventResetMode.ManualReset,Prefix+key+"-end");
        worker=Process.Start(new ProcessStartInfo(Application.ExecutablePath,arg+Process.GetCurrentProcess().Id+" "+key){
            UseShellExecute=true,Verb="runas",WorkingDirectory=Environment.SystemDirectory});
        for(int i=0;i<200;i++){
            if(ready.WaitOne(200)){Thread.Sleep(450);return;}
            if(worker.HasExited)throw new IOException("Handover cancelled or unavailable. Check L-Connect in Services.");
        }
        throw new IOException("Timed out waiting for L-Connect. Check Windows Services.");
    }
    public void Dispose(){
        if(release!=null){release.Set();release.Dispose();release=null;}
        if(ready!=null){ready.Dispose();ready=null;}
        if(worker!=null){worker.Dispose();worker=null;}
        if(frames!=null){frames.Dispose();frames=null;}
    }
}

