using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Web.Script.Serialization;

partial class Studio {
    static Workspace Fixture(DateTime now){
        var a=new Workspace();
        a.Tick("Codex",true,1,now);
        a.seconds=1316;a.visits=5;a.total=5377;a.focus=9461;
        long epoch=new DateTimeOffset(now).ToUnixTimeSeconds();
        a.data=new AiData{sampled=now.AddSeconds(-7),stage="Working",taskTime=now.AddMinutes(-3),
            fast=new WindowLimit{used_percent=28,resets_at=epoch+9000,window_minutes=300},
            week=new WindowLimit{used_percent=59,resets_at=epoch+298800,window_minutes=10080},tokens=248620,last=97200,context=270000};
        return a;
    }
    void ValidateSix(Action<string> pass){
        var now=DateTime.UtcNow;
        var copy=Options.Migrate5("{\"pin\":4,\"level\":55,\"autoUSB\":true,\"reconnect\":false,\"effect\":6}");
        Check(!copy.autoUSB&&copy.pin==-1&&copy.reconnect&&copy.level==55&&copy.effect==6,"Migration");
        Check(Standalone.Delay(0)==2&&Standalone.Delay(10000)==15,"Bounded backoff");
        for(int i=0;i<200;i++)Check(Standalone.WaitReason(i<130?0:1,i>=130&&i<199,false)==""==(i==199),"USB arrival");
        Check(Standalone.WaitReason(1,false,true)!=""&&Standalone.WaitReason(2,false,false)!="","USB guard");
        Power(0x218,4);Check(sleeping,"Suspend");Power(0x218,18);Check(!sleeping,"Wake");
        Power(0x2b1,7);Check(locked,"Lock");Power(0x2b1,8);Check(!locked,"Unlock");
        wanted=true;tries=30;o.reconnect=true;Lost(true);Check(wanted&&tries==31&&!linked,"Retry after initial failure");
        o.reconnect=false;Lost(true);Check(!wanted&&!linked,"Stop retry");o.reconnect=true;tries=0;
        Check(Standalone.ActionLabel(true,true)=="Go standalone"&&Standalone.ActionLabel(false,true)=="Stop retry","Blocked connection button");
        pass("V5 migration, 199 delayed / busy USB checks, late arrival, two-device guard, suspend / resume and session lock");
        var reader=new CodexReader();var snapshot=new AiData();
        long epoch=new DateTimeOffset(now).ToUnixTimeSeconds();
        string line="{\"timestamp\":\""+now.ToString("O")+"\",\"type\":\"event_msg\",\"payload\":{\"type\":\"token_count\",\"info\":{\"model_context_window\":200000,\"total_token_usage\":{\"total_tokens\":777},\"last_token_usage\":{\"total_tokens\":50000}},\"rate_limits\":{\"limit_id\":\"codex\",\"primary\":{\"window_minutes\":300,\"used_percent\":24,\"resets_at\":"+(epoch+2500)+"},\"secondary\":{\"window_minutes\":10080,\"used_percent\":92,\"resets_at\":"+(epoch+45300)+"}}}}";
        reader.Parse(snapshot,line.Replace("codex","else"));Check(snapshot.tokens==-1,"Unrelated bucket");
        reader.Parse(snapshot,line.Substring(0,103));reader.Parse(snapshot,line);
        Check(snapshot.tokens==777&&snapshot.Context=="25%"&&snapshot.Value(false,now)=="76%"&&snapshot.Value(true,now)=="8%"&&snapshot.Warn(15,now),"Limits");
        Check(snapshot.Value(false,now.AddHours(1))=="—"&&snapshot.Value(true,now.AddHours(1))=="8%","Independent resets");
        string path=Path.Combine(Path.GetTempPath(),"Underbar-fixture-"+Guid.NewGuid().ToString("N"));
        string sub=Path.Combine(path,now.ToString("yyyy"),now.ToString("MM"),now.ToString("dd"));
        Directory.CreateDirectory(sub);string file=Path.Combine(sub,"rollout-fixture.jsonl");
        try{
            File.WriteAllText(file,new string('x',810000)+"\n"+line+"\n");
            var found=reader.Read(path,now);Check(found.tokens==777,"Tail read");
            File.AppendAllText(file,"{\"timestamp\":\""+now.ToString("O")+"\",\"type\":\"event_msg\",\"payload\":{\"type\":\"task_complete\"}}\n");
            Check(reader.Read(path,now).Stage(now)=="Complete","Task completion");
        }finally{File.Delete(file);var parent=new DirectoryInfo(sub);for(int i=0;i<4;i++){var prev=parent.Parent;parent.Delete(false);parent=prev;}}
        Check(Workspace.Detect("Codex",false)=="Codex"&&Workspace.Detect("firefox",true,"ChatGPT - Firefox")=="ChatGPT"&&Workspace.Detect("firefox",false,"Codex")==""&&Workspace.Detect("firefox",true,"Research")=="","App matching");
        d.ai=Fixture(now);o.pin=-1;rules.reason="Music";o.ai=true;d.meeting=false;d.task="";d.progress=-1;
        Check(Route(4)==22,"AI above music");
        rules.reason="RDR2";Check(Route(1)==1,"Game priority");
        o.pin=3;Check(Route(0)==3,"Manual priority");o.pin=-1;o.privacy=true;
        Check(Route(0)!=22&&render.Reading(52)=="—","Private");
        o.privacy=false;flow=true;o.autoFlow=true;d.ai=new Workspace();Check(Route(0)==23,"Work routing");
        pass("Codex session metadata, independent expiry, partial records, quota warnings, active app detection, privacy and routing");
        var screenUsage=new UsageView();
        screenUsage.Read("Weekly limit 62% remaining");screenUsage.Read("5-hour usage 43% used");screenUsage.Read("Weekly 271% left");screenUsage.Read("Reply 56% left");
        screenUsage.seen=now;Check(screenUsage.shortLeft==57&&screenUsage.weeklyLeft==62&&screenUsage.Valid(now)&&!screenUsage.Valid(now.AddMinutes(16)),"Settings usage guard");
        Check(new WindowLimit{window_minutes=300,resets_at=epoch+5000}.Left(now)<0,"Unknown data");
        screenUsage.Read("Daily usage limit");screenUsage.Read("21%");screenUsage.Read("remaining");
        Check(screenUsage.shortWindow=="DAILY"&&screenUsage.shortLeft==21,"Split usage controls");
        var sample=new JavaScriptSerializer();
        var payload=new {rateLimitsByLimitId=new {codex=new {primary=new {windowDurationMins=10080,usedPercent=89,resetsAt=epoch+86400},secondary=new {windowDurationMins=300,usedPercent=0,resetsAt=epoch+200}}}};
        var live=UsageAccount.Parse(sample.DeserializeObject(sample.Serialize(payload)),now);
        var desk=new Workspace{account=live,data=snapshot};
        Check(desk.Remaining(true,now)==11&&desk.Remaining(false,now)==100&&desk.Low(12,now),"Reversed limits");
        Check(desk.Remaining(false,now.AddMinutes(4))==-1&&desk.Remaining(true,now.AddMinutes(4))==11,"Short expired");
        Check(desk.Remaining(true,now.AddMinutes(11))==-1&&!desk.Low(25,now.AddMinutes(11)),"Discard stale limits");
        desk.visible=screenUsage;Check(desk.Remaining(false,now)==21&&desk.Remaining(true,now)==62,"Settings priority");
        pass("Daily and five-hour labels, reversed limits, independent expiry, visible settings, invalid and stale usage");
        var due=UsageAccount.Schedule(live,now);
        Check(UsageAccount.Due(now,DateTime.MinValue,true,false)&&!UsageAccount.Due(now,DateTime.MinValue,false,true),"Refresh opt-in and startup");
        Check(!UsageAccount.Due(now.AddSeconds(179),due,true,true)&&UsageAccount.Due(now.AddSeconds(180),due,true,true)&&!UsageAccount.Due(now.AddMinutes(12),due,true,false),"Three minute cadence");
        Check(UsageAccount.Schedule(live,now.AddSeconds(180))==now.AddSeconds(202)&&UsageAccount.Schedule(null,now)==now.AddSeconds(45),"Reset and retry timer");
        var persisted=sample.Deserialize<Options>(sample.Serialize(new Options{liveLimits=true}));
        Check(persisted.liveLimits,"Live limits persistence");
        pass("Live refresh at startup, saved preference, idle suppression, 3 minute refresh, reset and retry");
        var packet=new FpsPacket{tick=Environment.TickCount,fps=95,ms=10.5,target=987};
        var gameStats=new Stats();
        Check(!packet.Apply(100,gameStats)&&packet.Apply(987,gameStats)&&gameStats.fps==95,"Target filtering");
        using(var stream=new MemoryStream()){
            packet.kernel=true;packet.stage=1;packet.error=5;packet.warm=true;packet.details=true;packet.token=197;packet.Send(new BinaryWriter(stream));stream.Position=0;
            var received=FpsPacket.Receive(new BinaryReader(stream));Check(received.warm&&received.Problem()=="Trace start denied (5)"&&received.token==197&&received.kernel&&!received.pm&&received.Apply(987,gameStats),"Kernel source transport");
        }
        packet.tick-=3000;Check(!packet.Apply(987,gameStats),"Stale service sample");
        pass("FPS target filtering and stale sample rejection");
        var watcher=new SignalState();
        Check(watcher.Read("Working",3,false)==""&&watcher.Read("",3,true)==""&&watcher.Read("",4,true)==""&&watcher.Read("",4,true)=="Complete"&&watcher.Read("",4,true)=="","Completion guard");
        Check(watcher.Read("Approval",0,false)=="Approval"&&watcher.Read("Approval",0,false)=="","Approval deduplication");
        Check(AppWatch.Classify("Approve once",true)=="Approval"&&AppWatch.Classify("Something went wrong.",false)=="Error"&&AppWatch.Classify("Usage limit reached",false)=="Limit"&&AppWatch.Classify("Submit answers",true)=="Input","AI status labels");
        o.alerts=true;NotifyAI("ChatGPT","Approval");
        Check(d.alert.Visible(DateTime.UtcNow.AddSeconds(50))&&!d.alert.Visible(DateTime.UtcNow.AddSeconds(65)),"Attention duration");
        using(var pic=new Bitmap("Desk22.png")){DrawAlert(pic);pic.Save("Attention.png",System.Drawing.Imaging.ImageFormat.Png);}
        d.alert.Clear();o.privacy=true;NotifyAI("Codex","Error");Check(!d.alert.Visible(DateTime.UtcNow),"Private alert");
        o.privacy=false;ResetAlerts();
        pass("AI alert transitions, repeated events, errors, action, limit, expiry and privacy");
        var opts=new Options();var track=new Song{source="Spotify",playing=true};
        Check(BeatEngine.Playing(opts,track),"Spotify active");track.playing=false;Check(!BeatEngine.Playing(opts,track),"Pause");
        track.playing=true;track.source="Web player";Check(!BeatEngine.Playing(opts,track),"Other player");
        track.source="Spotify";opts.effect=7;Check(!BeatEngine.Playing(opts,track),"Blackout");
        var log=new List<string>();
        foreach(int bpm in new[]{80,120,160}){
            var beat=new BeatEngine();var fft=new LoopAudio();int rate=48000;
            int frames=(int)Math.Round(8*60.0/bpm*32);
            for(int i=0;i<frames;i++){
                for(int k=0;k<1500;k++){
                    double t=(i*1500.0+k)/rate;double pos=t%(60.0/bpm);
                    fft.Push((float)(Math.Sin(t*2*Math.PI*70)*Math.Exp(-pos*21)*.63+.02*Math.Sin(t*2*Math.PI*780)));
                }
                beat.Process(fft.Spectrum(rate),1/32.0,1);
            }
            Check(beat.hits==8,"Kick count "+bpm+" got "+beat.hits);
            log.Add(bpm+" BPM "+beat.hits+"/8");
            var silent=new Sound();for(int i=0;i<40;i++)beat.Process(silent,.035,1);
            Check(beat.hits==8&&silent.beat<.01,"Silence");
        }
        pass("Synthetic audio through FFT and beat detector    "+String.Join("    ",log));
        song=track;d.sample=new Sound{beat=1,bass=.85,treble=.67,front=.1};
        o.effect=4;o.groove=true;
        for(int i=0;i<3;i++){
            o.grooveStyle=i;RefreshLights();Check(lights.effect==14,"Groove");
            foreach(int offset in new[]{0,20,40}){
                var peak=lights.Packet(offset,0);lights.beat=lights.bass=lights.treble=0;lights.front=9;
                Check(peak.Length==64&&peak[1]==offset&&!peak.SequenceEqual(lights.Packet(offset,0)),"Dynamic LED packet");RefreshLights();
            }
        }
        song.playing=false;RefreshLights();Check(lights.effect==4,"Restore");
        song.playing=true;RefreshLights();Check(lights.effect==14,"Resume");
        pass("Spotify gating, silence, pause, resume, three styles across 60 LED addresses and previous effect restoration");
    }
}