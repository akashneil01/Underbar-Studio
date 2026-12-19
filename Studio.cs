using System;
using System.Drawing;
using System.Windows.Forms;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Globalization;

[assembly:System.Reflection.AssemblyTitle("Underbar Studio")]
[assembly:System.Reflection.AssemblyProduct("Underbar Studio")]
[assembly:System.Reflection.AssemblyVersion("8.0.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("8.0.0.0")]
partial class Studio:Form {
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [STAThread] static void Main(string[] args){
        if(args.Length==1&&(args[0]=="--verify-dx"||args[0]=="--verify-graphics")){
            Environment.ExitCode=FrameCheck.Render(args[0]=="--verify-graphics");return;
        }
        if(args.Length==1&&(args[0]=="--add-frames"||args[0]=="--remove-frames")){
            try{FramesSetup.Apply(args[0]=="--add-frames");}catch(Exception ex){Environment.ExitCode=1;MessageBox.Show(ex.Message,"Underbar FPS setup");}return;
        }
        if(args.Length==1&&(args[0]=="--sole-owner"||args[0]=="--restore-vendor")){
            Environment.ExitCode=OwnerSettings.Run(args[0]=="--restore-vendor");return;
        }
        if(args.Length==1&&(args[0]=="--install-clock"||args[0]=="--remove-clock")){
            try{ClockSetup.Apply(args[0]=="--install-clock");}catch(Exception ex){Environment.ExitCode=1;MessageBox.Show(ex.Message,"Underbar Clock");}return;
        }
        if(!args.Contains("--check")&&(args.Length==0||args.Contains("--tray")))MonitorErrors(args);
        SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        if(args.Length>0&&(args[0]=="--handover"||args[0]=="--handover-fps"||args[0]=="--fps")){Handover.RunHelper(args);return;}
        if(args.Length==1&&args[0]=="--prepare-start"){
            try{var settings=Options.Load();settings.autoUSB=settings.reconnect=true;settings.pin=-1;settings.Save();}catch{Environment.ExitCode=1;}return;
        }
        bool first,free3,free5;
        using(var gate=new System.Threading.Mutex(true,@"Local\UnderbarStudio6",out first)){
            bool test=args.Contains("--check");
            using(var older3=new System.Threading.Mutex(true,test?null:@"Local\UnderbarStudio3",out free3))
            using(var older5=new System.Threading.Mutex(true,test?null:@"Local\UnderbarStudio5",out free5)){
            if((!free3||!free5)&&!test&&first){if(!args.Contains("--tray"))MessageBox.Show("Exit the earlier Studio version before starting Studio 8.","Underbar");return;}
            if(!first&&!test){if(!args.Contains("--tray"))Wake();return;}
            using(var ui=new Studio(test)){
                if(test){try{
                    ui.StartPosition=FormStartPosition.Manual;ui.Location=new Point(-20000,-20000);ui.Opacity=0;ui.ShowInTaskbar=false;ui.Show();Application.DoEvents();
                    for(int i=0;i<ui.tabs.Length;i++){
                        ui.Page(i);ui.Frame();Application.DoEvents();
                        using(var pic=new Bitmap(ui.Width,ui.Height)){ui.DrawToBitmap(pic,new Rectangle(0,0,ui.Width,ui.Height));pic.Save("ui"+i+".png",ImageFormat.Png);}
                    }
                    ui.ValidateAll();ui.Close();return;}catch(Exception ex){File.WriteAllText("smoke-error.txt",ex.ToString());Environment.ExitCode=1;return;}
                }
                ui.fpsUpgrade=args.Contains("--check-upgrade");
                if(ui.fpsUpgrade&&args.Contains("--enable-live-limits")){
                    ui.o.liveLimits=ui.o.usage=true;
                    try{ui.o.Save();}catch{MessageBox.Show("Could not save Live limits for the next launch.","Underbar Studio");}
                }
                ui.boot=args.Contains("--tray");if(ui.boot)ui.Opacity=0;ui.migrate=args.Contains("--switch-owner");Application.Run(ui);
            }
            }
        }
    }
    Options o;
    readonly Activity activity=new Activity();
    readonly Clockwork clock;
    readonly Stats stats=new Stats();
    readonly Sensors sensors=new Sensors();
    readonly Player player=new Player();
    Rules rules=new Rules();
    readonly GameFrames gameFrames=new GameFrames();
    readonly Faces render=new Faces();
    readonly Timer timer=new Timer{Interval=1000};
    readonly ToolTip tips=new ToolTip{InitialDelay=420,AutoPopDelay=7500,ReshowDelay=220};
    readonly SmoothPanel body=new SmoothPanel(),root=new SmoothPanel();
    readonly PictureBox screen=new PictureBox(),cover=new PictureBox();
    readonly Tile[] tabs=new Tile[28],cards=new Tile[32];
    readonly NotifyIcon tray=new NotifyIcon();
    readonly string[] icons={"\uE9D9","\uE7FC","\uE91B","\uE916","\uE8D6","\uE945","\uECA5","\uE823"};
    readonly string[] desc={"CPU & GPU gauges","FPS, lows & thermals","Landscape clock","Countdown & breaks","Album art & progress","Watts & energy","Five custom readings","Analog desk clock"};
    Label link,mode,track,artist,footer,why;
    Tile usb,autoBtn,play,run,prev,next,session;
    Song song=new Song();
    bool test,busy,quitting,closing,polling,acting,ready;
    bool linked,migrate;
    int page,scene=-1;
    Panel panel;
    Handover lease;
    string foreground="",conn="",note="";
    DateTime until;
    double idle;
    readonly ContextMenuStrip trayMenu=new ContextMenuStrip();
    public Studio(bool demo){
        test=demo;o=test?new Options():Options.Load();clock=new Clockwork(o.minutes);
        render.opt=o;render.activity=activity;d=render.d;
        Text="Underbar Studio 8.0.0";Icon=Ink.Logo();
        StartPosition=FormStartPosition.CenterScreen;AutoScaleMode=AutoScaleMode.None;BackColor=Ink.bg;ForeColor=Ink.text;
        FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;DoubleBuffered=true;AutoScroll=true;
        var work=Screen.PrimaryScreen.WorkingArea;
        ClientSize=new Size(Math.Min(1312+(work.Height<807?20:0),work.Width-24),Math.Min(760,work.Height-50));
        Sidebar();root.SetBounds(192,0,1120,760);Controls.Add(root);root.BackColor=Ink.bg;
        root.Paint+=(a,e)=>{
            var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            
            Ink.Round(g,new Rectangle(28,83,1064,272),14,Color.Black,Ink.edge);
            Halo(g);using(var b=new SolidBrush(Ink.bar))g.FillRectangle(b,0,661,1120,99);
            using(var p=new Pen(Ink.edge)){g.DrawLine(p,32,416,1088,416);g.DrawLine(p,0,661,1120,661);g.DrawLine(p,696,682,696,738);}
        };
        heading=LabelAt(root,"Dashboards",31,16,314,51,27,Ink.text);
        link=LabelAt(root,"",349,23,399,37,14,Ink.muted);link.TextAlign=ContentAlignment.MiddleRight;
        usb=ButtonAt(root,"Connect USB",764,20,165,44,1,Connect);
        ButtonAt(root,"Hide to tray",941,20,147,44,0,Hide);
        screen.MouseUp+=(a,e)=>{if(e.Button==MouseButtons.Right)FaceOptions(scene);};
        screen.SetBounds(32,87,1056,264);screen.SizeMode=PictureBoxSizeMode.StretchImage;screen.BackColor=Color.Black;root.Controls.Add(screen);
        using(var path=Ink.Box(new Rectangle(0,0,1056,264),11))screen.Region=new Region(path);
        subhead=LabelAt(root,"",33,365,360,42,17,Ink.text);
        earlier=ButtonAt(root,"Previous",402,366,112,40,0,()=>Gallery(-1));
        later=ButtonAt(root,"Next",523,366,109,40,0,()=>Gallery(1));
        mode=LabelAt(root,"",689,367,224,39,14,Ink.green);mode.TextAlign=ContentAlignment.MiddleRight;
        autoBtn=ButtonAt(root,"Auto",922,366,166,41,4,()=>Pin(o.pin<0?Math.Max(0,scene):-1));
        body.SetBounds(32,426,1056,192);root.Controls.Add(body);
        footer=LabelAt(root,"",32,620,1056,31,13,Ink.muted);
        cover.SetBounds(32,681,59,59);cover.BackColor=Ink.card;cover.SizeMode=PictureBoxSizeMode.Zoom;root.Controls.Add(cover);
        cover.Paint+=(a,e)=>{if(cover.Image==null)Ink.Draw(e.Graphics,"\uE8D6",0,29,59,26,Ink.green,true,"Segoe MDL2 Assets");};
        track=LabelAt(root,"",105,680,380,32,16,Ink.text);artist=LabelAt(root,"",105,710,380,27,14,Ink.muted);
        track.BackColor=artist.BackColor=Ink.bar;
        prev=IconBtn("Previous track","\uE892",493,688,44,()=>Command(-1));
        play=IconBtn("Play or pause","\uE768",544,685,50,()=>Command(0));
        next=IconBtn("Next track","\uE893",601,688,44,()=>Command(1));
        session=ButtonAt(root,"",728,687,194,46,0,()=>Page(3));session.BackColor=Ink.bar;
        run=ButtonAt(root,"Start timer",935,687,153,46,0,ToggleTimer);run.BackColor=Ink.bar;
        tray.Text="Underbar Studio";tray.Icon=Icon;tray.DoubleClick+=(a,e)=>Reveal();
        trayMenu.Items.Add("Open Studio",null,(a,e)=>Reveal());
        trayMenu.Items.Add("Hold current view",null,(a,e)=>FaceOptions(scene));
        trayMenu.Items.Add("Desk profiles",null,(a,e)=>{Reveal();Page(20);});
        trayMenu.Items.Add("Health",null,(a,e)=>{Reveal();Page(23);});
        trayMenu.Items.Add("Open file location",null,(a,e)=>{
            try{Process.Start(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),"/select,\""+Application.ExecutablePath+"\"");}
            catch{Notice("App folder   /   "+Application.StartupPath,20);}
        });
        trayMenu.Items.Add("Notifications",null,(a,e)=>{Reveal();Page(17);});
        trayMenu.Items.Add("Clear Underbar alerts",null,(a,e)=>ClearInbox());
        trayMenu.Items.Add("Restart display",null,(a,e)=>RestartDisplay());
        trayMenu.Items.Add("Resume automatic switching",null,(a,e)=>Pin(-1));
        var pins=new ToolStripMenuItem("Pin dashboard");trayMenu.Items.Add(pins);
        for(int i=0;i<Options.titles.Length;i++){int n=i;pins.DropDownItems.Add(Options.titles[i],null,(a,e)=>Pin(n));}
        trayMenu.Items.Add("Play / pause",null,(a,e)=>Command(0));
        trayMenu.Items.Add("Next track",null,(a,e)=>Command(1));
        trayMenu.Items.Add("Start / pause timer",null,(a,e)=>ToggleTimer());
        trayMenu.Items.Add("Disconnect and exit",null,(a,e)=>Close());
        tray.ContextMenuStrip=trayMenu;
        Resize+=(a,e)=>{if(WindowState==FormWindowState.Minimized)Hide();};
        Shown+=(a,e)=>{
            ready=true;tray.Visible=!test;BeginDesk();
            Page(18);DeviceState();Sample();
            if(!test){if(!File.Exists(Options.file))try{o.Save();}catch{}if(boot){Hide();Opacity=1;}paintEdge.Tick+=(aa,ee)=>EdgePaint();paintEdge.Start();timer.Start();if(fpsUpgrade)BeginInvoke(new Action(()=>FrameSetup(true,true)));if(migrate)BeginInvoke(new Action(()=>OwnerDialog(false,true)));else if(o.autoUSB){Arm();Recover();}}
        };
        timer.Tick+=(a,e)=>Sample();
        FormClosing+=(a,e)=>{if(switching){e.Cancel=true;return;}if(busy){closing=true;e.Cancel=true;timer.Stop();link.Text="Finishing USB transfer…";}};
        FormClosed+=(a,e)=>Cleanup();
    }
    Label LabelAt(Control parent,string text,int x,int y,int w,int h,int size,Color color){
        var l=new Label{Text=text,AutoSize=false,AutoEllipsis=true,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Segoe UI",size,FontStyle.Bold,GraphicsUnit.Pixel),ForeColor=color,BackColor=parent.BackColor};
        l.SetBounds(x,y,w,h);parent.Controls.Add(l);return l;
    }
    Tile ButtonAt(Control parent,string text,int x,int y,int w,int h,int kind,Action action,string tip=""){
        var t=new Tile{kind=kind,Text=text,BackColor=parent.BackColor,AccessibleName=text};
        t.SetBounds(x,y,w,h);parent.Controls.Add(t);
        t.Click+=(a,e)=>action();if(tip.Length>0)tips.SetToolTip(t,tip);return t;
    }
    Tile IconBtn(string title,string icon,int x,int y,int d,Action action){
        var t=ButtonAt(root,title,x,y,d,d,6,action,title);t.BackColor=Ink.bar;t.glyph=icon;return t;
    }
    void Reveal(){Show();WindowState=FormWindowState.Normal;Activate();}
    void Set(Tile t,bool on){if(t.selected!=on){t.selected=on;t.Invalidate();}}
    void Notice(string message,int sec=6){note=message;until=DateTime.UtcNow.AddSeconds(sec);footer.Text=message;tips.SetToolTip(footer,message);}
    void Change(){
        if(!test)try{o.Save();}catch{Notice("Settings could not be saved to Local AppData.");}
        if(ready)Frame();
    }
    void Pin(int n){if(n<0)o.deskMode=0;o.SetPin(n,0,DateTime.UtcNow);Change();}
    void Page(int n){
        if(probe!=null)EndTest();page=n;info=null;body.SuspendLayout();
        while(body.Controls.Count>0){var c=body.Controls[0];tips.SetToolTip(c,null);body.Controls.RemoveAt(0);c.Dispose();}
        why=null;
        Nav(n);
        heading.Text=menu[n];subhead.Text=n==0?groups[group]:captions[n];earlier.Visible=later.Visible=n==0;
        if(n==0)GalleryCards();else if(n==1)SwitchPage();else if(n==2)DesignPage();else if(n==3)TimerPage();else if(n==4)Lighting();else if(n==5)Games();else MorePage(n);
        body.ResumeLayout(true);if(ready)Frame();
    }
    void Switch(Control p,string name,int x,int y,int w,bool val,Action<bool> set,string tip=""){
        Tile t=null;t=ButtonAt(p,name,x,y,w,43,4,()=>{set(!t.selected);Set(t,!t.selected);Change();},tip);t.selected=val;
    }
    void ChooseMenu(string label,string[] items,int idx,int x,int y,int w,Action<int> set){
        Tile t=null;t=ButtonAt(body,items[idx],x,y,w,61,7,()=>{
            var list=new ContextMenuStrip{ShowImageMargin=false,Font=new Font("Segoe UI",10)};
            for(int i=0;i<items.Length;i++){int k=i;list.Items.Add(items[i],null,(a,e)=>{t.Text=items[k];set(k);Change();});}
            list.Closed+=(a,e)=>BeginInvoke(new Action(()=>list.Dispose()));
            list.Show(t,0,t.Height);
        });
        t.hint=label;t.AccessibleName=label;
    }
    void SwitchPage(){
        Switch(body,"Game detection",0,2,244,o.game,v=>o.game=v,"Foreground game names or positive Afterburner FPS.");
        Switch(body,"Music detection",254,2,244,o.music,v=>o.music=v);
        Switch(body,"Spotify only",508,2,236,o.spotify,v=>{o.spotify=v;Poll();},"Off accepts other Windows media players too.");
        Switch(body,"Show running timer",754,2,302,o.timed,v=>o.timed=v);
        ChooseMenu("Home screen",Options.titles,o.home,0,52,222,n=>o.home=n);
        ChooseMenu("First priority on the left",Options.orders,o.order,232,52,322,n=>o.order=n);
        int[] hold={0,3,6,10,20,30,60};
        ChooseMenu("Hold after playback",hold.Select(x=>x+" seconds").ToArray(),Math.Max(0,Array.IndexOf(hold,o.grace)),564,52,211,n=>o.grace=hold[n]);
        ChooseMenu("Idle landscape",new[]{"Off","After 2 min","After 5 min","After 10 min","After 30 min"},o.idleFace?Math.Max(1,Array.IndexOf(new[]{0,2,5,10,30},o.idle)):0,785,52,271,n=>{o.idleFace=n>0;if(n>0)o.idle=new[]{0,2,5,10,30}[n];});
        ButtonAt(body,"Edit game list",0,132,205,47,0,GameList);
        Switch(body,"Auto USB at sign-in",231,135,291,o.autoUSB,AutoUSB,"Wait for a free USB display. Never pauses L-Connect automatically.");
        ButtonAt(body,"FPS settings",534,135,238,47,0,()=>Page(5));
        why=LabelAt(body,"",791,122,265,67,13,Ink.muted);
    }
    void GameList(){
        using(var f=new Form{Text="Foreground games",StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(550,427),BackColor=Ink.bg,ForeColor=Ink.text,MinimizeBox=false,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
            LabelAt(f,"Add the executable name from Task Manager, one per line.",23,12,512,42,15,Ink.text);
            var t=new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,BackColor=Ink.card,ForeColor=Ink.text,Font=new Font("Consolas",12),BorderStyle=BorderStyle.FixedSingle,MaxLength=12000};
            t.SetBounds(24,65,502,285);f.Controls.Add(t);
            t.Lines=o.games.Split(',',';','\r','\n').Select(x=>x.Trim()).Where(x=>x.Length>0).ToArray();
            f.CancelButton=ButtonAt(f,"Cancel",274,366,117,42,0,()=>f.Close());
            ButtonAt(f,"Save list",400,366,126,42,1,()=>{o.games=String.Join(", ",t.Lines.Select(x=>x.Trim()).Where(x=>x.Length>0));Change();f.Close();});
            f.ShowDialog(this);
        }
    }
    void DesignPage(){
        for(int i=0;i<5;i++){int k=i;var b=ButtonAt(body,Options.colors[i],i*143,0,135,43,8,()=>{o.palette=k;o.skin=0;Change();Page(2);});b.accent=Ink.Hex(Faces.first[i]);b.selected=o.palette==i;}
        int[] levels={100,85,70,55,40,25,10};
        ChooseMenu("Panel image",levels.Select(v=>v+"%").ToArray(),Math.Max(0,Array.IndexOf(levels,o.level)),723,0,151,n=>o.level=levels[n]);
        Switch(body,"Flip 180°",885,2,171,o.flip,v=>o.flip=v);
        Switch(body,"12-hour time",0,59,186,o.h12,v=>o.h12=v);
        Switch(body,"Album art",196,59,178,o.art,v=>o.art=v);
        Switch(body,"Orbit seconds",384,59,209,o.seconds,v=>o.seconds=v);
        Switch(body,"Dim 10 pm – 7 am",603,59,272,o.quiet,v=>o.quiet=v,"Caps image intensity at 35% during these hours.");
        ButtonAt(body,"Show My mix",885,59,171,43,0,()=>Pin(6));
        for(int i=0;i<5;i++){int k=i;ChooseMenu("My mix   /   "+(i+1),Options.labels,o.slots[i],213*i,119,204,n=>{o.slots[k]=n;o.SetPin(6,0,DateTime.UtcNow);});}
    }
    void TimerPage(){
        why=LabelAt(body,"",5,0,270,82,26,Ink.text);
        ButtonAt(body,"Stopwatch",268,15,133,49,0,()=>{if(d.stopwatch.IsRunning)d.stopwatch.Stop();else d.stopwatch.Start();Pin(16);});
        ButtonAt(body,"Clear watch",407,15,128,49,0,()=>{d.stopwatch.Reset();Pin(16);});
        ButtonAt(body,"Start / pause",543,15,250,49,1,ToggleTimer);
        ButtonAt(body,"Reset",807,15,248,49,0,()=>ResetClock(clock.length/60,clock.rest));
        int[] lens={5,15,25,50,90};
        for(int i=0;i<5;i++){int k=lens[i];ButtonAt(body,k==5?"5 min break":k+" min",i*139,105,132,58,0,()=>ResetClock(k,k==5));}
        var mins=new NumericUpDown{Minimum=1,Maximum=180,Value=o.minutes,Font=new Font("Segoe UI",15),ForeColor=Ink.text,BackColor=Ink.card,BorderStyle=BorderStyle.FixedSingle,AccessibleName="Custom minutes"};
        mins.SetBounds(718,117,103,42);body.Controls.Add(mins);
        ButtonAt(body,"Set custom minutes",841,105,215,58,0,()=>ResetClock((int)mins.Value,false));
    }
}
