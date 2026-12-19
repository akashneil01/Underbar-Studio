using System;
using System.Drawing;
using System.Globalization;
using System.Text.RegularExpressions;

// An optional, short-lived reading of labelled controls, independent of the Codex session cache.
sealed class UsageView {
    public int shortLeft=-1,weeklyLeft=-1;
    public DateTime seen;
    public bool Valid(DateTime now){return Found&&seen!=default(DateTime)&&now>=seen&&(now-seen).TotalMinutes<3;}
    public bool Found{get{return shortLeft>=0||weeklyLeft>=0;}}
    string pending="";
    public string shortWindow="5 HOUR";
    static readonly Regex pattern=new Regex(@"^\s*(?:your\s+)?(weekly|7[- ]days?|daily|24[- ]hours?|24h|5[- ]hours?|five[- ]hours?|5h)(?:\s+(?:usage|limit|allowance|rate|window|session|budget|plan)){0,4}[\s:·•]*(?:(\d{1,3}(?:\.\d+)?)\s*%\s*(left|remaining|used)?(?:\s.*)?)?$",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    public void Read(string label){
        if(String.IsNullOrWhiteSpace(label)||label.Length>145){pending="";return;}
        label=label.Trim().Replace('‑','-').Replace('–','-').Replace('\u00a0',' ');
        var m=pattern.Match(label);
        if(!m.Success&&pending!=""&&Regex.IsMatch(label,@"^(?:\d{1,3}(?:\.\d+)?\s*%.*|left|remaining|used)$",RegexOptions.IgnoreCase)){
            label=pending+" "+label;m=pattern.Match(label);
        }
        pending="";
        if(!m.Success)return;
        if(!m.Groups[3].Success){if(label.Length<80)pending=label;return;}
        double pct;if(!double.TryParse(m.Groups[2].Value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out pct)||pct>100)return;
        int left=(int)Math.Floor(m.Groups[3].Value.Equals("used",StringComparison.OrdinalIgnoreCase)?100-pct:pct);
        var window=m.Groups[1].Value.ToLowerInvariant();
        if(window.StartsWith("7")||window.StartsWith("w"))weeklyLeft=left;
        else{shortWindow=window.StartsWith("24")||window=="daily"?"DAILY":"5 HOUR";shortLeft=left;}
    }
    public string Age(DateTime now){int mins=(int)(now-seen).TotalMinutes;return mins<=0?"Seen just now":"Seen "+mins+"m ago";}
}
partial class Faces {
    void VisibleLimits(UsageView read,AiData usage,DateTime now){
        Left("CHATGPT   /   USAGE",925,63,35,citrus,450);
        Txt(read.Age(now),1860,64,30,dim,"",464,1);
        Stroke(line,2,926,108,1860,108);
        for(int i=0;i<2;i++){
            int x=i==0?927:1422,n=i==0?read.shortLeft:read.weeklyLeft;
            if(n<0){Allowance(x,i==0?usage.fast:usage.week,i==1,now,i==0?citrus:violet);continue;}
            Color tone=opt.warnAt>0&&n>=0&&n<=opt.warnAt?amber:i==0?citrus:violet;
            Left(i==0?read.shortWindow+"  LEFT":"WEEKLY  LEFT",x,155,30,dim,390);
            Left(n<0?"—":n+"%",x-5,246,116,tone,376);
            Meter(x,321,377,n,tone);
            Left(n<0?"Not reported":"Settings > Usage",x,395,32,n<0?dim:paper,390);
        }
        Stroke(line,2,1370,146,1370,418);
    }
}