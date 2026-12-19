using System;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Linq;
using System.Drawing;

sealed class Sound {
    public double beat,bass,treble,front=9;
    public float left,right;
    public float[] bands=new float[36],wave=new float[160];
    public double rmsL,rmsR;public int rate,bits;
    public int volume=-1;
    public string device="Default audio",status="Off";
}
sealed class LoopAudio:IDisposable {
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class Enumerator{}
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Default(IntPtr p,int flow,int role,out IntPtr d);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Activate(IntPtr p,ref Guid id,int ctx,IntPtr args,out IntPtr q);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int GetPtr(IntPtr p,out IntPtr q);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int GetInt(IntPtr p,out int v);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int GetFloat(IntPtr p,out float v);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Init(IntPtr p,int mode,uint flags,long duration,long period,IntPtr fmt,IntPtr session);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Service(IntPtr p,ref Guid id,out IntPtr result);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Action(IntPtr p);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Read(IntPtr p,out IntPtr data,out int size,out int flags,IntPtr pos,IntPtr t);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Release(IntPtr p,int n);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Props(IntPtr p,int access,out IntPtr q);
    [StructLayout(LayoutKind.Sequential)]struct Key {public Guid guid;public int pid;}
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Value(IntPtr p,ref Key k,IntPtr v);
    [DllImport("ole32.dll")]static extern int PropVariantClear(IntPtr p);
    static T Fn<T>(IntPtr p,int n) where T:class{return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(p),n*8),typeof(T));}
    static void OK(int r){Marshal.ThrowExceptionForHR(r);}
    static IntPtr Open(IntPtr d,string guid){IntPtr a;var id=new Guid(guid);OK(Fn<Activate>(d,3)(d,ref id,23,IntPtr.Zero,out a));return a;}
    static string Name(IntPtr d){
        IntPtr q=IntPtr.Zero,v=Marshal.AllocCoTaskMem(32);
        try{
            Marshal.Copy(new byte[32],0,v,32);
            OK(Fn<Props>(d,4)(d,0,out q));var k=new Key{guid=new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),pid=14};
            OK(Fn<Value>(q,5)(q,ref k,v));if(Marshal.ReadInt16(v)==31)return Marshal.PtrToStringUni(Marshal.ReadIntPtr(v,8));
        }catch{}finally{PropVariantClear(v);Marshal.FreeCoTaskMem(v);if(q!=IntPtr.Zero)Marshal.Release(q);}
        return "Windows output";
    }
    public volatile Sound current=new Sound();
    public volatile bool enabled,readLevel;
    public volatile int level=-1;
    static int Level(){
        IntPtr en=IntPtr.Zero,d=IntPtr.Zero,vol=IntPtr.Zero;
        object obj=new Enumerator();
        try{
            var unknown=Marshal.GetIUnknownForObject(obj);
            try{var iid=typeof(IMMDeviceEnumerator).GUID;OK(Marshal.QueryInterface(unknown,ref iid,out en));}finally{Marshal.Release(unknown);}
            OK(Fn<Default>(en,4)(en,0,1,out d));vol=Open(d,"5CDF2C82-841E-4546-9722-0CF74078229A");
            float v;int mute;
            OK(Fn<GetFloat>(vol,9)(vol,out v));OK(Fn<GetInt>(vol,15)(vol,out mute));
            return mute!=0?0:(int)Math.Round(v*100);
        }finally{foreach(var ptr in new[]{en,d,vol})if(ptr!=IntPtr.Zero)Marshal.Release(ptr);Marshal.ReleaseComObject(obj);}
    }
    public volatile int sensitivity=1;
    volatile bool done;
    Thread worker;
    public void Start(){worker=new Thread(Run){IsBackground=true};worker.SetApartmentState(ApartmentState.MTA);worker.Start();}
    void Run(){
        while(!done){
            if(!enabled){try{level=readLevel?Level():-1;}catch{level=-1;}Thread.Sleep(250);continue;}
            try{Listen();}catch(Exception ex){current=new Sound{status="Audio unavailable "+ex.HResult.ToString("X")};Thread.Sleep(1300);}
        }
    }
    const int N=2048;
    readonly float[] data=new float[N];
    int cursor;
    public Sound Spectrum(int rate){
        var outp=new Sound();double[] x=new double[N],y=new double[N];
        for(int i=0,j=0;i<N;i++){
            x[j]=data[(cursor+i)%N]*(.5-.5*Math.Cos(2*Math.PI*i/N));
            int bit=N/2;while(bit>0&&(j&bit)!=0){j^=bit;bit>>=1;}j^=bit;
        }
        for(int len=2;len<=N;len*=2){
            double a=-2*Math.PI/len,c=Math.Cos(a),s=Math.Sin(a);
            for(int i=0;i<N;i+=len){double u=1,v=0;
                for(int k=i;k<i+len/2;k++){
                    int r=k+len/2;double re=x[r]*u-y[r]*v,im=x[r]*v+y[r]*u;
                    x[r]=x[k]-re;y[r]=y[k]-im;x[k]+=re;y[k]+=im;
                    double z=u*c-v*s;v=u*s+v*c;u=z;
                }
            }
        }
        for(int i=0;i<36;i++){
            int start=Math.Max(1,(int)(38*Math.Pow(450,i/36.0)*N/rate)),end=Math.Max(start+1,(int)(38*Math.Pow(450,(i+1)/36.0)*N/rate));
            double top=0;for(int j=start;j<end&&j<N/2;j++)top=Math.Max(top,Math.Sqrt(x[j]*x[j]+y[j]*y[j])*4/N);
            outp.bands[i]=(float)Math.Min(1,Math.Max(0,1+Math.Log10(top+1e-7)/3.4));
        }
        for(int i=0;i<160;i++)outp.wave[i]=data[(cursor+N-800+5*i)%N];
        return outp;
    }
    public void Push(float x){data[cursor++]=x;cursor%=N;}
    public void Probe(){Listen(true);}
    void Listen(bool check=false){
        IntPtr en=IntPtr.Zero,d=IntPtr.Zero,a=IntPtr.Zero,f=IntPtr.Zero,cap=IntPtr.Zero,vol=IntPtr.Zero;
        object obj=new Enumerator();
        try{
            var unknown=Marshal.GetIUnknownForObject(obj);
            try{var iid=typeof(IMMDeviceEnumerator).GUID;OK(Marshal.QueryInterface(unknown,ref iid,out en));}finally{Marshal.Release(unknown);}
            OK(Fn<Default>(en,4)(en,0,1,out d));var name=Name(d);
            a=Open(d,"1CB9AD4C-DBFA-4c32-B178-C2F568A703B2");
            try{vol=Open(d,"5CDF2C82-841E-4546-9722-0CF74078229A");}catch{}
            OK(Fn<GetPtr>(a,8)(a,out f));
            int ch=Marshal.ReadInt16(f,2),rate=Marshal.ReadInt32(f,4),bits=Marshal.ReadInt16(f,14),tag=(ushort)Marshal.ReadInt16(f);
            if(tag==65534)tag=Marshal.ReadInt16(f,24);
            if(ch<1||ch>32||rate<8000||!(bits==32&&(tag==1||tag==3)||bits==16&&tag==1))throw new NotSupportedException();
            OK(Fn<Init>(a,3)(a,0,0x20000,1000000,0,f,IntPtr.Zero));
            Guid id=new Guid("C8ADBD64-E71E-48a0-A4DE-185C395CD317");OK(Fn<Service>(a,14)(a,ref id,out cap));
            var read=Fn<Read>(cap,3);var next=Fn<GetInt>(cap,5);var release=Fn<Release>(cap,4);
            if(check)return;
            OK(Fn<Action>(a,10)(a));var clock=Stopwatch.StartNew();var silent=Stopwatch.StartNew();var beat=new BeatEngine();
            Array.Clear(data,0,N);double sqL=0,sqR=0;int count=0;int wait=0;float left=0,right=0;float[] buf=new float[0];
            while(!done&&enabled){
                Thread.Sleep(15);int size;
                while(true){
                    OK(next(cap,out size));if(size==0)break;
                    IntPtr p;int flags;OK(read(cap,out p,out size,out flags,IntPtr.Zero,IntPtr.Zero));
                    try{
                        if((flags&2)!=0||p==IntPtr.Zero)continue;
                        silent.Restart();if(buf.Length<size*ch)buf=new float[size*ch];
                        if(tag==3)Marshal.Copy(p,buf,0,size*ch);
                        else for(int j=0;j<size*ch;j++)buf[j]=bits==16?Marshal.ReadInt16(p,2*j)/32768f:Marshal.ReadInt32(p,4*j)/2147483648f;
                        for(int j=0;j<size*ch;j+=ch){
                            float l=buf[j],r=ch==1?l:buf[j+1];if(float.IsNaN(l+r))continue;
                            sqL+=l*l;sqR+=r*r;count++;left=Math.Max(left,Math.Abs(l));right=Math.Max(right,Math.Abs(r));Push(Math.Max(-1,Math.Min(1,(l+r)/2)));
                        }
                    }finally{release(cap,size);}
                }
                if(clock.ElapsedMilliseconds<28)continue;double dt=clock.Elapsed.TotalSeconds;clock.Restart();
                if(++wait%65==0){IntPtr fresh;OK(Fn<Default>(en,4)(en,0,1,out fresh));try{if(Name(fresh)!=name)break;}finally{Marshal.Release(fresh);}}
                var now=silent.ElapsedMilliseconds<65?Spectrum(rate):new Sound();
                now.bits=bits;now.rate=rate;now.rmsL=Math.Sqrt(sqL/Math.Max(1,count));now.rmsR=Math.Sqrt(sqR/Math.Max(1,count));sqL=sqR=0;count=0;now.device=name;now.status="Output active";now.left=Math.Min(1,left);now.right=Math.Min(1,right);left*=.72f;right*=.72f;
                if(vol!=IntPtr.Zero){float level;int mute;if(Fn<GetFloat>(vol,9)(vol,out level)==0&&Fn<GetInt>(vol,15)(vol,out mute)==0)now.volume=mute==1?0:(int)Math.Round(level*100);}
                beat.Process(now,dt,sensitivity);current=now;
            }
            Fn<Action>(a,11)(a);current=new Sound();
        }finally{
            if(f!=IntPtr.Zero)Marshal.FreeCoTaskMem(f);
            foreach(var p in new[]{vol,cap,a,d,en})if(p!=IntPtr.Zero)Marshal.Release(p);
            Marshal.ReleaseComObject(obj);
        }
    }
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator{}
    public void Dispose(){done=true;if(worker!=null)worker.Join(400);}
}
