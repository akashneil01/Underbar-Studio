using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Networking.Connectivity;
using Microsoft.Win32;

class SteamJob {
    public string id,name;
    public int percent;
    public bool finished;
    static string Field(string text,string key){
        return Regex.Match(text,"\""+key+"\"\\s*\"([^\"]{1,200})\"",RegexOptions.IgnoreCase).Groups[1].Value;
    }
    static long Num(string text,string key){
        long v;return long.TryParse(Field(text,key),out v)?v:0;
    }
    public static SteamJob Parse(string text){
        long total=Num(text,"BytesToDownload"),got=Num(text,"BytesDownloaded"),flags=Num(text,"StateFlags");
        if(total<1||got<0||got>total)return null;
        bool done=flags==4&&got==total;
        if(!done&&(flags&(1024|1048576|2097152|4194304))==0)return null;
        return new SteamJob{name=Signal.Clean(Field(text,"name")),percent=(int)(100.0*got/total),finished=done,id=Field(text,"appid")};
    }
    public static List<SteamJob> Scan(){
        var jobs=new List<SteamJob>();
        var root=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
        if(string.IsNullOrEmpty(root))root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),"Steam");
        var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase){root};
        foreach(Match m in Regex.Matches(Feeds.Text(Path.Combine(root,@"steamapps\libraryfolders.vdf"),524288),"\"path\"\\s*\"([^\"]+)\""))
            paths.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
        foreach(var folder in paths.Take(15)){
            if(!Regex.IsMatch(folder,@"^[a-zA-Z]:[\\/]"))continue;
            string apps=Path.Combine(folder,"steamapps");
            if(!Directory.Exists(apps))continue;
            foreach(var f in Directory.EnumerateFiles(apps,"appmanifest_*.acf").Take(600))try{
                if(File.GetLastWriteTimeUtc(f)<DateTime.UtcNow.AddHours(-1))continue;
                var job=Parse(Feeds.Text(f,256000));if(job!=null)jobs.Add(job);
            }catch{}
        }
        return jobs;
    }
}
partial class Studio {
    bool allCam,allMic,checkingStatus,lowBT,lowPad,volumeShown;
    bool? online;
    int netRepeat,steamPct=-1,lastVol=-1,renderLast=-1;
    DateTime volumeUntil,seenMeeting,seenRender;
    double agendaMinutes=-1;
    HashSet<string> steamActive=new HashSet<string>();
    bool UpdateVolume(){
        int v=Listening?output.current.volume:output.level;
        if(v>=0&&v!=lastVol){
            if(lastVol>=0){volumeUntil=DateTime.UtcNow.AddSeconds(1.65);VolumePill(v);}
            lastVol=v;return true;
        }
        bool now=DateTime.UtcNow<volumeUntil;if(now!=volumeShown){volumeShown=now;return true;}
        return false;
    }
    static bool? Online(){
        try{var p=NetworkInformation.GetInternetConnectionProfile();return p!=null&&p.GetNetworkConnectivityLevel()==NetworkConnectivityLevel.InternetAccess;}catch{return null;}
    }
    async void CheckSources(){
        if(checkingStatus)return;checkingStatus=true;
        int seq=winBox.generation;
        bool io=o.ioRing,steam=o.steamRing&&ticks%5==1,net=o.netRing;
        try{
            var sample=await Task.Run(()=>new {mic=io&&Feeds.InUse("microphone",false),cam=io&&Feeds.InUse("webcam",false),
                jobs=steam?SteamJob.Scan():null,connected=net?Online():null});
            if(seq!=winBox.generation||locked||quitting||sleeping||o.privacy||o.quietNow)return;
            allCam=sample.cam;allMic=sample.mic;
            if(net&&sample.connected.HasValue){
                if(!online.HasValue)online=sample.connected;
                if(online==sample.connected)netRepeat=0;
                else if(++netRepeat>=3){
                    online=sample.connected;netRepeat=0;
                    Receive(online.Value?Signal.Local("Network","Back online","52DEAF"):Signal.Local("Network","Internet disconnected","FF735B",2));
                }
            }
            if(steam&&o.steamRing){
                steamPct=-1;
                foreach(var job in sample.jobs){
                    if(job.finished){
                        if(steamActive.Remove(job.id))Receive(new Signal{app="Steam",channel="Steam",privateData=true,title=job.name,label="Download complete",body="Download complete",pattern=3,color=Ink.Hex("62E7E8")});
                    }else{
                        steamActive.Add(job.id);steamPct=Math.Max(steamPct,job.percent);
                    }
                }
            }
        }catch{}finally{checkingStatus=false;}
    }
    void SignalsTick(DateTime now){
        box.Tick(now);
        if(o.privacy||o.quietNow)return;
        ReadWindows();CheckSources();
        if(Visible&&page==17&&inboxPanel==4)UpdateRecent(); 
        if(o.deviceRing&&o.devices){
            if(d.bt>=0&&d.bt<=20&&!lowBT){
                Receive(Signal.Local("Battery",d.bluetooth+"  /  "+d.bt+"%","FFCE4C",1));lowBT=true;
            }else if(d.bt>23)lowBT=false;
            bool pad=d.controller=="Low"||d.controller=="Empty";
            if(pad&&!lowPad)Receive(Signal.Local("Battery","Controller  /  "+d.controller,"FFCE4C",1));
            lowPad=pad;
        }
        if(o.renderRing){
            if(d.progress>=0&&d.progress<100)seenRender=now;
            if(d.progress==100&&renderLast!=100&&(now-seenRender).TotalSeconds<30)Receive(Signal.Local("Resolve","Render complete","56F1A0",5));
            if(d.progress>=0)renderLast=d.progress;
        }
        agendaMinutes=(d.nextMeeting-now.ToLocalTime()).TotalMinutes;
        if(o.agendaRing&&o.calendar!=""&&agendaMinutes>0&&agendaMinutes<=10&&seenMeeting!=d.nextMeeting){
            seenMeeting=d.nextMeeting;
            Receive(new Signal{app="Calendar",channel="Calendar",privateData=true,title=d.eventName,body="Starts at "+d.eventAt,label="Meeting at "+d.eventAt,job=3,color=System.Drawing.Color.Orange});
        }
        if(box.current!=null&&box.current.call&&box.current.app.IndexOf("teams",StringComparison.OrdinalIgnoreCase)>=0&&d.meeting)
            box.Dismiss(box.current.id);
    }
}
