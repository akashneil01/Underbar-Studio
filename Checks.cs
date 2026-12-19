using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Web.Script.Serialization;
static class Checks {
    static void Assert(bool ok){if(!ok)throw new Exception("Rule or rendering check failed");}
    static void Timings(){
        var sample=new Stats();
        var v2=new FrameSeries();
        v2.Read("Application, ProcessID, SwapChainAddress, CPUStartTime, FrameTime",81);
        for(int j=0;j<220;j++){
            v2.Read("Other,82,0x111,"+j*8+",2",81);
            v2.Read("Game,81,0x111,"+j*8+",8",81);
        }
        Assert(v2.Apply(sample)&&sample.fps==125&&sample.low==125);
        IntPtr evt=Marshal.AllocHGlobal(160),buf=IntPtr.Add(evt,120);
        try{
            using(var capture=new PresentTrace(42)){
                Marshal.Copy(new byte[160],0,evt,160);
                Marshal.WriteInt32(evt,24,unchecked((int)0xca11c036));
                Marshal.WriteInt16(evt,40,42);Marshal.WriteInt16(evt,86,16);
                Marshal.WriteIntPtr(evt,96,buf);Marshal.WriteInt64(buf,22);
                for(int j=0;j<600;j++){
                    Marshal.WriteInt32(evt,12,j%3==1?77:42);
                    Marshal.WriteInt32(buf,8,j%3==2?1:0);
                    Marshal.WriteInt64(evt,16,134192123456000000L+(j/3)*100000+(j%3)*20000);
                    capture.OnEvent(evt);
                }
                Assert(capture.Apply(sample)&&sample.fps==100&&sample.low==100);
                Marshal.WriteInt32(evt,24,unchecked((int)0x802ec45a));
                Marshal.WriteInt16(evt,40,184);Marshal.WriteByte(evt,42,1);Marshal.WriteInt16(evt,86,40);
                Marshal.WriteInt64(buf,4,310);
                for(int j=0;j<180;j++){
                    Marshal.WriteInt32(evt,12,42);Marshal.WriteInt32(buf,24,0);
                    Marshal.WriteInt64(evt,16,134192123456000000L+j*80000);
                    capture.OnEvent(evt);
                    Marshal.WriteInt64(evt,16,134192123456000000L+j*80000+30000);
                    Marshal.WriteInt32(evt,12,77);capture.OnEvent(evt);
                    Marshal.WriteInt32(evt,12,42);Marshal.WriteInt32(buf,24,-1);capture.OnEvent(evt);
                    Marshal.WriteInt16(evt,86,8);capture.OnEvent(evt);Marshal.WriteInt16(evt,86,40);
                }
                Assert(capture.KernelStats(sample)&&sample.fps==125&&sample.low==125);
                Assert(capture.Apply(sample)&&sample.fps==100);
                Assert(capture.Pause()&&capture.Target==0&&!capture.Apply(sample)&&!capture.KernelStats(sample));
                capture.OnEvent(evt);Assert(!capture.KernelStats(sample));
                Console.WriteLine("Idle trace ignores events and discards measurements from the previous target.");
                Console.WriteLine("Isolated graphics fallback at 125 FPS, DirectX at 100 FPS, foreign PID and failed presents rejected.");
            }
        }finally{Marshal.FreeHGlobal(evt);}
        Console.WriteLine("PresentMon v2 and Windows event fixtures passed, including PID and test-present filters.");
    }
    static void Ring(){
        Console.WriteLine("Detected LED controllers = "+Edge.Find().Length);
        var light=new EdgeState{brightness=100,effect=4,a=Color.FromArgb(5,120,255),b=Color.Red,temp=53,period=12,reverse=false};
        foreach(int offset in new[]{0,20,40}){
            var p=light.Packet(offset,1);
            Assert(p.Length==64&&p[0]==17&&p[1]==offset&&p[2]==0&&p[3]==0);
            for(int i=4;i<64;i+=3)Assert(p[i]==5&&p[i+1]==120&&p[i+2]==255);
        }
        light.effect=2;var orig=light.Packet(0,1);light.reverse=true;
        Assert(!orig.SequenceEqual(light.Packet(0,1)));
        for(int i=1;i<=6;i++){light.effect=i;Assert(light.Packet(20,1).Skip(4).Any(x=>x>0));}
        light.effect=7;Assert(light.Packet(40,2).Skip(4).All(x=>x==0));
        Console.WriteLine("LED block positions, channels, effects and blackout passed.");
    }
    public static void Run(){
        Ring();Timings();
        var user=Options.Import("{\"games\":\"MyGame.exe\",\"level\":70}");
        Assert(user.presentMon&&user.windowsFPS&&user.level==70&&Rules.Match(user,"r5apex_dx12")&&Rules.Match(user,"MyGame"));
        Assert(!Options.Import("{\"presentMon\":false}").presentMon);
        var screen=new Rules{extraMatch=true};
        Assert(screen.Choose(user,new Stats(),new Song(),new Clockwork(25),"AnotherGame",0,DateTime.UtcNow)==1);
        Console.WriteLine("Settings migration and unlisted game switching passed.");
        var series=new FrameSeries();var sample=new Stats();
        series.Read("Application,ProcessID,SwapChainAddress,TimeInSeconds,MsBetweenPresents",42);
        for(int j=0;j<200;j++)series.Read("Test,42,0xabc,"+(j/100.0).ToString(System.Globalization.CultureInfo.InvariantCulture)+","+(j%100==0?"20":"10"),42);
        Assert(series.Apply(sample)&&sample.fps==99&&sample.low==50);
        Assert(Rules.Label("r5apex_dx12")=="Apex Legends");
        var cfg=new Options{home=7};var watch=new Clockwork(25);var artist=new Song();
        var s=new Stats();var rules=new Rules();var now=DateTime.UtcNow;
        Func<string,int,int> pick=(name,t)=>rules.Choose(cfg,s,artist,watch,name,0,now.AddSeconds(t));
        Assert(pick("",0)==7);
        artist.playing=true;artist.source="Spotify";Assert(pick("",1)==4);
        watch.Toggle();Assert(pick("",2)==3);
        Assert(pick("r5apex_dx12",3)==1);Assert(pick("",4)==1);
        cfg.order=2;Assert(pick("",5)==4);
        cfg.order=1;Assert(pick("RDR2",6)==3);watch.Toggle();
        cfg.pin=5;Assert(pick("",7)==5);
        cfg.pin=-1;Assert(pick("",15)==4);
        artist.playing=false;Assert(pick("",18)==4);Assert(pick("",23)==7);
        cfg.idleFace=true;Assert(rules.Choose(cfg,s,artist,watch,"",605,now.AddSeconds(28))==2);
        s.fps=113;Assert(pick("",36)==1);
        cfg.game=false;Assert(pick("",38)==7);
        cfg.quiet=true;Assert(cfg.Bright(now.Date.AddHours(2))==35);Assert(cfg.Bright(now.Date.AddHours(11))==100);
        cfg.games="GameTest.exe";cfg.game=true;s.fps=-1;
        Assert(pick("gametest",51)==1);
        var json=new JavaScriptSerializer();var b=json.Deserialize<Options>(json.Serialize(cfg)).Validate();
        Assert(b.home==7&&b.slots.Length==5&&b.games==cfg.games);
        var painter=new Faces{opt=b,song=new Song{source="Spotify",title=new String('W',245),artist="Testing a long track",total=3805,elapsed=803,playing=true},game="r5apex_dx12"};
        for(int k=0;k<5;k++){
            b.palette=k;b.colourMode=k%4;b.h12=(k%2==0);b.slots=Enumerable.Range(k*2,5).ToArray();
            for(int i=0;i<8;i++){
                using(var pic=painter.Render(s,i,70))Assert(Panel.Encode(pic,false).Length<=512000);
            }
        }
        Console.WriteLine("Rules, priority, manual pin, pause, idle, dimming, serialization, 40 palette and layout tests passed.");
    }
    public static Bitmap Artwork(){
        var image=new Bitmap(408,408);
        using(var g=Graphics.FromImage(image)){
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(30,18,44));
            using(var b=new LinearGradientBrush(new Rectangle(0,0,408,408),Color.FromArgb(245,202,151),Color.FromArgb(232,76,100),90f))g.FillEllipse(b,65,44,278,278);
            for(int j=0;j<40;j++){
                var curve=Enumerable.Range(0,205).Select(i=>new PointF(i*2,(float)(220+j*5+Math.Sin(i*.037+j*.04)*24+Math.Cos(i*.08+j*.16)*9))).ToArray();
                using(var p=new Pen(Color.FromArgb(32,18,48),9))g.DrawLines(p,curve);
                using(var p=new Pen(Color.FromArgb(255,114+j*2,128+j*2),1.6f))g.DrawLines(p,curve);
            }
        }
        return image;
    }
}
