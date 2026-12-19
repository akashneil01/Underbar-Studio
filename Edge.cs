// 8.8-inch lighting transport. Protocol credit: immortalbob (CC BY 4.0). See README.
using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

class Hue {
    public static Color Wheel(double h){
        double v=(h-Math.Floor(h))*6;int n=(int)v;
        int hi=255,lo=50,x=(int)(lo+(hi-lo)*(v-n)),y=hi+lo-x;
        switch(n){case 0:return Color.FromArgb(hi,x,lo);case 1:return Color.FromArgb(y,hi,lo);
        case 2:return Color.FromArgb(lo,hi,x);case 3:return Color.FromArgb(lo,y,hi);
        case 4:return Color.FromArgb(x,lo,hi);default:return Color.FromArgb(hi,lo,y);}
    }
    public static Color Mix(Color a,Color b,double f){f=Math.Min(1,Math.Max(0,f));return Color.FromArgb((int)(a.R+(b.R-a.R)*f),(int)(a.G+(b.G-a.G)*f),(int)(a.B+(b.B-a.B)*f));}
    public static double Wave(double x){return .5-.5*Math.Cos(2*Math.PI*x);}
    public static Color Heat(int c){return c<0?Color.FromArgb(90,108,130):c<65?Mix(Wheel(.51),Wheel(.29),(c-35)/30.0):Mix(Wheel(.16),Wheel(0),(c-65)/20.0);}
}
sealed class EdgeState {
    #if !BOOT_ONLY
    public StatusRing statusRing;
#endif
    public int effect,brightness,period,temp;
    public bool reverse;
    public Color a,b; public Sound audio;public Color[] border;
    public double beat,bass,front,treble; public int style;
    public double completion;public int fps,goal,limit;public bool alert;
    public static string[] effects={"Leave unchanged","Match dashboard","Spectrum","Breathe","Solid","Comet","GPU temperature","Lights off","Album colours","Audio spectrum","Screen edges","Thermal alert","Timer progress","FPS target"};
    public static string[] swatches={"Ice","Mint","Violet","Pink","Amber","White"};
    public static Color[] colors={Color.FromArgb(38,188,255),Color.FromArgb(40,255,156),Color.FromArgb(150,63,255),Color.FromArgb(255,36,129),Color.FromArgb(255,132,25),Color.White};
    public Color At(int i,double sec){
        double u=i/60.0,phase=sec/Math.Max(1,period)*(reverse?-1:1);
        Color c=Color.Black;
        switch(effect){
            case 15:{
                int index=i<30?i:59-i,k=index/10;float peak=0;
                if(audio!=null)for(int q=k*12;q<k*12+12;q++)peak=Math.Max(peak,audio.bands[q]);
                Color tone=k==0?a:k==1?Hue.Mix(a,b,.6):b;
                c=Hue.Mix(Color.Black,tone,.04+.96*Math.Max(0,Math.Min(1,peak*10-(index%10))));break;
            }
            case 16:{double p=sec%3.4;c=Hue.Mix(Color.Black,a,.035+.58*Math.Exp(-Math.Pow((p-.45)*9,2))+.38*Math.Exp(-Math.Pow((p-.78)*10,2)));break;}
            case 14:{
                double r=Math.Abs(i%30-14.5)/14.5;
                if(reverse)r=1-r;
                double wave=Math.Exp(-Math.Pow((r-front)*4.2,2));
                double amp=style==1?.07+.83*beat+.14*bass:
                    style==2?.06+(r<bass*.72+.28*beat?.28+.48*bass:0)+.22*treble:
                    .06+.12*bass+.73*wave+.26*beat;
                Color tone=Hue.Mix(a,b,Math.Min(1,r*.7+.28*treble));
                if(treble>.55&&i%5==0)tone=Hue.Mix(tone,Color.White,(treble-.55)*1.3);
                c=Hue.Mix(Color.Black,tone,amp);break;
            }
            case 8:case 1:c=Hue.Mix(a,b,Hue.Wave(u-phase));break;
            case 2:c=Hue.Wheel(u-phase);break;
            case 3:c=Hue.Mix(Color.Black,a,.09+.91*Hue.Wave(phase));break;
            case 4:c=a;break;
            case 5:c=Hue.Mix(Color.Black,a,Math.Pow(Hue.Wave(u-phase),9));break;
            case 6:c=Hue.Heat(temp);break;
            case 9:if(audio!=null)c=Hue.Mix(Color.Black,Hue.Wheel(phase+u),Math.Min(1,audio.bands[(int)(Math.Abs(i-29.5)*1.2)]*1.35));break;
            case 10:if(border!=null)c=border[reverse?59-i:i];break;
            case 11:c=temp>=limit?Hue.Mix(Color.DarkRed,Color.OrangeRed,Hue.Wave(sec)):Hue.Heat(temp);break;
            case 12:c=(reverse?59-i:i)<completion*60?a:Hue.Mix(Color.Black,a,.035);break;
            case 13:c=fps<=0?Color.FromArgb(30,42,63):fps>=goal?Color.SpringGreen:fps>=goal*.8?Color.Orange:Color.OrangeRed;break;
        }
        if(alert)c=Hue.Mix(c,Color.White,Hue.Wave(sec*1.8));
#if !BOOT_ONLY
        if(statusRing!=null&&effect!=7&&effect!=0)c=statusRing.Pixel(c,i,sec);
#endif
        return Hue.Mix(Color.Black,c,brightness/100.0);
    }
    public byte[] Packet(int offset,double sec){
        if(offset!=0&&offset!=20&&offset!=40)throw new ArgumentException();
        byte[] p=new byte[64];p[0]=17;p[1]=(byte)offset;
        for(int j=0;j<20;j++){var c=At(offset+j,sec);p[4+3*j]=c.R;p[5+3*j]=c.G;p[6+3*j]=c.B;}
        return p;
    }
}
sealed class Edge:IDisposable {
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out uint count,ref Guid id,string dev,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(ref Guid id,string dev,[Out]char[] names,uint n,uint flags);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern SafeFileHandle CreateFile(string path,uint access,uint share,IntPtr sa,uint mode,uint flags,IntPtr tmp);
    [DllImport("winusb.dll",SetLastError=true)]static extern bool WinUsb_Initialize(SafeFileHandle dev,out IntPtr h);
    [DllImport("winusb.dll")]static extern bool WinUsb_Free(IntPtr h);
    [DllImport("winusb.dll",SetLastError=true)]static extern bool WinUsb_SetPipePolicy(IntPtr h,byte ep,uint policy,uint size,ref uint timeout);
    [DllImport("winusb.dll",SetLastError=true)]static extern bool WinUsb_WritePipe(IntPtr h,byte ep,byte[] data,uint len,out uint n,IntPtr ov);
    [DllImport("winusb.dll",SetLastError=true)]static extern bool WinUsb_ReadPipe(IntPtr h,byte ep,[Out] byte[] data,uint len,out uint n,IntPtr ov);
    public static string[] Find(){
        var id=new Guid("1D4B2365-4749-48EA-B38A-7C6FDDDD7E26");uint n;
        if(CM_Get_Device_Interface_List_SizeW(out n,ref id,null,0)!=0||n<2)return new string[0];
        var paths=new char[n];if(CM_Get_Device_Interface_ListW(ref id,null,paths,n,0)!=0)return new string[0];
        return new string(paths).Split('\0').Where(x=>x.StartsWith(@"\\?\usb#vid_0416&pid_8050#",StringComparison.OrdinalIgnoreCase)).Distinct().ToArray();
    }
    volatile EdgeState frame;
    public volatile string status="Ready";
    readonly ManualResetEvent end=new ManualResetEvent(false);
    Thread worker;
    SafeFileHandle handle;IntPtr h;
    static void Check(bool ok){if(!ok)throw new IOException("LED USB error "+Marshal.GetLastWin32Error());}
    void Write(byte[] buf){
        uint n;Check(WinUsb_WritePipe(h,1,buf,64,out n,IntPtr.Zero));if(n!=64)throw new IOException("Short LED transfer");
    }
    void Open(){
        var paths=Find();if(paths.Length!=1)throw new IOException("Expected one 8.8-inch LED device");
        handle=CreateFile(paths[0],0xc0000000,0,IntPtr.Zero,3,0x40000080,IntPtr.Zero);
        Check(!handle.IsInvalid);Check(WinUsb_Initialize(handle,out h));
        uint timeout=850;Check(WinUsb_SetPipePolicy(h,1,3,4,ref timeout));Check(WinUsb_SetPipePolicy(h,129,3,4,ref timeout));
        var ask=new byte[64];ask[0]=16;Write(ask);
        uint n;var reply=new byte[64];Check(WinUsb_ReadPipe(h,129,reply,64,out n,IntPtr.Zero));
        if(n<3||reply[0]!=16||reply[1]==0)throw new IOException("LED identity check failed");
        status="Connected  /  LED "+reply[1]+"."+reply[2];
    }
    void Close(){
        if(h!=IntPtr.Zero){WinUsb_Free(h);h=IntPtr.Zero;}
        if(handle!=null){handle.Dispose();handle=null;}
    }
    public void Set(EdgeState f){
        frame=f;if(worker!=null||f.effect==0)return;
        worker=new Thread(Loop){IsBackground=true,Name="Underbar LEDs"};worker.Start();
    }
    void Loop(){
        var time=Stopwatch.StartNew();DateTime retry=DateTime.MinValue;byte[][] prev=new byte[3][];
        try{
            while(!end.WaitOne(50)){
                var f=frame;
                if(f.effect==0){Close();status="Released";retry=DateTime.MinValue;continue;}
                if(DateTime.UtcNow<retry)continue;
                try{
                    if(h==IntPtr.Zero){Open();prev=new byte[3][];}
                    if(end.WaitOne(0))break;
                    double t=time.Elapsed.TotalSeconds;
                    var batch=new[]{f.Packet(0,t),f.Packet(20,t),f.Packet(40,t)};
                    if(prev[0]!=null&&Enumerable.Range(0,3).All(i=>prev[i].SequenceEqual(batch[i])))continue;
                    foreach(var b in batch)Write(b);prev=batch;
                }catch(Exception ex){Close();status=ex.Message;retry=DateTime.UtcNow.AddSeconds(6);}
            }
        }finally{Close();}
    }
    public void Dispose(){end.Set();if(worker==null||worker.Join(1600))end.Dispose();}
}
