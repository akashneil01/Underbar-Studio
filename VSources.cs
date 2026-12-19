using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Management;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Web.Script.Serialization;
using Microsoft.Win32;
using Windows.Devices.Enumeration;

class Inputs {
    public string[] values=null;public string notification=null,download=null;
    public int render=-1,eta=-1,ssd=-1,hotspot=-1,memory=-1,millivolts=-1;
}
class Feeds {
    public static string FeedPath=Path.Combine(Options.Folder,"widgets.json");
    public static string Text(string path,int limit=1000000){
        if(String.IsNullOrWhiteSpace(path)||path.StartsWith("\\")||!Path.IsPathRooted(path)||!File.Exists(path)||new FileInfo(path).Length>limit)return "";
        return File.ReadAllText(path);
    }
    public static string Lyric(string raw,double pos){
        string selected="";double last=-1;
        foreach(string row in raw.Split('\n')){
            var list=Regex.Matches(row,@"\[(\d{1,3}):(\d\d(?:\.\d{1,3})?)\]");
            foreach(Match m in list){
                double t=int.Parse(m.Groups[1].Value)*60+double.Parse(m.Groups[2].Value,CultureInfo.InvariantCulture);
                if(t<=pos&&t>=last){selected=row.Substring(row.LastIndexOf(']')+1).Trim();last=t;}
            }
        }return selected;
    }
    public static void Agenda(Desk d,string text,DateTime now){
        d.nextMeeting=DateTime.MaxValue;d.eventAt="";d.eventName="No upcoming events";DateTime next=DateTime.MaxValue;
        foreach(var e in Regex.Replace(text,@"\r?\n[ \t]","").Split(new[]{"BEGIN:VEVENT"},StringSplitOptions.None).Skip(1)){
            var block=e.Split(new[]{"END:VEVENT"},StringSplitOptions.None)[0];
            var start=Regex.Match(block,@"(?m)^DTSTART([^:\r\n]*):([^\r\n]+)");
            var name=Regex.Match(block,@"(?m)^SUMMARY[^:\r\n]*:([^\r\n]+)");
            if(!start.Success||!name.Success||block.Contains("STATUS:CANCELLED"))continue;
            DateTime time;var stamp=start.Groups[2].Value;
            if(!DateTime.TryParseExact(stamp.TrimEnd('Z'),new[]{"yyyyMMdd","yyyyMMdd'T'HHmmss","yyyyMMdd'T'HHmm"},CultureInfo.InvariantCulture,DateTimeStyles.None,out time))continue;
            if(stamp.EndsWith("Z"))time=DateTime.SpecifyKind(time,DateTimeKind.Utc).ToLocalTime();
            else if(start.Groups[1].Value.Contains("TZID=")){
                var zone=start.Groups[1].Value.Split('=').Last().Trim('"');
                switch(zone){case "Asia/Kolkata":case "Asia/Calcutta":zone="India Standard Time";break;case "America/New_York":zone="Eastern Standard Time";break;case "Europe/London":zone="GMT Standard Time";break;}
                try{time=TimeZoneInfo.ConvertTime(time,TimeZoneInfo.FindSystemTimeZoneById(zone),TimeZoneInfo.Local);}catch{continue;}
            }
            if(time<now||time>=next)continue;
            next=time;d.nextMeeting=time;d.eventAt=time.ToString(now.Date==time.Date?"HH:mm":"dd MMM HH:mm");d.eventName=name.Groups[1].Value.Replace("\\,",",");
        }
    }
    public static void Zones(Options o,Desk d){
        var labels=new List<string>();var times=new List<string>();
        foreach(var x in o.zones.Split(',').Take(4))try{
            var zone=TimeZoneInfo.FindSystemTimeZoneById(x.Trim());var t=TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,zone);
            labels.Add(zone.Id.Replace(" Standard Time",""));times.Add(t.ToString(o.h12?"h:mm tt|ddd dd MMM":"HH:mm|ddd dd MMM",CultureInfo.InvariantCulture));
        }catch{}d.cities=labels.ToArray();d.clocks=times.ToArray();
    }
    string lastAlert,track="",lrc="",artist="";
    public void Files(Options o,Desk d,Stats s,Song song,int tick){
        d.progress=d.eta=-1;d.transferName="";d.plugin=new string[4];
        try{
            if(o.feed&&File.Exists(FeedPath)&&(DateTime.UtcNow-File.GetLastWriteTimeUtc(FeedPath)).TotalSeconds<45){
                var plug=new JavaScriptSerializer().Deserialize<Inputs>(Text(FeedPath,65536));
                if(plug.values!=null)for(int j=0;j<Math.Min(4,plug.values.Length);j++)d.plugin[j]=(plug.values[j]??"").Substring(0,Math.Min(100,(plug.values[j]??"").Length));
                d.progress=plug.render<=100?plug.render:-1;d.eta=plug.eta>864000?-1:plug.eta;d.transferName=plug.download??"";
                if(plug.hotspot>=0&&plug.hotspot<180)s.hotspot=plug.hotspot;
                if(plug.memory>=0&&plug.memory<180)s.memTemp=plug.memory;
                if(plug.millivolts>0&&plug.millivolts<=2000)s.volt=plug.millivolts;
                if(plug.ssd>0&&plug.ssd<140)d.ssd=plug.ssd;
                if(plug.notification!=null&&lastAlert!=plug.notification){lastAlert=plug.notification;d.lastPulse=DateTime.UtcNow;}
                d.linkStatus="Widget feed active";
            }else d.linkStatus=o.feed?"Waiting for widgets.json":"Widget feed off";
        }catch{d.linkStatus="Check widgets.json";}
        if(o.feed||o.renderRing)try{
            string path=Path.Combine(Options.Folder,"resolve.txt");int pct;
            if((DateTime.UtcNow-File.GetLastWriteTimeUtc(path)).TotalSeconds<10&&int.TryParse(Text(path,32),out pct)&&pct>=0&&pct<=100)d.progress=pct;
        }catch{}
        if(tick%15==1||track!=song.Key||artist!=o.lyrics){
            artist=o.lyrics;track=song.Key;lrc="";
            try{
                if(!String.IsNullOrWhiteSpace(o.lyrics)&&song.title.Length>0){
                    var name=new string((song.artist+" - "+song.title).Where(ch=>!Path.GetInvalidFileNameChars().Contains(ch)).ToArray());
                    lrc=Text(Path.Combine(o.lyrics,name+".lrc"),150000);
                }
            }catch{}
        }
        d.line=Lyric(lrc,song.elapsed);
        if(tick%15==1){
            try{Agenda(d,Text(o.calendar,5000000),DateTime.Now);}catch{d.eventName="Calendar unavailable";}
            try{
                var filter=o.watchlist.Split(',').Select(z=>z.Trim().ToUpperInvariant()).Where(x=>x!="").ToList();
                d.tickers=Text(o.quotes).Split('\n').Select(x=>x.Trim()).Where(x=>x.Length<170&&x.Split(',').Length>=3&&!x.StartsWith("symbol",StringComparison.OrdinalIgnoreCase)&&(filter.Count==0||filter.Contains(x.Split(',')[0].Trim().ToUpperInvariant()))).Take(100).ToList();
            }catch{d.tickers.Clear();}
        }
        Zones(o,d);
    }
    static Dictionary<string,object> Get(string url){
        var req=(HttpWebRequest)WebRequest.Create(url);req.Timeout=4800;req.ReadWriteTimeout=4800;req.AllowAutoRedirect=false;
        using(var r=req.GetResponse())using(var reader=new StreamReader(r.GetResponseStream())){
            var data=new JavaScriptSerializer().Deserialize<Dictionary<string,object>>(reader.ReadToEnd());return (Dictionary<string,object>)data["current"];
        }
    }
    bool weatherBusy;DateTime refresh;
    public void Reset(){refresh=DateTime.MinValue;}
    public async void Weather(Options o,Desk d){
        if(!o.weather){d.temperature=-999;d.aqi=-1;d.weather="Weather off";d.skyTime="";return;}
        if(weatherBusy||DateTime.UtcNow<refresh)return;
        var p=String.Format(CultureInfo.InvariantCulture,"?latitude={0:F3}&longitude={1:F3}",o.latitude,o.longitude);weatherBusy=true;
        refresh=DateTime.UtcNow.AddMinutes(15);d.weather="Refreshing";
        try{
            var fields=await Task.Run(()=>Get("https://api.open-meteo.com/v1/forecast"+p+"&current=temperature_2m,weather_code"));
            int code=Convert.ToInt32(fields["weather_code"]);d.temperature=Convert.ToInt32(fields["temperature_2m"]);
            d.weather=code==0?"Clear":code<=3?"Clouds":code<=48?"Fog":code<=67?"Rain":code<=77?"Snow":code<=82?"Rain showers":code>=95?"Thunderstorms":"Showers";
            d.skyTime=DateTime.Now.ToString("HH:mm");d.aqi=-1;
            var air=await Task.Run(()=>Get("https://air-quality-api.open-meteo.com/v1/air-quality"+p+"&current=us_aqi"));
            if(air["us_aqi"]!=null)d.aqi=Convert.ToInt32(air["us_aqi"]);
        }catch{if(d.weather=="Refreshing"){d.weather="Offline";d.temperature=-999;d.skyTime="";d.aqi=-1;}refresh=DateTime.UtcNow.AddMinutes(3);}
        finally{weatherBusy=false;}
    }
    [StructLayout(LayoutKind.Sequential)]struct Battery {public byte kind,level;}
    [DllImport("xinput1_4.dll")]static extern int XInputGetBatteryInformation(uint index,byte type,out Battery value);
    public static bool InUse(string kind,bool teams=true){
        try{
            string path=@"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\"+kind;
            foreach(var key in new[]{path,path+@"\NonPackaged"})using(var root=Registry.CurrentUser.OpenSubKey(key)){
                if(root==null)continue;
                foreach(var item in root.GetSubKeyNames().Where(n=>!teams||n.ToLowerInvariant().Contains("teams")))
                    using(var sub=root.OpenSubKey(item))if(sub!=null&&Convert.ToInt64(sub.GetValue("LastUsedTimeStart",0))>0&&Convert.ToInt64(sub.GetValue("LastUsedTimeStop",1))==0)return true;
            }
        }catch{}return false;
    }
    bool ioBusy,btBusy,netBusy;
    PerformanceCounter disk;
    public async void Poll(Options o,Desk d,int tick){
        if(o.autoMeet){
            d.mic=InUse("microphone");d.cam=InUse("webcam");
            if(!d.meeting&&(d.mic||d.cam))d.meetingSince=DateTime.UtcNow;
            d.meeting=d.mic||d.cam;
        }else d.meeting=d.mic=d.cam=false;
        if(o.devices){
            d.controller="—";try{for(uint j=0;j<4;j++){
                Battery b;if(XInputGetBatteryInformation(j,0,out b)==0&&b.kind!=0){d.controller=b.kind==1?"Wired":new[]{"Empty","Low","Medium","Full"}[Math.Min(3,(int)b.level)];break;}
            }}catch{}
            if(tick%60==1&&!btBusy)Bluetooth(d);
        }else{d.controller="—";d.bt=-1;d.devices.Clear();d.bluetooth="Devices off";}
        if(tick%5==1&&!netBusy)Latency(o,d);
        if(ioBusy)return;ioBusy=true;
        try{
            var snap=await Task.Run(()=>{
                double[] result={-1,-1,-1};
                try{var drive=new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory));result[0]=drive.AvailableFreeSpace/1e9;}catch{}
                try{if(disk==null)disk=new PerformanceCounter("PhysicalDisk","Disk Bytes/sec","_Total",true);result[1]=disk.NextValue();}catch{}
                if(o.devices&&tick%60==1)try{
                    using(var search=new ManagementObjectSearcher(@"root\Microsoft\Windows\Storage","SELECT Temperature FROM MSFT_StorageReliabilityCounter")){
                        search.Options.Timeout=TimeSpan.FromSeconds(3);
                        using(var items=search.Get())foreach(ManagementBaseObject x in items)using(x){
                            int v=Convert.ToInt32(x["Temperature"]);if(v>0&&v<160)result[2]=Math.Max(v,result[2]);
                        }
                    }
                }catch{}return result;
            });d.free=snap[0];d.driveRate=snap[1];if(tick%60==1)d.ssd=(int)snap[2];
        }catch{}finally{ioBusy=false;}
    }
    async void Bluetooth(Desk d){
        btBusy=true;
        try{
            const string prop="System.Devices.BatteryLifePercent";
            var devices=await Player.Result(DeviceInformation.FindAllAsync("System.Devices.Aep.IsConnected:=System.StructuredQueryType.Boolean#True AND (System.Devices.Aep.ProtocolId:=\"{e0cbf06c-cd8b-4647-bb8a-263b43f0f974}\" OR System.Devices.Aep.ProtocolId:=\"{bb7bb05e-5972-42b5-94fc-76eaa7084d49}\")",new[]{prop,"System.Devices.Aep.Bluetooth.Le.IsConnectable"},DeviceInformationKind.AssociationEndpoint));
            var listed=new List<string>();int lowest=-1;string name="No battery report";foreach(var x in devices){
                object v;if(x.Properties.TryGetValue(prop,out v)&&v!=null&&Convert.ToInt32(v)<=100){int b=Convert.ToInt32(v);if(b>=0)listed.Add(Signal.Clean(x.Name)+"   "+b+"%");if(b>=0&&(lowest<0||b<lowest)){lowest=b;name=x.Name;}}
            }
        d.devices=listed;d.bt=lowest;d.bluetooth=name;}catch{d.bt=-1;d.devices.Clear();}finally{btBusy=false;}
    }
    async void Latency(Options o,Desk d){
        netBusy=true;
        try{d.latency=-1;if(!String.IsNullOrWhiteSpace(o.ping))using(var p=new Ping()){var reply=await p.SendPingAsync(o.ping,1200);if(reply.Status==IPStatus.Success)d.latency=(int)reply.RoundtripTime;}}
        catch{}finally{if(!string.IsNullOrWhiteSpace(o.ping))d.PingSample(d.latency);else{d.probeHistory.Clear();d.loss=d.jitter=-1;}netBusy=false;}
    }
}
