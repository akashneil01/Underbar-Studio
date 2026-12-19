using System;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using System.Web.Script.Serialization;
partial class Studio {
    void ValidateEight(Action<string> pass){
        Check(areas.SelectMany(i=>i).Distinct().Count()==tabs.Length&&areas.Length==6,"Navigation coverage");
        var model=new Options().Validate();var t=DateTime.UtcNow;
        model.SetPin(4,0,t);model.SetPin(22,15,t);Check(!model.Expire(t.AddMinutes(14))&&model.Expire(t.AddMinutes(16))&&model.pin==4,"Timed pin restore");
        Check(model.Preset(1,"r5apex_dx12",false)==1&&model.Preset(1,"RDR2",false)==2&&model.Preset(22,"",false)==4&&model.Preset(4,"",false)==5,"Profiles");
        Check(model.Dark(new DateTime(2026,12,1,23,59,0))&&!model.Dark(new DateTime(2026,12,1,12,0,0)),"Night range");
        var edit=new Board();var undo=new BoardHistory(edit);edit.items[0].x=16;BoardHistory.Snap(edit,edit.items[0],false);Check(edit.items[0].x==20,"Snap");
        undo.Push(edit);edit.items[0].x=110;undo.Push(edit);Check(undo.Travel(true).items[0].x==20&&undo.Travel(false).items[0].x==110,"Undo redo");
        var js=new JavaScriptSerializer();
        model.boards[0].wall=@"C:\Example.jpg";model.priorityNames="SensitiveName";
        var pack=js.Serialize(ThemePack8.Create(model));Check(!pack.Contains("SensitiveName")&&!pack.Contains("Example.jpg")&&ThemePack8.Parse(pack).canvas.items.Count==4,"Sanitized pack");
        bool bad=false;try{ThemePack8.Parse("{}");}catch{bad=true;}Check(bad,"Reject bad pack");
        pass("Six navigation groups, timed pin restore, app profiles, night schedule, magnetic alignment, undo/redo and theme isolation");
        string temp=Path.Combine(Path.GetTempPath(),"Underbar-8-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(temp);
        Check(Workspace.Detect("Claude",false,"",true)=="Claude"&&Workspace.Detect("Claude",false)==""&&Workspace.Detect("firefox",true,"Gemini",true)=="Gemini","Assistant opt-in");
        var report=CricketUpdate.Read("Cricbuzz","KKR 162/3 (16.2 ov)","",t);
        Check(report!=null&&report.score=="162 / 3"&&report.overs.Contains("16.2")&&!report.Fresh(t.AddMinutes(6))&&CricketUpdate.Read("Mail","KKR 162/3","",t)==null,"Cricket alerts");
        using(var sampleBatch=new ExportBatch(temp,2)){
            string file=Path.Combine(temp,"demo.jpg"); File.WriteAllText(file,"test");sampleBatch.Queue(file);sampleBatch.Queue(file);sampleBatch.Tick();
            Check(sampleBatch.progress==50,"Unique photo count"); File.Delete(file);
            file=Path.Combine(temp,"test.png"); File.WriteAllText(file,"test");sampleBatch.Queue(file);sampleBatch.Tick();Check(sampleBatch.progress==100,"Photo batch");File.Delete(file);
        }
        pass("Assistant detection opt-in, cricket alert recognition and expiry, duplicate-safe export count");
        var path=Path.Combine(temp,"prefs.json");
        Options.StoreSettings(path,new Options{level=67});Options.StoreSettings(path,new Options{level=82});
        File.WriteAllText(path,"broken");Check(Options.RecoverSettings(path).level==67,"Recover prior file");
        File.WriteAllText(path+".bak","broken");Check(Options.RecoverSettings(path).level==67,"Known good");
        File.WriteAllText(path,"{\"score\":\"162 / 3\",\"tasks\":[\"Review\"]}");Check(ScoreFeed.Read(path,DateTime.UtcNow.AddSeconds(2)).score=="162 / 3"&&ScoreFeed.Read(path,t.AddMinutes(20)).score=="","Freshness");
        foreach(string f in new[]{path,path+".bak",path+".good"})File.Delete(f);Directory.Delete(temp);
        var data=new Desk{audio="Desktop DAC",ai=Fixture(t),target=165,phase=1.5,vol=65,temperature=24,aqi=62,eventName="Portfolio review",eventAt="15:30"};
        foreach(int i in new[]{10,20,-1,30,40})data.PingSample(i);
        Check(data.loss==20&&data.jitter==10,"Loss jitter");
        var log=new RunLog{name="Apex Legends",target=165};
        var sample=new Stats{cpu=34,gpu=97,ram=48,ct=67,gt=62,vram=53,power=240,fps=120,low=101,pointOne=88,frameMS=8.33,used=15.8,time=t.ToLocalTime()};
        for(int i=0;i<90;i++){log.Add(sample,1);sample.gpu=78+(int)(Math.Sin(i/4.0)*15);sample.fps=120+(int)(5*Math.Sin(i*.4)+4*Math.Cos(i*.85));sample.Record();sample.gpu=97;sample.fps=120;}
        Check(log.Consistency()==100&&log.Efficiency()==.5&&log.Bound()=="GPU likely"&&RunLog.Baseline(new[]{log,log},log.name,165)==120,"Performance");
        data.current=log;data.baseline=145;data.latency=40;data.assistant="AI   /   Working";model.ping="Sample host";data.day.Count(2,true,true,false,180);
        Check(data.day.energy==.1&&data.day.gaming==2,"Local digest");
        data.day.Count(3,false,false,true,200);data.day.gaming=4500;data.day.ai=1350;data.day.focus=1500;data.day.energy=384;data.day.completed=3;data.feedAge="4 pts used in 21 min";data.live=ScoreFeed.Parse("{\"score\":\"162 / 3\",\"match\":\"KKR   •   16.2 overs\",\"photo\":\"Lightroom export\",\"progress\":62,\"tasks\":[\"Design   /   Review\"]}");
        data.devices.Add("Headphones   73%");data.controller="Full";
        data.sample.rate=48000;data.sample.bits=32;data.sample.rmsL=.33;data.sample.rmsR=.27;data.sample.left=.66f;data.sample.right=.54f;
        pass("Fallback after two corrupt settings files, expiring JSON, jitter, packet loss, performance, efficiency, historical baseline, energy");
        using(var art=Checks.Artwork()){
            var view=new Faces{opt=model,d=data,game=log.name,song=new Song{art=art,title="The Long Way Home",artist="Low Tide",playing=true,elapsed=111,total=257,source="Spotify"}};
            model.boards[0].wall="";model.pin=-1;data.Colours(art);
            foreach(var band in Enumerable.Range(0,36))data.sample.bands[band]=(float)(.35+.35*Math.Sin(band*4));
            int worst=0;
            using(var sheet=new Bitmap(1616,8*216))
            using(var gr=Graphics.FromImage(sheet)){
                gr.Clear(Color.FromArgb(39,44,55));
                int[] which={0,1,0,0,22,0,4,24,25,26,27,28,29,30,31,1};
                for(int j=0;j<which.Length;j++){
                    model.finish=j<6?j+1:1;model.mix=j!=2;model.secondary=0;
                    using(var pic=view.Render(sample,which[j])){
                        if(j==15){box.Clear();box.current=Signal.Toast("sample","WhatsApp","","Alex","New message");box.current.stamp=t.AddSeconds(-1);Pill(pic,box.current);}
                        gr.DrawImage(pic,(j%2)*808+4,(j/2)*216+8,800,200);
                        pic.Save("Sample"+j+".png",ImageFormat.Png);
                    }
                }
                sheet.Save("Gallery8.png",ImageFormat.Png);
            }
            for(int k=0;k<4;k++){
                model.boards[0]=Starter(k);data.board=0;
                var preset=js.Serialize(ThemePack8.Create(model));
                Check(ThemePack8.Parse(preset).canvas.items.Count==5,"Starter template");
                using(var preview=view.Render(sample,17))preview.Save("Starter"+k+".png",ImageFormat.Png);
            }
            pass("Four editable Collection presets, theme pack round trip and native-size rendering");
            model.mix=true;
            for(int j=1;j<=6;j++){
                model.finish=j;
                for(int face=0;face<32;face++)using(var bmp=view.Render(sample,face)){
                    Check(bmp.Width==1920&&bmp.Height==480,"LCD shape");
                    int len=Panel.Encode(bmp,(j%2)==0).Length;Check(len>0&&len<512000,"USB image size");worst=Math.Max(worst,len);
                }
            }
            pass("All 32 faces under six design settings, 192 JPEG checks, max "+worst+" bytes");
        }
        o=new Options();render.opt=o;d=render.d=new Desk();d.mode=0;matched=false;song=new Song();box.Reset();stats.time=DateTime.Now;
        Check(o.presets.All(z=>z.light!=2)&&o.presets[5].light==0,"No screen capture defaults or Groove override");
        rules.reason="Game";o.presets[1].screen=24;o.pin=-1;
        Check(EightRoute(1)==24&&EightRoute(3)==3&&EightRoute(18)==18,"Automatic profiles respect timer and custom gameplay faces");
        o.pin=1;Check(EightRoute(1)==1,"Pin supersedes profile");
        o.pin=-1;rules.reason="Home";
        foreach(int j in Enumerable.Range(0,9)){o.ambience=j;RefreshLights();for(int k=0;k<60;k++)lights.At(k,.2);}
        for(int j=0;j<8;j++){o.deskMode=j;Page(20);Frame();}
        o.deskMode=0;o.ambience=0;Page(18);Frame();
        using(var pic=new Bitmap(Width,Height)){DrawToBitmap(pic,new Rectangle(0,0,Width,Height));pic.Save("Home8.png",ImageFormat.Png);}
        pass("Eight profile selections and nine ambient choices. No installation or physical lighting writes.");
    }
}
