using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Reflection;
using System.ServiceProcess;
using System.Security.Principal;
using System.Windows.Forms;
using Microsoft.Win32;

static class FramesSetup {
    const string Name="UnderbarFrames6";
    static string Folder{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Underbar Frames 6");}}
    static string PathToExe{get{return Path.Combine(Folder,"UnderbarFrames.exe");}}
    static string Quoted{get{return "\""+PathToExe+"\"";}}
    public static string State(){
        try{using(var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\"+Name)){
            if(key==null)return "Off";
            if(!String.Equals(key.GetValue("ImagePath") as string,Quoted,StringComparison.OrdinalIgnoreCase))return "Conflict";
            using(var service=new ServiceController(Name))return service.Status.ToString();
        }}catch{return "Unavailable";}
    }
    static void Sc(string args){
        using(var p=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"sc.exe"),args){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Environment.SystemDirectory})){
            if(!p.WaitForExit(15000)||p.ExitCode!=0)throw new IOException("Service command failed. Check Windows Services for "+Name+".");
        }
    }
    public static bool NeedsUpgrade(){
        using(var hash=System.Security.Cryptography.SHA256.Create())
        using(var system=File.OpenRead(PathToExe))
        using(var bundled=Assembly.GetExecutingAssembly().GetManifestResourceStream("UnderbarFrames.exe")){
            return Convert.ToBase64String(hash.ComputeHash(system))!=Convert.ToBase64String(hash.ComputeHash(bundled));
        }
    }
    static void Update(){
        if((File.GetAttributes(Folder)&FileAttributes.ReparsePoint)!=0||(File.GetAttributes(PathToExe)&FileAttributes.ReparsePoint)!=0)throw new IOException("Unexpected FPS installation path.");
        using(var svc=new ServiceController(Name)){
            if(NeedsUpgrade()){
                var newFile=PathToExe+"."+Guid.NewGuid().ToString("N");
                var backup=newFile+".previous";
                using(var bundled=Assembly.GetExecutingAssembly().GetManifestResourceStream("UnderbarFrames.exe"))
                using(var dest=new FileStream(newFile,FileMode.CreateNew,FileAccess.Write,FileShare.None))bundled.CopyTo(dest);
                try{
                    if(svc.Status!=ServiceControllerStatus.Stopped){
                        svc.Stop();svc.WaitForStatus(ServiceControllerStatus.Stopped,TimeSpan.FromSeconds(20));
                    }
                    for(int i=0;;i++)try{File.Replace(newFile,PathToExe,backup);break;}catch(IOException){if(i==15)throw;Thread.Sleep(250);}
                    svc.Start();svc.WaitForStatus(ServiceControllerStatus.Running,TimeSpan.FromSeconds(15));
                }catch{
                    svc.Refresh();
                    if(svc.Status==ServiceControllerStatus.Stopped){
                        if(File.Exists(backup))File.Replace(backup,PathToExe,null);
                        svc.Start();
                    }
                    throw;
                }finally{if(File.Exists(newFile))File.Delete(newFile);}
                File.Delete(backup);
            }else if(svc.Status==ServiceControllerStatus.Stopped)svc.Start();
        }
    }
    public static void Apply(bool add){
        if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))throw new UnauthorizedAccessException();
        var state=State();
        if(add){
            if(state=="Running"||state=="Stopped"){Update();return;}
            if(state!="Off"||Directory.Exists(Folder))throw new IOException("FPS service already installed or folder occupied. Remove the previous helper first.");
            Directory.CreateDirectory(Folder);
            bool created=false,registered=false;
            try{
                using(var source=Assembly.GetExecutingAssembly().GetManifestResourceStream("UnderbarFrames.exe"))
                using(var dest=new FileStream(PathToExe,FileMode.CreateNew,FileAccess.Write,FileShare.None)){created=true;source.CopyTo(dest);}
                Sc("create "+Name+" binPath= \"\\\""+PathToExe+"\\\"\" start= auto obj= \"NT AUTHORITY\\LocalService\" DisplayName= \"Underbar 6 game frame timings\"");
                registered=true;
                Sc("failure "+Name+" reset= 86400 actions= restart/5000/restart/30000/restart/60000");
                using(var svc=new ServiceController(Name)){svc.Start();svc.WaitForStatus(ServiceControllerStatus.Running,TimeSpan.FromSeconds(15));}
            }catch{
                if(registered)Sc("delete "+Name);
                if(created)File.Delete(PathToExe);
                Directory.Delete(Folder,false);throw;
            }
        }else{
            if(state=="Off")return;
            if(state=="Unavailable"||state=="Conflict"||(File.GetAttributes(Folder)&FileAttributes.ReparsePoint)!=0)throw new IOException("Cannot verify the FPS installation.");
            using(var service=new ServiceController(Name)){
                if(service.Status!=ServiceControllerStatus.Stopped){
                    if(service.Status!=ServiceControllerStatus.StopPending)service.Stop();
                    service.WaitForStatus(ServiceControllerStatus.Stopped,TimeSpan.FromSeconds(25));
                }
            }
            Sc("delete "+Name);
            for(int i=0;;i++){
                try{File.Delete(PathToExe);break;}catch(IOException){if(i==15)throw;Thread.Sleep(200);}
            }
            if(Directory.GetFileSystemEntries(Folder).Length==0)Directory.Delete(Folder,false);
        }
    }
}
partial class Studio {
    bool fpsUpgrade,settingFrames;
    async void FrameSetup(bool add,bool check){
        if(test||settingFrames||quitting)return;
        if(!check&&MessageBox.Show(this,add?"Enable automatic frame measurement for detected games? This installs the UnderbarFrames6 Local Service and requires administrator approval. No game hooks.":"Remove the Underbar FPS service? Manual session access will still be available.","Automatic FPS",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
        settingFrames=true;
        if(check)RecordUpgrade("Updating FPS helper");
        try{
            string initial=FramesSetup.State();
            if(add&&(initial=="Off"||initial=="Stopped"||initial=="Running"&&FramesSetup.NeedsUpgrade())||!add&&initial!="Off"){
                using(var p=Process.Start(new ProcessStartInfo(Application.ExecutablePath,add?"--add-frames":"--remove-frames"){UseShellExecute=true,Verb="runas",WorkingDirectory=Environment.SystemDirectory})){
                    await System.Threading.Tasks.Task.Run(()=>p.WaitForExit());
                    if(quitting)return;
                    if(p.ExitCode!=0){if(check)RecordUpgrade("Helper update failed");Notice("FPS setup did not finish. Open Gaming to retry.",30);return;}
                }
            }
            svcState=FramesSetup.State();nextCheck=DateTime.MinValue;
            if(add&&serviceRun){o.windowsFPS=true;Change();}
            if(check||page==5)Page(5);
            if(check&&serviceRun)await VerifyUpgrade();else Notice("FPS service   /   "+svcState,15);
        }catch(Exception ex){if(check)RecordUpgrade("Setup error "+ex.GetBaseException().Message);if(!quitting)Notice(ex.GetBaseException().Message,20);}
        finally{settingFrames=false;}
    }
}
