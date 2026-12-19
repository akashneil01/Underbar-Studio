using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;
using System.Web.Script.Serialization;

partial class Studio {
    void ValidateSeven(Action<string> pass){
        var now=DateTime.UtcNow;
        try{pass("Windows notification API status only / "+Windows.UI.Notifications.Management.UserNotificationListener.Current.GetAccessStatus().ToString());}catch(Exception ex){pass("Windows status unavailable in test host / "+ex.GetBaseException().HResult.ToString("X8"));}
        var model=new Options().Validate();
        var inbox=new Inbox();
        var mail=Signal.Toast("m","Outlook","","Sam","Subject");
        var call=Signal.Toast("c","WhatsApp","","Taylor","Incoming video call");
        var m=Signal.Toast("win/1","WhatsApp","","Alex","Private message");
        Check(inbox.Receive(model,m,now,1,false)&&m.mode==3&&m.title==""&&m.body==""&&inbox.skipped==1,"In-game privacy");
        Check(!inbox.Receive(model,Signal.Toast("2","WhatsApp","","Alex","Private message"),now,1,false),"Repeated message");
        Check(inbox.Receive(model,call,now,1,false)&&inbox.current==call&&call.mode==2&&call.title=="","Call priority");
        inbox.Dismiss("c");inbox.Tick(now);Check(inbox.current==m,"Restore lower priority");
        inbox.Dismiss("win/1");Check(inbox.marks.Count==0,"Clear marker");
        Check(!inbox.Receive(model,mail,now,3,false),"Video suppression");
        Check(inbox.history.Count==0,"No history by default");
        var missed=Signal.Toast("3","WhatsApp","","Taylor","Missed voice call");
        Check(missed.missed&&!missed.call&&inbox.Receive(model,missed,now,0,false),"Missed call");
        inbox.Tick(now.AddSeconds(10));Check(inbox.current==null&&inbox.marks.Count==1,"Latch until dismissed");
        var win=new WindowsInbox();var snap=new WindowsInbox.Snapshot{allowed=true};snap.ids["3"]=1;
        win.Apply(snap,inbox,t=>{});win.Apply(new WindowsInbox.Snapshot{allowed=true},inbox,t=>{});
        Check(inbox.marks.Count==0,"Windows remove");
        Check(Signal.Toast("t","Microsoft Teams","","Sam","Incoming call").call,"Teams call");
        Check(Signal.Toast("w","Windows Security","","Critical warning","").urgent,"Warning");
        Check(Signal.Toast("g","Chrome","","mail.google.com","New mail").channel=="Gmail","Gmail");
        pass("Incoming calls, private previews, removal, latching, gaming, video, priority, duplicate and expiry policies");
        inbox.Reset();model.peekText=model.keepRecent=true;model.priorityNames="Alex";
        model.routes.Add(new SignalRule{app="WhatsApp",mode=4});
        model.routes.Add(new SignalRule{app="WhatsApp",context=1,zone=6,hex="ABCDEF",mode=3,pattern=4,seconds=8,power=25});
        var x=Signal.Toast("x","WhatsApp","","Alex","Hi");
        Check(!inbox.Receive(model,x,now,0,false)&&inbox.Receive(model,x,now,1,false),"Rule precedence");
        Check(x.zone==6&&x.color.B==239&&x.priority&&x.power==25&&x.seconds==8&&x.pattern==4,"Custom");
        model.routes.Clear();
        var meeting=Signal.Toast("meet","Outlook","","Customer","Sensitive");
        Check(inbox.Receive(model,meeting,now,4,false)&&meeting.title==""&&meeting.body=="","Meeting redaction");
        Check(inbox.history.All(h=>!h.Contains("Sensitive")&&!h.Contains("Alex")),"Metadata only");
        model.privacy=true;Check(!inbox.Receive(model,mail,now,0,false),"Privacy");
        model.privacy=false;model.quietNow=true;Check(!inbox.Receive(model,call,now,0,false),"DND");
        var prev=new JavaScriptSerializer().Deserialize<Options>("{\"autoUSB\":true,\"liveLimits\":true,\"effect\":1}").Validate();
        Check(prev.autoUSB&&prev.liveLimits&&!prev.listenWindows&&!prev.peekText&&prev.segments.Length==6,"Upgrade defaults");
        pass("Custom rules, VIP matching, meeting redaction, memory-only history, privacy, DND and 6.x migration");
        var ring=new StatusRing{map=prev.segments,now=x};
        var frame=new EdgeState{effect=4,a=Color.Navy,brightness=100,statusRing=ring};
        for(int i=0;i<60;i++){
            Check(StatusRing.Zone(i)==(i<30?4+i/10:1+(59-i)/10),"Ring orientation");
            Check(frame.At(i,0).ToArgb()==(i>=20&&i<30?Hue.Mix(Color.Black,x.color,.25):Color.Navy).ToArgb(),"Zone isolation");
        }
        ring.volume=50;ring.now=null;
        Check(frame.At(0,0).B==255&&frame.At(15,0).B==32,"Volume");
        ring.mic=ring.cam=true;Check(frame.At(45,0).R==255&&frame.At(46,0).G==205,"Devices");
        frame.effect=7;Check(frame.At(45,0).R==0,"Off");
        var job=SteamJob.Parse("\"appid\" \"89\" \"StateFlags\" \"1026\" \"BytesToDownload\" \"100\" \"BytesDownloaded\" \"35\"");
        Check(job!=null&&job.percent==35&&!job.finished,"Steam progress");
        Check(SteamJob.Parse("\"StateFlags\" \"4\" \"BytesToDownload\" \"100\" \"BytesDownloaded\" \"0\"")==null,"Inactive download");
        pass("Six physical zones across 60 LEDs, volume, camera, microphone, blackout and Steam progress");
        for(int panelNo=0;panelNo<5;panelNo++){
            ShowInbox(panelNo);Application.DoEvents();
            foreach(Control c in body.Controls)Check(c.Right<=body.Width&&c.Bottom<=body.Height,"Bounds "+c.Text);
            using(var pic=new Bitmap(Width,Height)){DrawToBitmap(pic,new Rectangle(0,0,Width,Height));pic.Save("inbox"+panelNo+".png",ImageFormat.Png);}
        }
        foreach(bool full in new[]{true,false})using(var bmp=new Bitmap("Desk22.png")){
            var n=full?Signal.Toast("c","WhatsApp","","Alex Morgan","Incoming voice call"):Signal.Toast("m","Outlook","","Studio team","Your weekly digest is ready");
            PaintCard(bmp,n,true,1.5,false);bmp.Save(full?"Call.png":"Mail.png",ImageFormat.Png);
        }
        pass("5 notification panels and 1920 x 480 synthetic call and mail images");
    }
}
