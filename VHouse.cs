using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

class BoardHistory {
    readonly List<string> states=new List<string>();int index=-1;
    JavaScriptSerializer js=new JavaScriptSerializer();
    public BoardHistory(Board b){Push(b);}
    public void Push(Board b){
        string s=js.Serialize(b);if(index>=0&&states[index]==s)return;
        states.RemoveRange(index+1,states.Count-1-index);states.Add(s);
        if(states.Count>70)states.RemoveAt(0);index=states.Count-1;
    }
    public Board Travel(bool back){index=Math.Max(0,Math.Min(states.Count-1,index+(back?-1:1)));return js.Deserialize<Board>(states[index]);}
    static int Align(int n,IEnumerable<int> points){
        var v=points.OrderBy(i=>Math.Abs(i-n)).First();return Math.Abs(n-v)<=10?v:n;
    }
    public static void Snap(Board b,Block z,bool resize){
        var xs=new List<int>{0,20,960,1900,1920};var ys=new List<int>{0,20,240,460,480};
        foreach(var k in b.items.Where(k=>k!=z)){xs.AddRange(new[]{k.x,k.x+k.w});ys.AddRange(new[]{k.y,k.y+k.h});}
        if(resize){z.w=Align(z.x+z.w,xs)-z.x;z.h=Align(z.y+z.h,ys)-z.y;}
        else{z.x=Align(z.x,xs.SelectMany(v=>new[]{v,v-z.w,v-z.w/2}));z.y=Align(z.y,ys.SelectMany(v=>new[]{v,v-z.h,v-z.h/2}));}
    }
}
partial class Options {
    public static string recovery="";
    public static Options RecoverSettings(string path){
        foreach(var name in new[]{path,path+".bak",path+".good"})try{
            if(!File.Exists(name))continue;
            string raw=File.ReadAllText(name);
            if(!raw.Contains("\"boards\""))continue;
            var o=new JavaScriptSerializer().Deserialize<Options>(raw).Validate();
            if(name!=path)recovery="Restored settings from "+Path.GetFileName(name);
            return o;
        }catch{}return null;
    }
    public static void StoreSettings(string path,Options current){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string json=new JavaScriptSerializer().Serialize(current);
        File.WriteAllText(path+".tmp",json);
        if(File.Exists(path))File.Replace(path+".tmp",path,path+".bak");else File.Move(path+".tmp",path);
        if(!File.Exists(path+".good")||DateTime.UtcNow-File.GetLastWriteTimeUtc(path+".good")>TimeSpan.FromDays(1))
            File.Copy(path,path+".good",true);
    }
}
partial class Studio {
    static int revealMessage;
    [DllImport("user32.dll",EntryPoint="PostMessageW")]static extern bool WakeStudio(IntPtr h,int msg,IntPtr wp,IntPtr lp);
    static void Wake(){
        int m=RegisterWindowMessage("Underbar.Studio.8.Reveal");
        if(m!=0)WakeStudio(new IntPtr(65535),m,IntPtr.Zero,IntPtr.Zero);
    }
    static bool restarting;
    static void OnCrash(Exception e,bool retry){
        if(restarting)return;restarting=true;
        try{
            Directory.CreateDirectory(Options.Folder);
            File.WriteAllText(Path.Combine(Options.Folder,"last-error.txt"),DateTime.UtcNow.ToString("s")+"  "+e.GetType().Name+"  "+e.HResult.ToString("X"));
            if(retry)Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--tray --recover "+Process.GetCurrentProcess().Id){UseShellExecute=false,CreateNoWindow=true});
        }catch{}
    }
    static void MonitorErrors(string[] args){
        int pos=Array.IndexOf(args,"--recover"),id;
        if(pos>=0&&pos+1<args.Length&&int.TryParse(args[pos+1],out id))try{using(var prior=Process.GetProcessById(id))if(prior.ProcessName=="UnderbarStudio")prior.WaitForExit(9000);}catch{}
        Application.ThreadException+=(a,e)=>{OnCrash(e.Exception,pos<0);Application.Exit();};
        AppDomain.CurrentDomain.UnhandledException+=(a,e)=>OnCrash(e.ExceptionObject as Exception??new Exception(),pos<0);
    }
    static string dailyFile{get{return Path.Combine(Options.Folder,"activity8.json");}}
    public static bool LocalFeed(string path){return LocalPath(path)&&path.EndsWith(".json",StringComparison.OrdinalIgnoreCase);}
    DateTime cooldown,firstNoFrames,holdUntil,lastTemp;
    RunLog observed;List<RunLog> history8=new List<RunLog>();
    string controller8="",lastMode="",availability="Idle";
    int hold=-1,excess,repairs;
    double studioCpu,studioMb;
    TimeSpan previousCPU;DateTime lastHealth;
    bool restartService;
    Color blendedA=Color.Empty,blendedB=Color.Empty;
    void BootEight(){
        revealMessage=RegisterWindowMessage("Underbar.Studio.8.Reveal");
        d.day=DayBook.Read(dailyFile,DateTime.Now);
        try{history8=RunLog.History().Reverse().Take(500).Reverse().ToList();}catch{}
        if(Options.recovery!="")Notice(Options.recovery,18);
    }
    void SaveDay(){d.day.Store(dailyFile);}
    void DisplayStats(DateTime now){
        try{using(var p=Process.GetCurrentProcess()){
            var sample=p.TotalProcessorTime;
            if(lastHealth!=default(DateTime)&&now>lastHealth)studioCpu=(sample-previousCPU).TotalSeconds*100/(now-lastHealth).TotalSeconds/Environment.ProcessorCount;
            previousCPU=sample;studioMb=p.WorkingSet64/1048576.0;lastHealth=now;
        }}catch{}
    }
    async void RepairFrames(){
        if(test||restartService||!o.autoRepair||!o.windowsFPS||!matched||DateTime.UtcNow<cooldown)return;
        cooldown=DateTime.UtcNow.AddMinutes(2);restartService=true;
        try{
            if(svcState=="Stopped"){
                availability="Requesting FPS restart";
                await Task.Run(()=>{using(var svc=new System.ServiceProcess.ServiceController("UnderbarFrames6"))svc.Start();});
                nextCheck=DateTime.MinValue;
            }
            if(quitting)return;
            var old=frameClient;frameClient=new FpsClient();repairs++;availability="FPS client reset";
            await Task.Run(()=>old.Dispose());
        }catch{availability="FPS restart requires permission";}finally{restartService=false;}
    }
    void PulseEight(DateTime now,double elapsed){
        if(d.day.date!=DayBook.Key(now.ToLocalTime()))d.day=new DayBook{date=DayBook.Key(now.ToLocalTime())};
        d.day.Count(elapsed,matched,!o.privacy&&d.ai.IsAI(now),clock.running&&!clock.rest,stats.power);
        if(ticks%30==0)SaveDay();
        CheckBatch();
        foreach(var key in d.updated.Keys.ToArray())if((now-d.updated[key]).TotalSeconds>(d.tasks[key]=="Working"?45:300)){d.tasks.Remove(key);d.updated.Remove(key);}
        if(ticks%5==1){
            DisplayStats(now);
            d.live=o.privacy?new ScoreFeed():ScoreFeed.Read(o.linkedFeed,now);
        }
        if(d.current!=observed){
            if(observed!=null&&observed.sec>=5)history8.Add(observed);
            observed=d.current;
            if(observed!=null){
                d.comparison=history8.LastOrDefault(q=>q.name==observed.name&&q.count>0);
                d.baseline=RunLog.Baseline(history8,observed.name,observed.target);
            }
        }
        if(!matched||stats.fps>0||probe!=null)firstNoFrames=DateTime.MinValue;
        else if(firstNoFrames==DateTime.MinValue)firstNoFrames=now;
        else if((now-firstNoFrames).TotalSeconds>15&&(svcState=="Stopped"||serviceRun))RepairFrames();
        if(o.pills&&controller8=="-"&&d.controller!="-"&&d.controller!="")Receive(Signal.Local("Controller","Connected   /   "+d.controller,"8AE6CB"));
        controller8=d.controller;
        int temp=Math.Max(stats.ct,stats.gt);
        if(temp>=o.threshold)excess++;else excess=0;
        if(o.pills&&excess>=8&&(now-lastTemp).TotalMinutes>5){
            var n=Signal.Local("Thermal",(stats.ct>=stats.gt?"CPU":"GPU")+"   "+temp+"°C","FF8C61",2);
            n.urgent=true;n.rank=4;n.seconds=8;Receive(n);lastTemp=now;
        }
        if(temp<o.threshold-3)box.Dismiss("local/Thermal");
        if(o.privacy||!o.usage){d.assistant="";d.feedAge="";d.lastMinutes=-1;return;}
        int left=d.ai.Remaining(false,now);
        if(left>=0){
            if(d.lastMinutes<0||left>d.lastMinutes||(now-d.lastUse).TotalHours>1){d.lastMinutes=left;d.lastUse=now;}
            d.feedAge=(d.lastMinutes-left)+" pts used in "+Math.Max(0,(int)(now-d.lastUse).TotalMinutes)+" min";
        }else{d.feedAge="No recent quota sample";d.lastMinutes=-1;}
        d.assistant=d.ai.data.Stage(now)=="Working"?"AI   /   Working":box.marks.Any(n=>n.job==2)?"AI   /   Review":d.steam>=0?"Steam   "+d.steam+"%":"";
        d.steam=steamPct;
    }
    int EightRoute(int result){
        var now=DateTime.UtcNow;
        if(probe==null&&o.pin<0){
            if(matched&&rules.reason!="Home"&&result==profile){
                hold=result;holdUntil=now.AddSeconds(Math.Max(o.grace,8));lastMode=foreground;
            }else if(o.game&&hold>=0&&d.current!=null&&now<holdUntil&&rules.reason!="Teams"&&result!=3){
                result=hold;rules.reason="Game hold";
            }else if(now>=holdUntil||d.current==null)hold=-1;
        }
        if(o.deskMode!=0&&o.pin<0&&probe==null){result=o.presets[o.deskMode].screen;rules.reason=Options.modes[o.deskMode];}
        else if(o.pin<0&&rules.reason=="Idle"&&result==2&&o.saver!=1)result=27;
        d.mode=o.Preset(result,matched?foreground:lastMode,nightNow);
        if(o.deskMode==0&&o.pin<0&&probe==null&&d.mode!=0&&rules.reason!="Home"&&
            (result==1||result==4||result==20||result==22||result==23||result==27))
            result=o.presets[d.mode].screen;
        return result;
    }
    int DisplayLevel(){
        int v=o.Bright(DateTime.Now);
        if(o.followTime&&nightNow)v=Math.Min(v,Math.Max(25,o.night));
        return d.mode==0?v:Math.Min(v,o.presets[d.mode].level);
    }
    int ActiveLight(){return d.mode==0?o.ambience:o.presets[d.mode].light;}
    bool DeskAlerts(Signal x){
        if(d.mode==0||x.urgent||x.call)return true;
        int n=o.presets[d.mode].alerts;
        if(n==1)x.mode=3;
        return n!=2;
    }
    void EightLights(){
        if(o.effect==0||o.effect==7||locked||sleeping||o.privacy)return;
        int type=ActiveLight();
        int strength=d.mode==0?o.intensity:o.presets[d.mode].intensity;
        lights.brightness=Math.Min(100,(int)Math.Round(lights.brightness*new[]{.48,1,1.31}[strength]));
        Color tint=matched?o.GameColor(foreground):Color.Empty;
        if(!tint.IsEmpty){lights.a=tint;lights.b=Hue.Mix(tint,Color.White,.4);}
        if(type==0){
            if(!Dancing&&o.effect==1&&tint.IsEmpty&&d.ModeSkin(o)>0){
                lights.a=render.Accent;lights.b=Hue.Mix(lights.a,Color.Black,.68);
                if(d.ModeSkin(o)==5)lights.b=Ink.Hex("A48AFC");
                if(d.ModeSkin(o)==4)lights.b=Ink.Hex("D96035");
            }return;
        }
        if(type==2){if(border!=null){lights.effect=10;lights.border=border;}return;}
        if(type==3&&Listening){lights.effect=15;lights.audio=d.sample;return;}
        if(type==8||type==3){
            blendedA=blendedA.IsEmpty?d.cover:Hue.Mix(blendedA,d.cover,.045);
            blendedB=blendedB.IsEmpty?d.cover2:Hue.Mix(blendedB,d.cover2,.045);
            lights.a=blendedA;lights.b=blendedB;lights.effect=8;return;
        }
        lights.a=type==1?(tint.IsEmpty?Ink.Hex("47C8F5"):tint):type==5?Ink.Hex("AB91FF"):Ink.Hex("FFAA58");
        if(!tint.IsEmpty)lights.a=tint;
        lights.b=type==6?Ink.Hex("B43163"):Hue.Mix(lights.a,Color.Black,.52);
        lights.effect=type==7?16:type==1?4:1;lights.period=type==6?40:12;
    }
    void TrackPill(){
        var x=new Signal{app=song.source,channel=song.source,label="Track changed",title=song.title,body=song.artist,code="Music",seconds=4,color=d.cover};
        Receive(x);
    }
    void VolumePill(int v){
        if(!o.pills||test||!o.volumeRing||o.privacy||o.quietNow)return;
        box.Dismiss("local/Volume");
        var n=Signal.Local("Volume",v==0?"Muted":v+"%","73CDFF",4);n.seconds=2;n.code="Volume";n.job=0;n.power=0;
        if(box.current==null)Receive(n);
    }
    void Pill(Bitmap bmp,Signal x){
        double age=(DateTime.UtcNow-x.stamp).TotalSeconds;
        double f=o.eco||!o.smooth?1:1-Math.Pow(1-Math.Max(0,Math.Min(1,Math.Min(age/.24,(x.seconds-age)/.28))),3);
        bool music=x.code=="Music",level=x.code=="Volume";
        int width=(int)((level?650:music?1090:1210)*(.86+.14*f)),left=(1920-width)/2,top=(int)(480-149*f);
        using(var gr=Graphics.FromImage(bmp)){
            gr.SmoothingMode=SmoothingMode.AntiAlias;gr.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Ink.Round(gr,new Rectangle(left-5,top-5,width+10,137),67,Color.FromArgb(140,0,0,0),Color.Transparent);
            Ink.Round(gr,new Rectangle(left,top,width,126),63,Ink.Hex("10151C"),Hue.Mix(x.color,Color.Black,.43));
            if(music&&o.art&&song.art!=null){
                using(var circle=Ink.Box(new Rectangle(left+17,top+17,92,92),45)){
                    var state=gr.Save();gr.SetClip(circle);gr.DrawImage(song.art,left+17,top+17,92,92);gr.Restore(state);
                }
            }else Ink.Draw(gr,level?"\uE767":x.job==2?"\uE945":x.job==3?"\uE715":"\uE7ED",left+20,top+62,86,50,x.color,true,"Segoe MDL2 Assets");
            Ink.Draw(gr,x.app.ToUpperInvariant(),left+121,top+62,225,30,x.color);
            if(level){
                Ink.Round(gr,new Rectangle(left+274,top+57,191,10),5,Ink.edge,Color.Transparent);
                using(var b=new SolidBrush(x.color))gr.FillRectangle(b,left+274,top+57,(int)(191*Math.Max(0,lastVol)/100.0),10);
                Ink.Draw(gr,x.label,left+487,top+62,139,34,Ink.text);
            }else{
                bool detail=music||o.peekText&&!d.meeting;
                string title=detail&&x.title!=""?x.title:x.label;
                string subtitle=detail||!x.privateData?x.body:"";
                Ink.Draw(gr,title,left+361,top+(subtitle==""?62:43),width-416,39,Ink.text);
                if(subtitle!="")Ink.Draw(gr,subtitle,left+362,top+88,width-416,26,Ink.muted);
            }
        }
    }
}

