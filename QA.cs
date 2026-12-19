using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Diagnostics;
using System.Text;
using System.Threading;
using System.Runtime.InteropServices;
class QA{
    static void Require(bool pass,string title){if(!pass)throw new Exception("Failed "+title);Console.WriteLine("PASS  "+title);}
    static string Post(Handset r,string pin,string action){
        using(var client=new WebClient()){
            client.Proxy=null;client.Headers["X-Underbar"]=pin;
            try{return client.UploadString(r.address+"go/"+action,"POST","");}catch(WebException ex){
                if(ex.Response!=null&&((HttpWebResponse)ex.Response).StatusCode==HttpStatusCode.Forbidden)return "Denied";throw;
            }
        }
    }
    static int Main(string[] args){
        if(args.Length==1&&args[0]=="--probe"){
            Console.WriteLine("USB enumeration only: LCD="+Panel.Find().Length+" LEDs="+Edge.Find().Length);
            try{using(var loop=new LoopAudio())loop.Probe();Console.WriteLine("Windows output loopback initialized, no stream started.");}
            catch(Exception err){Console.WriteLine("Output initialization error "+err.GetType().Name+" "+err.HResult.ToString("X")+" "+err.StackTrace);}
            var now=DateTime.UtcNow;
            var stats=new CodexReader().Read(CodexReader.Home(),now);
            Console.WriteLine("Codex session present="+(stats.sampled!=default(DateTime))+" validPrimary="+(stats.Left(false,now)>=0)+" validSecondary="+(stats.Left(true,now)>=0)+" tokens="+(stats.tokens>=0)+" taskEvent="+(stats.stage!=""));
            return 0;
        }
        try{
            HandoverTest.Verify();Checks.Run();
            int last=100;var h=new Handset();
            try{
                h.Start(IPAddress.Loopback,c=>last=c);
                using(var agent=new WebClient()){agent.Proxy=null;Require(agent.DownloadString(h.address).Contains("Frame lab"),"Loopback remote page");}
                Require(Post(h,h.pin,"22")=="Sent"&&last==22,"Remote AI dashboard");
                Require(Post(h,h.pin,"23")=="Sent"&&last==23,"Remote Work dashboard");
                Require(Post(h,h.pin,"25")=="Sent"&&last==25,"Remote media control mapping");last=100;
                Require(Post(h,"WRONG","1")=="Denied"&&last==100,"Reject invalid pairing");
                Require(Post(h,h.pin,"98")=="Denied"&&last==100,"Reject invalid command");
                Require(Post(h,h.pin,"1")=="Sent"&&last==1,"Authenticated dashboard switch");
                string old=h.pin;h.Stop();h.Start(IPAddress.Loopback,c=>last=c);
                Require(Post(h,old,"2")=="Denied"&&last==1,"Expired pairing");
            }finally{h.Stop();}
            var o=Options.Import("{\"home\":7,\"game\":true,\"games\":\"custom\"}");
            Require(o.home==7&&Rules.Match(o,"custom")&&o.boards.Count==1&&o.effect==1,"Old preferences");
            using(var sensors=new Sensors()){var s=new Stats();sensors.Sample(s);Thread.Sleep(300);sensors.Sample(s);
                Console.WriteLine("Core count "+s.cores.Length+"   GPU clock "+s.hz+"   VRAM "+s.vtotal);}
            return 0;
        }catch(Exception ex){Console.WriteLine(ex);return 1;}
    }
}
