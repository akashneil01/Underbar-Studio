using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Web.Script.Serialization;
using Microsoft.Win32;

partial class Options {public bool liveLimits=false;}
sealed class UsageAccount {
    public static bool Due(DateTime now,DateTime next,bool enabled,bool active){
        return enabled&&(next==DateTime.MinValue||active&&now>=next);
    }
    public static DateTime Schedule(AiData fresh,DateTime now){
        if(fresh==null)return now.AddSeconds(45);
        DateTime next=now.AddMinutes(3);
        foreach(var w in new[]{fresh.fast,fresh.week}){
            if(w==null||w.Left(now)<0)continue;
            long seconds=w.resets_at-new DateTimeOffset(now).ToUnixTimeSeconds();
            if(seconds<178)next=now.AddSeconds(Math.Min((next-now).TotalSeconds,seconds+2));
        }
        return next;
    }
    static string Find(){
        using(var pkgs=Registry.ClassesRoot.OpenSubKey(@"Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages")){
            if(pkgs==null)return null;
            var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"WindowsApps");
            foreach(var id in pkgs.GetSubKeyNames().Where(x=>x.StartsWith("OpenAI.Codex_")&&x.EndsWith("__2p2nqsd0c76g0")).OrderByDescending(x=>x)){
                string bin=Path.Combine(root,id,@"app\resources\codex.exe");
                if(File.Exists(bin))return bin;
            }
        }
        return null;
    }
    static object Get(object d,string key){
        var dict=d as Dictionary<string,object>;object v;
        return dict!=null&&dict.TryGetValue(key,out v)?v:null;
    }
    public static AiData Parse(object result,DateTime now){
        var buckets=Get(result,"rateLimitsByLimitId");
        var bucket=Get(buckets,"chatgpt")??Get(buckets,"codex")??Get(result,"rateLimits");
        string label=(Get(bucket,"limitId") as string??"codex").ToLowerInvariant();
        if(buckets is Dictionary<string,object>&&((Dictionary<string,object>)buckets).Count>0&&Get(buckets,"chatgpt")==null&&Get(buckets,"codex")==null)return null;
        if(label!="codex"&&label!="chatgpt")return null;
        var usage=new AiData();
        foreach(string name in new[]{"primary","secondary"}){
            var obj=Get(bucket,name);
            if(obj==null||Get(obj,"usedPercent")==null||Get(obj,"resetsAt")==null)continue;
            var w=new WindowLimit{window_minutes=Convert.ToInt32(Get(obj,"windowDurationMins")),resets_at=Convert.ToInt64(Get(obj,"resetsAt")),used_percent=Convert.ToDouble(Get(obj,"usedPercent"),CultureInfo.InvariantCulture)};
            if(w.Left(now)<0)continue;
            usage.Add(w);
        }
        if(usage.week==null&&usage.fast==null)return null;
        usage.sampled=now;return usage;
    }
    public static AiData Read(){
        var bin=Find();
        if(bin==null)throw new IOException("Codex client not found");
        var pi=new ProcessStartInfo(bin,"app-server --listen stdio://"){
            UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=Path.GetDirectoryName(bin),
            RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true};
        using(var p=Process.Start(pi)){
            p.BeginErrorReadLine();
            var clock=Stopwatch.StartNew();
            try{
                p.StandardInput.AutoFlush=true;
                p.StandardInput.WriteLine(@"{""method"":""initialize"",""id"":1,""params"":{""clientInfo"":{""name"":""underbar"",""title"":""Underbar"",""version"":""8.0.0""}}}");
                var js=new JavaScriptSerializer();bool sent=false;
                for(int i=0;i<100;i++){
                    var line=p.StandardOutput.ReadLineAsync();
                    if(!line.Wait(Math.Max(1,14000-(int)clock.ElapsedMilliseconds)))break;
                    string raw=line.Result;if(raw==null)throw new IOException("Codex client unavailable");
                    if(raw.Length>262144)continue;
                    object record=js.DeserializeObject(raw);
                    string id=Convert.ToString(Get(record,"id"));
                    if(id=="1"&&!sent){
                        if(Get(record,"error")!=null)throw new IOException("Client initialization failed");
                        p.StandardInput.WriteLine(@"{""method"":""initialized""}");
                        p.StandardInput.WriteLine(@"{""method"":""account/rateLimits/read"",""id"":2}");sent=true;
                    }else if(id=="2"&&sent){
                        if(Get(record,"error")!=null)throw new IOException("Check Codex sign-in");
                        var usage=Parse(Get(record,"result"),DateTime.UtcNow);
                        if(usage==null)throw new IOException("No current account limits");
                        return usage;
                    }
                }
                throw new IOException("Account read timed out");
            }finally{
                try{p.StandardInput.Close();}catch{}
                try{if(!p.WaitForExit(2200))p.Kill();}catch{}
            }
        }
    }
}
partial class Studio {
    DateTime nextUsage;
    bool requesting;
    async void AccountLimits(bool manual){
        if(test||quitting||requesting||locked||sleeping)return;
        if(o.privacy||!o.usage){if(manual)Notice("Enable usage and turn off privacy mode first.");return;}
        var now=DateTime.UtcNow;
        bool active=scene==26||scene==22||scene==23||page==14&&Visible||d.ai.IsAI(now)||scene==17&&d.board>=0&&d.board<o.boards.Count&&o.boards[d.board].items.Any(w=>w.metric==52||w.metric==53);
        if(!manual&&!UsageAccount.Due(now,nextUsage,o.liveLimits,active))return;
        nextUsage=now.AddMinutes(3);
        int g=generation;
        requesting=true;d.ai.accountStatus="Checking limits…";
        try{
            var fresh=await Task.Run(()=>UsageAccount.Read());
            if(g!=generation||quitting||o.privacy||locked||!o.usage)return;
            d.ai.account=fresh;nextUsage=UsageAccount.Schedule(fresh,DateTime.UtcNow);
            d.ai.accountStatus="Account updated";
            if(manual)Notice("Usage updated   /   "+d.ai.Describe(DateTime.UtcNow),25);
        }catch(Exception e){
            if(g==generation&&!quitting){
                nextUsage=UsageAccount.Schedule(null,DateTime.UtcNow);
                d.ai.accountStatus=e is IOException?e.Message:"Usage not available";
                if(manual)Notice(d.ai.accountStatus+"   /   Check ChatGPT Settings > Usage.",30);
            }
        }finally{requesting=false;}
    }
}