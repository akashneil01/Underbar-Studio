using System;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Diagnostics;

// Visible, short Direct3D test surface. Its draw timer never supplies FPS values.
sealed class DisplayTest:Control {
    [StructLayout(LayoutKind.Sequential)]struct Desc {
        public uint width,height,num,den,format,scan,scale,count,quality,usage,buffers;
        public IntPtr hwnd;
        public uint windowed,swap,flags;
    }
    [DllImport("d3d11.dll")]static extern int D3D11CreateDeviceAndSwapChain(IntPtr adapter,uint kind,IntPtr sw,uint flags,IntPtr levels,uint length,uint sdk,ref Desc desc,out IntPtr swap,out IntPtr device,out uint level,out IntPtr ctx);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Buffer(IntPtr sc,uint n,ref Guid id,out IntPtr b);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int View(IntPtr dev,IntPtr buffer,IntPtr desc,out IntPtr rtv);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int Present(IntPtr sc,uint sync,uint flags);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate void Clear(IntPtr ctx,IntPtr view,float[] color);
    IntPtr sc,dev,context,rtv;
    Present show;Clear clear;
    readonly Timer draw=new Timer{Interval=16};
    readonly Stopwatch time=Stopwatch.StartNew();
    public int Seconds{get{return Math.Max(0,15-(int)time.Elapsed.TotalSeconds);}}
    public bool failed;
    static T Fn<T>(IntPtr instance,int slot) where T:class{
        return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(instance),slot*IntPtr.Size),typeof(T));
    }
    public void Start(){
        var desc=new Desc{width=(uint)Width,height=(uint)Height,den=1,format=28,count=1,usage=32,buffers=2,hwnd=Handle,windowed=1,swap=0};
        uint level;Marshal.ThrowExceptionForHR(D3D11CreateDeviceAndSwapChain(IntPtr.Zero,1,IntPtr.Zero,0,IntPtr.Zero,0,7,ref desc,out sc,out dev,out level,out context));
        var iid=new Guid("6f15aaf2-d208-4e89-9ab4-489535d34f9c");IntPtr buf;
        Marshal.ThrowExceptionForHR(Fn<Buffer>(sc,9)(sc,0,ref iid,out buf));
        try{Marshal.ThrowExceptionForHR(Fn<View>(dev,9)(dev,buf,IntPtr.Zero,out rtv));}finally{Marshal.Release(buf);}
        show=Fn<Present>(sc,8);clear=Fn<Clear>(context,50);
        draw.Tick+=(a,e)=>{
            double progress=time.Elapsed.TotalSeconds;
            float f=(float)Hue.Wave(progress/4);
            clear(context,rtv,new float[]{.07f+.44f*f,.6f-.35f*f,.88f,1});
            if(show(sc,0,0)<0){failed=true;draw.Stop();}
            if(progress>15)draw.Stop();
        };
        time.Restart();draw.Start();
    }
    protected override void Dispose(bool disposing){
        if(disposing){draw.Stop();draw.Dispose();foreach(var x in new[]{rtv,context,dev,sc})if(x!=IntPtr.Zero)Marshal.Release(x);rtv=context=dev=sc=IntPtr.Zero;}
        base.Dispose(disposing);
    }
}
