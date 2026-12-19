using System;
using System.IO;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Threading;
using System.Linq;
[assembly:AssemblyTitle("Underbar Studio 8 Setup")]
[assembly:AssemblyVersion("8.0.0.0")]
class Setup {
    static string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\Underbar Studio");
    static string[] files={"UnderbarStudio.exe","Guide.txt","UnderbarRender.lua"};
    const string reg=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\UnderbarStudio6";
    static string Link(Environment.SpecialFolder parent){return Path.Combine(Environment.GetFolderPath(parent),"Underbar Studio.lnk");}
    static string App{get{return Path.Combine(folder,files[0]);}}
    static string Manager{get{return Path.Combine(folder,"Setup.exe");}}
    static void Shortcut(string file,string args=""){
        if(!Path.IsPathRooted(file))throw new IOException("Windows did not report an absolute shortcut path.");
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(file);
        try{link.Arguments=args;link.TargetPath=App;link.IconLocation=App+",0";link.WorkingDirectory=folder;link.Save();}
        finally{Marshal.FinalReleaseComObject(link);Marshal.FinalReleaseComObject(shell);}
    }
    static void Unlink(string file){
        if(!File.Exists(file))return;
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(file);
        try{if(String.Equals(link.TargetPath,App,StringComparison.OrdinalIgnoreCase))File.Delete(file);}
        finally{Marshal.FinalReleaseComObject(link);Marshal.FinalReleaseComObject(shell);}
    }
    static bool Ask(string msg){return MessageBox.Show(msg,"Underbar Studio",MessageBoxButtons.YesNo,MessageBoxIcon.Information)==DialogResult.Yes;}
    delegate bool EnumProc(IntPtr hwnd,IntPtr extra);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc proc,IntPtr extra);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd,out int id);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr hwnd,System.Text.StringBuilder name,int size);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd,uint message,IntPtr w,IntPtr l);
    static void CloseStudio(string target){
        foreach(var p in Process.GetProcessesByName("UnderbarStudio"))using(p){
            if(p.SessionId!=Process.GetCurrentProcess().SessionId||!String.Equals(p.MainModule.FileName,target,StringComparison.OrdinalIgnoreCase))continue;
            EnumWindows((hwnd,arg)=>{
                int id;GetWindowThreadProcessId(hwnd,out id);if(id!=p.Id)return true;
                var title=new System.Text.StringBuilder(80);GetWindowText(hwnd,title,80);
                if(title.ToString().StartsWith("Underbar Studio ")){
                    PostMessage(hwnd,16,IntPtr.Zero,IntPtr.Zero);return false;
                }
                return true;
            },IntPtr.Zero);
            if(!p.WaitForExit(9000))throw new IOException("Use Disconnect and exit from the Studio tray menu, then try again.");
        }
    }
    static bool Equal(string a,string b){return String.Equals(a,b,StringComparison.OrdinalIgnoreCase);}
    static bool Ours(string path,string app){
        if(!File.Exists(path))return false;
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic l=shell.CreateShortcut(path);
        try{return Equal(l.TargetPath,app);}
        finally{Marshal.FinalReleaseComObject(l);Marshal.FinalReleaseComObject(shell);}
    }
    static string restoreFrom;
    static void ValidateSnapshot(string path){
        foreach(var name in files){
            string item=Path.Combine(path,name);
            if(!File.Exists(item)||(File.GetAttributes(item)&FileAttributes.ReparsePoint)!=0)throw new IOException("Incomplete backup.");
        }
        var v=FileVersionInfo.GetVersionInfo(Path.Combine(path,files[0]));
        if(v.ProductName!="Underbar Studio"||v.FileMajorPart<7)throw new IOException("Cannot verify this snapshot.");
    }
    static int Update(string prior){
        string six=Path.Combine(Path.GetDirectoryName(folder),"Underbar Studio 6");
        string seven=Path.Combine(Path.GetDirectoryName(folder),"Underbar Studio 7");
        if(!Equal(prior,six)&&!Equal(prior,seven)&&!Equal(prior,folder))throw new IOException("Unexpected existing installation folder.");
        string original=Path.Combine(prior,files[0]);
        if(!File.Exists(original)||FileVersionInfo.GetVersionInfo(original).ProductName!="Underbar Studio")throw new IOException("Cannot verify the current app.");
        if(Equal(Application.ExecutablePath,Manager)&&restoreFrom==null)return 0;
        bool migrating=!Equal(prior,folder);
        if(migrating&&Directory.Exists(folder)&&Directory.EnumerateFileSystemEntries(folder).Any())throw new IOException("The Studio 8 destination is already occupied.");
        string[] links={Link(Environment.SpecialFolder.Programs),Link(Environment.SpecialFolder.DesktopDirectory),Link(Environment.SpecialFolder.Startup)};
        var old=links.Select(s=>migrating?s.Replace("Underbar Studio.lnk",Path.GetFileName(prior)+".lnk"):s).ToArray();
        bool startup=Ours(old[2],original);
        foreach(string file in links)if(File.Exists(file)&&!Ours(file,original)&&!Ours(file,App))throw new IOException("A different shortcut uses the Studio 8 name.");
        string backup=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Underbar","Rollback",DateTime.Now.ToString("yyyyMMdd-HHmmss"));
        Directory.CreateDirectory(backup);
        foreach(var name in files.Concat(new[]{"Setup.exe"}))File.Copy(Path.Combine(prior,name),Path.Combine(backup,name));
        for(int i=0;i<3;i++)if(Ours(old[i],original))File.Copy(old[i],Path.Combine(backup,i+".lnk"));
        using(var key=Registry.CurrentUser.OpenSubKey(reg,true)){
            var keys=new[]{"DisplayName","DisplayVersion","DisplayIcon","InstallLocation","UninstallString"};
            var values=keys.Select(k=>key.GetValue(k)).ToArray();
            CloseStudio(original);
            bool free;
            using(var gate=new Mutex(false,@"Local\UnderbarStudio6",out free)){
                if(!free)throw new IOException("Exit the running Underbar instance and retry.");
                try{
                    if(restoreFrom!=null){
                        ValidateSnapshot(restoreFrom);
                        foreach(string name in files)File.Copy(Path.Combine(restoreFrom,name),Path.Combine(folder,name),true);
                    }else{
                        Extract();File.Copy(Application.ExecutablePath,Manager,true);
                        if(FileVersionInfo.GetVersionInfo(App).FileMajorPart!=8)throw new IOException("Studio 8 extraction failed.");
                    }
                    for(int i=0;i<3;i++)if((i!=1||Path.IsPathRooted(links[i]))&&(i!=2||startup))Shortcut(links[i],i==2?"--tray":"");
                    key.SetValue("DisplayName","Underbar Studio "+FileVersionInfo.GetVersionInfo(App).FileMajorPart);key.SetValue("DisplayVersion",AssemblyName.GetAssemblyName(App).Version.ToString(3));key.SetValue("DisplayIcon",App);
                    key.SetValue("InstallLocation",folder);key.SetValue("UninstallString","\""+Manager+"\" --uninstall");
                    if(migrating)foreach(string link in old)if(Ours(link,original))File.Delete(link);
                }catch{
                    foreach(var link in links)Unlink(link);
                    for(int i=0;i<3;i++)if(File.Exists(Path.Combine(backup,i+".lnk")))File.Copy(Path.Combine(backup,i+".lnk"),old[i],true);
                    for(int i=0;i<keys.Length;i++)if(values[i]!=null)key.SetValue(keys[i],values[i]);
                    foreach(var name in files.Concat(new[]{"Setup.exe"})){
                        if(name=="Setup.exe"&&restoreFrom!=null)continue;if(migrating)File.Delete(Path.Combine(folder,name));else File.Copy(Path.Combine(backup,name),Path.Combine(prior,name),true);
                    }
                    throw;
                }
            }
        }
        using(var app=Process.Start(App,"--tray"))if(app.WaitForExit(2700))throw new IOException("Studio exited during startup. The earlier binaries remain in "+backup);
        return 0;
    }
    static void Extract(){
        Directory.CreateDirectory(folder);
        foreach(var f in files){
            using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(f))
            using(var dest=File.Create(Path.Combine(folder,f)))s.CopyTo(dest);
        }
    }
    [STAThread] static int Main(string[] args){
        bool verify=args.Contains("--verify"),silent=args.Contains("--upgrade");
        try{
            if(verify){
                folder=Path.Combine(Path.GetTempPath(),"Underbar-verify-"+Guid.NewGuid().ToString("N"));Extract();
                foreach(var name in files){var path=Path.Combine(folder,name);if(!File.ReadAllBytes(path).SequenceEqual(File.ReadAllBytes(Path.Combine(Application.StartupPath,name))))return 2;File.Delete(path);}
                Directory.Delete(folder,false);return 0;
            }
            Application.EnableVisualStyles();
            if(args.Contains("--uninstall")){
                using(var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\UnderbarFrames6")){
                    if(key!=null){
                        if(!Ask("Remove the automatic FPS service before uninstalling? Windows will ask for approval."))return 0;
                        using(var frames=Process.Start(new ProcessStartInfo(App,"--remove-frames"){UseShellExecute=true,Verb="runas"})){
                            frames.WaitForExit();if(frames.ExitCode!=0)return 1;
                        }
                    }
                }
                using(var key=Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\UnderbarClock6")){
                    if(key!=null){
                        if(!Ask("Remove the pre-login clock first? Windows will ask for approval. Cancel to keep both installed."))return 0;
                        using(var clock=Process.Start(new ProcessStartInfo(App,"--remove-clock"){UseShellExecute=true,Verb="runas"})){
                            clock.WaitForExit();if(clock.ExitCode!=0)return 1;
                        }
                    }
                }
                if(!Ask("Uninstall Underbar Studio and remove its shortcuts? Settings and game history will be preserved."))return 0;
                CloseStudio(App);
                if(String.Equals(Application.ExecutablePath,Manager,StringComparison.OrdinalIgnoreCase)){
                    var tmp=Path.Combine(Path.GetTempPath(),"Underbar-removal-"+Guid.NewGuid().ToString("N")+".exe");
                    File.Copy(Manager,tmp);Process.Start(tmp,"--finish-removal");return 0;
                }
            }
            if(args.Contains("--finish-removal")||args.Contains("--uninstall")){
                if(!args.Contains("--uninstall")&&!Path.GetFileName(Application.ExecutablePath).StartsWith("Underbar-removal-"))return 2;
                using(var key=Registry.CurrentUser.OpenSubKey(reg)){if(key==null||!String.Equals(key.GetValue("InstallLocation") as string,folder,StringComparison.OrdinalIgnoreCase))return 2;}
                Thread.Sleep(400);
                foreach(var f in files)File.Delete(Path.Combine(folder,f));
                foreach(var loc in new[]{Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.Programs,Environment.SpecialFolder.Startup})Unlink(Link(loc));
                File.Delete(Manager);Registry.CurrentUser.DeleteSubKey(reg,false);
                if(!Directory.EnumerateFileSystemEntries(folder).Any())Directory.Delete(folder,false);
                MessageBox.Show("Underbar Studio was removed. Your settings and history are preserved.","Underbar");return 0;
            }
            string prior=null;
            using(var k=Registry.CurrentUser.OpenSubKey(reg))if(k!=null)prior=k.GetValue("InstallLocation") as string;
            if(args.Length==2&&args[0]=="--restore-local"){
                if(!Equal(prior,folder)||!Equal(Application.ExecutablePath,Manager)||!System.Text.RegularExpressions.Regex.IsMatch(args[1],@"^\d{8}-\d{6}$"))return 2;
                restoreFrom=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Underbar","Rollback",args[1]);
                ValidateSnapshot(restoreFrom);
                if(!Ask("Restart Studio with the local backup from "+args[1]+"? Only use trusted backups. The current version will be backed up first."))return 0;
                return Update(prior);
            }
            if(prior!=null){
                if(!silent&&!Ask("Update Underbar to 8.0 and restart it in the tray?\n\nExisting startup, USB, audio, notification and FPS preferences carry over. The previous build and settings are retained. No administrator access is needed."))return 0;
                return Update(prior);
            }
            if(silent)throw new IOException("Could not find your existing Underbar installation in this Windows account.");
            if(!Ask("Install Underbar Studio for this Windows user?\n\n"+folder+"\n\nAdds Desktop and Start menu shortcuts. No vendor driver required. Startup is optional. Exit older versions first."))return 0;
            if(File.Exists(App))using(var key=Registry.CurrentUser.OpenSubKey(reg))if(key==null)throw new IOException("Another copy already occupies the installation folder.");
            Extract();if(!String.Equals(Application.ExecutablePath,Manager,StringComparison.OrdinalIgnoreCase))File.Copy(Application.ExecutablePath,Manager,true);
            using(var key=Registry.CurrentUser.CreateSubKey(reg)){
                key.SetValue("DisplayName","Underbar Studio "+FileVersionInfo.GetVersionInfo(App).FileMajorPart);key.SetValue("DisplayVersion",AssemblyName.GetAssemblyName(App).Version.ToString(3));key.SetValue("DisplayIcon",App);
                key.SetValue("InstallLocation",folder);key.SetValue("UninstallString","\""+Manager+"\" --uninstall");
            }
            Shortcut(Link(Environment.SpecialFolder.Programs));Shortcut(Link(Environment.SpecialFolder.DesktopDirectory));
            bool start=Ask("Start Underbar in the tray at sign-in, wait for a free screen and enable automatic switching? L-Connect will not be stopped. The optional pre-login clock is available separately in Startup.");
            if(start){
                using(var p=Process.Start(new ProcessStartInfo(App,"--prepare-start"){UseShellExecute=false,CreateNoWindow=true})){
                    p.WaitForExit();if(p.ExitCode!=0)throw new IOException("Could not save preferences. Use Startup in Studio.");
                }
                Shortcut(Link(Environment.SpecialFolder.Startup),"--tray");
            }
            if(Ask("Underbar Studio installed. Launch now? Spotify groove uses the Windows output mix during Spotify playback. Local Codex usage is enabled. Both can be changed in Studio."))Process.Start(App);
            return 0;
        }catch(Exception ex){if(silent){try{File.WriteAllText(Path.Combine(Application.StartupPath,"Upgrade-error.txt"),ex.GetBaseException().Message);}catch{}}else if(!verify)MessageBox.Show(ex.GetBaseException().Message,"Underbar Setup",MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;}
    }
}

