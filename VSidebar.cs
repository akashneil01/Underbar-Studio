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

    int group;
    string[] menu={"Dashboards","Switching","Display","Timers","Lighting","Gaming","Themes","Designer","Sound","Automation","Sources","Remote","Settings","Diagnostics","AI & work","Startup","AI alerts","Notifications","Home","Design","Desk profiles","Atmosphere","Live feed","Health","Maintenance","Favourites","Insights","Collection"};
    string[] groups={"Essentials","Activity","Tools","Studio 8"};
    string[] captions={"","Switching rules","Picture & My mix","Focus & breaks","Edge & screen colours","Capture & detection","Visual styles","Custom canvases","Audio & artwork","Activity rules","Data connections","Phone controls","Preferences","Device health","Workspace automation","Standalone operation","Task notifications","Notifications & status lights","Overview","Visual families","Mode settings","Ring behaviour","Local integrations","Live diagnostics","Versions and backups","Pinned choices","Game history","Shared layouts"};
    string[] hints={"","","","","","","Choose a visual style. Select Spectrum cycle under Lighting for a full colour sweep.",
        "Edit live on the panel. Save a separate layout for each game, or export your canvas as a theme.",
        "Spotify groove follows the Windows output mix while Spotify plays. Choose a fallback effect under Lighting. Off stays off.",
        "Profiles use an executable, FPS target and dashboard or canvas name. Games take priority by default.",
        "Files stay on this PC. Weather uses Open-Meteo and CAMS. Ping sends a probe to your chosen host.",
        "Use a trusted private network. Your phone can control dashboards, music and timers. Stop to invalidate the code.",
        "Ctrl + Alt with Left / Right changes views, A enables Auto and U shows or hides the app.",
        "Studio waits for a free USB device. Automatic reconnect never stops another service.",
        "Refresh readings checks once. Live limits checks every 3 minutes during AI use. Browser titles is in AI alerts.",
        "Start with Windows enables sign-in, Auto and USB retry. The optional clock runs before sign-in and needs administrator approval.",
        "App status controls checks accessible AI buttons and status labels locally. For browser tabs enable Browser titles too.",
        "Windows access covers all apps. Rules filter locally. Preview text and recent activity are optional."};
    Tile earlier,later;
    Label heading,subhead,info;
    void Gallery(int dir){group=(group+dir+4)%4;Page(0);}
    void GalleryCards(){
        var extra=new[]{"Stereo VU meters","Spectrum & waveform","Resolve & Lightroom","Teams activity","Network & latency","Weather & calendar","Cores & batteries","Game recap","Elapsed time","Custom widgets","Frame times & clocks","Your watchlist","Browser media","Four time zones","ChatGPT limits & activity","Tasks, tokens & time","Pacing & efficiency","Stereo & output mix","Activity & resets","Art & clocks","Time & GPU energy","Battery reports","Loss & jitter","Score & exports"};
        var more=new[]{"\uE995","\uE9D9","\uE714","\uE716","\uE839","\uE787","\uE950","\uE9D2","\uE916","\uE943","\uE9D9","\uE9D2","\uE714","\uE774","\uE945","\uE821","\uE9D9","\uE7F6","\uE8FD","\uE790","\uE9D2","\uE772","\uE774","\uE8F2"};
        int[] all={0,4,1,22,23,5,2,3,8,9,18,15,10,11,20,12,13,14,17,21,16,19,6,7,24,25,26,27,28,29,30,31};
        for(int i=0;i<8&&group*8+i<Options.titles.Length;i++){
            int num=all[group*8+i];
            var t=cards[num]=ButtonAt(body,Options.titles[num],(i%4)*267,3+92*(i/4),255,83,3,()=>Pin(num),"Pin "+Options.titles[num]+" until Auto is enabled.");
            t.MouseUp+=(a,e)=>{if(e.Button==MouseButtons.Right)FaceOptions(num);};
            if(o.stars.Contains(num))t.Text="★ "+t.Text;t.glyph=num<8?icons[num]:more[num-8];t.hint=num<8?desc[num]:extra[num-8];t.accent=Ink.Hex(new[]{"79D4FF","73EAB3","CBADFF","FF9C91","C1A7FF","FFB18A","90BFFF","FFC66E"}[i]);
        }
    }
    void ChooseAll(){
        var popup=new ContextMenuStrip();
        for(int i=0;i<Options.titles.Length;i++){int n=i;popup.Items.Add(Options.titles[n],null,(a,e)=>Pin(n));}
        popup.Closed+=(a,e)=>BeginInvoke(new Action(()=>popup.Dispose()));popup.Show(Cursor.Position);
    }
    void Btn(string name,int col,int row,Action action,bool bright=false){
        ButtonAt(body,name,265*col,3+63*row,257,53,bright?1:0,()=>Safe(action));
    }
    void Toggle(string name,int col,int row,bool active,Action<bool> set){Switch(body,name,265*col,7+63*row,257,active,set);}
    void SavePage(){o.Validate();Change();Page(page);}
    void MorePage(int n){
        if(n>=18){EightPage(n);return;}
        if(n==17){InboxPage();return;}
        if(n==16){AlertsPage();return;}
        if(n>=14){WorkspacePage(n);return;}
        if(n==6){
            var colors=new[]{"AE98FF","FFFFFF","9AE900","FF4248","F4BD6D","FF48C8","FF5446","45F690","8FCFE9","44EBEB"};
            for(int i=0;i<10;i++){int k=i;var btn=ButtonAt(body,Options.skins[i],i%5*212,3+i/5*65,204,55,8,()=>{o.skin=k;o.colourMode=k==0?1:0;SavePage();});btn.accent=Ink.Hex(colors[i]);btn.selected=o.skin==i;}
            ChooseMenu("Transition",new[]{"Cut","Fade","Slide"},o.move,0,129,255,v=>o.move=v);
            Toggle("Animated gauges",1,2,o.smooth,v=>o.smooth=v);Toggle("Living landscape",2,2,o.sky,v=>o.sky=v);Btn("Screen colours",3,2,()=>Page(4));
        }else if(n==7){
            ChooseMenu("Active layout",o.boards.Select(x=>x.name).ToArray(),o.layout,0,0,257,i=>{o.layout=i;o.pin=17;});
            Btn("Open editor",1,0,Design,true);Btn("New canvas",2,0,()=>NewBoard(false));Btn("Duplicate",3,0,()=>NewBoard(true));
            Btn("Rename",0,1,()=>{var name=Ask("Rename","Layout name",o.boards[o.layout].name);if(!String.IsNullOrWhiteSpace(name)){o.boards[o.layout].name=name;SavePage();}});
            Btn("Export theme",1,1,()=>Config(false,false));Btn("Import theme",2,1,()=>Config(false,true));Btn("Pin canvas",3,1,()=>Pin(17));
            Btn("Remove canvas",0,2,()=>{if(o.boards.Count==1){Notice("Keep at least one canvas.");return;}if(MessageBox.Show(this,"Remove "+o.boards[o.layout].name+"?","Canvas",MessageBoxButtons.YesNo)==DialogResult.Yes){o.boards.RemoveAt(o.layout);o.layout=0;SavePage();}});
            LabelAt(body,"1920 × 480     /     Drag to place, resize, style and save",275,130,779,50,15,Ink.muted);
        }else if(n==8){
            Toggle("Output analysis",0,0,o.react,v=>{o.react=v;output.enabled=v;});
            ChooseMenu("Music dashboard",new[]{"Now playing","Hi-Fi","Spectrum"},Array.IndexOf(new[]{4,8,9},o.musicView),265,0,257,v=>o.musicView=new[]{4,8,9}[v]);
            Toggle("Spotify only",2,0,o.spotify,v=>{o.spotify=v;Poll();});Toggle("Show artwork",3,0,o.art,v=>o.art=v);
            Toggle("Spotify groove",0,1,o.groove,v=>{o.groove=v;if(v&&(o.effect==0||o.effect==7))o.effect=1;});
            ChooseMenu("Groove style",new[]{"Ripple","Pulse","Bass meter"},o.grooveStyle,265,63,257,i=>o.grooveStyle=i);
            Btn("Lyrics folder",2,1,()=>{using(var dlg=new FolderBrowserDialog{Description="Select a folder with Artist - Title.lrc files"})if(dlg.ShowDialog(this)==DialogResult.OK){o.lyrics=dlg.SelectedPath;Change();}});
            Btn("Preview music",3,1,()=>Pin(o.musicView));ChooseMenu("Beat sensitivity",new[]{"Soft","Balanced","High"},o.sensitivity,0,126,257,i=>o.sensitivity=i);
            info=LabelAt(body,"",272,126,777,59,14,Ink.muted);
        }else if(n==9){
            Toggle("Creative apps",0,0,o.work,v=>o.work=v);Toggle("Teams detection",1,0,o.autoMeet,v=>o.autoMeet=v);Toggle("Downloads",2,0,o.transfers,v=>o.transfers=v);Toggle("Session recap",3,0,o.summary,v=>o.summary=v);
            Btn("Game profiles",0,1,()=>{var p=Ask("Game profiles","Executable, FPS goal, dashboard or canvas name. One per line.\nExamples    RDR2, 90, Frame lab     or     r5apex_dx12, 165, Pace",o.profiles,true);if(p!=null){o.profiles=p;Change();}});
            Btn("Session history",1,1,History,true);Btn("Frame lab",2,1,()=>Pin(18));Btn("Session recap",3,1,()=>Pin(15));
            Choices("Default FPS goal",0,2,new[]{30,60,75,90,100,120,144,165,180,240},o.goal,v=>o.goal=v);
            Choices("Transfer trigger • MB/s",1,2,new[]{1,3,5,10,25,50,100},o.download,v=>o.download=v);
            Choices("Thermal alert • °C",2,2,new[]{65,70,75,80,85,90,95},o.threshold,v=>o.threshold=v);
            Choices("Break reminder • min",3,2,new[]{0,20,30,45,60,90,120},o.breakEvery,v=>{o.breakEvery=v;Remind();});
        }else OtherPage(n);
    }
}
