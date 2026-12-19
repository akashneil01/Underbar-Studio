using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Drawing;
using System.Windows.Forms;
using System.Threading.Tasks;

// Two short, independent rendering processes. Only the FPS service supplies numbers.
static class FrameCheck {
    public static int Render(bool kernel){
        try{
            int pid=Process.GetCurrentProcess().Id;
            using(var host=new Form{ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=new Point(-20000,-20000),Opacity=0,FormBorderStyle=FormBorderStyle.None,ClientSize=new Size(193,30)})
            using(var view=new DisplayTest{Width=193,Height=30})
            using(var client=new FpsClient()){
                host.Controls.Add(view);
                host.Show();Application.DoEvents();
                view.Start();
                var watch=Stopwatch.StartNew();
                var stats=new Stats();int token=0,readings=0;bool warm=true;
                string problem="No samples";
                while(watch.ElapsedMilliseconds<7600&&!view.failed){
                    Application.DoEvents();
                    var packet=client.Request(pid,false,kernel);
                    if(packet!=null){
                        if(packet.error!=0)problem=packet.Problem();
                        if(!packet.warm||packet.token==0||token!=0&&token!=packet.token)warm=false;
                        token=packet.token;
                        if(packet.kernel==kernel&&!packet.pm&&packet.Apply(pid,stats))readings++;
                    }
                    Thread.Sleep(4);
                }
                bool ok=warm&&readings>0&&stats.low>0&&!view.failed;
                Console.WriteLine(token+"|"+(kernel?"Windows graphics":"DirectX")+"   "+stats.fps+" FPS   1% low "+stats.low+"   "+(ok?"PASS":problem+" / "+client.status+" / ready "+warm));
                return ok?0:1;
            }
        }catch(Exception ex){Console.WriteLine("0|"+ex.GetType().Name);return 2;}
    }
    public static string Run(){
        string first=null,summary="";bool ok=true;
        foreach(string flag in new[]{"--verify-dx","--verify-graphics"}){
            using(var p=Process.Start(new ProcessStartInfo(Application.ExecutablePath,flag){
                UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,WorkingDirectory=Application.StartupPath})){
                if(!p.WaitForExit(16000)){try{p.Kill();}catch{}return "Timed out waiting for "+flag;}
                var parts=p.StandardOutput.ReadToEnd().Trim().Split('|');
                if(parts.Length!=2)return "Missing report for "+flag+" (exit "+p.ExitCode+")";
                if(first==null)first=parts[0];
                ok&=first!="0"&&parts[0]==first&&p.ExitCode==0;
                summary+=parts[1]+Environment.NewLine;
            }
            Thread.Sleep(750);
        }
        return summary+(ok?"PASS   Same prestarted trace across both processes":"Check capture and trace continuity");
    }
}
partial class Studio {
    void RecordUpgrade(string msg){
        if(test)return;
        try{
            Directory.CreateDirectory(Options.Folder);
            File.WriteAllText(Path.Combine(Options.Folder,"fps-check.txt"),DateTime.Now.ToString("s")+"   "+Application.ProductVersion+"   "+FramesSetup.State()+Environment.NewLine+msg+Environment.NewLine+
                "USB "+(linked?"connected":"waiting")+"   LEDs "+(edge==null?"inactive":edge.status)+"   Auto "+(o.pin<0)+"   Live limits "+o.liveLimits);
        }catch{}
    }
    async Task VerifyUpgrade(){
        if(matched||locked||sleeping||quitting){RecordUpgrade("Check deferred during gameplay, sleep or lock.");return;}
        RecordUpgrade("Testing two renderers");
        string outcome=await Task.Run(()=>FrameCheck.Run());
        if(quitting)return;
        RecordUpgrade(outcome);
        testStatus=outcome.Contains("PASS   Same")?"Both FPS sources and trace reuse verified":"Check the FPS diagnostic in Local AppData.";
    }
}