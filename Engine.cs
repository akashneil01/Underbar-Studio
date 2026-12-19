using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
using System.Net.NetworkInformation;
using System.Collections.Generic;

partial class Options {
    public int home=0,pin=-1,palette=0,level=100,order=0,grace=6,idle=10,minutes=25,night=35;
    public int effect=1,ledPower=35,ledPeriod=12,swatch=1,colourMode=1,cycle=36;
    public bool reverse=false,extraGames=true,windowsFPS=true;
    public bool presentMon=true,music=true,game=true,timed=true,spotify=false,flip=false,h12=false,quiet=false,idleFace=false,art=true,autoUSB=false,seconds=false;
    public string games="r5apex_dx12, r5apex, RDR2, GTA5, GTA5_Enhanced, bf6, ForzaHorizon5, ForzaHorizon6, Cyberpunk2077, witcher3, eldenring, sekiro, WoW, arcraiders, PioneerGame, RocketLeague, cs2, Overwatch, VALORANT-Win64-Shipping, FortniteClient-Win64-Shipping, HogwartsLegacy";
    public int[] slots={0,1,2,3,4};
    public static readonly string[] titles={"Apex","Pace","Summit","Focus","Now playing","Power","My mix","Orbit","Hi-Fi","Spectrum","Studio","Meeting","Transfer","Today","System","Session","Stopwatch","Canvas","Frame lab","Markets","Video","World","AI desk","Work desk","Performance","Listening room","Task board","Ambient","Daily digest","Peripherals","Line quality","Live desk"};
    public static readonly string[] labels={"CPU load","CPU temp","GPU load","GPU temp","RAM","GPU power","VRAM","FPS","1% low","Download","Upload","Uptime","Clock","Peak watts","RAM used"};
    public static readonly string[] colors={"Glacier","Orchid","Citrus","Ember","Silver"};
    public static readonly string[] orders={"Game   ›   Timer   ›   Music","Timer   ›   Game   ›   Music","Music   ›   Game   ›   Timer"};
    static readonly string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Underbar");
    public static readonly string file=Path.Combine(dir,"studio8.json");
    static int Limit(int v,int min,int max){return Math.Min(max,Math.Max(min,v));}
    public Options Validate(){
        ValidateEight();ValidateInbox();Extras();effect=Limit(effect,0,EdgeState.effects.Length-1);ledPower=Limit(ledPower,0,100);ledPeriod=Limit(ledPeriod,2,60);swatch=Limit(swatch,0,5);colourMode=Limit(colourMode,0,3);cycle=Limit(cycle,6,120);
        home=Limit(home,0,titles.Length-1);pin=Limit(pin,-1,titles.Length-1);palette=Limit(palette,0,4);order=Limit(order,0,2);
        level=Limit(level,10,100);night=Limit(night,10,100);grace=Limit(grace,0,60);idle=Limit(idle,1,120);minutes=Limit(minutes,1,180);
        if(games==null)games="";
        if(slots==null||slots.Length!=5)slots=new[]{0,1,2,3,4};
        for(int i=0;i<5;i++)slots[i]=Limit(slots[i],0,labels.Length-1);
        return this;
    }
    public static Options Load(){
        try{
            var saved=RecoverSettings(file);if(saved!=null)return saved;
            var seven=RecoverSettings(Path.Combine(dir,"studio7.json"));if(seven!=null)return seven;
            var v6=Path.Combine(dir,"studio6.json");if(File.Exists(v6))return new JavaScriptSerializer().Deserialize<Options>(File.ReadAllText(v6)).Validate();
            var v5=Path.Combine(dir,"studio5.json");
            if(File.Exists(v5))return Migrate5(File.ReadAllText(v5));
            var v3=Path.Combine(dir,"studio3.json");
            if(File.Exists(v3)){var copy=new JavaScriptSerializer().Deserialize<Options>(File.ReadAllText(v3)).Validate();copy.autoUSB=false;copy.spotify=false;return copy;}
            var legacy=Path.Combine(dir,"studio.json");
            if(File.Exists(legacy))return Import(File.ReadAllText(legacy));
            var old=File.ReadAllLines(Path.Combine(dir,"preferences.txt"));
            var backup=Import("{}");backup.flip=old[1]=="1";backup.level=new[]{100,70,40}[int.Parse(old[3])];return backup;
        }catch{return Import("{}");}
    }
    internal static Options Migrate5(string text){
        var old=new JavaScriptSerializer().Deserialize<Options>(text).Validate();
        old.autoUSB=false;old.pin=-1;old.reconnect=true;return old;
    }
    internal static Options Import(string json){
        var o=new JavaScriptSerializer().Deserialize<Options>(json).Validate();
        foreach(string ex in new[]{"r5apex_dx12","r5apex","BF6","bf2042","GTA5_Enhanced","aces","Discovery","RainbowSix","RainbowSix_Vulkan","Marvel-Win64-Shipping","F1_25","pubg","TslGame","DOOMEternalx64vk","HorizonForbiddenWest","BlackMythWukong","b1-Win64-Shipping","eldenring","cod","Deadlock","Hades2","dota2","bg3","bg3_dx11","FlightSimulator2024","Overwatch","RDR2","PioneerGame","PioneerGame-Win64-Shipping","ForzaHorizon6","VALORANT-Win64-Shipping","cs2","Cyberpunk2077"})
            if(!Rules.Match(o,ex))o.games+=", "+ex;
        return o;
    }
    public void Save(){
        StoreSettings(file,this);
    }
    public int Bright(DateTime t){return quiet&&(t.Hour>=22||t.Hour<7)?Math.Min(level,night):level;}
}
class Clockwork {
    public int length,left;
    public bool running,rest;
    public DateTime done;
    readonly Stopwatch watch=new Stopwatch();
    public Clockwork(int minutes){Reset(minutes,false);}
    public void Reset(int mins,bool isRest){
        rest=isRest;watch.Reset();running=false;length=left=mins*60;done=DateTime.MinValue;
    }
    public void Toggle(){
        if(running){watch.Stop();running=false;}
        else{if(left==0)Reset(length/60,rest);watch.Start();running=true;}
    }
    public bool Update(Stats s){
        left=Math.Max(0,length-(int)watch.Elapsed.TotalSeconds);
        bool end=left==0&&running;
        if(end){running=false;watch.Stop();done=DateTime.UtcNow.AddSeconds(10);}
        s.remaining=left;s.duration=length;s.mode=left==0?"FINISHED":(!running&&left<length?"PAUSED":rest?"BREAK":"FOCUS");
        return end;
    }
}
class Rules {
    public string reason="Home";
    public bool extraMatch;
    public string gameName="";
    DateTime gameUntil,musicUntil;
    public static string Name(string n){
        n=n.Trim();return n.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)?n.Substring(0,n.Length-4):n;
    }
    public static bool Match(Options o,string exe){
        return exe.Length>0 && o.games.Split(',', ';','\r','\n').Any(x=>String.Equals(Name(x),exe,StringComparison.OrdinalIgnoreCase));
    }
    public static string Label(string name){
        switch(name.ToLowerInvariant()){
            case "r5apex":case "r5apex_dx12":return "Apex Legends";
            case "rdr2":return "Red Dead Redemption 2";
            case "bf6":return "Battlefield 6";
            case "forzahorizon6":return "Forza Horizon 6";
            case "forzahorizon5":return "Forza Horizon 5";
            case "wow":return "World of Warcraft";
            case "witcher3":return "The Witcher 3";
            case "eldenring":return "Elden Ring";
            case "cs2":return "Counter-Strike 2";
            case "cyberpunk2077":return "Cyberpunk 2077";
            default:return name;
        }
    }
    public int Choose(Options o,Stats s,Song song,Clockwork clock,string exe,double idle,DateTime now){
        bool match=Match(o,exe)||extraMatch;
        if(match||s.fps>0){gameUntil=now.AddSeconds(o.grace);if(match)gameName=Label(exe);}
        else if(now>=gameUntil)gameName="";
        if(song.playing)musicUntil=now.AddSeconds(o.grace);
        bool play=o.game&&(match||s.fps>0||now<gameUntil);
        bool listen=o.music&&(song.playing||now<musicUntil&&song.present);
        bool focus=o.timed&&(clock.running||now<clock.done);
        if(o.pin>=0){reason="Pinned";return o.pin;}
        foreach(int n in o.order==0?new[]{1,3,4}:o.order==1?new[]{3,1,4}:new[]{4,1,3}){
            if(n==1&&play){reason=match?Label(exe):s.fps>0?"FPS detected":"Game hold";return 1;}
            if(n==3&&focus){reason=clock.rest?"Break":"Timer";return 3;}
            if(n==4&&listen){reason=song.playing?song.source:"Paused";return 4;}
        }
        if(o.idleFace&&idle>=o.idle*60){reason="Idle";return 2;}
        reason="Home";return o.home;
    }
}
class Activity {
    [StructLayout(LayoutKind.Sequential)]struct Input{public uint size,tick;}
    [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref Input input);
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
    [DllImport("kernel32.dll")]static extern ulong GetTickCount64();
        [StructLayout(LayoutKind.Sequential)] struct Rect {public int l,t,r,b;}
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr hwnd,out Rect rect);
    public bool Fullscreen(string name){
        if(String.IsNullOrWhiteSpace(name)||new[]{"explorer","dwm","applicationframehost","chrome","firefox","msedge","zen","vlc","mpv","brave","spotify","underbarstudio","underbar","steam","eadesktop","ealauncher","steamwebhelper","discord","obs64","opera","lockapp","shellexperiencehost","chatgpt","codex","codex-desktop","code","cursor","devenv","windowsterminal","photos","mstsc"}.Contains(name.ToLowerInvariant()))return false;
        IntPtr win=GetForegroundWindow();Rect rect;
        if(!GetWindowRect(win,out rect))return false;
        var box=System.Windows.Forms.Screen.FromHandle(win).Bounds;
        return Math.Abs(rect.l-box.Left)<=2&&Math.Abs(rect.r-box.Right)<=2&&Math.Abs(rect.t-box.Top)<=2&&Math.Abs(rect.b-box.Bottom)<=2;
    }
    public int pidSeen;
    public string Foreground(){
        pidSeen=0;
        try{int pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);if(pid>0)using(var p=Process.GetProcessById(pid)){pidSeen=pid;return p.ProcessName;}}catch{}return "";
    }
    public double Idle(){
        var input=new Input{size=8};
        return GetLastInputInfo(ref input)?unchecked((uint)Environment.TickCount-input.tick)/1000.0:0;
    }
    public List<int> watts=new List<int>();
    public int peak=-1;
    public double down=-1,up=-1,wh,seconds;
    public double received,sent;long rx,tx;
    int previous=-1;
    DateTime last;
    public string uptime="—";
    public void Read(Stats s,bool network){
        var now=DateTime.UtcNow;double dt=(now-last).TotalSeconds;last=now;
        var time=TimeSpan.FromMilliseconds(GetTickCount64());uptime=((int)time.TotalHours)+"h "+time.Minutes+"m";
        peak=Math.Max(peak,s.power);watts.Add(s.power);if(watts.Count>90)watts.RemoveAt(0);
        if(dt>0&&dt<5&&previous>=0&&s.power>=0){seconds+=dt;wh+=(s.power+previous)*dt/7200;}
        previous=s.power;
        if(!network){rx=tx=-1;down=up=-1;return;}
        try{
            long a=0,b=0;
            foreach(var ni in NetworkInterface.GetAllNetworkInterfaces()){
                if(ni.OperationalStatus!=OperationalStatus.Up||ni.NetworkInterfaceType==NetworkInterfaceType.Loopback||ni.NetworkInterfaceType==NetworkInterfaceType.Tunnel)continue;
                var counters=ni.GetIPStatistics();a+=counters.BytesReceived;b+=counters.BytesSent;
            }
            down=up=-1;
            if(rx>=0&&a>=rx&&b>=tx&&dt>0&&dt<5){down=(a-rx)/dt;up=(b-tx)/dt;received+=a-rx;sent+=b-tx;}
            rx=a;tx=b;
        }catch{down=up=-1;}
    }
    public static string Speed(double b){return b<0?"—":b<1e6?(b/1000).ToString("0")+" KB/s":(b/1e6).ToString("0.0")+" MB/s";}
}
