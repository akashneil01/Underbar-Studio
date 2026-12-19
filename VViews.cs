using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Collections.Generic;
partial class Faces {
    public Desk d=new Desk();
    public Image wallpaper;public string wallPath="",wallStatus="";
    public void Skin(){
        paper=C("F2F5F8");
        if(opt.skin==0)return;
        string[] sets={"","F9FAFB E2E4E7 A1A6AD","9AE900 74FC48 D4FF86","FF4248 FFC75B FC7738","F4BD6D FFE1AA E88C53","00EAFF FF48C8 FFE454","FF5446 F1F3F6 FFA15A","45F690 8DFF73 B1F7A4","8FCFE9 FCBF96 FFA19C","44EBEB 8CF7AF FFB340"};
        var pal=sets[opt.skin].Split(' ');
        ice=C(pal[0]);citrus=C(pal[1]);amber=C(pal[2]);violet=Hue.Mix(ice,citrus,.55);
        if(opt.skin==7)paper=C("A8FFC4");if(opt.skin==4)paper=C("FFE6BE");
        if(opt.colourMode==2){ice=Hue.Wheel(d.phase/opt.cycle);citrus=Hue.Wheel(.34+d.phase/opt.cycle);}
        if(opt.colourMode==3){if(s.ct>0)ice=Hue.Heat(s.ct);if(s.gt>0)citrus=Hue.Heat(s.gt);}
    }
    void Decorate(int face){
        if(face==17)return;
        if(opt.skin==7){for(int y=0;y<480;y+=5)Stroke(Color.FromArgb(68,0,0,0),2,0,y,1920,y);}
        if(opt.skin==3){
            int pct=s.fps>0?s.fps*100/d.target:s.gpu;
            for(int j=0;j<56;j++)Fill(j*100/56<pct?j<28?C("34FA99"):j<44?amber:ice:line,9+34*j,7,29,10);
        }
        if(opt.skin==9)for(int i=0;i<96;i++){int size=i%4==0?17:7;Stroke(ice,2,i*20,6,i*20,6+size);Stroke(citrus,2,i*20,480-size,i*20,480);}
        if(opt.skin==6){Fill(ice,0,0,13,480);Fill(ice,1907,0,13,480);}
        if(opt.skin==5)for(int j=0;j<6;j++)Stroke(j%2==0?ice:citrus,4,6+10*j,478,24+10*j,455);
    }
    void Sky(){
        if(!opt.sky)return;
        double t=d.phase;
        int hour=s.time.Hour;
        if(hour>=19||hour<6)Fill(Color.FromArgb(67,5,10,46),0,0,1920,394);
        if(hour>=7&&hour<16)Fill(Color.FromArgb(37,79,179,245),0,0,1920,394);
        for(int i=0;i<55;i++){
            float x=(float)((i*149+t*(3+i%4))%1920),y=28+i*107%300;
            if(x>570&&x<1350)continue;
            if(d.weather.Contains("Rain"))Stroke(Color.FromArgb(125,205,239,255),2,x,(y+(float)(t*190))%330,x-6,(y+(float)(t*190))%330+15);
            else Dot(Color.FromArgb(40+(int)(155*Hue.Wave(t/5+i*.29)),255,245,213),x,y,1+i%3);
        }
    }
    public string Reading(int k){
        var r=d.current??d.last;
        if(k>=59){
            switch(k){
                case 59:return V(r==null?-1:r.Consistency());
                case 60:return r==null||r.Efficiency()<0?"-":r.Efficiency().ToString("0.000");
                case 61:return V(d.baseline);
                case 62:return r==null?"-":r.Bound();
                case 63:return V(d.jitter," ms");
                case 64:return V(d.loss,"%");
                case 65:return opt.privacy?"-":V(d.photos>=0?d.photos:d.live.progress,"%");
                case 66:return opt.privacy||d.meeting?"-":d.live.score!=""?d.live.score:opt.cricket&&d.matchUpdate!=null&&d.matchUpdate.Fresh(s.time.ToUniversalTime())?d.matchUpdate.team+"  "+d.matchUpdate.score:"-";
                case 67:return d.day.powerSeconds>0?d.day.energy.ToString("0")+" Wh":"-";
                case 68:return d.day.powerSeconds>0&&opt.tariff>0?"INR "+(opt.tariff*d.day.energy/1000).ToString("0.00"):"-";
                case 69:return opt.privacy?"-":d.day.completed.ToString();
                case 70:return Options.modes[d.mode];
                case 71:return opt.privacy||d.meeting?"-":d.live.tasks.FirstOrDefault()??"-";
            }
        }
        if(k>=52){
            if(opt.privacy||(!opt.usage&&k!=56&&k!=57))return "—";
            var ai=d.ai;var now=s.time.ToUniversalTime();
            switch(k){
                case 52:case 53:int left=ai.Remaining(k==53,now);return left<0?"—":left+"%";
                case 54:return AiData.Count(ai.data.tokens);
                case 55:return ai.data.Context;
                case 56:return RunLog.Duration(ai.total);
                case 57:return RunLog.Duration(ai.focus);
                case 58:return ai.data.Stage(now);
            }
        }
        switch(k){
            case 0:return V(s.cpu,"%");case 1:return V(s.ct,"°");case 2:return V(s.gpu,"%");case 3:return V(s.gt,"°");case 4:return V(s.ram,"%");
            case 5:return V(s.power," W");case 6:return V(s.vram,"%");case 7:return V(s.fps);case 8:return V(s.low);case 9:return Activity.Speed(activity.down);case 10:return Activity.Speed(activity.up);
            case 11:return activity.uptime;case 12:return Clock;case 13:return V(activity.peak," W");case 14:return s.total<=0?"—":s.used.ToString("0.0")+" GB";
            case 15:return Day;case 16:return opt.privacy?"-":song.title;case 17:return opt.privacy?"-":song.artist;case 18:return V(d.vol,"%");case 19:return V(s.hz," MHz");case 20:return V(s.cpuHz," MHz");
            case 21:return V(s.volt," mV");case 22:return V(s.pointOne);case 23:return V(s.hotspot,"°");case 24:return V(s.memTemp,"°");
            case 25:return s.vtotal<=0?"—":s.vused.ToString("0.0")+" / "+s.vtotal.ToString("0")+" GB";
            case 26:return V(d.latency," ms");case 27:return d.free<0?"—":d.free.ToString("0")+" GB";case 28:return d.controller;
            case 29:return d.temperature< -100?"—":d.temperature+"°C";case 30:return V(d.aqi);case 31:return opt.privacy?"Private":d.eventAt+" "+d.eventName;
            case 32:return Song.Stamp(s.remaining);case 33:return RunLog.Duration(d.stopwatch.Elapsed.TotalSeconds);
            case 35:case 36:case 37:case 38:return opt.privacy?"Private":d.plugin[k-35]??"—";
            case 39:return V(d.bt,"%");case 40:return V(r==null?-1:r.Average);case 41:return V(s.stutters);
            case 42:return activity.wh.ToString("0.0")+" Wh";case 43:return d.line;case 44:return V(d.progress,"%");
            case 45:return d.cam?"In use":"Idle";case 46:return d.mic?"In use":"Idle";case 47:return d.weather;case 48:return game;
            case 49:return d.target.ToString();case 50:return s.frameMS>0?s.frameMS.ToString("0.0")+" ms":"—";case 51:return V(d.ssd,"°");
        }return "—";
    }
    public Dictionary<int,List<int>> traces=new Dictionary<int,List<int>>();
    public void RecordTraces(Stats current){s=current;
        foreach(int k in opt.boards.SelectMany(b=>b.items).Where(b=>b.kind==3).Select(b=>b.metric).Distinct()){
            if(!traces.ContainsKey(k))traces[k]=new List<int>();var a=traces[k];a.Add(Level(k));if(a.Count>90)a.RemoveAt(0);
        }
    }
    int Level(int k){
        if(k==9||k==10)return Math.Min(100,(int)((k==9?activity.down:activity.up)/100000));
        if(k==32)return s.remaining*100/Math.Max(1,s.duration);
        if(k==12)return s.time.Minute*100/60;
        string val=Reading(k);int n;if(!int.TryParse(new string(val.TakeWhile(Char.IsDigit).ToArray()),out n))return -1;
        int scale=k==7||k==8||k==22||k==40?d.target:k==5||k==13?320:k==19?3000:k==20?5500:k==21?1200:k==30?300:100;
        return Math.Max(0,Math.Min(100,n*100/scale));
    }
    public void CloseWall(){if(wallpaper!=null)wallpaper.Dispose();wallpaper=null;wallPath="";}
    MemoryStream wallStream;
    void Background(Board board){
        g.Clear(C(board.back));
        if(board.wall!=wallPath){
            CloseWall();if(wallStream!=null)wallStream.Dispose();wallStatus="";wallPath=board.wall;
            try{if(!String.IsNullOrEmpty(wallPath)){
                if(!File.Exists(wallPath)||new FileInfo(wallPath).Length>32000000)throw new IOException();
                wallStream=new MemoryStream(File.ReadAllBytes(wallPath));wallpaper=Image.FromStream(wallStream,true,true);
                if((long)wallpaper.Width*wallpaper.Height>36000000){wallpaper.Dispose();wallpaper=null;throw new IOException();}
            }}catch{wallStatus="Wallpaper unavailable";}
        }
        if(wallpaper==null)return;
        try{
            if(!opt.eco&&wallpaper.FrameDimensionsList.Contains(FrameDimension.Time.Guid)){
                int count=wallpaper.GetFrameCount(FrameDimension.Time);
                if(count>1)wallpaper.SelectActiveFrame(FrameDimension.Time,(int)(d.phase*10)%count);
            }
            double factor=Math.Max(1920.0/wallpaper.Width,480.0/wallpaper.Height);
            int w=(int)(wallpaper.Width*factor),h=(int)(wallpaper.Height*factor);g.DrawImage(wallpaper,(1920-w)/2,(480-h)/2,w,h);
        }catch{wallStatus="Cannot decode image";}
    }
    void Canvas(){
        var board=opt.boards[d.board<0||d.board>=opt.boards.Count?opt.layout:d.board];Background(board);
        foreach(var b in board.items){
            var save=g.Save();g.SetClip(new Rectangle(b.x,b.y,b.w,b.h));int x=b.x+b.w/2,y=b.y+b.h/2,w=b.w,h=b.h;
            Color c=C(b.color);string value=b.metric==34?b.label:Reading(b.metric);
            string label=b.metric==34?"":b.label!=""?b.label:Board.fields[b.metric].ToUpperInvariant();int pct=Level(b.metric);
            Ink.Round(g,new Rectangle(b.x,b.y,w-1,h-1),Math.Min(20,h/4),Color.FromArgb(b.opacity*255/100,12,18,31),Color.Transparent);
            if(b.kind==5&&song.art!=null&&opt.art&&!opt.privacy){g.DrawImage(song.art,b.x,b.y,w,h);g.Restore(save);continue;}
            if(b.kind==2){
                int r=Math.Min(w,h)*42/100;Arc(x,y,r,270,Math.Max(3,r/10),line);Arc(x,y,r,Math.Max(0,pct)*2.7f,Math.Max(3,r/10),c);
            }
            if(label!="")Txt(label,x,b.y+h*(b.kind==2?.33f:.18f),Math.Min(36,h*.18f),c,"Segoe UI",b.kind==2?Math.Min(w,h)*.58f:w*.78f);
            float size=Math.Min(b.size,h*(b.kind==2?.30f:.51f));float width=w*(b.kind==2?.61f:.91f);
            using(var font=new Font(b.font,size,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var brush=new SolidBrush(b.metric==34?c:paper))
            using(var fmt=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap}){
                var state=g.Save();g.TranslateTransform(x,y+(b.kind==2?h*.05f:0));float len=g.MeasureString(value,font).Width;
                if(len>width)g.ScaleTransform(width/len,Math.Max(.53f,width/len));g.DrawString(value,font,brush,0,0,fmt);g.Restore(state);
            }
            int left=b.x+w/12,bottom=b.y+h*82/100;
            if(b.kind==1)Bar(left,bottom,w*5/6,Math.Max(3,h/22),pct,c);
            if(b.kind==3&&traces.ContainsKey(b.metric))Lines(traces[b.metric],left,bottom-h/8,w*5/6,h/5,c,100);
            if(b.kind==4)for(int i=0;i<20;i++)Fill(i*5<pct?c:line,left+w*i/24,bottom,Math.Max(2,w/26-2),h/11);
            g.Restore(save);
        }
    }


