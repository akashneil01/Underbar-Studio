using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Globalization;
partial class Faces {
    public Options opt=new Options();
    public Activity activity=new Activity();
    public Song song=new Song();
    public string game="";
    public readonly static string[] first={"64DBFF","BB9BFF","D8F973","FFA171","E3E8F0"},second={"80F0BE","FF9FC7","84EDEA","FFDA7A","B4C0D6"};
    void Theme(){
        ice=C(first[opt.palette]);citrus=C(second[opt.palette]);
        amber=opt.palette==4?paper:opt.palette==0?C("FFB26C"):ice;
    }
    void Fill(Color c,int x,int y,int w,int h){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
    void Left(string t,int x,int y,int size,Color c,int width,string font="Segoe UI Semibold"){
        Txt(t,x,y,size,c,font,width,-1);
    }
    static string Cut(string str,int len){
        if(str==null)return "";
        var clean=str.Replace('\n',' ').Replace('\r',' ').Trim();
        var chars=new StringInfo(clean);
        return chars.LengthInTextElements>len?chars.SubstringByTextElements(0,len-1)+"…":clean;
    }
    void Fade(Color a,Color b){
        using(var br=new LinearGradientBrush(new Rectangle(0,0,1920,480),a,b,12f))g.FillRectangle(br,0,0,1920,480);
    }
    static Color tint(Color a,float n){return Color.FromArgb((int)(a.R*n),(int)(a.G*n),(int)(a.B*n));}
    void Vinyl(int x,int y,Color c){
        Dot(C("08090D"),x,y,190);
        for(int i=64;i<=188;i+=5){
            Arc(x,y,i,360,2,tint(c,.16f));
            Arc(x,y,i,37,3,tint(c,.30f),120);Arc(x,y,i,37,3,tint(c,.30f),300);
        }
        Dot(c,x,y,69);Dot(C("10131B"),x,y,11);Arc(x,y,59,360,2,C("10131B"));
    }
    void Music(){
        bool art=opt.art&&song.art!=null;
        Color tone=citrus;
        if(art&&opt.palette==0){
            int r=0,b=0,y=0;
            for(int i=20;i<400;i+=40)for(int j=20;j<400;j+=40){
                var pixel=song.art.GetPixel(i,j);r+=pixel.R;y+=pixel.G;b+=pixel.B;
            }
            int m=Math.Max(1,Math.Max(r,Math.Max(b,y)));
            tone=Color.FromArgb(100+152*r/m,100+152*y/m,100+152*b/m);
        }
        Fade(tint(tone,.26f),C("070B12"));
        if(art)g.DrawImage(song.art,36,36,408,408);else Vinyl(237,240,tone);
        ice=tone;
        string name=song.present?song.source:opt.spotify?"Spotify":"Music";
        for(int i=0;i<5;i++){
            int len=9+(int)(36*d.sample.bands[3+i*6]);
            Fill(tone,509+i*12,80-len/2,7,len);
        }
        Left(name.ToUpperInvariant()+"   /   "+(song.playing?"PLAYING":song.present?"PAUSED":"STANDBY"),592,79,33,tone,800,"Consolas");
        Txt(Clock,1856,79,45,paper,"Segoe UI Semibold",330,1);
        string title=song.present?Cut(song.title,48):opt.spotify?"Ready for Spotify":"Ready for music";
        if(title.Length==0)title=name;
        Left(title,505,187,title.Length>32?65:96,paper,1352,"Segoe UI Bold");
        Left(d.line!=""?d.line:song.present?Cut(song.artist,58):song.error.Length>0?song.error:"Play a track to show it here",509,286,54,Color.FromArgb(222,229,234),1335);
        if(song.total>0){
            Stroke(Color.FromArgb(68,255,255,255),8,513,370,1853,370);
            int x=513+(int)(1340.0*song.elapsed/song.total);
            Stroke(tone,8,513,370,x,370);Dot(tone,x,370,12);
            Left(Song.Stamp(song.elapsed),510,420,34,tone,220,"Consolas");
            Txt(Song.Stamp(song.total),1856,420,34,dim,"Consolas",220,1);
        }else{
            Stroke(tint(tone,.36f),3,512,373,1854,373);
            Left(Day,510,419,34,tone,500,"Consolas");
        }
    }
    void Energy(){
        Back();
        Left("GPU POWER",63,65,38,ice,580,"Consolas");
        Left(V(s.power," W"),57,203,158,paper,574,"Segoe UI Bold");
        Left("PEAK    "+V(activity.peak," W"),65,350,45,citrus,545);
        Left("SINCE LAUNCH",68,422,29,dim,560,"Consolas");
        int top=Math.Max(100,(activity.peak/50+1)*50);
        for(int j=0;j<=4;j++)Stroke(line,2,675,112+54*j,1852,112+54*j);
        Left("90 S   /   WATTS",674,58,33,dim,520,"Consolas");
        Txt(Clock,1852,55,45,paper,"Segoe UI Semibold",336,1);
        Lines(activity.watts,678,112,1172,216,ice,top);
        string avg=activity.seconds>0?Math.Round(activity.wh*3600/activity.seconds)+" W":"—";
        Left("AVG   "+avg,675,407,42,paper,360);
        Left(activity.seconds>0?"~ "+activity.wh.ToString("0.00")+" Wh":"— Wh",1080,407,42,citrus,385);
        Txt("VRAM   "+V(s.vram,"%"),1855,407,42,paper,"Segoe UI Semibold",384,1);
    }
    void Orbit(){
        var now=s.time;int x=274,y=240;
        for(int k=0;k<60;k++){
            double a=k*Math.PI/30;
            int r=k%5==0?170:187;
            Stroke(k%5==0?paper:dim,k%5==0?7:2,x+(int)(r*Math.Cos(a)),y+(int)(r*Math.Sin(a)),x+(int)(199*Math.Cos(a)),y+(int)(199*Math.Sin(a)));
        }
        double h=(now.Hour+now.Minute/60.0)*Math.PI/6, m=now.Minute*Math.PI/30;
        Stroke(paper,15,x,y,x+(int)(99*Math.Sin(h)),y-(int)(99*Math.Cos(h)));
        Stroke(ice,10,x,y,x+(int)(149*Math.Sin(m)),y-(int)(149*Math.Cos(m)));
        if(opt.seconds){double a=now.Second*Math.PI/30;Stroke(citrus,4,x,y,x+(int)(163*Math.Sin(a)),y-(int)(163*Math.Cos(a)));}
        Dot(citrus,x,y,14);
        Txt(Clock,884,184,183,paper,"Segoe UI Semibold",635);
        Mono(now.ToString("dddd  dd MMM",en).ToUpperInvariant(),884,340,44,ice,644);
        Txt("CPU  "+V(s.ct,"°")+"      GPU  "+V(s.gt,"°")+"      "+V(s.power," W"),884,415,33,citrus,"Segoe UI",663);
        Stroke(line,2,1260,63,1260,417);
        string[] lab={"CPU","GPU","RAM"};int[] vals={s.cpu,s.gpu,s.ram};
        for(int j=0;j<3;j++){
            int cy=87+126*j;
            Left(lab[j],1334,cy,39,dim,160);
            Txt(V(vals[j],"%"),1850,cy,54,paper,"Segoe UI Semibold",287,1);
            Stroke(line,11,1335,cy+50,1850,cy+50);Stroke(j==1?citrus:ice,11,1335,cy+50,1335+Math.Max(vals[j],0)*5.15f,cy+50);
        }
    }
}
