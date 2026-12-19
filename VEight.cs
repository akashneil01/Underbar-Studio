using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using System.Web.Script.Serialization;
using System.Diagnostics;

class DeskMode {
    public int design,screen,level,intensity,light,alerts;
    public DeskMode(){}
    public DeskMode(int theme,int face,int power,int led,int motion,int notice){
        design=theme;screen=face;level=power;intensity=led;light=motion;alerts=notice;
    }
    public static DeskMode[] Defaults(){
        return new[]{new DeskMode(1,0,100,1,0,0),new DeskMode(2,1,95,0,1,1),new DeskMode(3,1,85,0,6,1),
            new DeskMode(6,23,72,0,4,1),new DeskMode(5,22,90,1,5,0),new DeskMode(4,4,88,1,0,0),
            new DeskMode(6,27,26,0,4,2),new DeskMode(1,20,32,0,6,2)};
    }
    public void Verify(){
        design=Math.Max(0,Math.Min(6,design));screen=Math.Max(0,Math.Min(Options.titles.Length-1,screen));
        level=Math.Min(100,Math.Max(10,level));light=Math.Max(0,Math.Min(8,light));
        intensity=Math.Max(0,Math.Min(2,intensity));alerts=Math.Max(0,Math.Min(2,alerts));
    }
}
partial class Options {
    public static string[] modes={"Automatic","Competitive","Cinematic","Deep work","AI studio","Listening","Late night","Movie"};
    public static string[] finishes={"Classic","Obsidian Pro","Motorsport","Founders","Studio Reference","Aurora","Monochrome"};
    public static string[] atmos={"Existing effect","Ice blue","Screen edges","Three bands","Candlelight","Orchid","Sunset","Heartbeat","Album drift"};
    public int deskMode=0,secondary=0,ambience=0,intensity=1,finish=1,nightAt=22,dayAt=7,saver=0;
    public bool mix=true,followTime=true,pills=true,expert=false,autoProfiles=true,autoRepair=true;
    public double tariff=0;
    public string linkedFeed="",gameLights="r5apex_dx12, 55D8FA\r\nr5apex, 55D8FA\r\nRDR2, F5A460";
    public int[] hot={37,39,65,85,68,70,80,77};
    public DeskMode[] presets=DeskMode.Defaults();
    public List<int> stars=new List<int>{0,1,4,22};
    public long pinUntil;
    public int restorePin=-1;
    public void ValidateEight(){
        if(presets==null||presets.Length!=8)presets=DeskMode.Defaults();
        for(int i=0;i<8;i++){if(presets[i]==null)presets[i]=DeskMode.Defaults()[i];presets[i].Verify();}
        if(stars==null)stars=new List<int>();stars=stars.Where(i=>i>=0&&i<titles.Length).Distinct().Take(32).ToList();
        if(hot==null||hot.Length!=8||hot.Any(i=>i<32||i>123)||hot.Distinct().Count()!=8)hot=new[]{37,39,65,85,68,70,80,77};
        deskMode=Limit(deskMode,0,7);secondary=Limit(secondary,0,4);finish=Limit(finish,0,6);saver=Limit(saver,0,3);
        nightAt=Limit(nightAt,0,23);dayAt=Limit(dayAt,0,23);ambience=Limit(ambience,0,8);intensity=Limit(intensity,0,2);
        tariff=double.IsNaN(tariff)?0:Math.Max(0,Math.Min(1000,tariff));gameLights=gameLights??"";linkedFeed=linkedFeed??"";
        restorePin=Limit(restorePin,-1,titles.Length-1);
        if(pinUntil<0||pinUntil>DateTime.MaxValue.Ticks)pinUntil=0;
    }
    public bool Dark(DateTime at){return nightAt>dayAt?at.Hour>=nightAt||at.Hour<dayAt:at.Hour>=nightAt&&at.Hour<dayAt;}
    public void SetPin(int face,int mins,DateTime now){
        if(mins>0&&pinUntil==0)restorePin=pin;
        pin=face;pinUntil=mins>0?now.AddMinutes(mins).Ticks:0;
    }
    public bool Expire(DateTime now){
        if(pinUntil<=0||now.Ticks<pinUntil)return false;
        pin=restorePin;pinUntil=0;restorePin=-1;return true;
    }
    public int Preset(int face,string game,bool night){
        if(deskMode!=0)return deskMode;
        if(!autoProfiles)return 0;
        if(face==1||face==18||face==24)return (game??"").IndexOf("red dead",StringComparison.OrdinalIgnoreCase)>=0||(game??"").ToLowerInvariant().StartsWith("rdr2")?2:1;
        if(face==20)return 7;
        if(face==22||face==26)return 4;
        if(face==4||face==8||face==9||face==25)return 5;
        if(face==23||face==3)return 3;
        if(night&&followTime&&face==27)return 6;
        return 0;
    }
    public Color GameColor(string game){
        foreach(string row in gameLights.Split('\n')){
            var p=row.Split(',');if(p.Length!=2||!string.Equals(Rules.Name(p[0]),game,StringComparison.OrdinalIgnoreCase))continue;
            if(System.Text.RegularExpressions.Regex.IsMatch(p[1].Trim(),@"^[\da-fA-F]{6}$"))return Ink.Hex(p[1].Trim());
        }return Color.Empty;
    }
}
class ScoreFeed {
    public string match="",score="",detail="",photo="";
    public int progress=-1;
    public bool throttled=false;
    public string[] tasks=new string[0];
    public static ScoreFeed Parse(string raw){
        var f=new JavaScriptSerializer().Deserialize<ScoreFeed>(raw);
        f.match=Signal.Clean(f.match);f.detail=Signal.Clean(f.detail);f.photo=Signal.Clean(f.photo);f.score=Signal.Clean(f.score);
        f.tasks=(f.tasks??new string[0]).Where(t=>!String.IsNullOrWhiteSpace(t)).Take(8).Select(Signal.Clean).ToArray();
        if(f.progress<0||f.progress>100)f.progress=-1;
        return f;
    }
    public static ScoreFeed Read(string path,DateTime now){
        try{if(!Studio.LocalFeed(path))return new ScoreFeed();
            var age=now-File.GetLastWriteTimeUtc(path);
            if(age.TotalSeconds>=0&&age.TotalSeconds<120)return Parse(Feeds.Text(path,64000));
        }catch{}return new ScoreFeed();
    }
}
partial class RunLog {
    public int samples,slow,nearFull,hotSamples,coreBusy,paired;
    public double matchedRate,matchedPower,frameSum,frameSquares;
    public int frameCount;
    public double Efficiency(){return matchedPower<=0?-1:matchedRate/matchedPower;}
    public int Consistency(){
        if(frameCount<5||frameSum<=0)return -1;
        var mean=frameSum/frameCount;
        return (int)Math.Round(100/(1+Math.Sqrt(Math.Max(0,frameSquares/frameCount-mean*mean))/mean));
    }
    public void Observe(Stats s){
        if(s.fps<=0)return;
        samples++;if(s.fps<target*.9)slow++;
        if(s.gpu>=95)nearFull++;
        if(s.gpu>=0&&s.gpu<87&&s.cores!=null&&s.cores.Any(v=>v>=92))coreBusy++;
        if(s.vram>=90)hotSamples++;
        if(s.power>0){paired++;matchedPower+=s.power;matchedRate+=s.fps;}
        if(s.frameMS>0){frameSum+=s.frameMS;frameSquares+=s.frameMS*s.frameMS;frameCount++;}
    }
    public string Bound(){
        if(samples<6)return "Sampling";
        if(slow<samples*.15)return "Near target";
        if(nearFull>samples*.6)return "GPU likely";
        if(coreBusy>samples*.45)return "CPU possible";
        return "Mixed load";
    }
    public static int Baseline(IEnumerable<RunLog> logs,string name,int goal){
        var a=logs.Where(r=>r.name==name&&r.target==goal&&r.count>=30).Reverse().Take(10).Select(r=>r.Average).OrderBy(v=>v).ToArray();
        return a.Length<2?-1:(a[a.Length/2]+a[(a.Length-1)/2])/2;
    }
}
class DayBook {
    public string date="";
    public double gaming,ai,focus,energy,powerSeconds;
    public int completed;
    public static string Key(DateTime now){return now.ToString("yyyy-MM-dd");}
    public static DayBook Read(string path,DateTime now){
        try{var x=new JavaScriptSerializer().Deserialize<DayBook>(Feeds.Text(path,8192));if(x.date==Key(now))return x;}catch{}
        return new DayBook{date=Key(now)};
    }
    public void Store(string path){try{Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,new JavaScriptSerializer().Serialize(this));}catch{}}
    public void Count(double dt,bool game,bool usingAI,bool timer,int watts){
        dt=Math.Max(0,Math.Min(3,dt));if(game)gaming+=dt;if(usingAI)ai+=dt;if(timer)focus+=dt;if(watts>=0){energy+=dt*watts/3600;powerSeconds+=dt;}
    }
}
partial class Desk {
    public int mode,baseline=-1,steam=-1,loss=-1,jitter=-1;
    public int ModeSkin(Options o){return mode==0?o.finish:o.presets[mode].design;}
    public DayBook day=new DayBook();
    public ScoreFeed live=new ScoreFeed();
    public RunLog comparison;
    public List<string> devices=new List<string>();
    public Dictionary<string,string> tasks=new Dictionary<string,string>();
    public string feedAge="",assistant="";
    public DateTime lastUse;
    public int lastMinutes=-1;
    public List<int> probeHistory=new List<int>();
    public void PingSample(int v){
        probeHistory.Add(v);if(probeHistory.Count>60)probeHistory.RemoveAt(0);
        loss=(int)Math.Round(100.0*probeHistory.Count(t=>t<0)/probeHistory.Count);
        var diff=probeHistory.Zip(probeHistory.Skip(1),(a,b)=>a<0||b<0?-1:Math.Abs(a-b)).Where(t=>t>=0).ToArray();
        jitter=diff.Length==0?-1:(int)Math.Round(diff.Average());
    }
    public string DataAge(DateTime now){
        DateTime stamp=ai.Limits(now).sampled;if(ai.visible.Valid(now)&&ai.visible.seen>stamp)stamp=ai.visible.seen;
        if(stamp==DateTime.MinValue)return "Unavailable";
        var age=Math.Max(0,(int)(now-stamp).TotalSeconds);
        return (age<60?"Live":"Cached")+"  /  "+(age<60?age+"s":age/60+"m")+" ago";
    }
}

