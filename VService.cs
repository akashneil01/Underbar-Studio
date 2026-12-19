using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Reflection;
using System.ServiceProcess;
using System.Security.Principal;
using System.Windows.Forms;
using Microsoft.Win32;

static class ClockSetup {
    const string Name="UnderbarClock6";
    static string Folder{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Underbar Clock 6");}}
    static string PathToExe{get{return Path.Combine(Folder,"UnderbarClock.exe");}}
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
    public static void Apply(bool add){
        if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))throw new UnauthorizedAccessException();
        var state=State();
        if(add){
            if(state!="Off"||Directory.Exists(Folder))throw new IOException("Boot clock already installed or folder occupied. Remove the previous clock first.");
            Directory.CreateDirectory(Folder);
            bool created=false,registered=false;
            try{
                using(var source=Assembly.GetExecutingAssembly().GetManifestResourceStream("UnderbarClock.exe"))
                using(var dest=new FileStream(PathToExe,FileMode.CreateNew,FileAccess.Write,FileShare.None)){created=true;source.CopyTo(dest);}
                Sc("create "+Name+" binPath= \"\\\""+PathToExe+"\\\"\" start= auto obj= \"NT AUTHORITY\\LocalService\" DisplayName= \"Underbar 6 pre-login clock\"");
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
            if(state=="Unavailable"||state=="Conflict"||(File.GetAttributes(Folder)&FileAttributes.ReparsePoint)!=0)throw new IOException("Cannot verify the clock installation.");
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
    async void ClockCommand(bool add){
        string text=add?"Install the optional Underbar boot clock for this PC? Windows will ask for administrator approval. The Local Service account shows time and low brightness LEDs before sign-in. No L-Connect settings change.":"Remove the Underbar pre-login clock from this PC? The sign-in dashboard keeps its own settings.";
        if(MessageBox.Show(this,text,"Underbar",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
        try{
            using(var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,add?"--install-clock":"--remove-clock"){UseShellExecute=true,Verb="runas",WorkingDirectory=Environment.SystemDirectory})){
                await System.Threading.Tasks.Task.Run(()=>child.WaitForExit());
                if(!quitting){if(page==15)Page(15);Notice(child.ExitCode==0?"Boot clock   /   "+ClockSetup.State():"Boot clock setup did not complete.");}
            }
        }catch(Exception ex){Notice(ex.Message);}
    }
}