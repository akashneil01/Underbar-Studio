using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

partial class Options {
    public bool listenWindows=false,peekText=false,keepRecent=false,smartRing=true,quietGames=true,quietVideo=true,
        quietNow=false,nightRing=true,volumeRing=true,ioRing=true,netRing=true,steamRing=true,agendaRing=true,
        renderRing=true,deviceRing=true,stickRing=true;
    public string priorityNames="";
    public int[] segments={1,2,3,4,0,5};
    public List<SignalRule> routes=new List<SignalRule>();
    public void ValidateInbox(){
        priorityNames=priorityNames??"";
        if(segments==null||segments.Length!=6)segments=new[]{1,2,3,4,0,5};
        for(int i=0;i<6;i++)segments[i]=Limit(segments[i],0,9);
        routes=(routes??new List<SignalRule>()).Where(r=>r!=null&&!String.IsNullOrWhiteSpace(r.app)).Take(150).ToList();
        foreach(var r in routes){
            r.mode=Limit(r.mode,0,4);r.pattern=Limit(r.pattern,0,5);r.zone=Limit(r.zone,0,7);
            r.context=Limit(r.context,0,5);r.seconds=Limit(r.seconds,0,60);r.power=Limit(r.power,0,100);
            if(!Regex.IsMatch(r.hex??"",@"\A[0-9a-fA-F]{6}\z"))r.hex="";
        }
    }
}
class SignalRule {
    public string app="",hex="";
    public int mode,context,pattern,zone,seconds,power=100;
    public static string[] contexts={"Always","Gaming","Music","Video","Meeting","Night"};
    public static string[] modes={"Automatic","Banner","Full screen","Ring only","Off"};
    public static string[] patterns={"Automatic","Double pulse","Breathe","Sweep","Steady","Wave"};
    public static string[] zones={"Automatic","Upper left","Upper centre","Upper right","Lower left","Lower centre","Lower right","Entire ring"};
    public static string[] jobs={"Current effect","Messages","AI tasks","Mail & meetings","CPU heat","GPU heat","Progress","Microphone","Camera","Dark"};
    public static string[] channels={"WhatsApp","WhatsApp calls","Outlook","Gmail","Teams","Teams calls","Calendar","Windows","Other apps","Downloads","Battery","Network","Steam","Resolve","ChatGPT","Codex","Spotify","Volume","Controller","Thermal"};
}
class Signal {
    public string id="",app="",channel="",title="",body="",label="",code="";
    public bool call,missed,urgent,privateData,priority;
    public int zone=7,pattern=1,mode=1,seconds=5,power=100,rank=1,job;
    public Color color=Ink.Hex("89B9FF");
    public DateTime stamp,created;
    public bool Active(DateTime now){return (now-stamp).TotalSeconds<seconds;}
    public string Key{get{return channel+"\n"+title+"\n"+body+"\n"+label;}}
    public static string Clean(string x){
        return new string((x??"").Take(180).Where(c=>!Char.IsControl(c)&&Char.GetUnicodeCategory(c)!=System.Globalization.UnicodeCategory.Format).ToArray()).Trim();
    }
    public static Signal Local(string app,string label,string color,int pattern=3){
        return new Signal{app=app,channel=app,label=label,color=Ink.Hex(color),pattern=pattern};
    }
    public static Signal Toast(string id,string app,string aid,string title,string body){
        var n=new Signal{id=id,app=Clean(app),title=Clean(title),body=Clean(body),privateData=true,label="New notification"};
        if(n.app=="")n.app="Windows";
        string source=(app+" "+aid).ToLowerInvariant(),content=(n.title+" "+n.body).ToLowerInvariant();
        bool wa=source.Contains("whatsapp"),teams=source.Contains("teams"),mail=source.Contains("outlook")||source.Contains("windowscommunicationsapps")||source.Contains("mail");
        bool gmail=source.Contains("gmail")||source.Contains("mail.google.com")||Regex.IsMatch(content,@"\bmail\.google\.com\b");
        n.channel=wa?"WhatsApp":teams?"Teams":gmail?"Gmail":source.Contains("calendar")?"Calendar":mail?"Outlook":source.Contains("windows")||source.Contains("securityhealth")?"Windows":"Other apps";
        if(wa||teams){
            n.missed=Regex.IsMatch(content,@"\bmissed (?:voice |audio |video )?call\b");
            n.call=!n.missed&&Regex.IsMatch(content,@"\bincoming (?:whatsapp |teams )?(?:voice |video |audio )?call\b|\bis calling (?:you|from)\b|\bcalling you\b|^.{0,60}\bis calling\s*$|\bincoming group call\b");
            n.label=n.missed?"Missed call":n.call?"Incoming "+(content.Contains("video")?"video ":"")+"call":"New message";
            n.color=Ink.Hex(wa?"47E5A2":"B399FF");n.job=wa?1:3;
            if(n.call||n.missed)n.channel+=" calls";
            if(n.call){n.pattern=2;n.urgent=true;n.rank=5;n.mode=2;n.seconds=30;}
            if(n.missed)n.rank=3;
        }else if(n.channel=="Calendar"||Regex.IsMatch(content,@"\b(meeting reminder|meeting starts in)\b")){
            n.channel="Calendar";n.label="Meeting reminder";n.color=Ink.Hex("FFB04F");n.job=3;
        }else if(gmail||mail){
            n.job=3;n.label="New email";n.color=Ink.Hex(gmail?"FF5966":"52B5FF");n.pattern=3;
        }else if(Regex.IsMatch(content,@"\b(download complete[d]?|finished downloading|download finished)\b")){
            n.channel="Downloads";n.label="Download complete";n.color=Ink.Hex("54DDEC");n.pattern=3;
        }else if(n.channel=="Windows"&&Regex.IsMatch(content,@"\b(critical|warning|threat detected|action required)\b")){
            n.urgent=true;n.rank=4;n.label="Windows warning";n.mode=2;n.color=Ink.Hex("FF637C");
        }
        return n;
    }
}
class Inbox {
    public List<Signal> pending=new List<Signal>(),marks=new List<Signal>();
    public List<string> history=new List<string>();
    public SortedSet<string> apps=new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
    public Signal current;
    public int skipped;
    Dictionary<string,DateTime> duplicates=new Dictionary<string,DateTime>();
    public void Reset(){current=null;pending.Clear();marks.Clear();history.Clear();duplicates.Clear();apps.Clear();skipped=0;}
    public void Clear(){current=null;pending.Clear();marks.Clear();skipped=0;}
    public void Dismiss(string id){
        marks.RemoveAll(x=>x.id==id);pending.RemoveAll(x=>x.id==id);
        if(current!=null&&current.id==id)current=null;
    }
    public void Tick(DateTime now){
        if(current!=null&&!current.Active(now))current=null;
        pending.RemoveAll(x=>(now-x.created).TotalSeconds>45);
        if(current==null&&pending.Count>0){current=pending[0];pending.RemoveAt(0);current.stamp=now;}
    }
    public static SignalRule Pick(Options o,Signal x,int context,bool night){
        var rules=o.routes.Where(r=>r.app==x.channel||r.app==x.app||r.app=="*"+x.app||
            (x.channel.EndsWith(" calls")&&x.channel==r.app+" calls"));
        return rules.Where(r=>r.context==0||r.context==context||night&&r.context==5)
            .OrderByDescending(r=>(r.context==0?0:r.context==context?8:4)+(r.app=="*"+x.app?3:r.app==x.channel?2:1)).FirstOrDefault();
    }
    public bool Receive(Options o,Signal x,DateTime now,int context,bool night){
        if(o.privacy||o.quietNow)return false;
        var rule=Pick(o,x,context,night);
        if(rule!=null&&rule.mode==4)return false;
        x.priority=x.privateData&&o.priorityNames.Split(new[]{',','\r','\n'},StringSplitOptions.RemoveEmptyEntries)
            .Any(t=>t.Trim().Length>0&&x.title.IndexOf(t.Trim(),StringComparison.OrdinalIgnoreCase)>=0);
        if(x.priority){x.rank=Math.Max(3,x.rank);x.pattern=5;}
        string hash=x.Key.GetHashCode().ToString();
        DateTime prev;if(duplicates.TryGetValue(hash,out prev)&&(now-prev).TotalSeconds<4&&!x.call)return false;
        if(duplicates.Count>=120)duplicates.Clear();duplicates[hash]=now;
        if(x.privateData&&(!o.peekText||context==4)){x.title=x.body="";}
        if(context==1&&o.quietGames&&!x.urgent){x.mode=3;x.zone=1;}
        if(context==3&&o.quietVideo&&!x.urgent&&!x.priority)x.mode=4;
        if(context==4&&!x.urgent&&!x.priority)x.mode=3;
        if(rule!=null){
            if(rule.mode!=0)x.mode=rule.mode;
            if(rule.hex!="")x.color=Ink.Hex(rule.hex);
            if(rule.pattern!=0)x.pattern=rule.pattern;
            if(rule.zone!=0)x.zone=rule.zone;else if(rule.mode==2)x.zone=7;
            if(rule.seconds!=0)x.seconds=rule.seconds;
            x.power=rule.power;
        }
        if(x.mode==3&&x.job!=0&&o.smartRing&&(rule==null||rule.zone==0)){
            int i=Array.IndexOf(o.segments,x.job);if(i>=0)x.zone=i+1;
        }
        x.created=now;
        if(o.keepRecent){
            history.Insert(0,now.ToLocalTime().ToString("HH:mm:ss")+"     "+x.app+"     "+x.label);
            if(history.Count>50)history.RemoveAt(50);
        }
        if(x.mode>=3)skipped++;
        if(x.mode==4)return false;
        if(x.missed||x.job!=0&&x.mode==3&&x.privateData&&x.id.StartsWith("win/")||x.code=="Approval"||x.code=="Input"){
            marks.RemoveAll(v=>v.id==x.id);marks.Add(x);if(marks.Count>40)marks.RemoveAt(0);
        }
        Tick(now);
        if(current==null||x.rank>current.rank||x.call){
            if(current!=null&&!current.call&&pending.Count<8)pending.Add(current);
            current=x;x.stamp=now;
        }else pending.Add(x);
        pending=pending.OrderByDescending(t=>t.rank).ThenBy(t=>t.created).Take(8).ToList();
        return true;
    }
}
// Enumerate the current toast snapshot. A desktop process can lack the identity needed for change callbacks.
class WindowsInbox {
    public string status="Windows access off";
    public bool busy;
    public int generation;
    Dictionary<string,long> last;
    DateTime start=DateTime.UtcNow;
    public void Reset(){generation++;last=null;start=DateTime.UtcNow;}
    public static async Task<UserNotificationListenerAccessStatus> Ask(){
        var op=UserNotificationListener.Current.RequestAccessAsync();
        try{while(op.Status==Windows.Foundation.AsyncStatus.Started)await Task.Delay(100);return op.GetResults();}
        finally{op.Close();}
    }
    public class Snapshot {
        public Dictionary<string,long> ids=new Dictionary<string,long>();
        public List<Signal> items=new List<Signal>();
        public bool allowed;
    }
    public static async Task<Snapshot> Read(Dictionary<string,long> before,DateTime start){
        var res=new Snapshot();
        var listener=UserNotificationListener.Current;
        if(listener.GetAccessStatus()!=UserNotificationListenerAccessStatus.Allowed)return res;
        var all=await Player.Result(listener.GetNotificationsAsync(NotificationKinds.Toast)).ConfigureAwait(false);
        res.allowed=true;
        foreach(var toast in all)try{
            string id="win/"+toast.Id;DateTime created=toast.CreationTime.UtcDateTime;
            res.ids[id]=created.Ticks;
            long stamp;
            if(created<start||before!=null&&before.TryGetValue(id,out stamp)&&stamp==created.Ticks)continue;
            string app="",aid="";
            try{aid=toast.AppInfo.AppUserModelId;app=toast.AppInfo.DisplayInfo.DisplayName;}catch{}
            if((app+" "+aid).IndexOf("Underbar",StringComparison.OrdinalIgnoreCase)>=0)continue;
            var visual=toast.Notification.Visual;
            var binding=visual.GetBinding(KnownNotificationBindings.ToastGeneric)??visual.Bindings.FirstOrDefault();
            string[] lines=binding==null?new string[0]:binding.GetTextElements().Select(t=>t.Text).Where(t=>!String.IsNullOrWhiteSpace(t)).Take(3).ToArray();
            var x=Signal.Toast(id,app,aid,lines.FirstOrDefault(),String.Join("  ",lines.Skip(1)));
            x.created=created;res.items.Add(x);
        }catch{}
        return res;
    }
    public void Apply(Snapshot result,Inbox box,Action<Signal> deliver){
        if(!result.allowed){status="Access unavailable / reconnect";box.Reset();Reset();return;}
        if(last!=null)foreach(var old in last)if(!result.ids.ContainsKey(old.Key)||result.ids[old.Key]!=old.Value)box.Dismiss(old.Key);
        last=result.ids;
        foreach(var item in result.items.OrderBy(x=>x.created)){
            if(box.apps.Count<80)box.apps.Add(item.app);deliver(item);
        }
        status="Windows connected";
    }
    public async Task Poll(Inbox box,Action<Signal> deliver){
        if(busy)return;busy=true;int seq=generation;
        try{
            var prior=last;DateTime since=start;
            var r=await Task.Run(()=>Read(prior,since));
            if(seq==generation)Apply(r,box,deliver);
        }catch(Exception ex){if(seq==generation)status="Windows / "+ex.GetBaseException().HResult.ToString("X8");}
        finally{busy=false;}
    }
}
