using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Net;
using System.Threading.Tasks;

partial class Studio {
    Desk d;
    bool matched,boot,wanted;
    int tries,ticks,profile=1,lastFace=-1,flashMsg,downloadCount;
    DateTime retryAt,reminder=DateTime.MaxValue,releaseTransfer;
    double previous,easeFps=-1,easePower=-1;
    readonly Stopwatch motion=Stopwatch.StartNew();
    readonly Feeds feeds=new Feeds();
    readonly LoopAudio output=new LoopAudio();
    readonly Timer animate=new Timer{Interval=125};
    Bitmap fading;double since;
    double cpu=-1,gpu=-1;
    Color[] border;
    [DllImport("user32.dll")]static extern bool RegisterHotKey(IntPtr h,int id,int mod,int key);
    [DllImport("user32.dll")]static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll")]static extern bool RegisterShellHookWindow(IntPtr h);
    [DllImport("user32.dll")]static extern bool DeregisterShellHookWindow(IntPtr h);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int RegisterWindowMessage(string msg);
    void KeysOn(){
        if(test)return;
        for(int i=0;i<8;i++)UnregisterHotKey(Handle,30+i);
        if(o.shortcuts)for(int i=0;i<8;i++)if(!RegisterHotKey(Handle,30+i,0x4003,o.hot[i]))Notice("A shortcut is already in use.",12);
        DeregisterShellHookWindow(Handle);
        if(o.pulse){flashMsg=RegisterWindowMessage("SHELLHOOK");RegisterShellHookWindow(Handle);}
    }
    protected override void WndProc(ref Message m){
        if(ready&&!quitting&&!test){
            if(m.Msg==revealMessage&&revealMessage!=0){Reveal();return;}
            if(m.Msg==0x218||m.Msg==0x2b1||m.Msg==0x219)Power(m.Msg,unchecked((int)m.WParam.ToInt64()));
            if(m.Msg==0x312){
                int k=m.WParam.ToInt32()-30;
                if(k>=4)QuickAction(k);else if(k==2)Pin(-1);else if(k==3){if(Visible)Hide();else Reveal();}
                else if(k==0||k==1)Pin((scene+(k==0?Options.titles.Length-1:1))%Options.titles.Length);
            }
            if(o.pulse&&flashMsg!=0&&m.Msg==flashMsg&&m.WParam.ToInt64()==0x8006)d.lastPulse=DateTime.UtcNow;
        }
        base.WndProc(ref m);
    }
    void BeginDesk(){
        if(test)return;BootEight();WTSRegisterSessionNotification(Handle,0);KeysOn();output.enabled=Listening;output.Start();
        try{d.last=RunLog.History().LastOrDefault();}catch{}
        animate.Tick+=(a,e)=>Motion();animate.Start();Remind();
    }
    void Remind(){reminder=o.breakEvery==0?DateTime.MaxValue:DateTime.UtcNow.AddMinutes(o.breakEvery);}
    void StopDesk(){
        StopBatch();if(!test)SaveDay();frameClient.Dispose();
        animate.Stop();animate.Dispose();output.Dispose();remote.Stop();render.CloseWall();
        if(fading!=null)fading.Dispose();
        if(!test){if(IsHandleCreated)WTSUnRegisterSessionNotification(Handle);for(int i=0;i<8;i++)UnregisterHotKey(Handle,30+i);DeregisterShellHookWindow(Handle);
            if(d.current!=null&&d.current.sec>=5)try{d.current.Save();}catch{}}
    }
    void SetEffect(){
        lights.audio=d.sample;lights.limit=o.threshold;lights.goal=d.target;lights.fps=stats.fps;
        lights.temp=o.effect==11?Math.Max(stats.gt,stats.ct):stats.gt;
        lights.alert=!o.privacy&&!o.quietNow&&o.pulse&&(DateTime.UtcNow-d.lastPulse).TotalSeconds<2.6&&o.effect!=7;
        lights.completion=(double)clock.left/Math.Max(1,clock.length);lights.border=border;
        if(!o.smartRing&&!o.quietNow&&!o.privacy&&o.usage&&o.signal&&o.effect!=7&&o.effect!=0){
            var now=DateTime.UtcNow;
            if(scene==22||scene==23){
                if(o.usage&&!o.privacy&&d.ai.Low(o.warnAt,now)){lights.effect=3;lights.a=Color.Orange;lights.period=4;}
                else if(d.ai.data.Stage(now)=="Working"){lights.effect=5;lights.a=Color.MediumTurquoise;lights.period=3;}
            }
            if(o.donePulse&&d.ai.Pulse(now)){lights.effect=3;lights.a=Color.SpringGreen;lights.period=2;}
        }
        if(o.effect==8){lights.a=d.cover;lights.b=d.cover2;}
    }
    void Edges(){
        if(o.effect==0||o.effect==7||o.effect!=10&&ActiveLight()!=2||!linked||o.privacy||test){border=null;return;}
        try{
            var screenArea=Screen.PrimaryScreen.Bounds;
            using(var bmp=new Bitmap(screenArea.Width,8))using(var g=Graphics.FromImage(bmp)){
                var result=new Color[60];
                for(int k=0;k<2;k++){
                    g.CopyFromScreen(screenArea.Left,k==0?screenArea.Bottom-10:screenArea.Top+2,0,0,bmp.Size);
                    for(int i=0;i<30;i++){
                        int r=0,b=0,green=0;
                        for(int j=0;j<16;j++){var pix=bmp.GetPixel((int)((i+j/16.0)*bmp.Width/30),j%8);
                            r+=pix.R;b+=pix.B;green+=pix.G;}
                        result[k==0?i:59-i]=Color.FromArgb(r/16,green/16,b/16);
                    }
                }if(border!=null)for(int z=0;z<60;z++)result[z]=Hue.Mix(border[z],result[z],.23);border=result;
            }
        }catch{border=null;}
    }
    void TickDesk(){
        ticks++;var now=DateTime.UtcNow;var sec=motion.Elapsed.TotalSeconds;
        d.phase=sec;
        if(!test){
            output.enabled=Listening;WorkTick(sec-previous,now);
            feeds.Files(o,d,stats,song,ticks);feeds.Weather(o,d);feeds.Poll(o,d,ticks);Recover();
            if(now>=reminder){tray.ShowBalloonTip(5000,"Underbar","Time for a stretch and a screen break.",ToolTipIcon.Info);d.lastPulse=now;Remind();}
        }
        if(matched){profile=o.Profile(foreground,out d.target,out d.board);}
        else if(d.current==null){d.board=-1;d.target=o.goal;profile=1;}
        d.TickRun(o,foreground,matched,stats,now,sec-previous,!test);if(!test)PulseEight(now,sec-previous);previous=sec;
        if(matched&&d.current!=null){
            if(stats.fps>0)d.current.fpsSource=fpsFrom;
            else if(d.current.sec>=5)d.current.fpsIssue=fpsState;
        }
        d.task="";string exe=foreground.ToLowerInvariant();
        if(exe=="resolve")d.task="DaVinci Resolve";if(exe.StartsWith("lightroom"))d.task="Lightroom";
        if(activity.down>o.download*1e6){if(++downloadCount>=3)releaseTransfer=now.AddSeconds(5);}else downloadCount=0;
        d.traffic.Add((int)Math.Max(0,activity.down/1000));if(d.traffic.Count>90)d.traffic.RemoveAt(0);
        if(matched||probe!=null){if(d.timings.Count==90)d.timings.RemoveAt(0);d.timings.Add(stats.frameMS>0?(int)Math.Round(stats.frameMS):-1);}
        else d.timings.Clear();
        if(!test)SignalsTick(now);if(o.eco)Edges();
        if(o.privacy)d.line="";
        render.RecordTraces(stats);
    }
    int Route(int baseFace){
        if(probe!=null)return 1;
        if(o.pin>=0){d.board=o.layout;return o.pin;}
        if(o.game&&baseFace==1&&rules.reason!="Home"){
            if(matched)profile=o.Profile(foreground,out d.target,out d.board);return profile;}
        if(o.timed&&baseFace==3&&rules.reason!="Home")return 3;
        if(o.autoMeet&&d.meeting){rules.reason="Teams";return 11;}
        if(o.summary&&o.game&&d.current==null&&DateTime.UtcNow<d.until){rules.reason="Recap";return 15;}
        if(!o.privacy&&o.ai&&d.ai.IsAI(DateTime.UtcNow)){rules.reason="AI";return d.ai.name=="Claude"||d.ai.name=="Gemini"?26:22;}
        if(!o.privacy&&o.autoFlow&&flow){rules.reason="Work";return 23;}
        if(o.work&&(d.task!=""||d.progress>=0)){rules.reason="Work";return 10;}
        if(baseFace==4&&rules.reason!="Home")return song.video?20:o.musicView;
        if(o.transfers&&(DateTime.UtcNow<releaseTransfer||d.eta>=0)){rules.reason="Network";return 12;}
        return baseFace;
    }
    void Motion(){
        if(switching||sleeping||locked||!ready||quitting||o.eco||test)return;
        if(o.effect==10||ActiveLight()==2)Edges();
        if(Visible||linked){
            if((scene==1&&o.smooth&&(Math.Abs(easeFps-stats.fps)>.6||Math.Abs(easePower-stats.power)>.6))||scene==25||scene==27||d.ModeSkin(o)==5||Overlay||hadOverlay||fading!=null||(scene==0&&o.smooth&&(Math.Abs(cpu-stats.cpu)>.6||Math.Abs(gpu-stats.gpu)>.6))||
            (scene==8||scene==9||scene==16||scene==17||scene==2&&o.sky||scene==4&&Listening||scene==19)){
                DrawDisplay(DisplayLevel());if(linked&&!busy&&panel!=null)Transmit(false);
            }else if(o.effect==9||o.effect==10){d.sample=output.current;RefreshLights();}
        }
    }
    void DrawDisplay(int intensity){
        double now=d.phase=motion.Elapsed.TotalSeconds;
        d.sample=Listening?output.current:new Sound();d.audio=d.sample.device;d.vol=d.sample.volume;d.Colours(song.art);
        int actual=stats.cpu,real=stats.gpu,rate=stats.fps,watts=stats.power;
        bool ease=scene==1&&lastFace==1&&o.smooth&&!o.eco&&probe==null;
        easeFps=!ease||rate<=0||easeFps<=0?rate:easeFps+(rate-easeFps)*.63;
        easePower=!ease||watts<0||easePower<0?watts:easePower+(watts-easePower)*.53;
        if(ease){stats.fps=(int)Math.Round(easeFps);stats.power=(int)Math.Round(easePower);}
        cpu=cpu<0||!o.smooth||o.eco?actual:cpu+(actual-cpu)*.53;
        gpu=gpu<0||!o.smooth||o.eco?real:gpu+(real-gpu)*.53;
        if(scene==0&&actual>=0&&real>=0){stats.cpu=(int)Math.Round(cpu);stats.gpu=(int)Math.Round(gpu);}
        Bitmap bmp;try{bmp=render.Render(stats,scene,100);}finally{stats.cpu=actual;stats.gpu=real;stats.fps=rate;stats.power=watts;}
        var old=screen.Image;
        if(!hadOverlay&&!test&&lastFace!=scene&&old!=null&&o.smooth&&!o.eco&&scene!=17&&probe==null&&o.move>0){
            if(fading!=null)fading.Dispose();fading=(Bitmap)old.Clone();since=now;
        }
        lastFace=scene;
        if(fading!=null){
            float f=(float)((now-since)/.44);
            if(f>=1||o.eco||scene==17){fading.Dispose();fading=null;}
            else using(var g=Graphics.FromImage(bmp))using(var ia=new ImageAttributes()){
                var mat=new ColorMatrix();mat.Matrix33=1-f;ia.SetColorMatrix(mat);
                g.DrawImage(fading,new Rectangle(o.move==2?-(int)(f*500):0,0,1920,480),0,0,1920,480,GraphicsUnit.Pixel,ia);
            }
        }
        OverlayCard(bmp);screen.Image=bmp;if(old!=null)old.Dispose();RefreshLights();
    }
}
