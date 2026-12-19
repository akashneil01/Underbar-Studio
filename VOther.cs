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

    void OtherPage(int n){
        if(n==10){
            Toggle("Weather & AQI",0,0,o.weather,v=>{o.weather=v;feeds.Reset();});
            Btn("Weather location",1,0,()=>{var loc=Ask("Location","City, latitude, longitude. When enabled, weather sends coordinates to Open-Meteo.",String.Format(CultureInfo.InvariantCulture,"{0}, {1}, {2}",o.city,o.latitude,o.longitude));
                if(loc==null)return;var vals=loc.Split(',');var lat=double.Parse(vals[1],CultureInfo.InvariantCulture);var lng=double.Parse(vals[2],CultureInfo.InvariantCulture);
                if(!(Math.Abs(lat)<=90&&Math.Abs(lng)<=180))throw new ArgumentException("Invalid coordinates");o.city=vals[0].Trim();o.latitude=lat;o.longitude=lng;feeds.Reset();Change();});
            Btn("Calendar  •  ICS",2,0,()=>Source("Calendar|*.ics",v=>o.calendar=v));Btn("World clocks",3,0,()=>{var val=Ask("World clocks","Up to four Windows time-zone IDs, separated by commas.",o.zones);if(val!=null){o.zones=val;Change();}});
            Btn("Quotes  •  CSV",0,1,()=>Source("Prices|*.csv",v=>o.quotes=v));Btn("Watchlist",1,1,()=>{var val=Ask("Symbols","Comma-separated CSV symbols. Leave blank to show all.",o.watchlist);if(val!=null){o.watchlist=val;Change();}});
            Btn("Ping host",2,1,()=>{var val=Ask("Latency","One host name or IP to ping every five seconds. Clear to turn off.",o.ping);if(val!=null){o.ping=val;Change();}});
            Toggle("Device batteries",3,1,o.devices,v=>o.devices=v);
            Toggle("Widget feed",0,2,o.feed,v=>o.feed=v);Btn("Open data folder",1,2,OpenData);Btn("Clear file sources",2,2,()=>{o.lyrics=o.calendar=o.quotes="";ticks=0;Change();});
            Btn("Data format guide",3,2,Guide);
        }else if(n==11)PhonePage();
        else if(n==12){
            Toggle("Privacy mode",0,0,o.privacy,v=>{o.privacy=v;ClearPrivate();ForgetAI();if(v){border=null;remote.Stop();}});
            Toggle("Low power",1,0,o.eco,v=>o.eco=v);Toggle("Global shortcuts",2,0,o.shortcuts,v=>{o.shortcuts=v;KeysOn();});Toggle("Taskbar pulse",3,0,o.pulse,v=>{o.pulse=v;KeysOn();});
            Btn("Backup settings",0,1,()=>Config(true,false));Btn("Restore settings",1,1,()=>Config(true,true));Btn("Startup options",2,1,()=>Page(15));Btn("Stop auto-start",3,1,()=>Startup(false));
            Btn("Open file location",0,2,()=>Process.Start("explorer.exe","/select,\""+Application.ExecutablePath+"\""));Btn("Open data folder",1,2,OpenData);Btn("Setup guide",2,2,Guide);Btn("All dashboards",3,2,ChooseAll);
        }else if(n==13){
            info=LabelAt(body,"",3,2,1049,116,15,Ink.text);
            Toggle("Auto reconnect",0,2,o.reconnect,v=>o.reconnect=v);Btn("Refresh USB",1,2,()=>{if(!linked&&!busy&&!wanted)DeviceState();});Btn("Check FPS",2,2,()=>Page(5));Btn("Session history",3,2,History);
        }
    }
}
static class Shortcut {
    public static void Make(string path,string app,string args){
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic shortcut=shell.CreateShortcut(path);
        try{shortcut.TargetPath=app;shortcut.Arguments=args;shortcut.WorkingDirectory=Path.GetDirectoryName(app);shortcut.IconLocation=app+",0";shortcut.Save();}
        finally{Marshal.FinalReleaseComObject(shortcut);Marshal.FinalReleaseComObject(shell);}
    }
}
