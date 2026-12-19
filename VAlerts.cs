using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Windows.Forms;
using U=System.Windows.Automation.AutomationElement;
using WinCondition=System.Windows.Automation.Condition;

partial class Options {
    public bool alerts=true,watchUI=false,alertLight=true;
    public int toastSeconds=10;
}
class DeskAlert {
    public DateTime stamp=DateTime.MinValue;
    public string source="",kind="",action="";
    public int duration;
    public bool Visible(DateTime time){return time>=stamp&&(time-stamp).TotalSeconds<duration;}
    public bool Attention{get{return kind=="Approval"||kind=="Input"||kind=="Limit";}}
    public Color Tint{get{return kind=="Complete"?Color.FromArgb(81,236,178):kind=="Error"?Color.FromArgb(255,101,125):Color.FromArgb(255,188,77);}}
    public string Title{get{return kind=="Complete"?"Task complete":kind=="Limit"?"Limit reached":kind=="Error"?"Task error":kind=="Approval"?"Approval needed":"Your input is needed";}}
    public void Show(string app,string state,DateTime now,int seconds){
        if(source==app&&kind==state&&(now-stamp).TotalSeconds<6)return;
        if(state=="Complete"&&Visible(now)&&kind!="Complete"&&source!=app)return;
        kind=state;source=app;stamp=now;
        duration=state=="Complete"?seconds:state=="Error"?Math.Max(20,seconds):Math.Max(60,seconds);
        action=state=="Complete"?"Review the result":state=="Limit"?"Check Settings > Usage":
            state=="Error"?"Check the error and retry if needed":state=="Approval"?"Review the pending permission":"Return to answer the question";
    }
    public void Clear(){duration=0;}
}
sealed class SignalState {
    public string phase="Watching";
    public int copies,stable,previous;
    public bool busy;
    public string Read(string next,int results,bool ready){
        if(next=="Working"){
            if(!busy){copies=results;busy=true;}
            stable=0;phase=next;return "";
        }
        if(next!=""&&next!="Idle"){
            if(next==phase)return "";
            phase=next;stable=0;busy=false;return next;
        }
        if(!busy){phase="Watching";return "";}
        if(!ready||results<=copies){stable=0;return "";}
        stable=results==previous?stable+1:1;previous=results;
        if(stable<2)return "";
        busy=false;phase="Complete";return phase;
    }
}
// Optional desktop accessibility reader. Only recognized control labels become events.
// No user text is stored, acted on or sent elsewhere.
sealed class AppWatch {
    [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr win,out int pid);
    [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
    IntPtr handle;
    int process,titleHash;
    string app="";
    SignalState signals=new SignalState();
    public sealed class Result {public UsageView usage=new UsageView();public string source="",eventName="",status="Waiting for a supported window";}
    static readonly string[] running={"stop generating","stop streaming","stop response","stop generating response","stop answering","stop task","stop turn","stop generating answer","stop streaming response","stop model response"};
    static readonly string[] approval={"approve","approve once","allow once","approve this session","allow this time","request for approval","approval required","approve and continue","allow this action"};
    static readonly string[] action={"user input required","your input is needed","waiting for your input","answer questions","submit answers","take over","take control","resume after sign-in","action required","waiting for approval"};
    static readonly string[] failed={"something went wrong","there was an error generating a response","network error","task failed","error in message stream","error generating response","retry generation"};
    static readonly string[] limit={"you've reached your usage limit","usage limit reached","you've hit your limit","you have reached your limit","weekly limit reached"};
    static readonly string[] finished={"task completed","response complete","task complete","response ready"};
    static bool Starts(string t,string[] words){return words.Any(w=>t==w||t.StartsWith(w+".",StringComparison.Ordinal)||t.StartsWith(w+" ",StringComparison.Ordinal)||t.StartsWith(w+":",StringComparison.Ordinal));}
    internal static string Classify(string label,bool button){
        if(String.IsNullOrEmpty(label)||label.Length>450)return "";
        string t=label.Trim().ToLowerInvariant().Replace('’','\'').TrimEnd('.');
        if(button&&running.Contains(t))return "Working";
        if(approval.Contains(t))return "Approval";
        if(action.Contains(t))return "Input";
        if(Starts(t,limit))return "Limit";
        if(Starts(t,failed))return "Error";
        if(finished.Contains(t))return "Complete";
        if(button&&(t=="copy response"||t=="copy"||t=="good response"||t=="read aloud"))return "Copy";
        if(button&&(t=="send message"||t=="send"||t=="send prompt"||t=="start voice mode"||t=="use voice mode"||t=="voice mode"||t=="dictate"))return "Ready";
        return "";
    }
    static string Who(IntPtr h,bool web,bool more,out int pid,out int hash){
        hash=0;GetWindowThreadProcessId(h,out pid);
        using(var p=Process.GetProcessById(pid)){
            var exe=p.ProcessName;
            if(Workspace.Detect(exe,web,"",more)==""&&!web)return "";
            var title=new System.Text.StringBuilder(512);
            WindowTitle(h,title,512);string s=title.ToString();
            hash=s.GetHashCode();
            return Workspace.Detect(exe,web,s,more);
        }
    }
    [DllImport("user32.dll",CharSet=CharSet.Unicode,EntryPoint="GetWindowTextW")]static extern int WindowTitle(IntPtr h,System.Text.StringBuilder sb,int n);
    static WinCondition TypeIs(ControlType type){return new PropertyCondition(U.ControlTypeProperty,type);}
    public Result Check(bool web,bool limits,bool alerts=true,bool more=false){
        var result=new Result();
        try{
            IntPtr front=GetForegroundWindow();int id,hash;
            string found=Who(front,web,more,out id,out hash);
            if(found!=""&&(front!=handle||id!=process||hash!=titleHash)){
                handle=front;process=id;app=found;titleHash=hash;signals=new SignalState();
            }
            if(handle==IntPtr.Zero||!IsWindow(handle)||Who(handle,web,more,out id,out hash)!=app||id!=process||hash!=titleHash){
                handle=IntPtr.Zero;return result;
            }
            var root=U.FromHandle(handle);
            if(root==null)return result;
            int copies=0;bool ready=false;string phase="";int score=0;
            var ranks=new[]{"","Complete","Working","Error","Limit","Input","Approval"};
            var exact=approval.Concat(action).Concat(failed).Concat(limit).Concat(finished)
                .Select(x=>new PropertyCondition(U.NameProperty,Char.ToUpperInvariant(x[0])+x.Substring(1),PropertyConditionFlags.IgnoreCase)).Cast<WinCondition>().ToArray();
            var usageOpen=(app=="ChatGPT"||app=="Codex")&&limits&&root.FindFirst(TreeScope.Descendants,
                new OrCondition(new PropertyCondition(U.NameProperty,"Usage"),new PropertyCondition(U.NameProperty,"Usage limits")))!=null;
            if(!usageOpen&&!alerts)return result;
            var filter=new OrCondition(TypeIs(ControlType.Button),TypeIs(ControlType.StatusBar),TypeIs(ControlType.ToolTip),
                usageOpen?TypeIs(ControlType.Text):new AndCondition(TypeIs(ControlType.Text),new OrCondition(exact)),TypeIs(ControlType.ProgressBar));
            {var batch=new CacheRequest();
                batch.Add(U.NameProperty);batch.Add(U.ControlTypeProperty);batch.Add(U.IsOffscreenProperty);
                batch.AutomationElementMode=AutomationElementMode.None;
                using(batch.Activate()){
                    var nodes=root.FindAll(TreeScope.Descendants,filter);
                    foreach(U node in nodes){
                        var c=node.Cached;
                        string kind=Classify(c.Name,c.ControlType==ControlType.Button);
                        if(kind=="Copy"){copies++;continue;}
                        if(c.IsOffscreen)continue;
                        if(usageOpen)result.usage.Read(c.Name);
                        if(!alerts)continue;
                        if(kind=="Ready")ready=true;
                        int rank=Array.IndexOf(ranks,kind);if(rank>score){phase=kind;score=rank;}
                    }
                }
            }
            if(Who(handle,web,more,out id,out hash)!=app||hash!=titleHash||id!=process)return new Result();
            if(result.usage.Found)result.usage.seen=DateTime.UtcNow;
            result.source=app;result.eventName=signals.Read(phase,copies,ready);
            result.status=app+"   /   "+signals.phase;
        }catch{result.status="No accessible status controls";}
        return result;
    }
}
partial class Studio {
    AppWatch watch=new AppWatch();
    bool scanning;
    string uiStatus="Waiting for AI activity";
    async void ScanAI(){
        bool alerts=o.watchUI&&o.alerts;
        if(test||(!alerts&&!o.usage)||o.privacy||scanning||quitting||locked||sleeping)return;
        scanning=true;var agent=watch;
        try{
            var r=await Task.Run(()=>agent.Check(o.webAI,o.usage,alerts,o.moreAssistants));
            if(agent!=watch||quitting||o.privacy||locked||sleeping)return;
            uiStatus=r.status;if(r.usage.Valid(DateTime.UtcNow)&&o.usage)d.ai.visible=r.usage;
            if(alerts&&o.watchUI&&r.status.EndsWith(" /   Working"))d.TaskStatus(r.source,"Working",DateTime.UtcNow);
            if(alerts&&o.watchUI&&r.eventName!="")NotifyAI(r.source,r.eventName);
        }finally{scanning=false;}
    }
    void NotifyAI(string app,string state){
        if(!o.alerts||o.privacy||locked||sleeping)return;
        var old=d.alert.stamp;
        d.alert.Show(app,state,DateTime.UtcNow,o.toastSeconds);
        if(d.alert.stamp!=old){
            box.Dismiss("ai/"+app);d.TaskStatus(app,state,DateTime.UtcNow);if(state=="Complete")d.day.completed++;
            Receive(new Signal{app=app,channel=app,code=state,id="ai/"+app,job=2,body=d.alert.action,label=d.alert.Title,
                color=d.alert.Tint,pattern=state=="Complete"?5:2,zone=o.smartRing?2:7,rank=d.alert.Attention?3:2,seconds=d.alert.duration});
        }
        if(ready&&!test)Frame();
    }
    void AlertsPage(){
        Toggle("Panel alerts",0,0,o.alerts,v=>{o.alerts=v;ResetAlerts();});
        Toggle("App status controls",1,0,o.watchUI,v=>{o.watchUI=v;ResetAlerts();});
        Toggle("Browser titles",2,0,o.webAI,v=>{o.webAI=v;ForgetAI();});
        Toggle("Alert lighting",3,0,o.alertLight,v=>o.alertLight=v);
        Btn("Test done",0,1,()=>NotifyAI("ChatGPT","Complete"));Btn("Test approval",1,1,()=>NotifyAI("ChatGPT","Approval"));
        Btn("Test error",2,1,()=>NotifyAI("Codex","Error"));Btn("Dismiss",3,1,()=>{d.alert.Clear();box.Dismiss("ai/ChatGPT");box.Dismiss("ai/Codex");Frame();},true);
        Choices("Completion • seconds",0,2,new[]{5,10,15,20,30},o.toastSeconds,v=>o.toastSeconds=v);
        info=LabelAt(body,"",272,126,779,60,15,Ink.muted);
    }
    void ResetAlerts(){d.tasks.Clear();d.updated.Clear();box.Dismiss("ai/Claude");box.Dismiss("ai/Gemini");box.Dismiss("ai/ChatGPT");box.Dismiss("ai/Codex");watch=new AppWatch();uiStatus="Waiting for AI activity";d.alert=new DeskAlert();d.ai.visible=new UsageView();}
    void DrawAlert(Bitmap b){
        var a=d.alert;if(!o.alerts||o.privacy||!a.Visible(DateTime.UtcNow))return;
        using(var g=Graphics.FromImage(b)){
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            using(var surface=new SolidBrush(Color.FromArgb(10,17,30)))g.FillRectangle(surface,0,334,1920,146);
            using(var tone=new SolidBrush(a.Tint)){
                g.FillRectangle(tone,0,334,1920,4);g.FillRectangle(tone,25,361,9,91);
                using(var f=new Font("Segoe UI",37,FontStyle.Bold,GraphicsUnit.Pixel))g.DrawString(a.source.ToUpperInvariant(),f,tone,63,379);
                using(var f=new Font("Segoe UI Black",55,FontStyle.Regular,GraphicsUnit.Pixel))g.DrawString(a.Title,f,Brushes.White,343,360);
                using(var f=new Font("Segoe UI",35,FontStyle.Bold,GraphicsUnit.Pixel))g.DrawString(a.action,f,tone,1033,380);
                int progress=(int)(1920*Math.Max(0,1-(DateTime.UtcNow-a.stamp).TotalSeconds/a.duration));g.FillRectangle(tone,0,473,progress,7);
            }
        }
    }
}