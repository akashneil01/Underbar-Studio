using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading.Tasks;

partial class Studio {
    Edge edge;
    EdgeState lights=new EdgeState();
    Handover assistant;
    FpsClient frameClient=new FpsClient();
    string svcState="Off";DateTime nextCheck;
    bool serviceRun{get{return svcState=="Running";}}
    readonly Timer paintEdge=new Timer{Interval=40};
    readonly Stopwatch edgeTime=Stopwatch.StartNew();
    DisplayTest probe;
    int testBest,testLow=-1,testDx=-1,testKernel=-1;
    string testSource="",testStatus="",fpsState="",fpsFrom="";
    Tile access,testing;
    DateTime waitSince;int previousTarget;
    FrameLink Bridge{get{return assistant!=null?assistant.frames:lease!=null&&linked?lease.frames:null;}}
    void Lighting(){
        var b=new[]{0,10,20,35,50,65,80,100};var p=new[]{2,4,8,12,20,30,60};var seconds=new[]{6,12,24,36,60,90,120};
        ChooseMenu("Edge lights",EdgeState.effects,o.effect,0,1,237,n=>{o.effect=n;if(n==9)o.react=true;});
        ChooseMenu("LED brightness",b.Select(v=>v+"%").ToArray(),Math.Max(0,Array.IndexOf(b,o.ledPower)),247,1,179,n=>o.ledPower=b[n]);
        ChooseMenu("LED loop",p.Select(v=>v+" seconds").ToArray(),Math.Max(0,Array.IndexOf(p,o.ledPeriod)),436,1,174,n=>o.ledPeriod=p[n]);
        ChooseMenu("Solid, breath & comet",EdgeState.swatches,o.swatch,620,1,229,n=>o.swatch=n);
        Switch(body,"Reverse",860,10,195,o.reverse,v=>o.reverse=v);
        ChooseMenu("Screen colours",new[]{"Fixed palette","Aurora drift","Spectrum cycle","Temperature"},o.colourMode,0,78,237,n=>o.colourMode=n);
        ChooseMenu("Screen loop",seconds.Select(v=>v+" seconds").ToArray(),Math.Max(0,Array.IndexOf(seconds,o.cycle)),247,78,179,n=>o.cycle=seconds[n]);
        why=LabelAt(body,"",447,71,600,68,14,Ink.muted);
        var band=new SmoothPanel();band.SetBounds(0,152,1055,34);body.Controls.Add(band);
        band.Paint+=(a,e)=>{var g=e.Graphics;double t=edgeTime.Elapsed.TotalSeconds;
            for(int j=0;j<60;j++)using(var br=new SolidBrush(lights.effect==0?Ink.edge:lights.At(j,t)))g.FillRectangle(br,4+j*17.5f,4,15,25);
        };
    }
    void EdgePaint(){
        if(!ready||quitting)return;
        Rhythm();
        if(page==4&&body.Controls.Count>0)body.Controls[body.Controls.Count-1].Invalidate();
        root.Invalidate(new Rectangle(26,78,1068,9));root.Invalidate(new Rectangle(26,351,1068,10));
    }
    void Halo(Graphics g){
        double t=edgeTime.Elapsed.TotalSeconds;
        for(int j=0;j<30;j++){
            using(var b=new SolidBrush(lights.effect==0?Ink.edge:lights.At(59-j,t)))g.FillRectangle(b,35+35*j,81,34,4);
            using(var b=new SolidBrush(lights.effect==0?Ink.edge:lights.At(j,t)))g.FillRectangle(b,35+35*j,353,34,4);
        }
    }
    void RefreshLights(){
        lights=new EdgeState{effect=o.effect,period=o.ledPeriod,reverse=o.reverse,temp=stats.gt,
            brightness=o.quiet&&(stats.time.Hour>=22||stats.time.Hour<7)?Math.Min(20,o.ledPower):o.ledPower,
            a=o.effect==1?render.Primary:EdgeState.colors[o.swatch],b=render.Secondary};
        SetEffect();GrooveLights();
        if(!o.smartRing&&o.alerts&&o.alertLight&&!o.privacy&&!o.quietNow&&box.current!=null&&box.current.job==2&&o.effect!=7&&o.effect!=0&&d.alert.Visible(DateTime.UtcNow)&&(DateTime.UtcNow-d.alert.stamp).TotalSeconds<3){
            lights.effect=3;lights.a=d.alert.Tint;lights.period=2;
        }
        EightLights();UpdateRing();if(linked&&edge!=null)edge.Set(lights);
        if(page==4&&why!=null)why.Text=(linked&&edge!=null?edge.status:"Preview only    /    Connect the LCD to drive the LEDs")+Environment.NewLine+
            (o.effect==0?"Leave unchanged releases the ring. Lights off turns it black.":"60 LEDs    /    "+(Dancing?"Spotify groove":EdgeState.effects[o.effect])+"    /    "+lights.brightness+"%");
    }
    void Games(){
        Switch(body,"Windows FPS",0,1,194,o.windowsFPS,v=>o.windowsFPS=v,"Use the Windows graphics event helper when authorised.");
        Switch(body,"PresentMon",204,1,188,o.presentMon,v=>o.presentMon=v,"Fallback for games without a DirectX feed.");
        Switch(body,"Full-screen detection",402,1,248,o.extraGames,v=>o.extraGames=v,"Also check unlisted full-screen apps, except common browsers and video players.");
        ButtonAt(body,"Edit games",660,1,165,43,0,GameList);
        access=ButtonAt(body,"FPS access",836,1,219,43,1,RequestAccess);
        why=LabelAt(body,"",3,54,1037,73,15,Ink.text);
        testing=ButtonAt(body,"Test FPS • 15 s",0,135,207,47,0,TestFPS);
        ButtonAt(body,"Auto gaming",219,135,195,47,0,()=>{o.deskMode=0;o.SetPin(-1,0,DateTime.UtcNow);o.game=true;o.order=0;Change();Notice("Automatic switching on. Games have first priority.");});
        ButtonAt(body,serviceRun?"Remove FPS service":"Install FPS service",431,135,222,47,0,()=>FrameSetup(!serviceRun,false));
        LabelAt(body,"DirectX test",666,136,173,45,13,Ink.muted);
    }
    void TestFPS(){
        if(probe!=null){EndTest();Frame();return;}
        if(!o.game||o.pin>=0){Notice("Choose Auto gaming to enable automatic switching first.");return;}
        try{
            testBest=0;testDx=testKernel=testLow=-1;testStatus="";
            probe=new DisplayTest();probe.SetBounds(859,143,193,30);body.Controls.Add(probe);probe.Start();Sample();
        }catch(Exception ex){EndTest();Notice("DirectX test unavailable. "+ex.Message);}
    }
    void EndTest(){
        if(probe==null)return;
        string diagnostic=fpsState+" / "+frameClient.status;
        frameClient.Request(0,false);foreground="";matched=false;testStatus=testBest>0?"Test received "+testBest+" FPS"+(testLow>0?"   /   1% low "+testLow:"")+" via "+testSource:"No FPS measured. "+diagnostic;
        if(serviceRun&&o.windowsFPS){
            testStatus="DX "+(testDx>0?testDx+" FPS":"unavailable")+"   /   Windows graphics "+(testKernel>0?testKernel+" FPS":"unavailable")+(testLow>0?"   /   1% low "+testLow:"");
        }
        if(!test)try{System.IO.File.WriteAllText(System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Underbar\fps-check.txt"),DateTime.Now.ToString("s")+"  "+testStatus+"  "+svcState+"  "+diagnostic);}catch{}
        probe.Dispose();probe=null;previousTarget=0;
        if(Bridge!=null){int ignored;Bridge.Apply(0,stats,out ignored);}
        rules=new Rules();gameFrames.Dispose();stats.frames.Clear();stats.fps=stats.low=-1;
    }
    async void RequestAccess(){
        if(serviceRun){o.windowsFPS=true;Change();return;}
        if(busy)return;
        if(Bridge!=null){o.windowsFPS=true;Change();Page(5);Notice("Windows FPS access is active for this session.");return;}
        if(MessageBox.Show(this,"Allow a helper to measure frame times for the detected game or the 15-second test using Windows graphics events? If enabled, NVIDIA's installed PresentMon can also run through this helper when needed. No driver, trace files or startup changes. The helper will exit with Underbar.","Windows FPS access",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
        busy=true;usb.Enabled=false;
        try{
            var h=new Handover();
            try{await Task.Run(()=>h.Begin(true,false));assistant=h;o.windowsFPS=true;testStatus="";Change();if(page==5)Page(5);}
            catch{h.Dispose();throw;}
        }catch(Exception ex){Notice(ex.Message);}
        finally{busy=false;usb.Enabled=true;if(closing)Close();}
    }
    void DetectFrames(){
        if(probe!=null&&(probe.Seconds==0||probe.failed))EndTest();
        bool check=probe!=null;
        bool extra=o.game&&o.extraGames&&activity.Fullscreen(foreground);
        rules.extraMatch=extra||check||o.Listed(foreground);
        if(check)foreground="DirectX test";
        int target=check?Process.GetCurrentProcess().Id:o.game&&(extra||Rules.Match(o,foreground)||o.Listed(foreground))?activity.pidSeen:0;
        matched=target>0&&!check;
        if(target!=previousTarget){
            previousTarget=target;waitSince=DateTime.UtcNow;
            if(target!=0){stats.frames.Clear();stats.frames.Add(-1);}
        }
        if(!test&&DateTime.UtcNow>=nextCheck){svcState=FramesSetup.State();nextCheck=DateTime.UtcNow.AddSeconds(5);}
        int code=0;
        if(check)stats.fps=stats.low=-1;
        var link=Bridge;
        if(link!=null)link.fallback=o.presentMon;
        bool native=link!=null&&link.Apply(o.windowsFPS?target:0,stats,out code);
        bool useService=!test&&o.windowsFPS&&link==null&&serviceRun;
        bool verify=check&&probe.Seconds<=8;
        var packet=frameClient.Request(useService?target:0,o.presentMon,verify);
        bool captured=packet!=null&&packet.Apply(target,stats);
        bool backup=o.presentMon&&!useService&&(link==null||!o.windowsFPS);
        gameFrames.Tick(target,stats,!test&&o.game&&backup);
        fpsFrom=captured?(packet.kernel?"Windows graphics":packet.pm?"PresentMon service":"Windows DX service"):native?(link.usingPresentMon?"PresentMon":"Windows DX"):gameFrames.status=="PresentMon"?"PresentMon":stats.fps>0?"Afterburner":"";
        if(!check&&target>0)testStatus="";
        if(check&&captured&&!packet.pm){
            if(packet.kernel)testKernel=stats.fps;else if(!verify)testDx=stats.fps;
        }
        if(check&&stats.fps>0){testBest=stats.fps;testLow=stats.low;testSource=fpsFrom;}
        fpsState=stats.fps>0?fpsFrom+"   /   "+stats.fps+" FPS":target==0?"Waiting for a game":useService?(packet==null?frameClient.status:packet.error==7002?"Game session unavailable":packet.error==7001?"Inactive desktop":packet.error!=0?packet.Problem():packet.pm?"PresentMon / waiting for frames":verify||DateTime.UtcNow>=waitSince.AddSeconds(3)?"Checking Windows graphics":"Collecting game frames"):link!=null&&o.windowsFPS&&o.presentMon&&(DateTime.UtcNow-waitSince).TotalSeconds>5?(GameFrames.Installed?"Checking PresentMon":"PresentMon unavailable"):code!=0?"Windows FPS error "+code:gameFrames.status!=""?gameFrames.status:Bridge==null?"Enable FPS access":"Waiting for frames";
        render.source=stats.fps>0?fpsFrom:fpsState;
    }
    void UpdateGames(){
        if(page!=5||why==null)return;
        access.Enabled=(Bridge==null&&!serviceRun)||!o.windowsFPS;
        access.Text=(serviceRun||Bridge!=null)&&o.windowsFPS?"FPS access active":"Enable FPS access";
        testing.Text=probe!=null?"Stop test   "+probe.Seconds+"s":"Test FPS • 15 s";
        why.Text=(o.pin>=0?"Pinned   /   Enable Auto gaming":o.game?"Automatic detection":"Game detection off")+"     •     "+fpsState+
            Environment.NewLine+(testStatus.Length>0?testStatus:serviceRun&&o.windowsFPS?"Automatic FPS service running   /   "+frameClient.status:Bridge==null?"For Windows frame timings choose Enable FPS access.":o.windowsFPS?"Windows graphics access granted for this session.":"Windows FPS is off. Choose Enable FPS access to turn it back on.");
    }
}
