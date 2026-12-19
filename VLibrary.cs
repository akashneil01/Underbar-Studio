using System;
using System.Drawing;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows.Forms;
using System.Web.Script.Serialization;
using System.Globalization;
class ThemePack8 {
    public int format=8,finish,light,intensity,skin;
    public int[] segments;
    public Board canvas;
    public static ThemePack8 Create(Options o){
        var b=Board.Clone(o.boards[o.layout]);b.wall="";
        return new ThemePack8{finish=o.finish,light=o.ambience,intensity=o.intensity,skin=o.skin,segments=o.segments.ToArray(),canvas=b};
    }
    public static ThemePack8 Parse(string raw){
        if(raw==null||raw.Length>256000)throw new InvalidDataException("The theme file is too large.");
        var t=new JavaScriptSerializer{RecursionLimit=16}.Deserialize<ThemePack8>(raw);
        if(t==null||t.format!=8||t.canvas==null||t.canvas.items==null||t.canvas.items.Count>48||t.canvas.items.Any(i=>i==null)||
            t.finish<0||t.finish>6||t.skin<0||t.skin>=Options.skins.Length||t.light<0||t.light>8||t.intensity<0||t.intensity>2||
            t.segments==null||t.segments.Length!=6||t.segments.Any(z=>z<0||z>9))throw new InvalidDataException("Select a valid Studio 8 theme.");
        t.canvas.wall="";t.canvas.Validate();t.canvas.name=Signal.Clean(t.canvas.name);
        foreach(var m in t.canvas.items){m.label=Signal.Clean(m.label);m.font=Signal.Clean(m.font);}
        return t;
    }
}
partial class Studio {
    static string Vault{get{return Path.Combine(Options.Folder,"Rollback");}}
    void ManageVersion(bool history){
        if(test)return;
        if(!history){
            string path=Pick("Underbar installer|*.exe");if(path==null)return;
            if(!LocalPath(path))throw new IOException("Choose a local setup file.");
            var v=FileVersionInfo.GetVersionInfo(path);
            if(v.FileMajorPart<8||!(v.FileDescription??"").Contains("Underbar Studio")||!(v.FileDescription??"").Contains("Setup"))throw new IOException("Select an Underbar Studio 8 or later installer.");
            if(MessageBox.Show(this,"Only continue if you trust this local installer. The displayed version does not authenticate its publisher.\n\n"+path+"\nVersion "+v.FileVersion+"\n\nOpen its update prompt?","Local update",MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
            Process.Start(new ProcessStartInfo(path){UseShellExecute=true});return;
        }
        if(!Directory.Exists(Vault)){Notice("No saved versions on this PC yet.");return;}
        var popup=new ContextMenuStrip();
        foreach(var path in Directory.GetDirectories(Vault).OrderByDescending(z=>z).Take(12)){
            string folder=Path.GetFileName(path);string exe=Path.Combine(path,"UnderbarStudio.exe");
            if(!File.Exists(exe)||!System.Text.RegularExpressions.Regex.IsMatch(folder,@"^\d{8}-\d{6}$"))continue;
            var v=FileVersionInfo.GetVersionInfo(exe);
            if(v.FileMajorPart<7)continue;
            popup.Items.Add("Restore   "+v.FileVersion+"     /     "+folder,null,(a,e)=>Safe(()=>{
                string manager=Path.Combine(Application.StartupPath,"Setup.exe");
                if(!File.Exists(manager))throw new IOException("Version recovery is available in the installed app.");
                Process.Start(manager,"--restore-local "+folder);
            }));
        }
        if(popup.Items.Count==0)popup.Items.Add("No eligible backups");
        popup.Closed+=(a,e)=>BeginInvoke(new Action(()=>popup.Dispose()));popup.Show(Cursor.Position);
    }
    void RestoreEight(){
        string path=Options.file+".bak";if(!File.Exists(path)){Notice("No prior settings available yet.");return;}
        var next=Options.RecoverSettings(path);if(next==null)throw new IOException("The previous settings could not be loaded.");
        if(MessageBox.Show(this,"Return to your last saved configuration? This also resets the active timer.","Previous settings",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        next.listenWindows&=o.listenWindows;next.peekText&=o.peekText;next.keepRecent&=o.keepRecent;
        next.privacy|=o.privacy;next.liveLimits&=o.liveLimits;next.usage&=o.usage;next.watchUI&=o.watchUI;next.webAI&=o.webAI;
        remote.Stop();ClearPrivate();ForgetAI();o=next;render.opt=o;clock.Reset(o.minutes,false);KeysOn();Remind();SavePage();
    }
    void CompareRuns(){
        var rows=RunLog.History().Where(q=>q.count>0).Reverse().ToList();
        if(rows.Count<2){Notice("Play two sessions to compare their readings.");return;}
        using(var f=new Form{Text="Compare game sessions",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(920,496),BackColor=Ink.bg,ForeColor=Ink.text}){
            var combos=new ComboBox[2];
            for(int i=0;i<2;i++){
                var c=combos[i]=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Ink.card,ForeColor=Ink.text,Font=new Font("Segoe UI",11),FlatStyle=FlatStyle.Flat};
                c.SetBounds(32+i*445,26,417,35);c.Items.AddRange(rows.Select(x=>x.name+"     "+x.when.ToString("dd MMM yy   HH:mm")).ToArray());f.Controls.Add(c);
                c.SelectedIndex=i==0?0:Math.Max(1,rows.FindIndex(1,x=>x.name==rows[0].name));
                c.SelectedIndexChanged+=(a,e)=>f.Invalidate();
            }
            f.Paint+=(a,e)=>{
                var left=rows[combos[0].SelectedIndex];var right=rows[combos[1].SelectedIndex];
                Func<RunLog,double[]> val=r=>new[]{(double)r.Average,r.low,r.tiny,r.Consistency(),r.peak,r.measured>0?r.watts:-1,r.Efficiency(),r.measured>0?r.wh:-1};
                var v1=val(left);var v2=val(right);var g=e.Graphics;
                var labels=new[]{"Average FPS","1% low  ·  worst window","0.1% low  ·  worst window","Pacing score","Peak GPU °C","Mean GPU watts","FPS per GPU watt","GPU energy Wh"};
                for(int i=0;i<labels.Length;i++){
                    int y=98+i*46;string fmt=i==6?"0.000":i==5||i==7?"0.0":"0";
                    Ink.Draw(g,labels[i],38,y,300,17,Ink.muted);
                    Ink.Draw(g,v1[i]<0?"—":v1[i].ToString(fmt),370,y,142,20,Ink.green);
                    Ink.Draw(g,v2[i]<0?"—":v2[i].ToString(fmt),551,y,142,20,Ink.text);
                    Ink.Draw(g,v1[i]<0||v2[i]<0?"—":(v1[i]>=v2[i]?"+":"")+(v1[i]-v2[i]).ToString(fmt),736,y,145,18,Ink.accent);
                }
                Ink.Draw(g,"Compare similar settings and durations. Delta is the first session minus the second.",35,461,851,15,Ink.muted);
            };f.ShowDialog(this);
        }
    }
    static Board Starter(int which){
        string[] tones={"FF764A","70DBFF","C4FA7D","E0AAFF"};
        var fields=new[]{new[]{7,8,22,59,60},new[]{52,53,58,31,69},new[]{66,12,65,16,32},new[]{12,0,2,67,68}}[which];
        var c=tones[which];
        var b=new Board{name=new[]{"Pit lane","AI shift","Match day","After hours"}[which],back=new[]{"180E0C","08131B","081614","121020"}[which]};
        b.items.Clear();
        b.items.Add(new Block{x=20,y=20,w=770,h=440,size=191,metric=fields[0],label=which==1?"USAGE LEFT":"",kind=which==1?2:0,color=c});
        for(int i=1;i<5;i++){
            var k=fields[i];
            b.items.Add(new Block{x=810+550*((i-1)%2),y=20+230*((i-1)/2),w=530,h=210,size=82,metric=k,color=c,
                kind=k==8||k==22||k==59||k==65||k==53||k==32||k==0||k==2?1:0});
        }
        return b;
    }
    void AddStarter(int k){
        if(o.boards.Count>=32)throw new IOException("The collection has 32 canvases.");
        o.boards.Add(Starter(k));o.layout=o.boards.Count-1;
        o.SetPin(17,0,DateTime.UtcNow);SavePage();
    }
    void Collection(){
        ChooseMenu("Canvas to share",o.boards.Select(z=>z.name).ToArray(),o.layout,0,0,255,i=>o.layout=i);
        Btn("Export theme pack",1,0,()=>{
            string path=Pick("Underbar theme|*.underbar",true);if(path==null)return;
            File.WriteAllText(path,new JavaScriptSerializer().Serialize(ThemePack8.Create(o)));Notice("Saved "+Path.GetFileName(path));
        },true);
        Btn("Import theme pack",2,0,()=>{
            if(o.boards.Count>=32)throw new IOException("The collection has 32 canvases.");
            string path=Pick("Underbar theme|*.underbar");if(path==null)return;
            var t=ThemePack8.Parse(Feeds.Text(path,256000));
            if(MessageBox.Show(this,"Add "+t.canvas.name+" and use this palette and zone map? Screen sampling stays off for imported packs.","Import theme",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
            o.boards.Add(t.canvas);o.skin=t.skin;o.finish=t.finish;o.segments=t.segments;o.intensity=t.intensity;o.ambience=t.light==2?0:t.light;
            o.layout=o.boards.Count-1;o.SetPin(17,0,DateTime.UtcNow);SavePage();
        });
        Btn("Edit selected",3,0,Design);
        Btn("Duplicate canvas",0,1,()=>NewBoard(true));Btn("New canvas",1,1,()=>NewBoard(false));
        Btn("Pin selected",2,1,()=>Pin(17));Btn("Classic themes",3,1,()=>Page(6));
        for(int k=0;k<4;k++){int index=k;Btn("+   "+Starter(k).name,k,2,()=>AddStarter(index));}
    }
}

