using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Globalization;

partial class Options {
    public bool ai=true,usage=true,webAI=false,signal=true,autoFlow=false,donePulse=true;
    public int warnAt=15;
    public string flowApps="Code, devenv, Cursor, WINWORD, EXCEL, POWERPNT, Obsidian";
}
sealed class WindowLimit {
    public WindowLimit(){used_percent=-1;}
    public double used_percent {get;set;}
    public long resets_at {get;set;}
    public int window_minutes {get;set;}
    public int Left(DateTime now){
        if(window_minutes<1||used_percent<0||used_percent>100||double.IsNaN(used_percent)||resets_at<=new DateTimeOffset(now).ToUnixTimeSeconds()||resets_at>253402300799L)return -1;
        return (int)Math.Floor(100-used_percent);
    }
    public string Window {
        get{return window_minutes==10080?"WEEKLY":window_minutes==1440?"DAILY":window_minutes%1440==0?window_minutes/1440+" DAY":window_minutes%60==0?window_minutes/60+" HOUR":window_minutes+" MIN";}
    }
    public string Reset(DateTime now){
        if(Left(now)<0)return "Awaiting update";
        var at=DateTimeOffset.FromUnixTimeSeconds(resets_at).LocalDateTime;
        return "Resets "+at.ToString(at.Date==now.ToLocalTime().Date?"HH:mm":"ddd HH:mm",CultureInfo.InvariantCulture);
    }
}
sealed class AiData {
    public WindowLimit fast,week;
    public void Add(WindowLimit w){
        if(w==null)return;
        if(w.window_minutes==10080)week=w;
        else if(w.window_minutes>0&&w.window_minutes<=1440)fast=w;
    }
    public bool Fresh(DateTime now){
        return sampled<=now.AddSeconds(15)&&(now-sampled).TotalMinutes<10&&(Left(false,now)>=0||Left(true,now)>=0);
    }
    public long tokens=-1,context=-1,last=-1;
    public DateTime sampled,taskTime;
    public string stage="",status="No recent Codex data";
    public int Left(bool second,DateTime now){
        var w=second?week:fast;
        return w==null||sampled==default(DateTime)||sampled>now.AddMinutes(2)?-1:w.Left(now);
    }
    public string Value(bool second,DateTime now){int v=Left(second,now);return v<0?"—":v+"%";}
    public string Age(DateTime now){
        if(sampled==default(DateTime))return status;
        var age=now-sampled;
        if(age.TotalMinutes< -2)return "Check system clock";
        if(age.TotalMinutes<1)return "Updated just now";
        if(age.TotalHours<1)return "Updated "+(int)age.TotalMinutes+"m ago";
        return "Updated "+(int)age.TotalHours+"h ago";
    }
    public string Stage(DateTime now){
        return (now-taskTime).TotalMinutes<12&&taskTime<=now.AddSeconds(30)&&stage!=""?stage:"Standby";
    }
    public bool Warn(int threshold,DateTime now){
        int a=Left(false,now),b=Left(true,now);
        return threshold>0&&((a>=0&&a<=threshold)||(b>=0&&b<=threshold));
    }
    public static string Count(long n){return n<0?"—":n>=1000000?(n/1000000.0).ToString("0.00")+"M":n>=1000?(n/1000.0).ToString("0.0")+"k":n.ToString();}
    public string Context{get{return last<0||context<=0?"—":Math.Min(100,Math.Round(last*100.0/context))+"%";}}
}
sealed class CodexReader {
    public class Entry {public string timestamp{get;set;} public string type{get;set;} public Data payload{get;set;}}
    public class Data {public string type{get;set;} public Limits rate_limits{get;set;} public Info info{get;set;}}
    public class Limits {public string limit_id{get;set;} public WindowLimit primary{get;set;} public WindowLimit secondary{get;set;}}
    public class Info {public long model_context_window{get;set;} public Counts total_token_usage{get;set;} public Counts last_token_usage{get;set;}}
    public class Counts {public long total_tokens{get;set;}}
    readonly JavaScriptSerializer js=new JavaScriptSerializer{MaxJsonLength=32768,RecursionLimit=12};
    string previous="";
    AiData cached;
    // Parse only event envelopes selected by exact type. Never serialize messages or paths.
    public void Parse(AiData output,string line){
        if(line.Length>32768||line.IndexOf("\"type\":\"event_msg\",\"payload\":{\"type\":\"",StringComparison.Ordinal)<0)return;
        int start=line.IndexOf("\"payload\":{\"type\":\"",StringComparison.Ordinal)+19;
        int end=line.IndexOf('"',start);if(end<start)return;
        string kind=line.Substring(start,end-start);
        if(kind!="token_count"&&kind!="task_started"&&kind!="task_complete"&&kind!="turn_aborted"&&kind!="error"&&kind!="request_user_input"&&kind!="exec_approval_request"&&kind!="apply_patch_approval_request"&&kind!="request_permissions")return;
        try{
            DateTime t;int timeStart=line.IndexOf("\"timestamp\":\"",StringComparison.Ordinal)+13;
            if(timeStart<13||!DateTime.TryParse(line.Substring(timeStart,line.IndexOf('"',timeStart)-timeStart),CultureInfo.InvariantCulture,DateTimeStyles.AdjustToUniversal|DateTimeStyles.AssumeUniversal,out t))return;
            if(kind!="token_count"){
                if(output.taskTime<t){output.taskTime=t;output.stage=kind=="task_started"?"Working":kind=="task_complete"?"Complete":kind=="turn_aborted"?"Stopped":kind=="error"?"Error":kind=="request_user_input"?"Input":"Approval";}
                return;
            }
            if(t<=output.sampled)return;
            var e=js.Deserialize<Entry>(line);
            if(e.type!="event_msg"||e.payload==null||e.payload.type!=kind)return;
            var rate=e.payload.rate_limits;var info=e.payload.info;
            if(rate==null||rate.limit_id!="codex"||(rate.primary==null&&rate.secondary==null))return;
            output.sampled=t;output.fast=output.week=null;output.Add(rate.primary);output.Add(rate.secondary);
            output.tokens=info==null||info.total_token_usage==null?-1:info.total_token_usage.total_tokens;
            output.last=info==null||info.last_token_usage==null?-1:info.last_token_usage.total_tokens;
            output.context=info==null?-1:info.model_context_window;
        }catch(ArgumentException){}catch(InvalidOperationException){}catch(FormatException){}catch(OverflowException){}
    }
    public AiData Read(string folder,DateTime now){
        var output=new AiData();
        try{
            var files=new List<FileInfo>();
            for(int day=0;day<8;day++){
                string path=Path.Combine(folder,now.AddDays(-day).ToString("yyyy'/'MM'/'dd",CultureInfo.InvariantCulture));
                if(Directory.Exists(path))files.AddRange(new DirectoryInfo(path).GetFiles("rollout-*.jsonl"));
            }
            var recent=files.OrderByDescending(f=>f.LastWriteTimeUtc).Take(6).ToList();
            string key=String.Join(";",recent.Select(i=>i.Name+"-"+i.LastWriteTimeUtc.Ticks+"-"+i.Length));
            if(cached!=null&&key==previous)return cached;
            foreach(var file in recent){
                using(var stream=new FileStream(file.FullName,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                    bool partial=stream.Length>786432;
                    if(partial)stream.Seek(-786432,SeekOrigin.End);
                    using(var r=new StreamReader(stream,Encoding.UTF8)){
                        if(partial)r.ReadLine();
                        string line;while((line=r.ReadLine())!=null)Parse(output,line);
                    }
                }
                if(output.sampled!=default(DateTime)&&output.taskTime!=default(DateTime)&&file.LastWriteTimeUtc<=output.sampled)break;
            }
            previous=key;cached=output;
        }catch(Exception){output.status="Session files unavailable";}
        return output;
    }
    public static string Home(){
        string root=Environment.GetEnvironmentVariable("CODEX_HOME");
        if(String.IsNullOrWhiteSpace(root))root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".codex");
        return Path.Combine(root,"sessions");
    }
}
sealed class Workspace {
    public AiData data=new AiData();
    public UsageView visible=new UsageView();
    public AiData account=new AiData();
    public string accountStatus="Refresh in AI & work";
    public AiData Limits(DateTime now){
        if(account.Fresh(now))return account;
        if(data.Fresh(now))return data;
        return new AiData{status=accountStatus};
    }
    public int Remaining(bool weekly,DateTime now){
        var usage=Limits(now);
        if(visible.Valid(now)&&visible.seen>=usage.sampled){
            int n=weekly?visible.weeklyLeft:visible.shortLeft;
            if(n>=0)return n;
        }
        return usage.Left(weekly,now);
    }
    public bool Low(int threshold,DateTime now){
        int a=Remaining(false,now),b=Remaining(true,now);
        return threshold>0&&(a>=0&&a<=threshold||b>=0&&b<=threshold);
    }
    public string Describe(DateTime now){
        var read=Limits(now);
        int a=Remaining(false,now),b=Remaining(true,now);
        string brief=visible.Valid(now)&&visible.seen>=read.sampled&&visible.shortLeft>=0?visible.shortWindow:read.fast==null?"Short":read.fast.Window;
        return brief+" "+(a<0?"—":a+"% left")+"   /   Weekly "+(b<0?"—":b+"% left");
    }
    public string name="",active="";
    public double seconds,total,focus;
    public int visits;
    DateTime day,held,until;
    public bool IsAI(DateTime now){return name!=""&&now<held;}
    public bool Pulse(DateTime now){return now<until;}
    public void Accept(AiData next,DateTime now){
        if(next.taskTime>data.taskTime&&next.Stage(now)=="Complete"&&now-next.taskTime<TimeSpan.FromSeconds(10)&&data.taskTime!=default(DateTime))until=now.AddSeconds(5);
        data=next;
    }
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder text,int max);
    public static string Detect(string exe,bool browser,string title=null,bool more=false){
        string app=exe.ToLowerInvariant();
        if(more&&app=="claude")return "Claude";
        if(more&&app=="gemini")return "Gemini";
        if(app=="codex"||app=="codex-desktop")return "Codex";
        if(app=="chatgpt"||app=="chatgptdesktop")return "ChatGPT";
        if(!browser||!new[]{"msedge","chrome","firefox","zen","brave","opera","arc","windowsterminal"}.Contains(app))return "";
        if(title==null){var line=new StringBuilder(512);GetWindowText(GetForegroundWindow(),line,line.Capacity);title=line.ToString();}
        if(more&&title.IndexOf("Claude",StringComparison.OrdinalIgnoreCase)>=0)return "Claude";
        if(more&&title.IndexOf("Gemini",StringComparison.OrdinalIgnoreCase)>=0)return "Gemini";
        if(title.IndexOf("Codex",StringComparison.OrdinalIgnoreCase)>=0)return "Codex";
        if(title.IndexOf("ChatGPT",StringComparison.OrdinalIgnoreCase)>=0)return "ChatGPT";
        return "";
    }
    public void Tick(string app,bool work,double elapsed,DateTime now){
        if(day!=now.ToLocalTime().Date){day=now.ToLocalTime().Date;total=focus=seconds=0;visits=0;name="";}
        double dt=Math.Min(2,Math.Max(0,elapsed));
        if(work||app!="")focus+=dt;
        if(app!=""){
            if(app!=name||now>=held){visits++;seconds=0;}
            name=app;held=now.AddSeconds(4);seconds+=dt;total+=dt;
        }
        active=app;
    }
}
partial class Studio {
    CodexReader reader=new CodexReader();
    bool reading;
    int generation;
    readonly DateTime startedAt=DateTime.UtcNow;
    async void PollUsage(){
        if(reading||test||o.privacy||!o.usage||quitting)return;
        reading=true;int ticket=generation;
        var current=reader;
        try{
            var data=await Task.Run(()=>current.Read(CodexReader.Home(),DateTime.UtcNow));
            if(!quitting&&ticket==generation&&o.usage&&!o.privacy){
                if(data.taskTime>startedAt&&data.taskTime>d.ai.data.taskTime&&(DateTime.UtcNow-data.taskTime).TotalSeconds<25&&new[]{"Complete","Approval","Input","Error"}.Contains(data.stage))NotifyAI("Codex",data.stage);
                d.ai.Accept(data,DateTime.UtcNow);
            }
        }catch{}finally{reading=false;}
    }
    void ForgetAI(){d.tasks.Clear();d.updated.Clear();until=DateTime.MinValue;nextUsage=DateTime.MinValue;ResetAlerts();generation++;reader=new CodexReader();d.ai=new Workspace();}
    bool flow;
    void WorkTick(double dt,DateTime now){
        if(test||o.privacy)return;
        string exe=foreground;
        bool awake=activity.Idle()<120;
        flow=awake&&exe!=""&&o.flowApps.Split(',','\n',';').Any(v=>string.Equals(Rules.Name(v),exe,StringComparison.OrdinalIgnoreCase));
        d.ai.Tick(awake&&o.ai?Workspace.Detect(exe,o.webAI,null,o.moreAssistants):"",flow,dt,now);
        AccountLimits(false);if(ticks%5==1)PollUsage();if(ticks%2==1)ScanAI();
    }
}