    void VU(int x,float v,string name){
        Color gold=C("FFD997");Ink.Round(g,new Rectangle(x-426,31,852,304),21,C("211C18"),C("98683B"));
        using(var br=new LinearGradientBrush(new Rectangle(x-410,46,820,274),C("FBDCA6"),C("BE8E54"),90f))g.FillRectangle(br,x-410,46,820,274);
        var ink=C("27190F");const int cy=584;float p=Math.Max(0,(float)(1+Math.Log10(.0001+v)/2));
        for(int j=0;j<=50;j++){
            double a=(j-25)*.026;int k=j%5==0?26:12;float dx=(float)Math.Sin(a),dy=(float)Math.Cos(a);
            Color c=j>40?C("BF241F"):ink;
            Stroke(c,j%5==0?5:2,x+dx*490,cy-dy*490,x+dx*(490-k),cy-dy*(490-k));
            if(j%5==0)Txt((j*4/5-40).ToString(),x+dx*432,cy-dy*432,26,c);
        }
        Txt(name+"     VU",x,251,44,ink);
        var state=g.Save();g.SetClip(new Rectangle(x-408,46,816,274));double rot=(p-.5)*1.3;
        Stroke(C("AA3119"),6,x,cy,x+(float)Math.Sin(rot)*500,cy-(float)Math.Cos(rot)*500);g.Restore(state);
        ice=gold;
    }
    void Listen(int face){
        if(face==8){g.Clear(C("100D0D"));VU(493,d.sample.left,"L");VU(1427,d.sample.right,"R");}
        else{
            if(opt.art&&song.art!=null){ice=d.cover;citrus=d.cover2;}
            Back();
            for(int i=0;i<36;i++){
                Color col=Hue.Mix(ice,citrus,i/35.0);int height=5+(int)(d.sample.bands[i]*213);
                using(var br=new LinearGradientBrush(new Rectangle(0,16,1920,243),col,tint(col,.38f),90f))g.FillRectangle(br,58+i*50,257-height,39,height);
            }
            var pts=d.sample.wave.Select((v,i)=>new PointF(58+i*11.24f,304-v*51)).ToArray();using(var p=new Pen(ice,4))g.DrawLines(p,pts);
        }
        Left(!opt.react?"Enable output analysis in Sound":d.line!=""?d.line:song.present?song.title:"System audio",56,383,51,paper,1350);
        Left((song.artist==""?"":song.artist+"   /   ")+(opt.react?d.audio:"Loopback off"),58,441,30,ice,1410);
        Txt("VOL   "+V(d.vol,"%"),1858,414,52,ice,"Segoe UI",363,1);
    }
    void Readout(int i,int count,string title,string value,string sub,Color colour){
        int w=1836/count,x=42+i*w+w/2;
        if(i>0)Stroke(line,3,x-w/2,136,x-w/2,370);
        Txt(title,x,157,34,colour,"Segoe UI",w-64);Txt(value,x,251,102,paper,"Segoe UI Black",w-52);Txt(sub,x,351,31,dim,"Segoe UI",w-62);
    }
    void Head(string title,string note){
        Left(title.ToUpperInvariant(),54,59,43,ice,1430);Txt(Clock,1860,58,56,paper,"Segoe UI",393,1);
        Fill(C("101824"),0,397,1920,83);Left(note,55,437,36,dim,1810);
    }
    void More(int face){
        if(face==22){AIView();return;}
        if(face==23){WorkView();return;}
        if(face==17){Canvas();return;}
        if(face==8||face==9){Listen(face);return;}
        var run=d.current??d.last;
        if(face==20){
            if(song.art!=null&&opt.art)g.DrawImage(song.art,30,47,686,386);else Vinyl(361,240,ice);
            Left(song.present?song.source:"Video",770,86,42,ice,1000);
            Left(song.present?song.title:"Start a video in your browser",770,185,80,paper,1090);
            Left(song.artist,770,261,41,dim,1090);
            Bar(770,335,1080,11,song.elapsed*100/Math.Max(1,song.total),ice);
            Left(Song.Stamp(song.elapsed)+"   /   "+Song.Stamp(song.total),770,393,39,paper,790);Txt(Clock,1850,393,44,citrus,"Segoe UI",319,1);
        }else if(face==10){
            Head(d.task==""?"Creative studio":d.task,"GPU  "+Reading(19)+"      /      RAM  "+Reading(14)+"      /      Drive free  "+Reading(27)+"      /      Render  "+Reading(44));
            Readout(0,4,"CPU",Reading(0),Reading(20),ice);Readout(1,4,"GPU",Reading(2),Reading(5),citrus);
            Readout(2,4,"VRAM",Reading(6),Reading(25),violet);Readout(3,4,"DISK I/O",Activity.Speed(d.driveRate),"Read + write",amber);
        }else if(face==11){
            Head("Meeting   /   "+(d.meeting?"Teams activity":"Standby"),opt.privacy?"Privacy on":"Up next    /    "+Reading(31));
            Readout(0,3,"ELAPSED",d.meeting?RunLog.Duration((DateTime.UtcNow-d.meetingSince).TotalSeconds):"—","Device activity estimate",ice);
            Readout(1,3,"MICROPHONE",Reading(46),"Windows access",d.mic?amber:citrus);
            Readout(2,3,"CAMERA",Reading(45),"Windows access",d.cam?amber:citrus);
        }else if(face==12){
            Head("Network   /   "+(opt.privacy?"Private":d.transferName),"This run    /    Received   "+(activity.received/1e9).ToString("0.00")+" GB       Sent   "+(activity.sent/1e9).ToString("0.00")+" GB       ETA   "+(d.eta<0?"—":RunLog.Duration(d.eta)));
            Readout(0,3,"DOWN",Reading(9),"All active interfaces",ice);Readout(1,3,"UP",Reading(10),"All active interfaces",citrus);Readout(2,3,"PING",Reading(26),d.latency<0?"Set a host in Sources":"Round trip",amber);
            Lines(d.traffic,68,370,1784,33,ice,Math.Max(1,d.traffic.DefaultIfEmpty(1).Max()));
        }else if(face==13){
            Head(opt.city+"   /   "+Day,(opt.weather?"Open-Meteo   /   CAMS    "+d.skyTime:"Weather is off   /   Enable it in Sources")+"         •         "+(opt.privacy?"Private":d.eventName));
            Readout(0,3,"OUTSIDE",Reading(29),d.weather,ice);Readout(1,3,"AIR QUALITY",Reading(30),"US AQI   /   model",d.aqi>=150?amber:citrus);
            Readout(2,3,"UP NEXT",d.eventAt==""?"—":d.eventAt,opt.privacy?"Private":d.eventName,violet);
        }else if(face==14){
            Head("System   /   "+activity.uptime,"Gamepad   "+d.controller+"        /        "+(opt.privacy?"Bluetooth":d.bluetooth)+"   "+Reading(39)+"       /       SSD   "+Reading(51)+"       /       Free   "+Reading(27));
            Left("LOGICAL CPU   /   "+Reading(20),58,139,32,ice,820);
            for(int j=0;j<s.cores.Length;j++){int step=Math.Max(4,840/s.cores.Length);int h=2+s.cores[j]*171/100;Fill(line,61+j*step,185,step-3,175);Fill(Hue.Mix(ice,citrus,s.cores[j]/100.0),61+j*step,360-h,step-3,h);}
            for(int i=0;i<3;i++){int y=152+91*i;Left(new[]{"GPU","RAM","VRAM"}[i],983,y,36,dim,183);
                Bar(1160,y-11,456,22,new[]{s.gpu,s.ram,s.vram}[i],new[]{ice,citrus,violet}[i]);Txt(Reading(new[]{2,4,6}[i]),1854,y,50,paper,"Segoe UI",207,1);}
        }else if(face==15){
            Head(run==null?"Session   /   Play a game to begin":run.name+"   /   "+RunLog.Duration(run.sec),run==null?"History is stored locally": "GPU average   "+(run.measured>0?run.watts.ToString("0")+" W":"—")+"      /      Peak   "+V(run.peak,"°C")+"       /       Energy   "+(run.measured>0?run.wh.ToString("0.0")+" Wh":"—")+"       /       Goal   "+run.target+" FPS");
            Readout(0,4,"AVERAGE FPS",V(run==null?-1:run.Average),run==null?"Sample mean":run.count==0?"No FPS samples":String.IsNullOrEmpty(run.fpsSource)?"Sample mean":run.fpsSource,ice);
            Readout(1,4,"1% LOW",V(run==null?-1:run.low),"Worst window",citrus);
            Readout(2,4,"0.1% LOW",V(run==null?-1:run.tiny),"Worst window",violet);
            Readout(3,4,"ON TARGET",run==null||run.count==0?"—":run.hits*100/run.count+"%","Of FPS samples",amber);
        }else if(face==16){
            Head("Stopwatch",Day+"     /     "+(d.stopwatch.IsRunning?"RUNNING":"PAUSED"));Txt(RunLog.Duration(d.stopwatch.Elapsed.TotalSeconds)+"."+(d.stopwatch.ElapsedMilliseconds/100%10),960,231,231,paper,"Segoe UI Black",1730);
        }else if(face==18){
            Head(game+"   /   Frame times   •   "+source,"GPU   "+Reading(19)+"    /    "+Reading(21)+"     •     Hotspot   "+Reading(23)+"    /    Memory   "+Reading(24)+"     •     VRAM   "+Reading(25)+"     •     CPU   "+Reading(20));
            Left(Reading(7)+" FPS",52,194,104,paper,494);Left(Reading(50),61,296,54,ice,450);
            Left("1%   "+Reading(8)+"     /     0.1%   "+Reading(22)+"     /     Stutters   "+Reading(41)+"     /     Target   "+d.target,596,132,38,citrus,1260);
            for(int j=0;j<4;j++)Stroke(line,2,590,193+j*54,1851,193+j*54);
            Lines(d.timings,590,185,1260,175,ice,Math.Max(33,d.timings.DefaultIfEmpty(1).Max()));
        }else if(face==19){
            Head("Watchlist","Custom feed   /   Verify timestamps with your provider");
            if(d.tickers.Count==0||opt.privacy)Txt(opt.privacy?"Private":"Connect a quotes CSV in Sources",960,241,80,paper);
            else {int count=Math.Min(4,d.tickers.Count);for(int i=0;i<count;i++){
                var row=d.tickers[(i+((int)d.phase/7)*count)%d.tickers.Count].Split(',');
                Readout(i,count,row[0],row[1],String.Join("   ",row.Skip(2)),row[2].Contains("-")?amber:citrus);}}
        }else{
            Head("World clocks",Day+"    /    "+opt.city);
            for(int i=0;i<d.cities.Length;i++)Readout(i,d.cities.Length,d.cities[i],d.clocks[i].Split('|')[0],d.clocks[i].Split('|')[1],new[]{ice,citrus,violet,amber}[i]);
            if(d.cities.Length==0)Txt("Select Windows time zones in Sources",960,235,64,dim);
        }
    }
}
