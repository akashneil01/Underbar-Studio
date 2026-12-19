// Underbar • WinUSB transport. Protocol reference by immortalbob (CC BY 4.0), see README.
// Only the Universal Screen LCD is addressed. No mode switch or persistent settings.
using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;
using System.Threading;
using System.Linq;
using System.ComponentModel;

sealed class Panel : IDisposable {
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_List_SizeW(out uint n,ref Guid id,string dev,uint flags);
    [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)] static extern int CM_Get_Device_Interface_ListW(ref Guid id,string dev,[Out] char[] names,uint size,uint flags);
    [DllImport("kernel32.dll", SetLastError=true,CharSet=CharSet.Unicode)] static extern SafeFileHandle CreateFile(string file,uint access,uint share,IntPtr security,uint mode,uint flags,IntPtr temp);
    [DllImport("winusb.dll",SetLastError=true)] static extern bool WinUsb_Initialize(SafeFileHandle h,out IntPtr usb);
    [DllImport("winusb.dll")] static extern bool WinUsb_Free(IntPtr usb);
    [DllImport("winusb.dll",SetLastError=true)] static extern bool WinUsb_SetPipePolicy(IntPtr h,byte ep,uint policy,uint size,ref uint value);
    [DllImport("winusb.dll",SetLastError=true)] static extern bool WinUsb_WritePipe(IntPtr h,byte ep,byte[] data,uint len,out uint done,IntPtr asyncPtr);
    [DllImport("winusb.dll",SetLastError=true)] static extern bool WinUsb_ReadPipe(IntPtr h,byte ep,[Out]byte[] data,uint len,out uint done,IntPtr asyncPtr);
    IntPtr usb;
    SafeFileHandle file;
    uint stamp;
    internal static string[] Find() {return Paths(false);}
    static string[] Paths(bool alt) {
        foreach(Guid category in new[]{new Guid("A5DCBF10-6530-11D2-901F-00C04FB951ED"),new Guid("88BAE032-5A81-49f0-BC3D-A4FF138216D6")}) {
            Guid id=category;if(alt&&category.ToString().StartsWith("a5dc"))continue;
            uint n;
            if(CM_Get_Device_Interface_List_SizeW(out n,ref id,null,0)!=0 || n<2) continue;
            var buf=new char[n];
            if(CM_Get_Device_Interface_ListW(ref id,null,buf,n,0)!=0) continue;
            var paths=new string(buf).Split('\0').Where(x=>x.StartsWith(@"\\?\usb#vid_1cbe&pid_a088#",StringComparison.OrdinalIgnoreCase)).Distinct().ToArray();
            if(paths.Length>0) return paths;
        }
        return new string[0];
    }
    static void Check(bool ok) { if(!ok) throw new Win32Exception(Marshal.GetLastWin32Error()); }
    internal string Start() {
        var list=Find();
        if(list.Length!=1) throw new IOException(list.Length==0?"No USB LCD found. Select LCD mode in L-Connect and check the cable.":"Connect just one 8.8-inch LCD.");
        int err=0;
        string phase="Open USB";
        foreach(string path in list.Concat(Paths(true)).Distinct(StringComparer.OrdinalIgnoreCase)){
            phase="Open USB";
            file=CreateFile(path,0xc0000000,0,IntPtr.Zero,3,0x40000080,IntPtr.Zero);
            err=Marshal.GetLastWin32Error();
            if(file.IsInvalid){file.Dispose();continue;}
            phase="Start WinUSB";
            if(WinUsb_Initialize(file,out usb))break;
            err=Marshal.GetLastWin32Error();usb=IntPtr.Zero;file.Dispose();
        }
        if(usb==IntPtr.Zero){
            if(err==5||err==32){
                string advice=Handover.Active()?"L-Connect running. Select Go standalone.":"Close other LCD apps and check WinUSB.";
                throw new IOException(phase+" "+err+" / "+(err==5?"Access denied. ":"Device in use. ")+advice);
            }
            throw new IOException(phase+" "+err+" / "+new Win32Exception(err).Message);
        }
        uint timeout=4500;
        Check(WinUsb_SetPipePolicy(usb,1,3,4,ref timeout));
        Check(WinUsb_SetPipePolicy(usb,0x81,3,4,ref timeout));
        // Get firmware string before changing the displayed picture.
        string ver=Encoding.ASCII.GetString(Command(10,null),8,60).Split('\0')[0];
        if(!ver.StartsWith("lianli88",StringComparison.OrdinalIgnoreCase)) throw new IOException("Unrecognised firmware. Stopped before streaming.");
        Command(0x7b,null); Thread.Sleep(160);
        Command(0x34,null); Thread.Sleep(270);
        using(var bmp=new Bitmap(480,1920,PixelFormat.Format32bppArgb))
        using(var data=new MemoryStream()) {
            bmp.Save(data,ImageFormat.Png); Command(0x66,data.ToArray());
        }
        return ver;
    }
    internal static byte[] Packet(byte op,uint time,byte[] image) {
        int n=image==null?0:image.Length;
        if(n>512000 || ((op==0x65||op==0x66)?n==0: (n!=0 || (op!=10 && op!=0x7b && op!=0x34 && op!=0x7a)))) throw new InvalidDataException();
        byte[] raw=new byte[500],wire=new byte[512+n];
        raw[0]=op; raw[2]=0x1a; raw[3]=0x6d;
        BitConverter.GetBytes(time).CopyTo(raw,4);
        raw[9]=(byte)(n>>16);raw[10]=(byte)(n>>8);raw[11]=(byte)n;
        using(var des=DES.Create()) {
            byte[] tag=Encoding.ASCII.GetBytes("slv3tuzx");
            des.Mode=CipherMode.CBC; des.Padding=PaddingMode.PKCS7;
            using(var enc=des.CreateEncryptor(tag,tag)) enc.TransformFinalBlock(raw,0,500).CopyTo(wire,0);
        }
        wire[510]=0xa1;wire[511]=0x1a;
        if(n>0) image.CopyTo(wire,512);
        return wire;
    }
    byte[] Command(byte op,byte[] data) {
        stamp=Math.Max(stamp+1,unchecked((uint)Environment.TickCount));
        byte[] buf=Packet(op,stamp,data),reply=new byte[512];uint n;
        if(!WinUsb_WritePipe(usb,1,buf,(uint)buf.Length,out n,IntPtr.Zero)){int e=Marshal.GetLastWin32Error();throw new IOException("Write "+op.ToString("X2")+" / "+e+" / "+new Win32Exception(e).Message);}
        if(n!=buf.Length) throw new IOException("Incomplete USB write.");
        for(int i=0;i<4;i++) {
            if(!WinUsb_ReadPipe(usb,0x81,reply,512,out n,IntPtr.Zero)){int e=Marshal.GetLastWin32Error();throw new IOException("Read "+op.ToString("X2")+" / "+e+" / "+new Win32Exception(e).Message);}
            if(n==512 && reply[0]==op && reply[1]==200 && BitConverter.ToUInt32(reply,2)==stamp) return reply;
        }
        throw new IOException("No matching reply from screen.");
    }
    static readonly ImageCodecInfo jpg=ImageCodecInfo.GetImageEncoders().First(c=>c.MimeType=="image/jpeg");
    internal static byte[] Encode(Bitmap bmp,bool flip) {
        bmp.RotateFlip(flip?RotateFlipType.Rotate270FlipNone:RotateFlipType.Rotate90FlipNone);
        if(bmp.Width!=480||bmp.Height!=1920) throw new InvalidDataException();
        using(var stream=new MemoryStream())
        using(var opts=new EncoderParameters(1)) {
            opts.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,93L);
            bmp.Save(stream,jpg,opts); return stream.ToArray();
        }
    }
    internal void Show(Bitmap bmp,bool flip) {
        if(Command(0x65,Encode(bmp,flip))[8]<=3) return;
        for(int i=0;i<20;i++) {Thread.Sleep(50);if(Command(0x7a,null)[8]<=2)return;}
        throw new IOException("Panel is still busy.");
    }
    public void Dispose(){
        if(usb!=IntPtr.Zero){WinUsb_Free(usb);usb=IntPtr.Zero;}
        if(file!=null) file.Dispose();
    }
}

