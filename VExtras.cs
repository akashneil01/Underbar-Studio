using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Windows.Forms;

partial class Options {
    public bool moreAssistants=false,cricket=false;
}
class CricketUpdate {
    public string team,score,overs;
    public DateTime received;
    public bool Fresh(DateTime now){return now>=received&&(now-received).TotalMinutes<5;}
    public static CricketUpdate Read(string app,string title,string body,DateTime now){
        string text=Signal.Clean(title)+" "+Signal.Clean(body);
        if(!Regex.IsMatch(app+" "+text,@"\b(?:cricbuzz|espncricinfo|cricket|IPL|cricinfo|crictracker)\b",RegexOptions.IgnoreCase))return null;
        var m=Regex.Match(text,@"\b([A-Z]{2,6})\s*[:\-]?\s*(\d{1,3})\s*[/\-]\s*(10|[0-9])\b");
        if(!m.Success)return null;
        var ov=Regex.Match(text.Substring(m.Index+m.Length),@"^\s*[\(\[]?\s*(\d{1,3}(?:\.[0-5])?)\s*(?:overs?|ov\b|\))",RegexOptions.IgnoreCase);
        return new CricketUpdate{team=m.Groups[1].Value,score=m.Groups[2].Value+" / "+m.Groups[3].Value,received=now,
            overs=ov.Success?"   "+ov.Groups[1].Value+" overs":""};
    }
}
// Count newly completed images in a user-selected export folder for this session only.
class ExportBatch:IDisposable {
    readonly FileSystemWatcher watcher;
    readonly HashSet<string> seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> pending=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public readonly int target;
    public volatile bool failed;
    public bool announced;
    public int count{get{return seen.Count;}}
    public int progress{get{return Math.Min(100,100*count/target);}}
    public ExportBatch(string folder,int n){
        target=Math.Max(1,Math.Min(10000,n));
        watcher=new FileSystemWatcher(folder){NotifyFilter=NotifyFilters.FileName,IncludeSubdirectories=false};
        watcher.Created+=(a,e)=>Queue(e.FullPath);
        watcher.Renamed+=(a,e)=>Queue(e.FullPath);
        watcher.Error+=(a,e)=>failed=true;
        watcher.EnableRaisingEvents=true;
    }
    public void Queue(string path){
        if(!Regex.IsMatch(path,@"\.(?:jpe?g|tiff?|png|webp|avif|heic|dng)$",RegexOptions.IgnoreCase))return;
        lock(pending){if(pending.Count<12000)pending.Add(path);else failed=true;}
    }
    public void Tick(){
        string[] list;lock(pending)list=pending.Take(120).ToArray();
        foreach(var path in list){
            if(count>=target)break;
            try{
                if(File.Exists(path)&&!seen.Contains(path)){
                    using(var handle=File.Open(path,FileMode.Open,FileAccess.Read,FileShare.None)){
                        if(handle.Length==0)continue;
                    }
                    seen.Add(path);
                }
                lock(pending)pending.Remove(path);
            }catch(IOException){}catch{failed=true;}
        }
        if(count>=target)watcher.EnableRaisingEvents=false;
    }
    public void Dispose(){watcher.Dispose();}
}
partial class Desk {
    public CricketUpdate matchUpdate;
    public int photos=-1;
    public string photoBatch="";
    public Dictionary<string,DateTime> updated=new Dictionary<string,DateTime>();
    public void TaskStatus(string app,string stage,DateTime now){
        if(String.IsNullOrEmpty(app))return;
        tasks[app]=stage;updated[app]=now;
    }
}
partial class Studio {
    ExportBatch batch;
    void StopBatch(){
        if(batch!=null){batch.Dispose();batch=null;}
        d.photoBatch="";d.photos=-1;
    }
    void PhotoMonitor(){
        if(batch!=null){StopBatch();Page(22);Frame();return;}
        if(o.privacy){Notice("Turn off privacy mode to track exports.");return;}
        using(var picker=new FolderBrowserDialog{Description="Choose the local destination for your next photo export. Only new images here will count."}){
            if(picker.ShowDialog(this)!=DialogResult.OK)return;
            string path=picker.SelectedPath;
            if(path.StartsWith(@"\\")||new DriveInfo(Path.GetPathRoot(path)).DriveType==DriveType.Network)throw new IOException("Choose a local folder.");
            string input=Ask("Photo batch","How many new files are you exporting? Start the export after saving this count.","20");int n;
            if(input==null)return;
            if(!int.TryParse(input,out n)||n<1||n>10000)throw new IOException("Enter 1 to 10000 files.");
            batch=new ExportBatch(path,n);CheckBatch();Pin(31);Page(22);
        }
    }
    void CheckBatch(){
        if(batch==null)return;
        if(o.privacy||locked||sleeping){StopBatch();return;}
        if(!batch.announced)batch.Tick();
        d.photos=batch.progress;
        d.photoBatch=batch.failed?"Check export folder":"Photos   "+batch.count+" / "+batch.target;
        if(d.photos>=100&&!batch.announced){
            batch.announced=true;Receive(Signal.Local("Photos","Export count reached","66EBAC"));
        }
    }
    void SportsSignal(Signal n){
        if(!o.cricket||!o.listenWindows||!n.id.StartsWith("win/")||d.meeting)return;
        var result=CricketUpdate.Read(n.app,n.title,n.body,DateTime.UtcNow);
        if(result!=null)d.matchUpdate=result;
    }
}
