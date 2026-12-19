using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Globalization;
using System.Runtime.InteropServices;
partial class Studio {

    static void Check(bool good,string why){if(!good)throw new Exception(why);}
    void ValidateAll(){
        var notes=new List<string>();Action<string> pass=s1=>{notes.Add(s1);File.WriteAllLines("Tests.txt",notes);};
        Check(scene>=0,"No scene");Gallery(1);Gallery(1);Gallery(1);Gallery(1);
        pass("28 pages and 4 gallery sections");Design();Check(o.boards[0].items.Count==4&&o.pin<0,"Cancel design");pass("Canvas edit, add, resize and cancel");
        var opt=Board.Clone(o).Validate();opt.finish=0;opt.react=opt.weather=true;
        Check(opt.boards.Count==1&&opt.boards[0].items.Count==4,"Canvas defaults");
        int target,canvas;Check(opt.Profile("RDR2",out target,out canvas)==1&&target==90,"Profile");
        opt.profiles="MyGame, 144, Desk mix";Check(opt.Profile("MyGame",out target,out canvas)==17&&canvas==0&&target==144,"Canvas routing");
        var tile=new Block{x=-1,y=333,w=3000,h=900};tile.Fit();Check(tile.x==0&&tile.y==0&&tile.w==1920&&tile.h==480,"Bounds");
        var when=DateTime.UtcNow;
        var dd=new Desk();
        var st=new Stats{time=new DateTime(2026,12,15,18,42,28),ct=62,cpu=39,gt=64,gpu=93,ram=61,vram=58,vused=9.3,vtotal=16,used=19.6,total=32,low=77,pointOne=66,hz=2805,cpuHz=4920,volt=1015,hotspot=76,memTemp=68,power=263,stutters=3,frameMS=10.2,cores=Enumerable.Range(0,16).Select(i=>(i*19+17)%100).ToArray(),remaining=1288};
        var rng=new Random(32);
        for(int j=0;j<90;j++){st.cpu=rng.Next(25,52);st.gpu=rng.Next(77,97);st.fps=rng.Next(89,102);st.Record();dd.timings.Add(j==52?37:rng.Next(6,15));dd.TickRun(opt,"RDR2",true,st,when.AddSeconds(j),1,false);}
        dd.TickRun(opt,"",false,st,when.AddSeconds(111),1,false);
        Check(dd.last!=null&&dd.last.count==90&&Math.Abs(dd.last.wh-6.575)<.01&&dd.last.low==77,"Gaming recap");
        pass("Canvas profiles, constraints, migration and session energy");
        Check(Feeds.Lyric("[00:03.5]One\n[00:11.30]Two",10)=="One","LRC");
        Feeds.Agenda(dd,"BEGIN:VEVENT\nDTSTART:20301120T153000\nSUMMARY:Sample event\nEND:VEVENT",new DateTime(2029,1,1));
        Check(dd.eventName=="Sample event","Calendar");Feeds.Zones(opt,dd);Check(dd.cities.Length>=3,"Time zones");
        var series=new FrameSeries();for(int j=0;j<1500;j++)series.Add("A",j/100.0,j==100?50:10);
        var timed=new Stats();Check(series.Apply(timed)&&timed.fps==100&&timed.stutters==1&&timed.pointOne==33,"Frame stats");
        pass("Synchronized text, calendar, clocks, synthetic frame intervals and stutter counting");
        var fft=new LoopAudio();for(int j=0;j<2048;j++)fft.Push((float)Math.Sin(2*Math.PI*440*j/48000));
        var sound=fft.Spectrum(48000);Check(sound.bands.Max()>.8&&sound.bands[35]<.2,"FFT");
        for(int j=0;j<36;j++)sound.bands[j]=(float)(.1+.8*rng.NextDouble());sound.left=.32f;sound.right=.52f;dd.sample=sound;
        var ring=new EdgeState{brightness=35,a=Color.Turquoise,b=Color.Blue,audio=sound,period=10,completion=.75,fps=90,goal=90,limit=80,temp=56,border=Enumerable.Repeat(Color.Cyan,60).ToArray()};
        for(int i=0;i<14;i++){ring.effect=i;Check(ring.Packet(40,3).Length==64,"LED packet");}
        pass("440 Hz spectrum fixture and 14 lighting states");
        dd.phase=13.6;dd.vol=62;dd.audio="Desktop DAC";dd.controller="Full";dd.bt=79;dd.ssd=46;dd.free=892;dd.progress=66;dd.task="DaVinci Resolve";dd.latency=18;
        dd.driveRate=43520000;dd.bluetooth="Headphones";dd.skyTime="18:42";dd.temperature=26;dd.aqi=78;dd.weather="Clear";dd.eventAt="19:30";dd.eventName="Evening walk";dd.meeting=true;dd.mic=true;dd.meetingSince=DateTime.UtcNow.AddMinutes(-12);
        dd.tickers.Add("DEMO,100.20,+0.5%,Example");
        var face=new Faces{opt=opt,d=dd,game="Red Dead Redemption 2",source="Windows DX",activity=new Activity{down=24300000,up=840000,peak=303,seconds=1450,wh=85.3,uptime="4h 23m"}};
        using(var art=Checks.Artwork()){
            face.activity.received=12300000000;face.activity.sent=990000000;face.song=new Song{source="Spotify",title="After the Last Light",artist="North Avenue",total=292,elapsed=128,art=art,playing=true};dd.Colours(art);
            for(int i=0;i<90;i++){face.activity.watts.Add(rng.Next(130,275));dd.traffic.Add(rng.Next(500,2700));face.RecordTraces(st);}
            int worst=0;
            dd.ai=Fixture(st.time.ToUniversalTime());
            int[] order={22,23,0,1,8,9,17,18,2,4,14,15,10,13,5,6,11,12,16,19,20,21,3,7};
            using(var sheet=new Bitmap(1938,12*253-13))
            using(var g=Graphics.FromImage(sheet)){
                g.Clear(Color.FromArgb(40,45,58));
                for(int j=0;j<order.Length;j++){
                    int k=order[j];dd.current=k==1?dd.last:null;
                    for(int theme=0;theme<10;theme++){
                        opt.skin=theme;opt.colourMode=0;
                        using(var image=face.Render(st,k)){
                            if(theme==(k==1?3:k==18?5:k==14?2:k==5?9:k==6?7:0))g.DrawImage(image,(j%2)*978,(j/2)*253,960,240);
                            if(theme==0&&k>=22)image.Save("Desk"+k+".png",System.Drawing.Imaging.ImageFormat.Png);
                            int len=Panel.Encode(image,false).Length;worst=Math.Max(worst,len);Check(len<512000,"Panel payload "+k);
                        }
                    }
                }
                sheet.Save("Classic-Views.png",System.Drawing.Imaging.ImageFormat.Png);
            }
            pass("24 layouts x 10 styles encoded, max JPEG "+worst+" bytes");
            for(int k=0;k<Board.fields.Length;k++){
                opt.boards[0].items[0].metric=k;opt.boards[0].items[0].kind=k%6;face.RecordTraces(st);using(var pic=face.Render(st,17))Check(pic.Width==1920,"Canvas");
            }
            pass(Board.fields.Length+" widget data selections");
        }
        o.pin=-1;o.game=true;o.music=true;o.order=0;d.meeting=true;Check(Route(0)==11,"meeting");d.meeting=false;
        d.task="Lightroom";Check(Route(0)==10,"creative");d.task="";rules.reason="Music";song.video=true;Check(Route(4)==20,"video");o.pin=9;Check(Route(4)==9,"pinned");
        pass("Meeting, creative, browser and pinned routing");
        ValidateSix(pass);
        ValidateSeven(pass);ValidateEight(pass);pass("PASS");
    }
}
