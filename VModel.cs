using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Web.Script.Serialization;
using System.Globalization;

partial class Options {
    public static string Folder{get{return dir;}}
    public static string[] skins={"Aurora","Obsidian","NVIDIA","Motorsport","Studio Hi-Fi","Cyberpunk","Swiss","Retro CRT","Zen","Flight Deck"};
    public int skin=0,goal=90,musicView=4,threshold=80,download=5,breakEvery=0,layout=0,move=1;
    public bool smooth=true,eco=false,react=false,pulse=false,privacy=false,work=true,transfers=true,weather=false,
        reconnect=true,shortcuts=false,summary=true,feed=false,autoMeet=true,devices=true,sky=true;
    public string profiles="RDR2, 90, Pace\r\nr5apex_dx12, 165, Pace\r\nbf6, 144, Pace",zones="India Standard Time, GMT Standard Time, Eastern Standard Time, Tokyo Standard Time";
    public string calendar="",lyrics="",quotes="",ping="",watchlist="NIFTY 50, NIFTY BANK",city="Hyderabad";
    public double latitude=17.385,longitude=78.487;
    public List<Board> boards=new List<Board>{new Board()};
    public void Extras(){
        toastSeconds=Limit(toastSeconds,5,30);grooveStyle=Limit(grooveStyle,0,2);sensitivity=Limit(sensitivity,0,2);warnAt=Limit(warnAt,0,100);flowApps=flowApps??"";
        skin=Limit(skin,0,skins.Length-1);goal=Limit(goal,20,500);threshold=Limit(threshold,55,100);
        download=Limit(download,1,500);breakEvery=Limit(breakEvery,0,240);move=Limit(move,0,2);
        if(!new[]{4,8,9}.Contains(musicView))musicView=4;
        if(boards==null||boards.Count==0)boards=new List<Board>{new Board()};
        boards=boards.Where(b=>b!=null).Take(32).ToList();if(boards.Count==0)boards.Add(new Board());
        foreach(var b in boards)b.Validate(); layout=Limit(layout,0,boards.Count-1);
        profiles=profiles??"";zones=zones??"";watchlist=watchlist??"";city=city??"Hyderabad";
        latitude=Math.Max(-90,Math.Min(90,latitude));longitude=Math.Max(-180,Math.Min(180,longitude));
    }
    public int Profile(string exe,out int target,out int canvas){
        target=goal;canvas=layout;
        foreach(string row in profiles.Split('\n')){
            var t=row.Split(',').Select(z=>z.Trim()).ToArray();
            if(t.Length<2||!String.Equals(Rules.Name(t[0]),exe,StringComparison.OrdinalIgnoreCase))continue;
            int val;if(int.TryParse(t[1],out val))target=Limit(val,20,500);
            if(t.Length>=3){
                int index=Array.FindIndex(titles,x=>String.Equals(x,t[2],StringComparison.OrdinalIgnoreCase));
                if(index>=0)return index;
                index=boards.FindIndex(x=>String.Equals(x.name,t[2],StringComparison.OrdinalIgnoreCase));
                if(index>=0){canvas=index;return 17;}
            }
        }
        return 1;
    }
    public bool Listed(string exe){return exe.Length>0&&profiles.Split('\n').Any(line=>line.Contains(",")&&String.Equals(Rules.Name(line.Split(',')[0]),exe,StringComparison.OrdinalIgnoreCase));}
}
class Block {
    public int x=20,y=20,w=400,h=220,metric=0,kind=0,size=88,opacity=80;
    public string font="Segoe UI Black",color="72E9CB",label="";
    public void Fit(){
        w=Math.Max(90,Math.Min(1920,w));h=Math.Max(50,Math.Min(480,h));x=Math.Max(0,Math.Min(1920-w,x));y=Math.Max(0,Math.Min(480-h,y));
        size=Math.Max(14,Math.Min(320,size));opacity=Math.Max(0,Math.Min(100,opacity));metric=Math.Max(0,Math.Min(Board.fields.Length-1,metric));kind=Math.Max(0,Math.Min(5,kind));
        if(color==null||!System.Text.RegularExpressions.Regex.IsMatch(color,"^[0-9a-fA-F]{6}$"))color="72E9CB";
        font=font??"Segoe UI";label=label??"";
    }
}
class Board {
    public string name="Desk mix",wall="",back="080E19";
    public List<Block> items=new List<Block>{
        new Block{x=24,y=25,w=713,h=430,metric=12,size=182,kind=0,opacity=64},
        new Block{x=758,y=25,w=550,h=430,metric=0,kind=2,color="68D1FE",size=96},
        new Block{x=1330,y=25,w=565,h=205,metric=3,kind=1,color="FFAD63"},
        new Block{x=1330,y=250,w=565,h=205,metric=7,kind=3,color="C2A2FF"}};
    public static string[] fields=Options.labels.Concat(new[]{"Date","Track","Artist","Volume","GPU MHz","CPU MHz","GPU mV","0.1% low","Hotspot","Memory temp","GPU GB","Latency","Storage free","Controller","Temperature","AQI","Next event","Timer","Stopwatch","Text","Plugin 1","Plugin 2","Plugin 3","Plugin 4","Battery","Session avg","Stutters","Energy","Lyrics","Render progress","Camera","Microphone","Weather","Game","Target FPS","Frame time","Storage temp","Short window left","Weekly left","Thread tokens","Context estimate","AI time","Work time","Codex task","Pacing score","FPS per GPU watt","FPS baseline","Possible limit","Jitter","Probe loss","Photos","Score","GPU energy today","GPU cost today","Tasks completed","Current desk","Live task"}).ToArray();
    public static string[] kinds={"Number","Bar","Dial","Trace","Segments","Artwork"};
    public void Validate(){
        if(String.IsNullOrWhiteSpace(name))name="Untitled";
        if(back==null||!System.Text.RegularExpressions.Regex.IsMatch(back,"^[0-9a-fA-F]{6}$"))back="080E19";
        if(items==null)items=new List<Block>();items=items.Where(x=>x!=null).Take(48).ToList();foreach(var a in items)a.Fit();
    }
    public static T Clone<T>(T a){var js=new JavaScriptSerializer();return js.Deserialize<T>(js.Serialize(a));}
}
partial class RunLog {
    public string fpsSource="",fpsIssue="";public string name; public DateTime when;public double sec,wh,watts,measured,rate;public int count,peak=-1,min=-1,max=-1,target,hits,low=-1,tiny=-1;
    public int Average{get{return count==0?-1:(int)Math.Round(rate/count);}}
    public void Add(Stats s,double elapsed){
        Observe(s);sec+=elapsed;peak=Math.Max(s.gt,peak);
        if(s.power>=0){wh+=s.power*elapsed/3600;measured+=elapsed;watts=wh*3600/Math.Max(.001,measured);}
        if(s.fps>0){rate+=s.fps;count++;if(s.fps>=target)hits++;min=min<0?s.fps:Math.Min(min,s.fps);max=Math.Max(max,s.fps);}
        if(s.low>0)low=low<0?s.low:Math.Min(low,s.low);
        if(s.pointOne>0)tiny=tiny<0?s.pointOne:Math.Min(tiny,s.pointOne);
    }
    public static string Duration(double value){return TimeSpan.FromSeconds(Math.Max(0,value)).ToString(@"hh\:mm\:ss");}
    public static string file=Path.Combine(Options.Folder,"sessions.jsonl");
    public void Save(){Directory.CreateDirectory(Options.Folder);File.AppendAllText(file,new JavaScriptSerializer().Serialize(this)+Environment.NewLine);}
    public static IEnumerable<RunLog> History(){
        if(File.Exists(file))foreach(var line in File.ReadLines(file)){
            RunLog item=null;try{item=new JavaScriptSerializer().Deserialize<RunLog>(line);}catch{}
            if(item!=null)yield return item;
        }
    }
}
partial class Desk {
    public DateTime nextMeeting=DateTime.MaxValue;
    public Workspace ai=new Workspace();
    public DeskAlert alert=new DeskAlert();
    public int target=90,board=-1,latency=-1,ssd=-1,progress=-1,eta=-1,vol=-1,aqi=-1,bt=-1,temperature=-999;
    public double free=-1,driveRate=-1;
    public string game="",task="",audio="",controller="—",weather="Weather off",eventName="No event",eventAt="",line="",bluetooth="No reading",skyTime="",linkStatus="Idle",transferName="";
    public bool mic,cam,meeting;
    public DateTime meetingSince,lastPulse,until,lastSeen;
    public RunLog current,last;
    public Stopwatch stopwatch=new Stopwatch();
    public Sound sample=new Sound();
    public double phase;
    public List<int> traffic=new List<int>(),latencies=new List<int>(),timings=new List<int>();
    public List<string> tickers=new List<string>();
    public string[] plugin=new string[4];
    public string[] cities=new string[0],clocks=new string[0];
    public Color cover=Color.FromArgb(230,157,122),cover2=Color.FromArgb(130,99,248);
    public Bitmap paletteArt;
    public void Colours(Bitmap bitmap){
        if(bitmap==paletteArt)return;paletteArt=bitmap;if(bitmap==null)return;
        var list=new List<Color>();
        for(int x=9;x<bitmap.Width;x+=19)for(int y=9;y<bitmap.Height;y+=19)list.Add(bitmap.GetPixel(x,y));
        var groups=list.GroupBy(c=>(int)c.GetHue()/24).OrderByDescending(a=>a.Sum(c=>c.GetSaturation()*(1-Math.Abs(c.GetBrightness()-.5))+.01)).ToArray();
        Func<IEnumerable<Color>,Color> pick=set=>{
            var c=set.OrderByDescending(q=>q.GetSaturation()*(1-Math.Abs(q.GetBrightness()-.5))).First();double factor=225.0/Math.Max(1,(int)Math.Max(c.R,Math.Max(c.G,c.B)));
            return Color.FromArgb((int)(c.R*factor),(int)(c.G*factor),(int)(c.B*factor));};
        if(groups.Length==0)return;cover=pick(groups[0]);cover2=groups.Length>1?pick(groups[1]):Hue.Mix(cover,Color.White,.6);
    }
    public void TickRun(Options o,string exe,bool match,Stats s,DateTime now,double dt,bool persist){
        if(match){lastSeen=now;game=Rules.Label(exe);}
        if(current!=null&&((match&&current.name!=game)||!o.game||now>lastSeen.AddSeconds(Math.Max(8,o.grace)))){
            var done=current;current=null;if(done.sec>=5){last=done;until=now.AddSeconds(30);if(persist)try{done.Save();}catch{linkStatus="Session write failed";}}
        }
        if(match){
            if(current==null)current=new RunLog{name=game,when=now.ToLocalTime(),target=target};
            current.Add(s,Math.Max(0,Math.Min(2,dt)));
        }
    }
}
