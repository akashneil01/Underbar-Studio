using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
using System.Threading.Tasks;

class FrameSeries {
    class Point {public double t,ms;}
    readonly Dictionary<string,Queue<Point>> streams=new Dictionary<string,Queue<Point>>();
    int chain=-1,ms=-1,time=-1,pid=-1;
    double latest;
    readonly Stopwatch fresh=new Stopwatch();
    public void Read(string row,int target){
        if(String.IsNullOrEmpty(row)||row.Length>8192)return;
        string[] f=row.Split(',').Select(x=>x.Trim().Trim((char)34)).ToArray();
        if(ms<0){
            ms=Array.IndexOf(f,"MsBetweenPresents");if(ms<0)ms=v2=Array.IndexOf(f,"FrameTime");chain=Array.IndexOf(f,"SwapChainAddress");time=Array.IndexOf(f,"TimeInSeconds");pid=Array.IndexOf(f,"ProcessID");if(time<0)time=Array.IndexOf(f,"CPUStartTime");
            if(time<0||pid<0||chain<0)ms=-1;
            return;
        }
        if(ms>=f.Length||chain>=f.Length||time>=f.Length||pid>=f.Length||f[pid]!=target.ToString(CultureInfo.InvariantCulture))return;
        double t,v;
        if(!Double.TryParse(f[ms],NumberStyles.Float,CultureInfo.InvariantCulture,out v)||!(v>0&&v<10000)||
           !Double.TryParse(f[time],NumberStyles.Float,CultureInfo.InvariantCulture,out t)||!(t>=0&&t<1e8))return;
        if(f[time]!=null&&ms==v2)t/=1000.0;
        Add(f[chain],t,v);
    }
    int v2=-2;
    public void Add(string key,double t,double v){
        lock(streams){
            Queue<Point> data;
            if(!streams.TryGetValue(key,out data)){
                if(streams.Count>=16)streams.Remove(streams.OrderBy(k=>k.Value.Last().t).First().Key);
                data=streams[key]=new Queue<Point>();
            }
            data.Enqueue(new Point{t=t,ms=v});latest=Math.Max(t,latest);
            while(data.Count>0&&(latest-data.Peek().t>30||data.Count>20000))data.Dequeue();
            fresh.Restart();
        }
    }
    public bool Apply(Stats s){
        lock(streams){
            if(!fresh.IsRunning||fresh.Elapsed.TotalSeconds>3)return false;
            if(streams.Count==0)return false;
            var data=streams.Values.OrderByDescending(x=>x.Count(pt=>pt.t>=latest-2)).First();
            var recent=data.Where(x=>x.t>=latest-2).ToArray();if(recent.Length<4)return false;
            s.fps=(int)Math.Round(1000/recent.Average(x=>x.ms));s.low=-1;
            s.frameMS=recent.Last().ms;s.pointOne=-1;
            double avg=recent.Average(q=>q.ms);
            s.stutters=data.Count(pt=>pt.ms>Math.Max(33.33,avg*2.5));
            if(data.Count>=100){
                var sorted=data.Select(x=>x.ms).OrderByDescending(x=>x).ToArray();
                s.low=(int)Math.Round(1000/sorted.Take((data.Count+99)/100).Average());
                if(data.Count>=1000)s.pointOne=(int)Math.Round(1000/sorted.Take((data.Count+999)/1000).Average());
            }
            if(s.frames.Count>0)s.frames[s.frames.Count-1]=s.fps;
            return s.fps>0;
        }
    }
}
class GameFrames:IDisposable {
    const string path=@"C:\Program Files\NVIDIA Corporation\FrameViewSDK\bin\PresentMon_x64.exe";
    public static bool Installed {get{return File.Exists(path);}}
    Process proc;FrameSeries series;string session;
    int pid;DateTime lastSeen,started,backOff;
    public string status="";
    static ProcessStartInfo Launch(string args){
        return new ProcessStartInfo(path,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Path.GetDirectoryName(path)};
    }
    public void Tick(int target,Stats s,bool enabled){
        DateTime now=DateTime.UtcNow;
        if(!enabled||!Installed){Stop();backOff=DateTime.MinValue;status=enabled?"PresentMon unavailable":"";return;}
        if(target>0)lastSeen=now;
        if(proc!=null&&(proc.HasExited||now>lastSeen.AddSeconds(6)||target>0&&target!=pid)){
            if(proc.HasExited&&target==pid&&now<started.AddSeconds(10)){
                status="PresentMon exit "+proc.ExitCode+" / Try Windows FPS";backOff=now.AddSeconds(20);
            }
            Stop();
        }
        if(proc==null&&target==0){status="";backOff=DateTime.MinValue;return;}
        if(proc==null&&target>0&&now>=backOff){
            pid=target;started=now;
            session="Underbar_"+Guid.NewGuid().ToString("N");
            var counts=series=new FrameSeries();
            try{
                var p=new Process{StartInfo=Launch("--process_id "+target+" --session_name "+session+" --output_stdout --no_console_stats --v1_metrics --no_track_input --no_track_gpu --timed 900 --terminate_after_timed")};
                p.OutputDataReceived+=(sender,e)=>counts.Read(e.Data,target);
                p.ErrorDataReceived+=(sender,e)=>{};
                p.Start();proc=p;p.BeginOutputReadLine();p.BeginErrorReadLine();
            }catch{Stop();backOff=now.AddSeconds(20);status="Could not start PresentMon";}
        }
        if(proc!=null){
            if(target>0&&series.Apply(s))status="PresentMon";
            else status=now>started.AddSeconds(6)?"No frames / Try Windows FPS":"Starting PresentMon";
        }
    }
    void Stop(){
        var p=proc;string tag=session;proc=null;pid=0;
        if(p==null)return;
        try{
            if(!p.HasExited){
                // End only our own uniquely named measurement session.
                var stop=Process.Start(Launch("--session_name "+tag+" --terminate_existing_session"));
                if(stop!=null)stop.Dispose();
            }
        }catch{}finally{p.Dispose();}
    }
    public void Dispose(){Stop();}
}
