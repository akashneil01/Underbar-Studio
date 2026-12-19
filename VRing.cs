using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using System.Threading.Tasks;
using Windows.UI.Notifications.Management;

// Immutable snapshot handed to the USB thread. Upper LEDs run in the opposite direction to lower LEDs.
class StatusRing {
    public int[] map;
    public bool flip,mic,cam,activeAI,progressEnabled;
    public int cpu=-1,gpu=-1,progress=-1,volume=-1;
    public double agenda=-1;
    public Signal now;
    public Color[] marks=new Color[10];
    public static int Zone(int i){return i>=30?(59-i)/10+1:i/10+4;}
    public Color Pixel(Color c,int i,double t){
        int j=flip?(i+30)%60:i,z=Zone(j),job=map[z-1],pos=j<30?j:59-j;
        double wave=Hue.Wave(t*.6);
        if(job==9)c=Color.Black;
        if(job==4&&cpu>=0)c=Hue.Heat(cpu);
        if(job==5&&gpu>=0)c=Hue.Heat(gpu);
        if(job==2&&activeAI)c=Hue.Mix(Color.Teal,Color.Aquamarine,wave);
        if(job==3&&agenda>=0&&pos%10<Math.Ceiling(agenda*10))c=Color.Orange;
        if((job==6||progressEnabled&&z==5&&job==0)&&progress>=0)c=pos%10<Math.Ceiling(progress/10.0)?Color.Aquamarine:Color.FromArgb(10,25,37);
        if(!marks[job].IsEmpty)c=Hue.Mix(Color.Black,marks[job],.35+.65*wave);
        if(volume>=0)c=pos<Math.Ceiling(volume*.30)?Color.FromArgb(90,208,255):Color.FromArgb(10,17,32);
        if(now!=null&&now.code!="Volume"&&(now.zone==7||now.zone==z)){
            double u=now.zone==7?j/60.0:pos%10/10.0,v=t%1.65;
            double brightness=now.pattern==1?(v<.23||v>.39&&v<.62?1:.08):
                now.pattern==2?.15+.85*wave:now.pattern==3?.07+.93*Math.Pow(Hue.Wave(u-t*.86),5):
                now.pattern==4?1:.2+.8*Hue.Wave(u*2-t);
            var accent=now.channel=="Gmail"?Hue.Mix(now.color,Color.White,Hue.Wave(u-t)):now.color;
            c=Hue.Mix(Color.Black,accent,brightness*now.power/100.0);
        }
        if(mic&&(job==7||j>=44&&j<=45))c=Color.OrangeRed;
        if(cam&&(job==8||j>=46&&j<=47))c=Color.LimeGreen;
        return c;
    }
}
partial class Studio {
    readonly WindowsInbox winBox=new WindowsInbox();
    readonly Inbox box=new Inbox();
    bool nightNow{get{return o.Dark(DateTime.Now);}}
    int ContextNow{get{return d.meeting?4:matched?1:song.playing?(song.video?3:2):0;}}
    void ClearPrivate(){
        StopBatch();d.matchUpdate=null;d.updated.Clear();d.tasks.Clear();d.live=new ScoreFeed();d.assistant="";winBox.Reset();box.Reset();UpdateRecent();d.alert.Clear();allCam=allMic=false;online=null;lastVol=-1;volumeUntil=DateTime.MinValue;
        if(fading!=null){fading.Dispose();fading=null;}
        lastFace=-1;hadOverlay=true;
        if(screen.Image!=null){var old=screen.Image;screen.Image=new Bitmap(1920,480);old.Dispose();}
    }
    void ClearInbox(){d.updated.Clear();d.tasks.Clear();box.Clear();UpdateRecent();d.alert.Clear();Frame();}
    void Receive(Signal n){
        if(quitting||sleeping||locked||o.privacy||o.quietNow)return;
        SportsSignal(n);if(n.id=="")n.id="local/"+n.app;
        if(DeskAlerts(n)&&box.Receive(o,n,DateTime.UtcNow,ContextNow,nightNow)&&matched&&foreground.ToLowerInvariant().StartsWith("rdr2")&&!n.urgent)n.power=Math.Min(n.power,35);
    }
    async void AccessWindows(){
        if(o.listenWindows){o.listenWindows=false;ClearPrivate();winBox.status="Windows access off";SavePage();return;}
        if(o.privacy){Notice("Turn off privacy mode to connect Windows.");return;}
        if(MessageBox.Show(this,"Allow Underbar to read new Windows notifications from all apps on this PC? Rules filter them locally after access. Previews and recent activity start off. Disconnect any time in Notifications.","Connect Windows notifications",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
        try{
            var access=await WindowsInbox.Ask();
            if(quitting||o.privacy)return;
            o.listenWindows=access==UserNotificationListenerAccessStatus.Allowed;
            winBox.Reset();winBox.status=o.listenWindows?"Checking Windows":"Access "+access+" / check Windows privacy settings";
        }catch(Exception ex){winBox.status="Windows access failed / "+ex.GetBaseException().HResult.ToString("X8");}
        if(!quitting)SavePage();
    }
    async void ReadWindows(){
        if(!o.listenWindows||o.privacy||o.quietNow||test||sleeping||locked||winBox.busy)return;
        await winBox.Poll(box,Receive);
        if(!quitting&&o.listenWindows&&winBox.status.StartsWith("Access unavailable")){
            o.listenWindows=false;ClearPrivate();Change();if(page==17)Page(17);
        }
    }
    void UpdateRing(){
        if(o.effect==0||o.effect==7||locked||sleeping)return;
        if(o.nightRing&&nightNow)lights.brightness=Math.Min(15,lights.brightness);
        if(o.privacy||o.quietNow)return;
        var utc=DateTime.UtcNow;
        var active=box.current;
        if(active!=null&&(!active.Active(utc)||active.job==2&&!o.alertLight))active=null;
        var ring=new StatusRing{map=o.smartRing?(int[])o.segments.Clone():new int[6],flip=o.flip,now=active,
            mic=o.ioRing&&allMic,cam=o.ioRing&&allCam,cpu=stats.ct,gpu=stats.gt,activeAI=o.signal&&o.usage&&d.ai.data.Stage(utc)=="Working",
            progressEnabled=o.smartRing,volume=o.volumeRing&&utc<volumeUntil?lastVol:-1,
            progress=o.renderRing&&d.photos>=0&&d.photos<100?d.photos:o.renderRing&&d.progress>=0?d.progress:o.steamRing?steamPct:-1};
        if(o.agendaRing&&agendaMinutes>=0&&agendaMinutes<=10)ring.agenda=1-agendaMinutes/10;
        if(o.smartRing&&o.usage&&o.signal){
            if(d.ai.Low(o.warnAt,utc))ring.marks[2]=Color.Orange;
            if(o.donePulse&&d.ai.Pulse(utc))ring.marks[2]=Color.SpringGreen;
        }
        if(o.stickRing&&o.smartRing)foreach(var n in box.marks)
            if(n.job!=0&&(n.job!=2||o.alertLight))ring.marks[n.job]=n.color;
        lights.statusRing=ring;
    }
    bool hadOverlay;
    bool Overlay{get{return !o.privacy&&!o.quietNow&&box.current!=null&&box.current.mode<=2&&box.current.Active(DateTime.UtcNow);}}
    void OverlayCard(Bitmap bmp){
        hadOverlay=Overlay;if(!hadOverlay)return;
        var x=box.current;
        if(o.pills&&x.mode==1){Pill(bmp,x);return;}
        PaintCard(bmp,x,o.peekText&&!d.meeting,(DateTime.UtcNow-x.stamp).TotalSeconds,o.eco||!o.smooth);
    }
    static void PaintCard(Bitmap bmp,Signal x,bool preview,double elapsed,bool still){
        bool big=x.mode==2;
        string top=x.app.ToUpperInvariant(),detail=preview&&x.title!=""?x.title:x.label;
        string caption=preview&&x.title!=""?(x.call?x.label:x.body!=""?x.body:x.label):
            x.call?"Answer on your PC":x.privateData?"Open "+x.app+" to view":x.body;
        if(!x.privateData)caption=x.body;
        var ink=x.color;
        using(var g=Graphics.FromImage(bmp)){
            g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            double phase=still?1:Math.Min(1,Math.Min(elapsed/.28,(x.seconds-elapsed)/.34));
            int h=big?480:158;g.TranslateTransform(0,480-h+(float)(h*Math.Pow(1-Math.Max(0,phase),3)));
            using(var bg=new LinearGradientBrush(new Rectangle(0,0,1920,h),Hue.Mix(Ink.bg,ink,.19),Ink.bg,0f))
                g.FillRectangle(bg,0,0,1920,h);
            using(var brush=new SolidBrush(ink)){
                g.FillRectangle(brush,0,0,1920,4);
                g.FillRectangle(brush,0,h-7,(int)(1920*Math.Max(0,1-elapsed/x.seconds)),7);
                int cx=big?240:95,cy=big?240:79,r=big?102:47;
                if(big)for(int k=0;k<3;k++){
                    int extra=15+k*22+(int)(Hue.Wave(elapsed*.65)*14);
                    using(var pen=new Pen(Color.FromArgb(115-k*30,ink),4))g.DrawEllipse(pen,cx-r-extra,cy-r-extra,2*(r+extra),2*(r+extra));
                }
                g.FillEllipse(brush,cx-r,cy-r,r*2,r*2);
                string icon=x.call?"\uE717":x.missed?"\uE815":x.job==3?"\uE715":x.job==1?"\uE8BD":x.job==2?"\uE945":x.channel=="Battery"?"\uE850":"\uEA8F";
                Ink.Draw(g,icon,cx-r,cy,2*r,r,Ink.bg,true,"Segoe MDL2 Assets");
            }
            if(big){
                Ink.Draw(g,top,474,108,1270,43,ink);
                Ink.Draw(g,detail,465,222,1405,101,Ink.text);
                Ink.Draw(g,caption,475,348,1390,44,Ink.muted);
            }else{
                Ink.Draw(g,top,177,77,344,37,ink);
                Ink.Draw(g,detail,535,caption==""?76:52,1330,50,Ink.text);
                if(caption!="")Ink.Draw(g,caption,537,110,1325,33,Ink.muted);
            }
        }
    }
}
