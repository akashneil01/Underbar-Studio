using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

partial class Faces {
    static Color C(string hex){return ColorTranslator.FromHtml("#"+hex);}
    Color paper=C("F2F5F8"),dim=C("AEBCCB"),line=C("23313D"),ice=C("60E1FF"),citrus=C("C1FC58"),amber=C("FFAE66");
    Graphics g; Stats s;
    static readonly CultureInfo en=CultureInfo.InvariantCulture;
    string Clock {get{return s.time.ToString(opt.h12?"h:mm tt":"HH:mm",en);}}
    string Day {get{return s.time.ToString("ddd  dd MMM",en).ToUpperInvariant();}}
    static string V(int n,string unit=""){return n<0?"—":n.ToString()+unit;}
    void Txt(string str,float x,float y,float px,Color color,string face="Segoe UI Semibold",float max=0,int side=0){
        using(var f=new Font(px>=74?"Segoe UI Black":"Segoe UI",px,px>=74?FontStyle.Regular:FontStyle.Bold,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(color))
        using(var fmt=(StringFormat)StringFormat.GenericTypographic.Clone()){
            fmt.Alignment=side==0?StringAlignment.Center:side<0?StringAlignment.Near:StringAlignment.Far;
            fmt.LineAlignment=StringAlignment.Center;fmt.FormatFlags|=StringFormatFlags.NoWrap;
            float w=g.MeasureString(str,f,3000,fmt).Width;
            var state=g.Save();g.TranslateTransform(x,y);if(max>0&&w>max)g.ScaleTransform(max/w,1);
            g.DrawString(str,f,b,0,0,fmt);g.Restore(state);
        }
    }
    void Mono(string str,float x,float y,float px,Color col,float max=0){Txt(str,x,y,px,col,"Consolas",max);}
    void Stroke(Color col,float w,float x,float y,float a,float b){using(var p=new Pen(col,w))g.DrawLine(p,x,y,a,b);}
    void Dot(Color col,float x,float y,float r){using(var b=new SolidBrush(col))g.FillEllipse(b,x-r,y-r,2*r,2*r);}
    void Arc(int x,int y,int r,float sweep,float width,Color c,float start=135){
        if(sweep<=0)return;
        using(var p=new Pen(c,width))g.DrawArc(p,x-r,y-r,r*2,r*2,start,sweep);
    }
    void Strip(int x,int y,int w,int n,Color col){
        int step=w/40;
        using(var a=new SolidBrush(line))using(var b=new SolidBrush(col))
        for(int i=0;i<40;i++)g.FillRectangle(i<Math.Round(n*0.4)?b:a,x+i*step,y,step-4,19);
    }
    static Bitmap panorama;
    static Bitmap Mountains(){
        var pic=new Bitmap(1920,480,PixelFormat.Format24bppRgb);
        using(var canvas=Graphics.FromImage(pic)){
            canvas.SmoothingMode=SmoothingMode.AntiAlias;
            using(var sky=new LinearGradientBrush(new Rectangle(0,0,1920,480),Color.Black,Color.White,90f)){
                sky.InterpolationColors=new ColorBlend{Colors=new[]{C("070F21"),C("342D50"),C("AE536A"),C("FC9763"),C("FFC884")},Positions=new[]{0f,.37f,.62f,.77f,1f}};
                canvas.FillRectangle(sky,0,0,1920,480);
            }
            Random rand=new Random(2123);
            for(int i=0;i<450;i++){
                int x=rand.Next(1920),y=rand.Next(260),r=rand.Next(1,4);
                using(var b=new SolidBrush(Color.FromArgb(rand.Next(60,211),Color.White)))canvas.FillEllipse(b,x,y,r,r);
            }
            for(int i=100;i>0;i--)using(var b=new SolidBrush(Color.FromArgb(2,255,148,66)))canvas.FillEllipse(b,1460-i*4,299-i*3,i*8,i*6);
            using(var sun=new SolidBrush(C("FFE8AE")))canvas.FillEllipse(sun,1377,211,166,166);
            int[][] ridges={
                new[]{196,222,277,231,284,290,325,353,332,365,327,351,334,308,336,302,283,235,271,191,221},
                new[]{265,232,174,102,186,240,294,336,379,386,377,390,384,366,349,340,314,252,197,255,184},
                new[]{211,307,276,228,269,345,368,372,402,403,410,411,398,393,390,339,329,296,322,280,225},
                new[]{269,295,346,329,364,374,424,427,431,445,445,440,420,414,403,408,391,337,351,314,283},
                new[]{336,380,356,398,441,433,452,460,478,475,469,472,455,460,438,427,412,408,377,389,323}};
            string[] colors={"995467","623C59","382943","1C1A30","090F1D"};
            for(int k=0;k<5;k++){
                var pts=new List<PointF>();double jitter=0;
                for(int x=0;x<1920;x+=2){
                    int i=x/96;float f=(x%96)/96f;jitter=jitter*.93+(rand.NextDouble()-.5)*(k<3?9:5);
                    float y=ridges[k][i]*(1-f)+ridges[k][i+1]*f+(float)jitter;
                    pts.Add(new PointF(x,y));
                }
                pts.Add(new PointF(1920,pts.Last().Y));pts.Add(new PointF(1920,480));pts.Add(new PointF(0,480));
                using(var b=new SolidBrush(C(colors[k]))){
                    canvas.FillPolygon(b,pts.ToArray());
                    if(k>2)for(int i=0;i<960;i+=rand.Next(2,6)){
                        float x=pts[i].X,y=pts[i].Y+7,r=rand.Next(8,33)*(k==4?1.6f:1);
                        canvas.FillPolygon(b,new[]{new PointF(x-r*.19f,y),new PointF(x,y-r),new PointF(x+r*.19f,y)});
                    }
                }
            }
        }
        return pic;
    }
    void Summit(bool bare){
        if(panorama==null)panorama=Mountains();
        g.DrawImageUnscaled(panorama,0,0);
        if(bare)return;
        Txt(Clock,960,150,205,paper,"Segoe UI Semibold",650);
        Mono(s.time.ToString("dddd   dd MMMM",en).ToUpperInvariant(),960,282,41,C("FFF0E1"),650);
        Fill(Color.FromArgb(155,5,10,22),0,395,1920,85);
        Left("RAM   "+V(s.ram,"%"),50,435,39,ice,415);
        Txt(song.playing?Cut(song.title+"   /   "+song.artist,45):"CPU   "+V(s.ct,"°")+"       GPU   "+V(s.gt,"°")+"       VRAM   "+V(s.vram,"%"),960,435,36,paper,"Segoe UI",906);
        Txt(V(s.power," W")+"   GPU",1870,435,39,citrus,"Segoe UI",360,1);
    }
    void Focus(){
        double left=(double)s.remaining/s.duration;var c=s.mode=="BREAK"?ice:amber;
        Arc(288,240,171,360,13,line,-90);Arc(288,240,171,(float)(left*360),13,c,-90);
        Mono(s.mode,288,203,39,c,270);Txt(s.remaining==0?"Done":s.duration/60+" min",288,272,56,paper);
        Txt((s.remaining/60).ToString("00")+":"+(s.remaining%60).ToString("00"),918,220,218,paper,"Segoe UI Semibold",710);
        Strip(598,386,640,(int)Math.Round(left*100),c);
        Stroke(line,2,1380,75,1380,405);Mono(Day,1630,155,37,dim);
        Txt(Clock,1630,265,121,c,"Segoe UI Semibold",425);
        Txt((int)(100-left*100)+"% COMPLETE",1630,378,33,citrus);
    }
    internal Bitmap Render(Stats data,int face,int brightness=100){
        s=data;Theme();Spectrum();
        var bmp=new Bitmap(1920,480,PixelFormat.Format24bppRgb);
        using(g=Graphics.FromImage(bmp)){
            g.Clear(C("05090E"));g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
            int style=d.ModeSkin(opt);
            if(face>=24)Detail8(face);
            else if(style!=0&&(face==0||face==1||face==4||face==22))MainSurface(face,style);
            else{Back();if(face==0)Dashboard();else if(face==1)Race();else if(face==2){Summit(false);Sky();}else if(face==3)Focus();else if(face==4)Music();else if(face==5)Energy();else if(face==6)Custom();else if(face==7)Orbit();else More(face);Decorate(face);
            if(face!=2&&face!=17){Ribbon(0,0,960,5,ice,violet);Ribbon(960,0,960,5,violet,citrus);}
            }
            if(brightness<100) using(var shade=new SolidBrush(Color.FromArgb(255*(100-brightness)/100,Color.Black)))g.FillRectangle(shade,0,0,1920,480);
        }
        return bmp;
    }
}
