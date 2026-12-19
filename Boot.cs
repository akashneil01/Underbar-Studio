using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.ServiceProcess;
using System.Threading;
using System.Globalization;

// Small independent executable. No user profile, IPC, network or UI in session 0.
sealed class Sound { public float[] bands=new float[36]; }
static class Handover {
    internal static bool Active(){
        foreach(string name in new[]{"LConnectService","LConnectServiceWatcher"}){
            try{using(var sc=new ServiceController(name))if(sc.Status!=ServiceControllerStatus.Stopped)return true;}
            catch(InvalidOperationException e){var w=e.InnerException as System.ComponentModel.Win32Exception;if(w==null||w.NativeErrorCode!=1060)return true;}
            catch{return true;}
        }
        return false;
    }
}
sealed class Boot : ServiceBase {
    readonly ManualResetEvent stop=new ManualResetEvent(false);
    readonly AutoResetEvent changed=new AutoResetEvent(false);
    volatile bool signedIn,sleeping;
    Thread worker;
    Boot(){ServiceName="UnderbarClock6";CanHandleSessionChangeEvent=true;CanHandlePowerEvent=true;CanShutdown=true;AutoLog=false;}
    static bool UserPresent(){
        foreach(var name in new[]{"explorer","UnderbarStudio","L-Connect 3"}){
            var list=Process.GetProcessesByName(name);
            foreach(var item in list)item.Dispose();
            if(list.Length>0)return true;
        }
        return false;
    }
    protected override void OnStart(string[] args){
        signedIn=UserPresent();
        worker=new Thread(Loop){IsBackground=true};worker.Start();
    }
    protected override void OnSessionChange(SessionChangeDescription c){
        if(c.Reason==SessionChangeReason.SessionLogon||c.Reason==SessionChangeReason.SessionUnlock)signedIn=true;
        if(c.Reason==SessionChangeReason.SessionLogoff)signedIn=false;
        changed.Set();
    }
    protected override bool OnPowerEvent(PowerBroadcastStatus p){
        if(p==PowerBroadcastStatus.Suspend)sleeping=true;
        if(p==PowerBroadcastStatus.ResumeAutomatic||p==PowerBroadcastStatus.ResumeSuspend||p==PowerBroadcastStatus.ResumeCritical)sleeping=false;
        changed.Set();return true;
    }
    protected override void OnStop(){stop.Set();if(worker!=null)worker.Join(7000);}
    protected override void OnShutdown(){OnStop();}
    static Bitmap Clock(DateTime t){
        var b=new Bitmap(1920,480);
        using(var g=Graphics.FromImage(b))
        using(var date=new Font("Segoe UI",43,FontStyle.Bold,GraphicsUnit.Pixel))
        using(var big=new Font("Segoe UI Black",206,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
            g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.FromArgb(5,11,20));
            g.DrawString("U N D E R B A R",date,Brushes.Aquamarine,960,67,fmt);
            g.DrawString(t.ToString("HH:mm",CultureInfo.InvariantCulture),big,Brushes.White,960,214,fmt);
            g.DrawString(t.ToString("dddd   dd MMMM",CultureInfo.InvariantCulture),date,Brushes.LightSteelBlue,960,390,fmt);
            for(int i=0;i<60;i++)g.FillRectangle(i<=t.Second?Brushes.Aquamarine:Brushes.DarkSlateGray,62+30*i,457,24,7);
        }return b;
    }
    void Loop(){
        var waits=new WaitHandle[]{stop,changed};
        while(!stop.WaitOne(0)){
            int delay=2500;
            try{
                if(!signedIn&&!sleeping&&!UserPresent()&&!Handover.Active()&&Panel.Find().Length==1){
                    using(var panel=new Panel())using(var ring=new Edge()){
                        panel.Start();
                        if(!signedIn&&!sleeping)ring.Set(new EdgeState{effect=1,a=Color.Turquoise,b=Color.MediumPurple,period=25,brightness=14});
                        while(!signedIn&&!sleeping&&!stop.WaitOne(0)&&!UserPresent()&&!Handover.Active()){
                            using(var frame=Clock(DateTime.Now))panel.Show(frame,false);
                            if(WaitHandle.WaitAny(waits,1000)!=WaitHandle.WaitTimeout)break;
                        }
                        if(sleeping&&!signedIn){
                            ring.Set(new EdgeState{effect=7});Thread.Sleep(75);
                            using(var blank=new Bitmap(1920,480))panel.Show(blank,false);
                        }
                    }
                }
            }catch{delay=7000;}
            if(WaitHandle.WaitAny(waits,delay)==0)break;
        }
    }
    static int Main(string[] args){
        if(args.Length==1&&args[0]=="--check"){
            using(var b=Clock(new DateTime(2026,12,17,20,32,41))){
                b.Save("Boot.png",System.Drawing.Imaging.ImageFormat.Png);
                return Panel.Encode(b,false).Length<=512000?0:1;
            }
        }
        if(Environment.UserInteractive)return 2;
        ServiceBase.Run(new Boot());return 0;
    }
}