using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using System.Collections.Generic;

partial class Studio {
    int inboxPanel;
    string editApp="WhatsApp";
    int editContext;
    SignalRule draft;
    void ShowInbox(int n){inboxPanel=n;Page(17);}
    void InboxPage(){
        var nav=new[]{"Overview","Rules","Zones","Sources","Recent"};
        for(int i=0;i<nav.Length;i++){
            int n=i;
            var t=ButtonAt(body,nav[i],i*144,0,136,39,inboxPanel==i?1:0,()=>ShowInbox(n));
            if(i==inboxPanel)t.accent=Ink.Hex("FFB56F");
        }
        ButtonAt(body,"Test alert",727,0,154,39,0,Examples);
        ButtonAt(body,"Clear alerts",890,0,163,39,0,ClearInbox);
        if(inboxPanel==0){
            ButtonAt(body,o.listenWindows?"Disconnect Windows":"Connect Windows",0,57,251,50,1,AccessWindows);
            Switch(body,"Message previews",264,60,252,o.peekText,v=>{o.peekText=v;ClearPrivate();});
            Switch(body,"Do not disturb",529,60,252,o.quietNow,v=>{o.quietNow=v;ClearPrivate();});
            Switch(body,"Status zones",794,60,259,o.smartRing,v=>o.smartRing=v);
            Switch(body,"Quiet games",0,128,251,o.quietGames,v=>o.quietGames=v);
            Switch(body,"Quiet video",264,128,252,o.quietVideo,v=>o.quietVideo=v);
            info=LabelAt(body,"",538,123,513,55,15,Ink.green);
        }else if(inboxPanel==1){
            var apps=SignalRule.channels.Concat(box.apps.Select(s=>"*"+s)).Concat(o.routes.Select(r=>r.app)).Distinct().ToList();
            if(!apps.Contains(editApp)){editApp=apps[0];draft=null;}
            var existing=o.routes.FirstOrDefault(r=>r.app==editApp&&r.context==editContext);
            if(draft==null)draft=existing==null?new SignalRule{app=editApp,context=editContext}:Board.Clone(existing);
            ChooseMenu("Application",apps.Select(x=>x.StartsWith("*")?"App · "+x.Substring(1):x).ToArray(),apps.IndexOf(editApp),0,49,212,n=>{editApp=apps[n];draft=null;Page(17);});
            ChooseMenu("When",SignalRule.contexts,editContext,219,49,160,n=>{editContext=n;draft=null;Page(17);});
            ChooseMenu("Show",SignalRule.modes,draft.mode,387,49,161,n=>draft.mode=n);
            ChooseMenu("Lighting",SignalRule.patterns,draft.pattern,556,49,156,n=>draft.pattern=n);
            ChooseMenu("Segment",SignalRule.zones,draft.zone,720,49,172,n=>draft.zone=n);
            ButtonAt(body,existing==null?"Save rule":"Update rule",900,53,153,51,1,()=>{
                if(existing!=null)o.routes.Remove(existing);
                o.routes.Insert(0,Board.Clone(draft));draft=null;SavePage();Notice("Saved "+editApp+" / "+SignalRule.contexts[editContext]);
            });
            var seconds=new[]{0,3,5,8,10,15,20,30,45,60,draft.seconds}.Distinct().OrderBy(i=>i).ToArray();
            var power=new[]{0,10,25,50,75,100,draft.power}.Distinct().OrderBy(i=>i).ToArray();
            ChooseMenu("Duration",seconds.Select(x=>x==0?"Default":x+" sec").ToArray(),Array.IndexOf(seconds,draft.seconds),0,121,153,n=>draft.seconds=seconds[n]);
            ChooseMenu("LED brightness cap",power.Select(x=>x+"%").ToArray(),Array.IndexOf(power,draft.power),161,121,160,n=>draft.power=power[n]);
            var color=ButtonAt(body,draft.hex==""?"Pick colour":"#"+draft.hex,329,126,160,50,8,()=>{
                using(var dlg=new ColorDialog{FullOpen=true,Color=draft.hex==""?Ink.green:Ink.Hex(draft.hex)})
                    if(dlg.ShowDialog(this)==DialogResult.OK){draft.hex=(dlg.Color.ToArgb()&0xffffff).ToString("X6");Page(17);}
            });
            color.accent=draft.hex==""?Ink.green:Ink.Hex(draft.hex);
            ButtonAt(body,"Priority senders",497,126,187,50,0,()=>{
                var text=Ask("Priority senders","Comma-separated matches in the notification title. Saved locally in your settings.",o.priorityNames);
                if(text!=null){o.priorityNames=text;Change();}
            });
            ButtonAt(body,"Saved ("+o.routes.Count+")",692,126,200,50,0,()=>{
                var list=new ContextMenuStrip();
                if(o.routes.Count==0)list.Items.Add("No saved rules");
                foreach(var rule in o.routes)list.Items.Add(rule.app+"   /   "+SignalRule.contexts[rule.context]+"   /   "+SignalRule.modes[rule.mode],null,(a,e)=>{editApp=rule.app;editContext=rule.context;draft=null;Page(17);});
                list.Closed+=(a,e)=>BeginInvoke(new Action(()=>list.Dispose()));list.Show(Cursor.Position);
            });
            ButtonAt(body,"Reset rule",900,126,153,50,0,()=>{o.routes.Remove(existing);draft=null;SavePage();});
        }else if(inboxPanel==2){
            for(int j=0;j<6;j++){
                int k=j;
                ChooseMenu(SignalRule.zones[k+1],SignalRule.jobs,o.segments[k],266*(j%3),50+68*(j/3),256,n=>o.segments[k]=n);
            }
            Switch(body,"Keep missed alerts",798,59,255,o.stickRing,v=>o.stickRing=v);
            Switch(body,"Dim 10 pm to 7 am",798,127,255,o.nightRing,v=>o.nightRing=v);
        }else if(inboxPanel==3){
            Switch(body,"Mic & camera",0,58,252,o.ioRing,v=>o.ioRing=v);
            Switch(body,"Volume changes",265,58,252,o.volumeRing,v=>o.volumeRing=v);
            Switch(body,"Device batteries",530,58,252,o.deviceRing&&o.devices,v=>{o.deviceRing=v;if(v)o.devices=true;});
            Switch(body,"Internet status",795,58,258,o.netRing,v=>{o.netRing=v;online=null;});
            Switch(body,"Steam progress",0,126,252,o.steamRing,v=>{o.steamRing=v;steamActive.Clear();steamPct=-1;});
            Switch(body,"Resolve progress",265,126,252,o.renderRing,v=>o.renderRing=v);
            ButtonAt(body,"Resolve script",530,126,252,43,0,InstallRender);
            ButtonAt(body,o.calendar==""?"Link calendar (.ics)":"Calendar options",795,126,258,43,0,()=>{
                var menu=new ContextMenuStrip();
                menu.Items.Add("Choose ICS file",null,(a,e)=>{Source("Calendar|*.ics",v=>{o.calendar=v;o.agendaRing=true;seenMeeting=DateTime.MinValue;});Page(17);});
                menu.Items.Add(o.agendaRing?"Turn off countdown":"Turn on countdown",null,(a,e)=>{o.agendaRing=!o.agendaRing;Change();});
                menu.Closed+=(a,e)=>BeginInvoke(new Action(()=>menu.Dispose()));menu.Show(Cursor.Position);
            });
        }else{
            Switch(body,"Keep recent activity",0,55,255,o.keepRecent,v=>{o.keepRecent=v;if(!v)box.history.Clear();BeginInvoke(new Action(()=>Page(17)));});
            ButtonAt(body,"Clear recent",0,118,255,47,0,()=>{box.history.Clear();Page(17);});
            var list=new ListBox{BackColor=Ink.card,ForeColor=Ink.text,BorderStyle=BorderStyle.None,Font=new Font("Segoe UI",11),IntegralHeight=false};
            list.SetBounds(270,50,781,133);body.Controls.Add(list);
            recentList=list;UpdateRecent();
        }
    }
    ListBox recentList;
    void UpdateRecent(){
        var list=recentList;if(list==null||list.IsDisposed)return;
        int pos=list.TopIndex;list.BeginUpdate();list.Items.Clear();
            list.Items.Add("   "+box.skipped+" quiet alerts    /    "+box.marks.Count+" marked    /    "+box.pending.Count+" queued");
            if(o.keepRecent)foreach(var item in box.history)list.Items.Add("   "+item);
            else list.Items.Add("   Recent activity is off. When enabled, up to 50 events stay in memory.");
            foreach(var group in box.marks.GroupBy(m=>m.app))list.Items.Insert(1,"   "+group.Key+"   /   "+group.Count()+" marked");
        if(pos>=0&&pos<list.Items.Count)list.TopIndex=pos;
        list.EndUpdate();
    }
    void InstallRender(){
        string dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Blackmagic Design\DaVinci Resolve\Support\Fusion\Scripts\Utility");
        string dest=Path.Combine(dir,"UnderbarRender.lua");
        if(File.Exists(dest)&&MessageBox.Show(this,"Replace the existing UnderbarRender script?","Resolve",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        Safe(()=>{Directory.CreateDirectory(dir);File.Copy(Path.Combine(Application.StartupPath,"UnderbarRender.lua"),dest,true);
            o.renderRing=true;SavePage();Notice("Restart Resolve. During a render choose Workspace > Scripts > UnderbarRender.",12);});
    }
    void Examples(){
        var menu=new ContextMenuStrip();
        foreach(var x in new[]{Signal.Toast("demo/1","WhatsApp","","Alex","Incoming voice call"),Signal.Toast("demo/2","WhatsApp","","Alex","Missed video call"),
            Signal.Toast("demo/3","WhatsApp","","Alex","Meet at seven?"),Signal.Toast("demo/4","Outlook","","Studio","Your weekly digest"),
            Signal.Toast("demo/5","Gmail","","Taylor","Project update"),Signal.Toast("demo/6","Teams","","Design team","Incoming video call"),
            Signal.Toast("demo/7","Windows Security","","Warning","Review security settings"),Signal.Local("Battery","Controller low","FFCB51"),
            Signal.Local("Steam","Download complete","4EEACE"),Signal.Local("Resolve","Render complete","47E2AC"),Signal.Local("Calendar","Meeting in 10 min","FFBD54")}){
            menu.Items.Add(x.app+"   /   "+x.label,null,(a,e)=>{
                if(o.privacy||o.quietNow){Notice("Disable privacy and Do not disturb to test.");return;}
                if(box.current!=null&&box.current.id.StartsWith("demo/"))box.Dismiss(box.current.id);
                if(x.id=="")x.id="demo/"+x.app;
                x.seconds=5;Receive(x);Frame();Notice("Test sent through saved rules. Clear alerts removes indicators on Underbar only.");
            });
        }
        menu.Closed+=(a,e)=>BeginInvoke(new Action(()=>menu.Dispose()));menu.Show(Cursor.Position);
    }
}

