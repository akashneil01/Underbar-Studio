using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Threading.Tasks;
partial class Studio {
    void ResetClock(int mins,bool rest){
        if(clock.running&&MessageBox.Show(this,"Replace the running countdown?","Timer",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
        clock.Reset(mins,rest);if(!rest)o.minutes=mins;
        clock.Update(stats);Change();
    }
    void ToggleTimer(){
        clock.Toggle();clock.Update(stats);Frame();
        if(clock.running&&o.pin>=0&&o.pin!=3)Notice("Timer started. Switch Auto on to show it, or pin Focus.");
    }
    async void Poll(){
        if(polling||test||quitting||sleeping||locked)return;
        polling=true;
        try{
            var before=song;bool only=o.spotify;
            var nextSong=await Task.Run(()=>player.Read(only,before));
            if(quitting||only!=o.spotify){
                if(nextSong.art!=null&&nextSong.art!=before.art)nextSong.art.Dispose();return;
            }
            song=nextSong;cover.Image=o.art?song.art:null;
            if(before.art!=null&&before.art!=song.art)before.art.Dispose();
            if(before.Key!=song.Key&&song.playing&&song.title!=""&&before.present&&o.pills&&!o.privacy)TrackPill();
            if(before.Key!=song.Key||before.playing!=song.playing||before.art!=song.art)Frame();
        }catch{if(!quitting)Notice("Unable to read Windows playback.");}
        finally{polling=false;}
    }
    async void Command(int cmd){
        if(acting||quitting)return;
        acting=true;
        try{
            if(!song.present){Notice("Start playback in Spotify first.");return;}
            bool ok=await Task.Run(()=>player.Command(cmd));
            if(!ok&&!quitting)Notice("The current player did not accept that control.");
            if(!quitting)Poll();
        }finally{acting=false;}
    }
    void Sample(){
        if(switching||locked||sleeping||quitting)return;
        sensors.Sample(stats);
        activity.Read(stats,true);
        foreground=activity.Foreground();idle=o.idleFace?activity.Idle():0;
        DetectFrames();TickDesk();
        if(clock.Update(stats)&&!test)tray.ShowBalloonTip(4500,"Underbar",clock.rest?"Break complete":"Focus session complete",ToolTipIcon.Info);
        Poll();Frame();
        if(!locked&&!sleeping&&panel!=null&&linked&&!busy)Transmit(false);
    }
    string Countdown(){return (clock.left/60).ToString("00")+":"+(clock.left%60).ToString("00");}
    void Frame(){
        if(!ready||quitting||locked||sleeping)return;
        if(o.Expire(DateTime.UtcNow)&&!test)try{o.Save();}catch{}
        scene=rules.Choose(o,stats,song,clock,foreground,idle,DateTime.UtcNow);
        scene=EightRoute(Route(scene));render.song=song;render.game=rules.gameName;
        int intensity=DisplayLevel();
        DrawDisplay(intensity);UpdateGames();UpdateInfo();LiveEight();
        Set(autoBtn,o.pin<0);
        mode.Text=WhyNow();
        if(page==0)for(int i=0;i<cards.Length;i++)if(cards[i]!=null&&!cards[i].IsDisposed)Set(cards[i],scene==i);
        if(why!=null&&page==1)why.Text=fpsState+Environment.NewLine+(song.present?song.source+(song.playing?" playing":" paused"):song.error.Length>0?song.error:"No active player");
        if(why!=null&&page==3)why.Text=Countdown()+"    "+stats.mode;
        session.Text=(clock.rest?"Break":"Focus")+"     "+Countdown();
        run.Text=clock.running?"Pause timer":clock.left==0?"Restart timer":clock.left<clock.length?"Resume timer":"Start timer";
        cover.Image=o.art?song.art:null;
        track.Text=song.present?(song.title==""?song.source:song.title):o.spotify?"Spotify":"Windows media";
        artist.Text=song.present?(song.playing?"Playing":"Paused")+(song.artist.Length>0?"   /   "+song.artist:""):song.error.Length>0?song.error:"Start playback to connect";
        string glyph=song.playing?"\uE769":"\uE768";if(play.glyph!=glyph){play.glyph=glyph;play.Invalidate();}
        play.Enabled=prev.Enabled=next.Enabled=song.present;
        if(DateTime.UtcNow>=until){
            string[] descs={"Select a dashboard to pin it. Turn Auto on to follow your current activity.",
                "Game detection uses foreground app names or FPS. Music follows a Windows media session. A pinned dashboard overrides both.",
                "Changing a slot pins My mix. Night dimming also caps LED brightness. Auto returns to your switching rules.",
                "Stopwatch toggles run and pause. Clear watch resets it. Turn Auto back on to resume automatic switching.",
                "Screen colours change the LCD. Edge effects drive the separate LED ring while connected. The strip previews all 60 lights.",
                "Auto gaming unpins and prioritises games. Windows FPS and PresentMon measure the game process. Afterburner is a fallback."};
            footer.Text=page>=18?newHints[page-18]:page==14&&!o.privacy&&o.usage?d.ai.accountStatus+"    /    "+d.ai.Describe(DateTime.UtcNow):page<6?descs[page]:hints[page];
        }
    }
    void DeviceState(){
        bool live=VendorActive()||Handover.GuiOpen();int found=0;
        try{found=Panel.Find().Length;}catch{}
        conn=found==1?(live?"L-Connect running":"USB detected"):found<1?"No USB LCD detected":"Multiple LCDs detected";
        link.Text="Preview   /   "+conn;
        link.ForeColor=Ink.muted;usb.Text=Standalone.ActionLabel(live,false);
        tips.SetToolTip(usb,"When L-Connect is active, exit its tray app first. Go standalone keeps L-Connect installed with its services stopped.");
    }
    void Connect(){
        if(busy)return;
        if(!linked&&(VendorActive()||Handover.GuiOpen())){OwnerDialog(false);return;}
        if(linked||wanted){wanted=false;Release();DeviceState();Notice("Display released. Select Connect USB to resume.");return;}
        DeviceState();
        if(Panel.Find().Length!=1){Notice("Use LCD mode in L-Connect and attach one 8.8-inch screen.");return;}
        if(Handover.GuiOpen()){MessageBox.Show(this,"Exit L-Connect 3 from the Windows tray first, then try again.","USB display");return;}
        StartUSB(false);
    }
    void StartUSB(bool borrow){if(busy||locked||sleeping||test)return;wanted=true;if(borrow)lease=new Handover();panel=new Panel();Transmit(true);}
    async void Transmit(bool start){
        busy=true;
        if(start){usb.Enabled=false;link.Text=lease!=null?"Waiting for L-Connect…":"Connecting…";}
        bool invert=o.flip;
        try{
            var device=panel;var sessionLease=lease;
            if(start){
                conn=await Task.Run(()=>{if(sessionLease!=null)sessionLease.Begin(o.windowsFPS&&assistant==null);return device.Start();});
            }
            using(var bmp=(Bitmap)screen.Image.Clone()){
                int level=DisplayLevel();
                if(level<100)using(var canvas=Graphics.FromImage(bmp))using(var veil=new SolidBrush(Color.FromArgb(255*(100-level)/100,Color.Black)))canvas.FillRectangle(veil,0,0,bmp.Width,bmp.Height);
                await Task.Run(()=>device.Show(bmp,invert));
            }
            if(start){
                linked=true;edge=new Edge();RefreshLights();usb.Text="Disconnect";link.Text="Live USB    /    1920 × 480";link.ForeColor=Ink.green;
                tips.SetToolTip(usb,"Release "+conn+" and return any borrowed services.");
            }
        }catch(Exception ex){
            Lost(start);Notice("USB   /   "+ex.Message,30);
            if(!Visible&&tries<=1)tray.ShowBalloonTip(5000,"USB disconnected",ex.Message,ToolTipIcon.Warning);
        }finally{busy=false;usb.Enabled=true;if(closing)Close();else if(resetPending){resetPending=false;if(locked||sleeping)Park();else RestartDisplay();}}
    }
    void Release(){
        linked=false;if(edge!=null){edge.Dispose();edge=null;}
        if(panel!=null){panel.Dispose();panel=null;}
        if(lease!=null){lease.Dispose();lease=null;}
    }
    void Cleanup(){
        quitting=true;StopDesk();EndTest();paintEdge.Stop();paintEdge.Dispose();if(assistant!=null){assistant.Dispose();assistant=null;}timer.Stop();timer.Dispose();Release();tray.Visible=false;tray.Dispose();trayMenu.Dispose();tips.Dispose();gameFrames.Dispose();sensors.Dispose();
        if(screen.Image!=null)screen.Image.Dispose();if(song.art!=null)song.art.Dispose();
    }
}
