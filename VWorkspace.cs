using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using System.Diagnostics;
using System.Linq;

partial class Studio {
    void WorkspacePage(int n){
        if(n==14){
            Toggle("Follow AI apps",0,0,o.ai,v=>{o.ai=v;ForgetAI();});
            Toggle("Completion flash",1,0,o.donePulse,v=>o.donePulse=v);
            Toggle("Usage readings",2,0,o.usage,v=>{o.usage=v;ForgetAI();if(v)PollUsage();else{o.liveLimits=false;BeginInvoke(new Action(()=>{if(page==14)Page(14);}));}});
            Btn("Show AI desk",3,0,()=>Pin(22),true);
            Toggle("AI edge cues",0,1,o.signal,v=>o.signal=v);
            Toggle("Live limits",1,1,o.liveLimits,v=>{o.liveLimits=v;ForgetAI();if(v){o.usage=true;AccountLimits(true);BeginInvoke(new Action(()=>{if(page==14)Page(14);}));}});
            Choices("Alert at % left",2,1,new[]{0,5,10,15,20,25,30},o.warnAt,v=>o.warnAt=v);
            Btn("Refresh readings",3,1,()=>{reader=new CodexReader();PollUsage();AccountLimits(true);});
            Toggle("Follow work apps",0,2,o.autoFlow,v=>o.autoFlow=v);
            Btn("Edit work apps",1,2,()=>{var val=Ask("Work apps","Executable names separated by commas. Active time stops after 2 minutes idle.",o.flowApps,true);if(val!=null){o.flowApps=val;Change();}});
            Btn("Show work desk",2,2,()=>Pin(23));Btn("Usage & privacy",3,2,()=>MessageBox.Show(this,
                "Refresh readings asks your installed Codex client for ChatGPT usage once. Live limits checks at startup, every 3 minutes during AI use and after a reset. Failed checks retry while active. It uses the client sign-in and does not send prompts. The dashboard shows percent remaining and the actual window. Local readings expire after 10 minutes or at reset.\n\nUsage readings can recognize visible Settings > Usage labels. AI alerts > Browser titles extends this to supported browsers. Privacy mode clears all readings.","AI desk"));
        }else{
            Btn("Start with Windows",0,0,()=>{Startup(true);o.autoUSB=o.reconnect=true;o.pin=-1;Change();Arm();Page(15);},true);
            Btn("Stop auto-start",1,0,()=>{Startup(false);Page(15);});
            Toggle("Auto USB",2,0,o.autoUSB,AutoUSB);
            Toggle("Retry until ready",3,0,o.reconnect,v=>o.reconnect=v);
            Btn("Install boot clock",0,1,()=>ClockCommand(true));
            Btn("Remove boot clock",1,1,()=>ClockCommand(false));
            bool backup=OwnerSettings.Saved;
            Btn(backup?"Restore L-Connect":"Go standalone",2,1,()=>OwnerDialog(backup),!backup);
            Btn("Open app folder",3,1,OpenAppFolder);
            string start=File.Exists(StartPath)?"On":"Off";
            string service=ClockSetup.State();
            info=LabelAt(body,"Sign-in   "+start+"      /      Pre-login clock   "+service+"      /      L-Connect   "+(VendorActive()||Handover.GuiOpen()?"Active":backup?"Disabled • standalone":"No active owner detected"),5,126,1050,55,16,Ink.muted);
        }
    }
    static string StartPath{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup),"Underbar Studio.lnk");}}
    void OpenAppFolder(){Process.Start(Path.Combine(Environment.SystemDirectory,@"..\explorer.exe"),"/select,\""+Application.ExecutablePath+"\"");}
}
partial class Faces {
    void Meter(int x,int y,int w,int value,Color tint){
        int steps=30;
        for(int i=0;i<steps;i++)Fill(i<Math.Round(value*steps/100.0)?tint:line,x+i*w/steps,y,w/steps-5,20);
    }
    void Allowance(int x,WindowLimit w,bool weekly,DateTime now,Color tone){
        int n=w==null?-1:w.Left(now);
        if(n>=0&&n<=opt.warnAt&&opt.warnAt>0)tone=amber;
        Left(w==null?(weekly?"WEEKLY  LEFT":"SHORT  WINDOW"):w.Window+"  LEFT",x,155,30,dim,390);
        Left(n>=0?n+"%":"—",x-5,246,116,tone,376);
        Meter(x,321,377,n,tone);
        Left(w==null?"No reading":w.Reset(now),x,395,32,paper,390);
    }
    void AIView(){
        var a=d.ai;var now=s.time.ToUniversalTime();var usage=a.Limits(now);
        bool privateMode=opt.privacy;
        var source=privateMode?"Private":a.IsAI(now)?a.name:"AI desk";
        var tone=source=="ChatGPT"?C("52ECC4"):ice;
        Fill(C("0B111E"),0,6,872,474);
        for(int i=0;i<12;i++){
            double f=Hue.Wave(d.phase*.21-i*.065);
            int height=28+(int)(92*f);
            Fill(Hue.Mix(violet,tone,i/11.0),570+i*20,256-height/2,11,height);
        }
        Dot(tone,67,66,11);Left(source.ToUpperInvariant()+"    /    ACTIVE TIME",96,65,34,tone,500);
        Txt(Clock,815,65,40,paper,"",204,1);
        Left(privateMode?"—":RunLog.Duration(a.seconds),42,218,112,paper,488);
        Left(privateMode?"Privacy mode":a.active!=""?"Current visit":"Last visit",55,313,32,dim,490);
        Stroke(line,2,56,358,808,358);
        Left(privateMode?"Readings paused":"AI total    "+RunLog.Duration(a.total),55,416,35,paper,471);
        if(!privateMode)Txt(a.visits+(a.visits==1?" visit":" visits"),812,416,32,tone,"",246,1);
        if(!privateMode&&opt.usage&&a.visible.Valid(now)&&a.visible.seen>=usage.sampled){VisibleLimits(a.visible,usage,now);return;}
        Left(usage==a.data?"CODEX   /   RECENT":"CHATGPT   /   LIMITS",925,63,35,citrus,450);
        Txt(privateMode?"Hidden":!opt.usage?"Usage off":usage.Age(now),1860,64,30,dim,"",464,1);
        Stroke(line,2,926,108,1860,108);
        if(privateMode||!opt.usage||usage.sampled==default(DateTime)){
            Left(privateMode?"Private":opt.usage?(a.accountStatus=="Checking limits…"?"Checking limits…":opt.liveLimits?"Waiting for limits":"Auto refresh off"):"Usage is off",922,220,79,paper,884);
            Left(privateMode?"Local readings paused":opt.usage?(opt.liveLimits?"Automatic retry during AI use":"AI & work  /  Turn on Live limits"):"Enable usage readings in AI & work.",929,326,37,dim,880);
            return;
        }
        Allowance(927,usage.fast,false,now,citrus);
        Allowance(1422,usage.week,true,now,violet);
        Stroke(line,2,1370,146,1370,418);
    }
    void WorkView(){
        var a=d.ai;var data=a.data;var now=s.time.ToUniversalTime();
        bool show=opt.usage&&!opt.privacy;
        var col=show&&data.Stage(now)=="Complete"?citrus:ice;
        Fill(C("0B1119"),0,6,1920,474);
        Left("WORK DESK",52,61,37,ice,400);
        Left(opt.privacy?"Private":RunLog.Duration(a.focus),40,189,108,paper,573);
        Left("Active work time",53,300,34,dim,493);
        Stroke(line,2,665,53,665,330);
        Left("CODEX   /   LATEST TASK",721,61,34,violet,614);
        Left(show?data.Stage(now):"Paused",712,185,94,col,568);
        Left(show?data.Age(now):"Readings off",721,300,32,dim,560);
        Stroke(line,2,1340,53,1340,330);
        Left("THREAD TOKENS",1398,61,33,citrus,452);
        Left(show?AiData.Count(data.tokens):"—",1391,186,102,paper,456);
        Left("Context estimate    "+(show?data.Context:"—"),1398,300,32,dim,458);
        Fill(C("141E2D"),0,362,1920,118);
        Left(Clock,52,418,56,paper,268);
        Left("CPU   "+V(s.cpu,"%"),366,418,37,ice,235);
        Left("RAM   "+V(s.ram,"%"),668,418,37,citrus,245);
        Left("GPU   "+V(s.gpu,"%"),980,418,37,violet,249);
        Left(opt.privacy?Day:song.playing?"♫   "+song.title:Day,1284,418,35,paper,568);
    }
}