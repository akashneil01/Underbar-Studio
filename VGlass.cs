using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;

partial class Faces {
    static readonly string[] tones={"76DBFF","8FF4D5","FF6049","B5ED59","FFCA82","9BE7FF","F0F1ED"};
    public Color Accent {get{return C(tones[d.ModeSkin(opt)]);}}
    void Fade(int x,int y,int w,int h,Color start,Color end,float angle=0f){
        var r=new Rectangle(x,y,w,h);
        using(var brush=new LinearGradientBrush(r,start,end,angle))g.FillRectangle(brush,r);
    }
    void Letter(string str,int x,int y,int size,Color tint,int width,bool right=false,string type="Segoe UI Semibold"){
        using(var f=new Font(type,size,FontStyle.Regular,GraphicsUnit.Pixel))
        using(var br=new SolidBrush(tint))
        using(var fmt=new StringFormat{Alignment=right?StringAlignment.Far:StringAlignment.Near,Trimming=StringTrimming.EllipsisCharacter,LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap})
            g.DrawString(str??"",f,br,new RectangleF(x-3,y-size,width+5,size*2),fmt);
    }
    void Rail(int x,int y,int w,int h,double percent,Color tint){
        Fill(C("293038"),x,y,w,h);
        int len=(int)(w*Math.Max(0,Math.Min(1,percent/100)));
        if(len>0)Fill(tint,x,y,len,h);
    }
    void Trace(IEnumerable<int> values,int x,int y,int w,int h,Color tint){
        int[] nums=values.ToArray();if(nums.Length<2){Letter("Collecting samples",x,y+h/2,29,dim,w);return;}
        int max=Math.Max(1,nums.Max()),min=nums.Where(z=>z>=0).DefaultIfEmpty(0).Min();
        float dy=Math.Max(6,max-min);PointF? prev=null;
        using(var pen=new Pen(tint,4){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
            for(int i=0;i<nums.Length;i++){
                if(nums[i]<0){prev=null;continue;}
                var p=new PointF(x+w*i/(float)(nums.Length-1),y+h-(nums[i]-min)*h/dy);
                if(prev.HasValue)g.DrawLine(pen,prev.Value,p);prev=p;
            }
        }
        if(prev.HasValue)Dot(tint,prev.Value.X,prev.Value.Y,7);
    }
    void Luminous(bool warm){
        double t=opt.eco?0:d.phase/14;
        Fade(0,0,1920,480,C(warm?"241526":"08172C"),C(warm?"653D36":"241C42"));
        for(int j=0;j<3;j++){
            var path=new PointF[82];
            for(int i=0;i<82;i++)path[i]=new PointF(i*24-8,(float)(300+44*j+85*Math.Sin(i*.075+t+j*.87)+40*Math.Cos(i*.136-t)));
            var hue=C(warm?new[]{"FFA568","FD6759","FFF0CD"}[j]:new[]{"786DFF","25A0C4","55EBCC"}[j]);
            using(var b=new LinearGradientBrush(new Rectangle(0,120,1920,390),Color.FromArgb(162,hue),Color.FromArgb(15,hue),90f))
                g.FillPolygon(b,path.Concat(new[]{new PointF(1940,500),new PointF(-10,500)}).ToArray());
            using(var pen=new Pen(Color.FromArgb(128,hue),2))g.DrawLines(pen,path);
        }
    }
    void MainSurface(int face,int style){
        bool gameFace=face==1,aiFace=face==22,media=face==4;
        var accent=Accent;var light=C("F8F8F6");var gray=C("A0ACBC");
        g.Clear(C(style==4?"191813":style==6?"050505":"090C10"));
        if(style==5)Luminous(false);
        if(style==2){
            Fade(0,0,1920,480,C("280F12"),C("130D13"));
            for(int i=0;i<45;i++){
                int x=10+i*43;int value=gameFace?s.fps*100/Math.Max(1,d.target):s.gpu;
                using(var brush=new SolidBrush(i*100<45*value?(i<31?C("FFB460"):accent):C("35262F")))
                    g.FillPolygon(brush,new[]{new Point(x,10),new Point(x+34,10),new Point(x+24,35),new Point(x-10,35)});
            }
        }
        if(style==3){
            for(int i=0;i<1920;i+=60)Stroke(C("172018"),1,i,0,i,480);
            for(int i=0;i<480;i+=60)Stroke(C("172018"),1,0,i,1920,i);
            Fill(accent,0,0,12,480);
        }
        if(style==4){Fade(0,0,1920,480,C("261E17"),C("110F0C"));for(int i=0;i<68;i++)Stroke(i%4==0?accent:C("715C42"),3,60+i*27,0,60+i*27,i%4==0?23:11);}
        if(style==6){gray=C("B7B7B7");Fill(light,52,42,11,43);}
        var now=s.time.ToUniversalTime();
        int leftLimit=opt.usage&&!opt.privacy?d.ai.Remaining(false,now):-1;
        string hero=gameFace?V(s.fps):aiFace?V(leftLimit,"%"):Clock;
        string label=gameFace?Cut(game==""?"GAME PERFORMANCE":game,32).ToUpperInvariant():aiFace?"AI   /   "+WindowName(now):s.time.ToString("dddd   dd MMMM",en).ToUpperInvariant();
        int baseline=style==2?84:65;
        Letter(label,style==6?87:58,baseline,36,accent,805);
        string detail=gameFace?(s.fps>0?"FRAMES / SEC      "+(s.frameMS>0?s.frameMS.ToString("0.0")+" ms":""):Cut(source,40)):
            aiFace?(opt.privacy||!opt.usage?"Usage off":d.DataAge(now)):"LOCAL TIME";
        if(style==4&&!gameFace&&!aiFace){
            ClassicDial(234,265,144,accent);
            Txt(hero,595,230,133,light,"Segoe UI",384);
            Letter("LOCAL TIME",414,347,30,gray,330);
        }else{
            if(style==2){
                var tr=g.Save();g.TranslateTransform(74,0);using(var skew=new Matrix(1,0,-.12f,1,0,0))g.MultiplyTransform(skew);
                Left(hero,10,226,224,light,770);g.Restore(tr);
            }else if(style==6)Letter(hero,52,217,181,light,810,false,"Segoe UI Light");
            else Left(hero,45,216,208,light,780);
            Letter(detail,60,355,32,gray,770);
            if(style==3&&!gameFace&&!aiFace||gameFace&&s.fps>0&&opt.mix&&(song.playing||opt.secondary>1))Trace(gameFace?s.frames:s.loads,519,329,267,42,accent);
        }
        if(media){AlbumArea(style,accent);return;}
        bool playing=opt.mix&&song.playing&&opt.secondary!=2&&opt.secondary!=3&&opt.secondary!=4&&!opt.privacy;
        bool showAI=opt.mix&&!aiFace&&opt.usage&&!opt.privacy&&(opt.secondary==2||opt.secondary==0&&!playing&&d.ai.data.Stage(now)=="Working");
        bool planner=opt.mix&&opt.secondary==3&&!opt.privacy;
        bool environment=opt.mix&&opt.secondary==4;
        int end=opt.mix?1360:1880;
        int x0=851;
        if(style!=5)Stroke(C("30343A"),2,x0,64,x0,377);
        string[] names=gameFace?new[]{"1% LOW","GPU TEMP","POWER"}:aiFace?new[]{"WEEK LEFT","STAGE","ACTIVE"}:new[]{"CPU","GPU","MEMORY"};
        string[] vals=gameFace?new[]{V(s.low),V(s.gt,"°"),V(s.power," W")}:
            aiFace?new[]{V(opt.usage&&!opt.privacy?d.ai.Remaining(true,now):-1,"%"),opt.privacy?"Hidden":d.ai.data.Stage(now),RunLog.Duration(d.ai.seconds)}:
            new[]{V(s.cpu,"%"),V(s.gpu,"%"),V(s.ram,"%")};
        int[] pct=gameFace?new[]{s.low*100/Math.Max(1,d.target),s.gt,s.power*100/350}:new[]{s.cpu,s.gpu,s.ram};
        for(int i=0;i<3;i++){
            if(style==3&&!aiFace&&!opt.mix){
                int mid=1020+i*335;Arc(mid,223,116,275,13,line);Arc(mid,223,116,Math.Max(0,Math.Min(275,pct[i]*2.75f)),13,accent);
                Txt(vals[i],mid,208,62,light,"Segoe UI",185);Txt(names[i],mid,285,26,gray);continue;
            }
            int y=103+i*111;
            Letter(names[i],904,y,30,gray,208);
            Txt(vals[i],end-38,y-3,aiFace?47:62,light,"Segoe UI",end-1107,1);
            if(!aiFace)Rail(905,y+43,end-946,7,pct[i],accent);
        }
        if(opt.mix){
            int x=1412;Stroke(Color.FromArgb(50,light),2,1361,64,1361,377);
            if(playing){
                if(opt.art&&song.art!=null)g.DrawImage(song.art,x,57,137,137);
                Letter(song.source.ToUpperInvariant(),opt.art&&song.art!=null?1576:x,89,32,accent,296);
                Letter(Song.Stamp(song.elapsed)+"  /  "+Song.Stamp(song.total),opt.art&&song.art!=null?1576:x,153,29,light,298);
                Letter(song.title,x,250,46,light,457);Letter(song.artist,x,312,32,gray,450);
                Rail(x,364,453,8,100.0*song.elapsed/Math.Max(1,song.total),accent);
            }else if(showAI){
                Letter("AI ACTIVITY",x,88,31,accent,440);Letter(d.ai.data.Stage(now),x,176,52,light,453);
                Letter(d.ai.Describe(now),x,259,26,light,452);Letter(d.DataAge(now),x,345,30,gray,450);
            }else if(planner||aiFace&&!opt.privacy&&opt.secondary==0){
                Letter("UP NEXT",x,88,31,accent,440);Left(d.eventAt==""?"Free":d.eventAt,x,192,92,light,446);
                Letter(d.eventName,x,305,38,light,450);Letter(d.progress>=0?"Render   "+d.progress+"%":Day,x,361,28,gray,440);
            }else if(environment){
                Letter("OUTSIDE",x,88,32,accent,440);Left(d.temperature<=-999?"—":d.temperature+"°",x,205,142,light,440);
                Letter(d.weather+"    AQI "+V(d.aqi),x,343,36,gray,455);
            }else{
                Letter(gameFace?"FRAME RATE":"GPU LOAD",x,83,31,accent,445);
                Trace(gameFace?s.frames:s.loads,x,151,437,134,accent);
                Letter(gameFace?"Target  "+d.target+" FPS":"Power  "+V(s.power," W"),x,356,36,light,450);
            }
        }
        Fade(0,411,1920,69,Color.FromArgb(204,7,10,14),Color.FromArgb(151,22,26,33));
        Letter(gameFace?Clock:"CPU  "+V(s.ct,"°"),58,445,30,light,305);
        Letter(gameFace?"GPU  "+V(s.gpu,"%"):"GPU  "+V(s.gt,"°"),413,445,30,light,290);
        Letter("VRAM  "+V(s.vram,"%"),756,445,30,light,305);
        Letter(gameFace?"CPU  "+V(s.cpu,"%"):aiFace?RemainingTime(now):"RAM  "+(s.used>0?s.used.ToString("0.0")+" GB":"—"),1100,445,30,light,399);
        Letter(aiFace?Clock:!opt.privacy&&d.assistant!=""?d.assistant:!opt.privacy&&d.eventAt!=""&&!gameFace?"Next   "+d.eventAt:gameFace?"0.1%   "+V(s.pointOne):Options.finishes[style].ToUpperInvariant(),1500,445,28,accent,362,true);
    }
    void ClassicDial(int x,int y,int r,Color tone){
        Arc(x,y,r,360,3,tone);
        for(int i=0;i<60;i++){
            double t=Math.PI*i/30;int k=r-(i%5==0?20:9);
            Stroke(tone,i%5==0?4:1,x+(float)Math.Sin(t)*r,y-(float)Math.Cos(t)*r,x+(float)Math.Sin(t)*k,y-(float)Math.Cos(t)*k);
        }
        Action<double,int,float> hand=(v,len,w)=>Stroke(tone,w,x,y,x+len*(float)Math.Sin(v*Math.PI*2),y-len*(float)Math.Cos(v*Math.PI*2));
        hand(s.time.TimeOfDay.TotalHours/12,72,11);hand(s.time.TimeOfDay.TotalMinutes/60,107,6);hand(s.time.Second/60.0,113,2);Dot(tone,x,y,9);
    }
    string WindowName(DateTime now){
        var v=d.ai.visible;var a=d.ai.Limits(now);
        return opt.privacy||!opt.usage?"USAGE OFF":v.Valid(now)&&v.seen>=a.sampled&&v.shortLeft>=0?v.shortWindow:a.fast!=null?a.fast.Window:"SHORT WINDOW";
    }
    string RemainingTime(DateTime now){
        if(opt.privacy||!opt.usage)return "Usage off";
        var w=d.ai.Limits(now).fast;
        if(w==null||w.Left(now)<0||d.ai.visible.Valid(now)&&d.ai.visible.seen>d.ai.Limits(now).sampled)return "Reset unknown";
        var rem=DateTimeOffset.FromUnixTimeSeconds(w.resets_at)-new DateTimeOffset(now);
        return "Reset in "+(int)rem.TotalHours+"h "+rem.Minutes+"m";
    }
    void AlbumArea(int style,Color hue){
        bool art=opt.art&&!opt.privacy&&song.art!=null;
        var tint=art&&style!=6?d.cover:hue;
        g.Clear(C("090A0D"));
        if(art){g.DrawImage(song.art,new Rectangle(0,0,1920,480),new Rectangle(0,song.art.Height/3,song.art.Width,Math.Max(1,song.art.Height/4)),GraphicsUnit.Pixel);
            Fade(0,0,1920,480,Color.FromArgb(241,6,8,12),Color.FromArgb(185,9,11,15));}
        if(art)g.DrawImage(song.art,37,37,406,406);
        else ClassicDial(240,240,156,tint);
        Letter(opt.privacy?"AUDIO":song.playing?song.source.ToUpperInvariant()+"    /    PLAYING":"NOW PLAYING",505,83,34,tint,920);
        Letter(opt.privacy?"Private session":song.title==""?"Ready to play":song.title,498,195,85,paper,1190,false,"Segoe UI Black");
        Letter(opt.privacy?d.audio:d.line!=""?d.line:song.artist,506,295,43,paper,1225);
        for(int i=0;i<36;i++){int h=4+(int)(55*d.sample.bands[i]);Fill(tint,1455+i*11,101-h,7,h);}
        Rail(508,373,1347,10,song.elapsed*100.0/Math.Max(1,song.total),tint);
        Letter(Song.Stamp(song.elapsed),508,426,30,paper,184);
        Letter(Clock,1030,426,30,paper,260);
        Letter(Song.Stamp(song.total),1600,426,30,paper,255,true);
    }
    static string Db(double a){return a<=.00001?"–":(20*Math.Log10(a)).ToString("0.0")+" dB";}
    void Detail8(int face){
        var now=s.time.ToUniversalTime();var a=Accent;
        if(face==27){
            if(opt.saver==1){Summit(false);Sky();return;}
            if(opt.saver==2){
                g.Clear(Color.Black);string digits=s.time.ToString("HHmm");
                for(int i=0;i<4;i++){int x=370+i*300;Ink.Round(g,new Rectangle(x,38,276,348),23,C("14171C"),C("252930"));Txt(digits[i].ToString(),x+138,200,285,paper);Fill(Color.Black,x,207,276,6);}
                Txt(Day,960,432,42,a);return;
            }
            Luminous(opt.Dark(s.time));if(opt.saver==3)return;
            Txt(Clock,960,188,214,paper,"Segoe UI",780);
            Txt(Day,960,328,42,paper);
            Left(d.temperature<=-999?d.weather:d.temperature+"°   /   AQI "+V(d.aqi),54,410,35,paper,533);
            if(!opt.privacy)Txt(d.eventAt+"   "+Cut(d.eventName,27),1860,410,35,paper,"Segoe UI",640,1);return;
        }
        g.Clear(C("080E15"));
        Fade(0,0,1920,480,Color.FromArgb(30,a),Color.Transparent);
        if(face==25){
            var q=d.sample;
            VU(473,q.left,"L");VU(1447,q.right,"R");
            string fmt=q.rate==0?"Enable Output analysis":(q.rate/1000.0).ToString("0.#")+" kHz   /   "+q.bits+" bit mix";
            Letter(d.audio,53,380,36,paper,703);Letter(fmt,52,436,28,dim,680);
            Letter("PEAK    "+Db(q.left)+"     "+Db(q.right),764,380,32,a,694);
            Letter("RMS      "+Db(q.rmsL)+"     "+Db(q.rmsR),764,436,32,paper,680);
            double pan=(q.rmsR-q.rmsL)/Math.Max(.0001,q.rmsR+q.rmsL);
            Letter("L     BALANCE     R",1506,376,29,a,370);
            Rail(1510,427,310,6,100,line);Dot(a,1665+(int)(pan*151),430,12);return;
        }
        string title=Options.titles[face].ToUpperInvariant();
        string footer="",sub="";
        string[] labels=null,vals=null,extra=null;
        if(face==24){
            var r=d.current??d.last??new RunLog();var prev=d.comparison;
            sub=String.IsNullOrEmpty(r.name)?"Waiting for a game":r.name;
            labels=new[]{"AVG FPS","PACING","FPS / W","VRAM"};
            vals=new[]{V(r.Average),V(r.Consistency()),r.Efficiency()<0?"—":r.Efficiency().ToString("0.000"),V(s.vram,"%")};
            extra=new[]{"Last   "+V(prev==null?-1:prev.Average),"Score out of 100","GPU only",r.hotSamples+" high samples"};
            footer="Baseline   "+V(d.baseline)+" FPS     /     "+r.Bound()+"     /     1% low   "+V(r.low)+"     /     "+(d.live.throttled?"Throttle reported":r.count>=30&&d.baseline>0&&r.Average<d.baseline*.85?"Below usual FPS":"Target   "+r.target);
        }else if(face==26){
            sub=opt.privacy?"Private":opt.usage?"OpenAI   /   "+d.DataAge(now):"Usage off";
            var items=d.updated.OrderByDescending(t=>t.Value).Select(t=>t.Key+"   /   "+d.tasks[t.Key]).Concat(d.live.tasks).ToList();
            bool other=d.ai.IsAI(now)&&(d.ai.name=="Claude"||d.ai.name=="Gemini");
            if(other&&!d.tasks.ContainsKey(d.ai.name))items.Insert(0,d.ai.name+"   /   Active");
            if(!opt.privacy&&opt.usage&&!d.tasks.ContainsKey("Codex"))items.Insert(Math.Min(items.Count,1),"Codex   /   "+d.ai.data.Stage(now));
            if(opt.privacy||d.meeting)items.Clear();
            for(int i=0;i<3;i++){Letter(items.Count>i?items[i]:i==0?"No active tasks":"—",60,159+i*90,44,i==0?a:paper,905);}
            if(!opt.privacy&&opt.usage){
                Letter(WindowName(now)+" LEFT",1050,153,29,dim,433);
                Letter("WEEK LEFT",1492,153,32,dim,370);
                Left(V(d.ai.Remaining(false,now),"%"),1044,277,109,a,374);Left(V(d.ai.Remaining(true,now),"%"),1485,277,109,paper,372);
                var limits=d.ai.Limits(now);
                var week=limits.week;
                string weekly=week!=null&&week.Left(now)>=0&&!(d.ai.visible.Valid(now)&&d.ai.visible.seen>limits.sampled)?"Week   "+week.Reset(now).ToLowerInvariant():"";
                footer=String.Join("     /     ",new[]{RemainingTime(now),weekly,d.feedAge,d.day.completed+" completed today"}.Where(z=>z!=""));
            }
        }else if(face==28){
            labels=new[]{"GAMING","AI TIME","FOCUS","GPU ENERGY"};
            vals=new[]{RunLog.Duration(d.day.gaming).Substring(0,5),RunLog.Duration(d.day.ai).Substring(0,5),RunLog.Duration(d.day.focus).Substring(0,5),d.day.powerSeconds<=0?"—":d.day.energy.ToString("0")+" Wh"};
            extra=new[]{"Hours / minutes",d.day.completed+" tasks done","Focus timer",d.day.powerSeconds<=0?"No power samples":opt.tariff>0?"Est. ₹"+(d.day.energy*opt.tariff/1000).ToString("0.00"):"Set tariff in Insights"};
            sub=Day;footer="Local daily totals   /   Energy covers sampled GPU power only";
        }else if(face==29){
            sub="Connected devices";Letter("CONTROLLER",60,148,32,a,650);Left(d.controller,54,253,93,paper,686);
            int j=0;foreach(var row in d.devices.Skip(d.devices.Count>4?((int)d.phase/5*4)%d.devices.Count:0).Take(4))Letter(row,824,132+65*j++,37,paper,1028);
            if(j==0)Letter("No Bluetooth battery reports",825,222,40,dim,975);
            footer=d.audio+"     /     "+V(d.vol,"%");
        }else if(face==30){
            labels=new[]{"LATENCY","JITTER","LOSS","DOWNLOAD"};
            vals=new[]{V(d.latency," ms"),V(d.jitter," ms"),V(d.loss,"%"),(activity.down/1e6).ToString("0.0")};
            extra=new[]{"Current","Mean change","Failed probes","MB per second"};
            sub=d.probeHistory.Count+" / 60 probes";footer=String.IsNullOrWhiteSpace(opt.ping)?"Set a ping host in Sources":"Round trip   /   "+opt.ping+"    •    One probe every five seconds";
        }else{
            var f=opt.privacy||d.meeting?new ScoreFeed():d.live;
            var update=d.matchUpdate;
            bool sports=!opt.privacy&&!d.meeting&&f.score==""&&opt.cricket&&update!=null&&update.Fresh(now);
            bool batch=!opt.privacy&&d.photos>=0;int value=batch?d.photos:f.progress;
            sub=opt.privacy?"Private":sports?"Windows alert   /   "+(int)(now-update.received).TotalMinutes+"m ago":batch?"Export folder":f.score==""&&f.progress<0?"Waiting for feed":"Local feed";
            Letter(sports?update.team+update.overs:f.match==""?"Live score":f.match,54,149,38,a,835);
            Left(sports?update.score:f.score==""?"-":f.score,48,263,110,paper,810);
            Letter(batch?d.photoBatch:f.photo==""?"Photo & export":f.photo,970,149,39,a,821);
            Left(V(value,"%"),967,257,93,paper,540);Rail(972,339,804,12,value,a);
            footer=batch?"Counting new images in your selected folder":sports?"Last reported score   /   Expires after five minutes":f.detail==""?"Link a local JSON source in Integrations   /   Live feed":f.detail;
        }
        if(labels!=null)for(int i=0;i<4;i++){
            int x=59+i*470;Letter(labels[i],x,145,31,a,422);
            Left(vals[i],x-5,243,94,paper,410);Letter(extra[i],x,338,30,dim,426);
            if(i>0)Stroke(line,2,x-34,129,x-34,351);
        }
        Letter(title,55,56,36,a,620);Letter(sub,691,56,35,paper,959,true);Letter(Clock,1656,56,38,paper,206,true);
        Stroke(line,2,54,97,1865,97);Fill(C("141C28"),0,399,1920,81);Letter(footer,55,437,33,paper,1812);
    }
}

