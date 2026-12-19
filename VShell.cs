using System;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Linq;
using System.Diagnostics;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;

partial class Studio {
    int[][] areas={new[]{18,25,26,3},new[]{0,19,7,27,2,6},new[]{20,1,9,5},new[]{21,4,8},new[]{17,14,16,22,10,11},new[]{23,24,12,15,13}};
    string[] names={"Home","Dashboards","Intelligence","Lighting","Integrations","System"};
    string[] areaIcons={"\uE80F","\uECA5","\uE945","\uE706","\uE774","\uE713"};
    string[] newHints={
        "Right-click the preview to hold a dashboard, add a favourite or return to automatic switching.",
        "Select a family for the default desk. Desk profiles can use independent designs for games, music and work.",
        "Select a profile to activate and edit it. Automatic follows your foreground activity and saved game profiles.",
        "Three bands uses Output analysis or Spotify Groove. Screen edges samples two thin rows of your primary display.",
        "A linked JSON file must be updated every two minutes. No account credentials are needed.",
        "Automatic repair retries stalled FPS capture during a game. USB and lighting have independent retry loops.",
        "Use a local installer for updates. Backups and earlier versions stay on this PC.",
        "Right-click any dashboard in the gallery to add or remove a favourite.",
        "Pacing uses variation in one-second frame-time samples. Limit estimates need multiple samples.",
        "Add an editable starter below or share a canvas. Theme packs include labels, colours and zones. Artwork stays local."};
    Tile[] navButtons=new Tile[6];
    Label categoryTitle,deskStatus,where,homeStatus,healthTop;
    readonly List<Tile> contextButtons=new List<Tile>();
    int currentArea=-1;
    void Sidebar(){
        var side=new SmoothPanel{BackColor=Ink.Hex("11151B")};side.SetBounds(0,0,192,760);Controls.Add(side);
        side.Paint+=(a,e)=>{
            var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Ink.Brand(g,17,39);using(var p=new Pen(Ink.edge)){g.DrawLine(p,191,0,191,760);g.DrawLine(p,20,389,172,389);g.DrawLine(p,20,681,172,681);}
        };
        LabelAt(side,"Underbar",60,16,128,44,22,Ink.text);
        var find=ButtonAt(side,"Find   Ctrl K",13,81,165,38,9,FindSetting);find.glyph="\uE721";
        for(int i=0;i<6;i++){
            int n=i;var b=navButtons[n]=ButtonAt(side,names[i],10,134+41*i,171,38,9,()=>Page(areas[n][0]));
            b.glyph=areaIcons[i];
        }
        categoryTitle=LabelAt(side,"",23,397,158,30,11,Ink.muted);
        for(int i=0;i<tabs.Length;i++){
            int j=i;
            tabs[i]=ButtonAt(side,i==18?"Overview":i==0?"Gallery":i==4?"LED effects":menu[i],12,430,168,35,9,()=>Page(j));
            tabs[i].glyph="\uE76C";tabs[i].Visible=false;
        }
        deskStatus=LabelAt(side,"STUDIO   /   8.0",22,693,159,25,13,Ink.accent);
        where=LabelAt(side,"",22,719,163,28,12,Ink.muted);
        KeyPreview=true;
        KeyDown+=(a,e)=>{if(e.Control&&e.KeyCode==Keys.K){e.SuppressKeyPress=true;FindSetting();}};
    }
    void Nav(int n){
        currentArea=Array.FindIndex(areas,arr=>arr.Contains(n));
        for(int i=0;i<6;i++)Set(navButtons[i],i==currentArea);
        categoryTitle.Text=names[currentArea].ToUpperInvariant()+"    /    PAGES";
        for(int i=0;i<tabs.Length;i++){
            int idx=Array.IndexOf(areas[currentArea].Where(q=>o.expert||q==n||!(q==6||q==11||q==13||q==9)).ToArray(),i);
            tabs[i].Visible=idx>=0;
            if(idx>=0){tabs[i].Top=430+idx*39;Set(tabs[i],i==n);}
        }
        homeStatus=healthTop=null;contextButtons.Clear();
    }
    void FindSetting(){
        using(var form=new Form{Text="Find in Underbar",ClientSize=new Size(585,390),BackColor=Ink.bg,StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false}){
            var search=new TextBox{BackColor=Ink.bar,ForeColor=Ink.text,Font=new Font("Segoe UI",15),BorderStyle=BorderStyle.FixedSingle};
            search.SetBounds(18,19,548,42);form.Controls.Add(search);
            var list=new ListBox{BackColor=Ink.bg,ForeColor=Ink.text,Font=new Font("Segoe UI",12),BorderStyle=BorderStyle.None,IntegralHeight=false};
            list.SetBounds(21,75,549,293);form.Controls.Add(list);
            int[] ids=null;
            string[] terms={"gallery faces clock","priority grace game rules","flip day brightness night dim","timer break focus","led edge ring power","fps service frames","classic skins colour","widget edit canvas undo","spotify audio groove spectrum","game profiles applications automation","calendar weather batteries network ping","phone pairing","privacy backup settings shortcuts","device usb status","codex chatgpt usage limits","sign in tray clock boot reconnect","approvals task ai","whatsapp mail windows rules zones notifications","quick controls","themes layout style","night cinema gaming profiles","lighting ambient intensity","cricket photo assistant json","recovery monitor cpu","update version rollback backups keys","stars favourites","stats comparison history tariff","share import export marketplace"};
            Action rebuild=()=>{
                list.Items.Clear();
                ids=Enumerable.Range(0,menu.Length).Where(i=>(menu[i]+" "+captions[i]+" "+terms[i]+" "+(i<18?hints[i]:newHints[i-18])).IndexOf(search.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0).ToArray();
                foreach(var i in ids)list.Items.Add("   "+names[Array.FindIndex(areas,v=>v.Contains(i))]+"     /     "+menu[i]);
                if(ids.Length>0)list.SelectedIndex=0;
            };
            Action open=()=>{if(list.SelectedIndex>=0){int target=ids[list.SelectedIndex];form.Close();Page(target);}};
            search.TextChanged+=(a,e)=>rebuild();form.KeyPreview=true;form.KeyDown+=(a,e)=>{
                if(e.KeyCode==Keys.Escape)form.Close();else if(e.KeyCode==Keys.Enter)open();
                else if(e.KeyCode==Keys.Down&&search.Focused&&list.SelectedIndex<ids.Length-1)list.SelectedIndex++;
                else if(e.KeyCode==Keys.Up&&search.Focused&&list.SelectedIndex>0)list.SelectedIndex--;else return;e.SuppressKeyPress=true;
            };
            list.DoubleClick+=(a,e)=>open();rebuild();form.ShowDialog(this);
        }
    }
    void FaceOptions(int n){
        if(n<0||n>=Options.titles.Length)return;
        var popup=new ContextMenuStrip();
        popup.Items.Add(Options.titles[n],null,(a,e)=>Pin(n));
        foreach(int m in new[]{15,30,60})popup.Items.Add("Hold for "+m+" minutes",null,(a,e)=>{o.SetPin(n,m,DateTime.UtcNow);Change();});
        popup.Items.Add(o.stars.Contains(n)?"Remove favourite":"Add favourite",null,(a,e)=>{
            if(!o.stars.Remove(n)){if(o.stars.Count>=11)o.stars.RemoveAt(0);o.stars.Add(n);}Change();if(page==25||page==18)Page(page);
        });
        popup.Items.Add("Resume automatic switching",null,(a,e)=>{o.deskMode=0;Pin(-1);});
        popup.Closed+=(a,e)=>BeginInvoke(new Action(()=>popup.Dispose()));popup.Show(Cursor.Position);
    }
    string[] actions8={"Previous view","Next view","Resume auto","Show / hide","Dismiss","Favourite","Hold 15 min","Play / pause"};
    void QuickAction(int k){
        if(k==4)ClearInbox();
        if(k==5&&o.stars.Count>0)Pin(o.stars[(o.stars.IndexOf(scene)+1)%o.stars.Count]);
        if(k==6){o.SetPin(scene,15,DateTime.UtcNow);Change();}
        if(k==7)Command(0);
    }
    void BindKeys(){
        string val=Ask("Keyboard shortcuts","Ctrl + Alt plus one key for each action in order. "+String.Join(", ",actions8),String.Join(", ",o.hot.Select(i=>((Keys)i).ToString())),true);
        if(val==null)return;
        int[] arr=val.Split(',').Select(v=>(int)(Keys)Enum.Parse(typeof(Keys),v.Trim(),true)).ToArray();
        if(arr.Length!=8||arr.Distinct().Count()!=8||arr.Any(i=>i<32||i>123))throw new InvalidDataException("Choose eight distinct letter, arrow or function keys.");
        o.hot=arr;o.shortcuts=true;KeysOn();SavePage();
    }
    string WhyNow(){
        return Options.titles[Math.Max(0,scene)]+"   /   "+(o.pinUntil>0?"Held until "+new DateTime(o.pinUntil,DateTimeKind.Utc).ToLocalTime().ToString("HH:mm"):rules.reason);
    }
    void LiveEight(){
        if(where==null)return;
        where.Text=linked?"●    USB connected":wanted?"○    Connecting":"○    Preview";
        where.ForeColor=linked?Ink.green:Ink.muted;
        if(page==18&&homeStatus!=null)homeStatus.Text=WhyNow()+"     ·     "+Options.modes[d.mode]+"     ·     "+(o.quietNow?"Do not disturb":o.listenWindows?winBox.status:"Notification access off");
        if(page==23&&healthTop!=null)healthTop.Text=
            "LCD     "+link.Text+"      /      LED     "+(edge==null?"Preview":edge.status)+"      /      FPS     "+svcState+"   "+frameClient.status+Environment.NewLine+
            "AI     "+(o.privacy||!o.usage?"Off":d.DataAge(DateTime.UtcNow))+"      /      Media     "+(song.error!=""?"Retrying":song.present?song.source:"Idle")+"      /      "+winBox.status+Environment.NewLine+
            "Studio     "+studioCpu.ToString("0.0")+"% CPU    "+studioMb.ToString("0")+" MB     /     "+availability+"     /     "+repairs+" FPS resets";
    }
    static Bitmap Miniature(int k){
        var model=new Options{finish=k,mix=k!=3};
        var data=new Stats{time=new DateTime(2026,12,20,10,28,0),cpu=38,gpu=83,ram=45,ct=54,gt=65,vram=42,power=224,fps=160,low=122,pointOne=98,frameMS=6.2};
        for(int i=0;i<30;i++){data.gpu=69+(int)(18*Math.Sin(i*.53)+9*Math.Sin(i*1.6));data.Record();}
        var preview=new Faces{opt=model,d=new Desk{target=165,phase=2},game="Apex Legends",song=new Song()};
        using(var img=preview.Render(data,k==2?1:0)){
            var small=new Bitmap(136,34);
            using(var g=Graphics.FromImage(small)){
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(img,0,0,136,34);
            }
            return small;
        }
    }
    void EightPage(int n){
        if(n==18){
            homeStatus=LabelAt(body,"",3,0,1048,43,18,Ink.green);
            string[] buttons={"Desk profile","Display style","Hold or pin","Health check"};
            string[] icons8={"\uE945","\uE790","\uE718","\uE9D9"};
            string[] detail={Options.modes[o.deskMode],Options.finishes[d.ModeSkin(o)],"15, 30 or 60 minutes","USB, FPS & sources"};
            for(int i=0;i<4;i++){
                int k=i;var b=ButtonAt(body,buttons[i],i*266,48,255,82,3,()=>{if(k==2)FaceOptions(scene);else Page(new[]{20,19,0,23}[k]);});
                b.glyph=icons8[i];b.hint=detail[i];b.accent=Ink.Hex(new[]{"FFB875","8AD5FF","D1ACFF","6FE1BD"}[i]);
            }
            ButtonAt(body,"Favourites",0,143,151,44,0,()=>Page(25));
            int c=0;foreach(int v in o.stars.Take(5)){int j=v;var b=ButtonAt(body,Options.titles[j],160+179*c++,143,171,44,2,()=>Pin(j));b.MouseUp+=(a,e)=>{if(e.Button==MouseButtons.Right)FaceOptions(j);};}
        }else if(n==19){
            for(int i=0;i<6;i++){
                int k=i+1;var tile=ButtonAt(body,Options.finishes[k],354*(i%3),3+62*(i/3),344,55,10,()=>{
                    o.finish=k;if(d.mode!=0)o.presets[d.mode].design=k;
                    if(scene!=0&&scene!=1&&scene!=4&&scene!=22){o.SetPin(0,0,DateTime.UtcNow);}
                    SavePage();
                });
                tile.thumbnail=Miniature(k);tile.accent=Ink.Hex(new[]{"93F1CC","FF694B","A1EA56","FFCC7F","82DDFF","F1F1EE"}[i]);tile.selected=d.ModeSkin(o)==k;
            }
            Toggle("Companion panel",0,2,o.mix,v=>o.mix=v);
            ChooseMenu("Companion",new[]{"Automatic","Music","AI status","Agenda","Weather"},o.secondary,265,126,254,v=>o.secondary=v);
            ChooseMenu("Ambient view",new[]{"Flow clock","Landscape","Flip clock","Colour waves"},o.saver,530,126,254,v=>{o.saver=v;o.SetPin(27,0,DateTime.UtcNow);});
            Btn("Use classic layout",3,2,()=>{o.finish=0;if(d.mode!=0)o.presets[d.mode].design=0;SavePage();});
        }else if(n==20){
            ChooseMenu("Active desk",Options.modes,o.deskMode,0,0,254,v=>{o.deskMode=v;o.SetPin(-1,0,DateTime.UtcNow);Frame();Page(20);});
            Toggle("Context profiles",1,0,o.autoProfiles,v=>o.autoProfiles=v);
            Toggle("Day / night",2,0,o.followTime,v=>o.followTime=v);
            Btn("Reset active profile",3,0,()=>{o.presets[o.deskMode]=DeskMode.Defaults()[o.deskMode];if(o.deskMode==0){o.finish=1;o.ambience=0;o.intensity=1;}SavePage();});
            bool auto=o.deskMode==0;var p=o.presets[o.deskMode];
            ChooseMenu("Dashboard",Options.titles,auto?o.home:p.screen,0,63,254,k=>{if(auto)o.home=k;else p.screen=k;});
            ChooseMenu("Design",Options.finishes,auto?o.finish:p.design,265,63,254,k=>{if(auto)o.finish=k;else p.design=k;});
            ChooseMenu("Ring",Options.atmos,auto?o.ambience:p.light,530,63,254,k=>{if(auto)o.ambience=k;else p.light=k;});
            ChooseMenu("Intensity",intensities,auto?o.intensity:p.intensity,795,63,258,k=>{if(auto)o.intensity=k;else p.intensity=k;});
            Choices("Max brightness %",0,2,new[]{10,20,26,32,50,65,72,85,88,90,95,100,auto?o.level:p.level}.Distinct().OrderBy(v=>v).ToArray(),auto?o.level:p.level,k=>{if(auto)o.level=k;else p.level=k;});
            if(!auto)ChooseMenu("Routine alerts",new[]{"Use rules","Ring only","Quiet"},p.alerts,265,126,254,k=>p.alerts=k);
            else Btn("Notification rules",1,2,()=>ShowInbox(1));
            ChooseMenu("Night begins",hours8,o.nightAt,530,126,254,k=>o.nightAt=k);
            ChooseMenu("Day begins",hours8,o.dayAt,795,126,258,k=>o.dayAt=k);
        }else if(n==21){
            ChooseMenu("Base effect",Options.atmos,o.ambience,0,0,254,k=>o.ambience=k);
            ChooseMenu("Base intensity",intensities,o.intensity,265,0,254,k=>o.intensity=k);
            Toggle("Status zones",2,0,o.smartRing,v=>o.smartRing=v);
            Toggle("Floating alerts",3,0,o.pills,v=>o.pills=v);
            Btn("Game colours",0,1,()=>{var x=Ask("Per-game colours","One executable and RGB colour per line. Example    RDR2, F5A460",o.gameLights,true);if(x!=null){o.gameLights=x;Change();}});
            Btn("Map six zones",1,1,()=>ShowInbox(2));Btn("Lighting controls",2,1,()=>Page(4));Btn("Music & groove",3,1,()=>Page(8));
            Btn("Active profile",0,2,()=>Page(20));Btn("Test notification",1,2,Examples);
            Toggle("Night cap",2,2,o.nightRing,v=>o.nightRing=v);Btn("Camera & volume",3,2,()=>ShowInbox(3));
        }else if(n==22){
            Btn("Link local JSON",0,0,()=>Source("Live desk|*.json",v=>o.linkedFeed=v),true);
            Btn("Disconnect feed",1,0,()=>{o.linkedFeed="";d.live=new ScoreFeed();Change();});Btn("Feed guide",2,0,Guide);Btn("Live desk",3,0,()=>Pin(31));
            Btn("Task board",0,1,()=>Pin(26));Btn("AI usage",1,1,()=>Page(14));Toggle("Claude & Gemini",2,1,o.moreAssistants,v=>{o.moreAssistants=v;ForgetAI();});Btn(batch==null?"Track photo export":"Stop photo tracking",3,1,PhotoMonitor);
            Toggle("Cricket from alerts",0,2,o.cricket,v=>{o.cricket=v;d.matchUpdate=null;if(v&&!o.listenWindows)Notice("Connect Windows in Notifications to receive sports scores.",8);});Btn("Data sources",1,2,()=>Page(10));Btn("Listening room",2,2,()=>Pin(25));Btn("Resolve script",3,2,InstallRender);
        }else if(n==23){
            healthTop=LabelAt(body,"",4,3,1044,108,16,Ink.text);
            Toggle("Auto FPS repair",0,2,o.autoRepair,v=>o.autoRepair=v);Btn("Reconnect display",1,2,RestartDisplay);Btn("Refresh AI usage",2,2,()=>AccountLimits(true));Btn("Diagnostics",3,2,()=>Page(13));
        }else if(n==24){
            Btn("Local update",0,0,()=>ManageVersion(false));Btn("Version history",1,0,()=>ManageVersion(true));Btn("Back up settings",2,0,()=>Config(true,false));Btn("Restore settings",3,0,()=>Config(true,true));
            Btn("Edit shortcuts",0,1,BindKeys);Toggle("Global shortcuts",1,1,o.shortcuts,v=>{o.shortcuts=v;KeysOn();});Btn("Open file location",2,1,OpenAppFolder);Btn("Setup guide",3,1,Guide);
            Btn("Open data folder",0,2,OpenData);Btn("Previous settings",1,2,RestoreEight);Btn("Start with Windows",2,2,()=>Page(15));Toggle("Advanced controls",3,2,o.expert,v=>{o.expert=v;Nav(24);});
        }else if(n==25){
            int i=0;foreach(int k in o.stars.Take(11)){
                int j=k;var b=ButtonAt(body,Options.titles[k],265*(i%4),4+62*(i/4),255,53,8,()=>Pin(j));b.accent=Ink.green;
                b.MouseUp+=(a,e)=>{if(e.Button==MouseButtons.Right)FaceOptions(j);};i++;
            }Btn("All dashboards",3,2,()=>Page(0),true);
        }else if(n==26){
            Btn("Performance",0,0,()=>Pin(24),true);Btn("Compare sessions",1,0,CompareRuns);Btn("History & CSV",2,0,History);Btn("Daily digest",3,0,()=>Pin(28));
            Btn("Set GPU tariff",0,1,()=>{var x=Ask("Energy estimate","Electricity cost per kWh in rupees. Zero hides cost. GPU power only.",o.tariff.ToString(CultureInfo.InvariantCulture));if(x==null)return;double value;if(!double.TryParse(x,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out value)||value>1000)throw new InvalidDataException("Enter 0 to 1000.");o.tariff=value;Change();});
            Btn("Game profiles",1,1,()=>Page(9));Btn("Frame timings",2,1,()=>Pin(18));Btn("Gaming settings",3,1,()=>Page(5));
            LabelAt(body,"A baseline needs two earlier sessions with the same game and target, each with 30 or more FPS samples.",4,132,1043,48,15,Ink.muted);
        }else Collection();
    }
    static string[] intensities={"Subtle","Balanced","Expressive"};
    static string[] hours8=Enumerable.Range(0,24).Select(h=>h.ToString("00")+":00").ToArray();
}

