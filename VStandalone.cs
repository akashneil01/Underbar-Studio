using System;
using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;
using System.Drawing;
using System.Runtime.InteropServices;

static class Standalone {
    public static string WaitReason(int count,bool inUse,bool sleeping){
        if(sleeping)return "Sleeping";
        if(inUse)return "Waiting for L-Connect";
        if(count==0)return "Waiting for USB";
        if(count!=1)return "Attach one LCD";
        return "";
    }
    public static string ActionLabel(bool blocked,bool retry){return blocked?"Go standalone":retry?"Stop retry":"Connect USB";}
    public static int Delay(int tries){return tries<3?2:tries<7?5:15;}
    public static bool Watcher(){
        try{using(var s=new System.ServiceProcess.ServiceController(Handover.Watcher))return s.Status!=System.ServiceProcess.ServiceControllerStatus.Stopped;}
        catch{return false;}
    }
}
partial class Studio {
    [DllImport("wtsapi32.dll")]static extern bool WTSRegisterSessionNotification(IntPtr h,uint flags);
    [DllImport("wtsapi32.dll")]static extern bool WTSUnRegisterSessionNotification(IntPtr h);
    bool sleeping,locked,resetPending;
    void Arm(){
        if(test||linked||busy||quitting)return;
        wanted=true;tries=0;retryAt=DateTime.MinValue;usb.Text="Stop retry";
    }
    void AutoUSB(bool on){
        o.autoUSB=on;
        if(on)Arm();else if(!linked&&!busy){wanted=false;Release();DeviceState();}
    }
    void RestartDisplay(){
        if(busy){resetPending=true;return;}
        wanted=false;Release();DeviceState();Arm();Recover();
    }
    void Park(){
        frameClient.Request(0,false);
        if(busy){resetPending=true;return;}
        bool resume=wanted||linked;
        if(linked&&panel!=null){
            try{
                if(edge!=null&&o.effect!=0){edge.Set(new EdgeState{effect=7});Thread.Sleep(75);}
                using(var black=new Bitmap(1920,480))panel.Show(black,false);
            }catch{}
        }
        Release();wanted=resume;retryAt=DateTime.MinValue;
    }
    void Power(int msg,int code){
        if(msg==0x218&&code==4){sleeping=true;ClearPrivate();output.enabled=false;Park();}
        if(msg==0x218&&(code==7||code==18||code==6)){
            sleeping=false;nextUsage=DateTime.MinValue;retryAt=DateTime.MinValue;tries=0;
        }
        if(msg==0x2b1&&(code==7||code==2)){
            locked=true;ClearPrivate();output.enabled=false;remote.Stop();ForgetAI();Park();
        }
        if(msg==0x2b1&&(code==8||code==1)){
            locked=false;retryAt=DateTime.MinValue;tries=0;
        }
        if(msg==0x219&&(code==7||code==0x8000)&&!linked){retryAt=DateTime.MinValue;tries=0;}
    }
    void Lost(bool start){
        linked=false;
        if(edge!=null){edge.Dispose();edge=null;}if(panel!=null){panel.Dispose();panel=null;}
        if(!o.reconnect||lease!=null){
            wanted=false;Release();DeviceState();return;
        }
        DelayUSB("Retrying USB");
    }
    void DelayUSB(string status){
        if(!o.reconnect){wanted=false;DeviceState();return;}
        int delay=Standalone.Delay(tries++);
        retryAt=DateTime.UtcNow.AddSeconds(delay);usb.Text="Stop retry";
        link.ForeColor=Ink.muted;link.Text=status+"    /    "+delay+"s";
    }
    void Recover(){
        if(switching||busy||!wanted||sleeping||locked||test)return;
        if(linked){tries=0;return;}
        if(DateTime.UtcNow<retryAt)return;
        if(!o.reconnect&&tries>0){wanted=false;DeviceState();return;}
        try{
            bool gui=Handover.GuiOpen();bool inUse=VendorActive();
            if(gui||inUse){
                retryAt=DateTime.UtcNow.AddSeconds(4);link.ForeColor=Ink.muted;
                link.Text=gui?"Exit L-Connect 3 in the tray":"L-Connect is holding USB";
                usb.Text=Standalone.ActionLabel(true,true);tips.SetToolTip(usb,"Switch once to direct USB control. Restore from Startup.");
                return;
            }
            var reason=Standalone.WaitReason(Panel.Find().Length,false,false);
            if(reason!=""){DelayUSB(reason);return;}
            StartUSB(false);
        }catch{DelayUSB("USB unavailable");}
    }
}