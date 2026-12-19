using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.Security.Principal;
using System.ServiceProcess;
using Microsoft.Win32;
using System.Windows.Forms;
using System.Threading.Tasks;

interface IOwnerSettings {
    int Read(string name);
    void Write(string name,int value);
    void Capture();
    void Commit();
    void Restore();
}
static class SwitchOwner {
    internal static readonly string[] Names={Handover.Watcher,Handover.MainService};
    public static void Enable(IOwnerSettings state){
        state.Capture();
        try{
            foreach(string n in Names)if(state.Read(n)>=0)state.Write(n,4);
            state.Commit();
        }catch(Exception cause){
            try{state.Restore();}catch(Exception e){throw new IOException("Switch failed. Check Services or use Restore L-Connect. "+e.Message+" / "+cause.Message);}
            throw new IOException("Previous settings restored. "+cause.Message);
        }
    }
}
sealed class OwnerSettings : IOwnerSettings {
    const string Backup=@"SOFTWARE\Underbar\DisplayOwner6";
    static readonly string Vendor=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),@"Lian-Li\L-Connect 3");
    static readonly WindowsPair service=new WindowsPair();
    public static bool Saved{get{using(var k=Registry.LocalMachine.OpenSubKey(Backup))return k!=null&&(int)k.GetValue("Ready",0)==1;}}
    static string Exe(string name){return Path.Combine(Vendor,name==Handover.Watcher?"L-Connect-Service-Watcher.exe":"L-Connect-Service.exe");}
    public int Read(string name){
        if(!SwitchOwner.Names.Contains(name))throw new InvalidOperationException();
        using(var k=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\"+name)){
            if(k==null)return -1;
            string path=Convert.ToString(k.GetValue("ImagePath","")).Trim().Trim('"');
            if(!String.Equals(path,Exe(name),StringComparison.OrdinalIgnoreCase))throw new IOException("Unexpected service location for "+name+". No changes.");
            int start=(int)k.GetValue("Start",-1);
            if(start<2||start>4)throw new IOException("Unsupported service type for "+name);
            return start==2&&(int)k.GetValue("DelayedAutoStart",0)==1?5:start;
        }
    }
    public void Write(string name,int value){
        int old=Read(name);if(old<0)return;
        if(value!=old){
            string mode=value==2?"auto":value==3?"demand":value==4?"disabled":value==5?"delayed-auto":null;
            if(mode==null)throw new IOException("Invalid saved setting.");
            using(var p=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"sc.exe"),"config "+name+" start= "+mode){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Environment.SystemDirectory})){
                if(!p.WaitForExit(10000)||p.ExitCode!=0||Read(name)!=value)throw new IOException("Could not set startup for "+name+".");
            }
        }
        if(value==4&&service.Running(name))service.Stop(name);
    }
    static bool IsVendor(string command){
        if(command==null)return false;
        string path=Path.Combine(Vendor,"L-Connect 3.exe");
        command=Environment.ExpandEnvironmentVariables(command.Trim());
        return new[]{path,"\""+path+"\""}.Any(full=>String.Equals(command,full,StringComparison.OrdinalIgnoreCase)||command.StartsWith(full+" ",StringComparison.OrdinalIgnoreCase));
    }
    const string RunPath=@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    static RegistryKey RunKey(int i,bool edit){
        return (i==0?Registry.CurrentUser:Registry.LocalMachine).OpenSubKey(i==2?@"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run":RunPath,edit);
    }
    // Only match single-application startup tasks pointing at the vendor's main executable.
    static Dictionary<string,object> VendorTasks(){
        dynamic scheduler=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service"));
        scheduler.Connect();
        var found=new Dictionary<string,object>(StringComparer.OrdinalIgnoreCase);
        dynamic root=scheduler.GetFolder(@"\");
        foreach(dynamic job in root.GetTasks(1)){
            string name=job.Name;
            if(name.IndexOf("L-Connect",StringComparison.OrdinalIgnoreCase)<0&&name.IndexOf("LConnect",StringComparison.OrdinalIgnoreCase)<0&&name.IndexOf("Lian",StringComparison.OrdinalIgnoreCase)<0)continue;
            var xml=new System.Xml.XmlDocument{XmlResolver=null};
            xml.LoadXml((string)job.Xml);
            var exec=xml.SelectNodes("/*[local-name()='Task']/*[local-name()='Actions']/*");
            if(exec.Count!=1||exec[0].LocalName!="Exec")continue;
            var command=exec[0].SelectSingleNode("*[local-name()='Command']");
            if(command==null||!IsVendor(command.InnerText))continue;
            if(xml.SelectSingleNode("/*[local-name()='Task']/*[local-name()='Triggers']/*[local-name()='LogonTrigger' or local-name()='BootTrigger']")!=null)found[name]=job;
        }
        return found;
    }
    public void Capture(){
        if(Handover.GuiOpen())throw new IOException("Exit L-Connect 3 from the tray and retry.");
        if(Saved)throw new IOException("A backup already exists. Use Restore L-Connect before switching again.");
        var tasks=VendorTasks();
        using(var k=Registry.LocalMachine.CreateSubKey(Backup)){
            k.SetValue("Ready",0);
            foreach(var n in SwitchOwner.Names){
                int value=Read(n);k.SetValue(n,value);
                k.SetValue(n+"Running",value>=0&&service.Running(n)?1:0);
            }
            k.SetValue("Tasks",tasks.Where(pair=>(bool)((dynamic)pair.Value).Enabled).Select(pair=>pair.Key).ToArray(),RegistryValueKind.MultiString);
            for(int i=0;i<3;i++)using(var r=RunKey(i,false)){
                var names=r==null?new string[0]:r.GetValueNames().Where(n=>IsVendor(r.GetValue(n) as string)).ToArray();
                k.SetValue("Keys"+i,names,RegistryValueKind.MultiString);
                foreach(var n in names)k.SetValue("Run"+i+"-"+n,(string)r.GetValue(n,null,RegistryValueOptions.DoNotExpandEnvironmentNames),r.GetValueKind(n));
            }
            k.SetValue("Ready",1);k.Flush();
        }
    }
    static void StartupItems(bool restore){
        using(var k=Registry.LocalMachine.OpenSubKey(Backup)){
            var ids=(string[])k.GetValue("Tasks",new string[0]);
            if(ids.Length>0){
                var jobs=VendorTasks();
                foreach(string id in ids)if(jobs.ContainsKey(id)){
                    dynamic job=jobs[id];job.Enabled=restore;
                    if((bool)job.Enabled!=restore)throw new IOException("Could not update "+id);
                }
            }
            for(int i=0;i<3;i++){
                var keys=(string[])k.GetValue("Keys"+i,new string[0]);if(keys.Length==0)continue;
                using(var target=RunKey(i,true)){
                    if(target==null)continue;
                    foreach(var n in keys){
                        string saved="Run"+i+"-"+n;
                        if(restore){
                            string value=k.GetValue(saved,null,RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                            if(IsVendor(value)&&target.GetValue(n)==null&&File.Exists(Path.Combine(Vendor,"L-Connect 3.exe")))target.SetValue(n,value,k.GetValueKind(saved));
                        }else if(IsVendor(target.GetValue(n) as string))target.DeleteValue(n);
                    }
                }
            }
        }
    }
    public void Commit(){
        StartupItems(false);
        foreach(var n in SwitchOwner.Names)if(Read(n)>=0&&(Read(n)!=4||service.Running(n)))throw new IOException("L-Connect still active.");
    }
    public void Restore(){
        if(!Saved)return;
        using(var k=Registry.LocalMachine.OpenSubKey(Backup)){
            foreach(var n in SwitchOwner.Names.Reverse()){
                int value=(int)k.GetValue(n,-1);
                if(value<0||Read(n)<0)continue;
                Write(n,value);
                if(value!=4&&(int)k.GetValue(n+"Running",0)==1)service.Restore(n);
            }
        }
        StartupItems(true);Registry.LocalMachine.DeleteSubKey(Backup,false);
    }
    public static int Run(bool restore){
        try{
            if(!new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))throw new UnauthorizedAccessException("Windows administrator approval is required.");
            var state=new OwnerSettings();
            if(restore)state.Restore();else SwitchOwner.Enable(state);
            return 0;
        }catch(Exception e){MessageBox.Show(e.Message,"Underbar • Display ownership",MessageBoxButtons.OK,MessageBoxIcon.Warning);return 1;}
    }
}
partial class Studio {
    bool switching;
    static bool VendorActive(){return Handover.Active()||Standalone.Watcher();}
    async void OwnerDialog(bool restore,bool confirmed=false){
        if(test||switching||quitting)return;
        if(busy){switching=true;try{for(int i=0;i<60&&busy&&!quitting;i++)await Task.Delay(100);}finally{switching=false;}}
        if(busy||quitting){if(!quitting)Notice("Waiting for USB. Try once the transfer finishes.");return;}
        if(!restore&&Handover.GuiOpen()){MessageBox.Show(this,"Exit L-Connect 3 from the Windows tray, then select Go standalone again.","Display ownership");return;}
        string prompt=restore?"Release the display and restore the saved L-Connect services and launch entries? Automatic USB connection will turn off.":"Only continue if L-Connect controls the screen alone. Do not use this if it handles fans or cooling.\n\nStop and disable the two L-Connect display services and their matching startup entries, then connect directly to USB? L-Connect stays installed. Undo with Startup > Restore L-Connect.";
        switching=true;
        try{
            if(!confirmed&&MessageBox.Show(this,prompt,"Underbar • Display ownership",MessageBoxButtons.OKCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
            if(busy)return;
            wanted=false;Release();usb.Enabled=false;link.Text="Changing display ownership…";
            using(var p=Process.Start(new ProcessStartInfo(Application.ExecutablePath,restore?"--restore-vendor":"--sole-owner"){UseShellExecute=true,Verb="runas",WorkingDirectory=Environment.SystemDirectory})){
                await Task.Run(()=>p.WaitForExit());
                if(quitting)return;
                if(p.ExitCode!=0){Notice("Ownership change did not finish. See Startup.",30);return;}
            }
            o.autoUSB=!restore;if(!restore)o.reconnect=true;
            Change();Notice(restore?"L-Connect startup settings restored.":"Standalone mode enabled. Connecting directly to USB.",15);
        }catch(Exception e){if(!quitting)Notice(e.GetBaseException().Message,20);}
        finally{
            switching=false;
            if(!quitting){
                usb.Enabled=true;
                if(!linked&&!busy){DeviceState();if(o.autoUSB){Arm();Recover();}}
                if(page==15)Page(15);
            }
        }
    }
}