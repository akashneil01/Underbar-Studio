using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Globalization;
using System.Runtime.InteropServices;
partial class Studio {

    void Choices(string title,int col,int row,int[] vals,int current,Action<int> set){
        ChooseMenu(title,vals.Select(x=>x==0?"Off":x.ToString()).ToArray(),Math.Max(0,Array.IndexOf(vals,current)),col*265,63*row,257,n=>set(vals[n]));
    }
    void Source(string filter,Action<string> set){string p=Pick(filter);if(p!=null){set(p);ticks=0;Change();Notice(Path.GetFileName(p)+" linked.");}}
    void OpenData(){Directory.CreateDirectory(Options.Folder);Process.Start("explorer.exe","\""+Options.Folder+"\"");}
    void Guide(){var p=Path.Combine(Application.StartupPath,"Guide.txt");if(File.Exists(p))Process.Start("notepad.exe","\""+p+"\"");else Notice("Keep Guide.txt beside the executable.");}
    void NewBoard(bool duplicate){
        if(o.boards.Count>=32){Notice("Up to 32 layouts.");return;}
        var b=duplicate?Board.Clone(o.boards[o.layout]):new Board();var name=Ask("Canvas","Choose a unique name",duplicate?b.name+" copy":"Layout "+(o.boards.Count+1));
        if(String.IsNullOrWhiteSpace(name))return;b.name=name;o.boards.Add(b);o.SetPin(17,0,DateTime.UtcNow);o.layout=o.boards.Count-1;SavePage();
    }
    void Config(bool full,bool import){
        var path=Pick(full?"Studio settings|*.json":"Underbar theme|*.json",!import);if(path==null)return;
        var js=new JavaScriptSerializer();
        if(!import){
            var copy=Board.Clone(o);if(!full){copy.boards=new List<Board>{copy.boards[copy.layout]};copy.layout=0;}
            if(full)File.WriteAllText(path,js.Serialize(copy));
            else File.WriteAllText(path,js.Serialize(new ThemeFile{canvas=copy.boards[0],style=o.skin,palette=o.palette,mode=o.colourMode,effect=o.effect}));
            Notice("Saved "+Path.GetFileName(path));return;
        }
        var text=Feeds.Text(path,2000000);
        if(full){
            if(!text.Contains("\"boards\""))throw new InvalidDataException("Choose an Underbar settings backup.");
            var nextOptions=js.Deserialize<Options>(text).Validate();
            if(MessageBox.Show(this,"Restore this local settings file? Timers reset. Network, screen sampling, audio analysis and hotkeys will be off until you re-enable them.","Restore",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
            nextOptions.cricket=nextOptions.moreAssistants=nextOptions.listenWindows=nextOptions.keepRecent=nextOptions.peekText=nextOptions.liveLimits=nextOptions.watchUI=nextOptions.groove=nextOptions.webAI=nextOptions.usage=nextOptions.react=nextOptions.weather=nextOptions.feed=nextOptions.shortcuts=nextOptions.pulse=nextOptions.autoUSB=false;
            nextOptions.linkedFeed=nextOptions.ping="";if(nextOptions.ambience==2)nextOptions.ambience=0;foreach(var preset in nextOptions.presets)if(preset.light==2)preset.light=0;if(nextOptions.effect==10)nextOptions.effect=0;remote.Stop();
            foreach(var b in nextOptions.boards)if(!LocalPath(b.wall))b.wall="";
            ClearPrivate();ForgetAI();o=nextOptions;render.opt=o;clock.Reset(o.minutes,false);Remind();KeysOn();ticks=0;
        }else{
            var t=js.Deserialize<ThemeFile>(text);if(t==null||t.canvas==null||o.boards.Count>=32)throw new InvalidDataException("Choose an exported canvas. Up to 32 are supported.");
            t.canvas.Validate();if(!LocalPath(t.canvas.wall))t.canvas.wall="";
            o.boards.Add(t.canvas);o.layout=o.boards.Count-1;o.SetPin(17,0,DateTime.UtcNow);o.skin=t.style;o.palette=t.palette;o.colourMode=t.mode;if(t.effect!=10)o.effect=t.effect;
        }
        SavePage();
    }
    static bool LocalPath(string path){return !String.IsNullOrEmpty(path)&&path.Length>=3&&path[1]==':'&&path[2]=='\\'&&File.Exists(path);}
    class ThemeFile{public Board canvas;public int style,palette,mode,effect;}
    void Startup(bool on){
        string path=StartPath;
        if(on)Shortcut.Make(path,Application.ExecutablePath,"--tray");else if(File.Exists(path))File.Delete(path);
        Notice(on?"Underbar will start in the tray when you sign in.":"Sign-in shortcut removed.");
    }
    void UpdateInfo(){
        if(info==null)return;
        if(page==17)info.Text=(o.privacy?"Privacy mode":o.quietNow?"Do not disturb":winBox.status)+"   /   "+box.skipped+" quiet   /   "+box.marks.Count+" marked";
        if(page==16)info.Text=o.privacy?"Privacy mode":!o.alerts?"Alerts disabled":(o.watchUI?uiStatus:"App status reader off")+"    /    "+(d.alert.source==""?"No alerts yet":d.alert.source+"   "+d.alert.Title+"   "+d.alert.stamp.ToLocalTime().ToString("HH:mm"));
        if(page==8)info.Text=(Dancing?"Groove active":o.groove?(o.effect==0||o.effect==7||o.ledPower==0?"LEDs disabled":"Waiting for Spotify"):"Groove off")+"   /   "+d.sample.status+"    /    "+d.audio+"    /    "+(d.vol<0?"—":d.vol+"%")+"      •      "+(String.IsNullOrEmpty(o.lyrics)?"No lyrics folder":d.line!=""?"Synced lyrics":"No time-matched lyric");
        if(page==13)info.Text=link.Text+"      •      "+(edge==null?"LED preview":edge.status)+"      •      "+fpsState+Environment.NewLine+
            "CPU "+stats.cpu+"%     /     GPU "+stats.gpu+"%     /     "+(GameFrames.Installed?"PresentMon installed":"No NVIDIA PresentMon")+"     /     "+d.sample.status+Environment.NewLine+
            d.linkStatus+"     /     "+(o.weather?d.weather:"Weather off")+"     /     "+d.bluetooth+"     /     "+(d.ssd<0?"No drive temperature":d.ssd+" °C drive");
    }
}
