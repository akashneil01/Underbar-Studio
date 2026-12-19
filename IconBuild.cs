using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.IO;
class IconBuild {
    static void Main(){
        var dims=new[]{16,20,24,32,40,48,64,96,128,256};
        using(var f=new BinaryWriter(File.Create("Underbar.ico"))){
            f.Write((short)0);f.Write((short)1);f.Write((short)dims.Length);
            int offset=6+dims.Length*16;
            using(var bytes=new MemoryStream()){
                foreach(int d in dims)using(var bmp=new Bitmap(d,d)){
                    using(var g=Graphics.FromImage(bmp)){
                        g.SmoothingMode=SmoothingMode.AntiAlias;g.ScaleTransform(d/64f,d/64f);Ink.Mark(g);
                    }
                    if(d==128)bmp.Save("Mark.png");
                    using(var m=new MemoryStream()){
                        bmp.Save(m,ImageFormat.Png);f.Write((byte)d);f.Write((byte)d);f.Write((short)0);
                        f.Write((short)1);f.Write((short)32);f.Write((int)m.Length);f.Write(offset);
                        offset+=(int)m.Length;m.WriteTo(bytes);
                    }
                }
                f.Write(bytes.ToArray());
            }
        }
    }
}
