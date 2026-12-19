using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Collections.Generic;
partial class Faces {
    public Color Primary{get{return ice;}}
    public Color Secondary{get{return citrus;}}
    public string source="";
    Color violet;
    void Spectrum(){
        double phase=s.time.TimeOfDay.TotalSeconds/opt.cycle;
        if(opt.colourMode==1){
            var factor=Hue.Wave(phase);
            ice=Hue.Mix(ice,C("AD7DFF"),factor);
            citrus=Hue.Mix(citrus,C("FF669D"),factor);
        }
        if(opt.colourMode==2){
            ice=Hue.Wheel(.52+phase);citrus=Hue.Wheel(.25+phase);
            amber=Hue.Wheel(.05+phase);
        }
        if(opt.colourMode==3){
            if(s.ct>0)ice=Hue.Heat(s.ct);
            if(s.gt>0)citrus=Hue.Heat(s.gt);
        }
        violet=Hue.Mix(C("BB93FF"),ice,.24);
        dim=C("C3CEDD");Skin();
    }
    void Back(){
        if(opt.skin==1||opt.skin==2){g.Clear(Color.Black);return;}
        using(var grad=new LinearGradientBrush(new Rectangle(0,0,1920,480),Color.Black,Color.Black,5f)){
            grad.InterpolationColors=new ColorBlend{Colors=new[]{tint(ice,.20f),C("070C16"),C("090A14"),tint(citrus,.19f)},Positions=new[]{0f,.34f,.64f,1f}};
            g.FillRectangle(grad,0,0,1920,480);
        }
    }
    void Ribbon(int x,int y,int width,int height,Color a,Color b){
        if(width<=0)return;
        using(var brush=new LinearGradientBrush(new Rectangle(x,y,width,height),a,b,0f))g.FillRectangle(brush,x,y,width,height);
    }
    void Bar(int x,int y,int width,int h,int v,Color col){
        Fill(C("283342"),x,y,width,h);
        Ribbon(x,y,(int)(width*Math.Max(0,Math.Min(100,v))/100.0),h,tint(col,.62f),col);
    }
    void Lines(List<int> values,int x,int y,int width,int h,Color col,int top){
        if(values.Count<2)return;
        var pts=new List<PointF>();
        for(int i=0;i<=values.Count;i++){
            if(i==values.Count||values[i]<0){
                if(pts.Count>=2){
                    using(var path=new GraphicsPath()){
                        path.AddLines(pts.ToArray());path.AddLine(pts.Last().X,y+h,pts[0].X,y+h);path.CloseFigure();
                        using(var shade=new LinearGradientBrush(new Rectangle(x,y,width,h+2),Color.FromArgb(118,col),Color.FromArgb(0,col),90f))g.FillPath(shade,path);
                    }
                    using(var pen=new Pen(col,5){LineJoin=LineJoin.Round})g.DrawLines(pen,pts.ToArray());
                }
                if(i==values.Count&&pts.Count>0)Dot(paper,pts.Last().X,pts.Last().Y,6);
                pts.Clear();continue;
            }
            pts.Add(new PointF(x+width*(90-values.Count+i)/89f,y+h-h*Math.Min(1f,values[i]/(float)top)));
        }
    }
    void Dial(int x,int pct,int temp,string name,Color col){
        const int cy=234;
        Dot(Color.FromArgb(145,4,10,20),x,cy,183);
        Arc(x,cy,178,270,24,C("2B3545"));
        if(pct>0){
            using(var brush=new LinearGradientBrush(new Rectangle(x-195,cy-195,390,390),Hue.Mix(col,violet,.52),col,0f))
            using(var p=new Pen(brush,24))g.DrawArc(p,x-178,cy-178,356,356,135,Math.Min(100,pct)*2.7f);
        }
        for(int i=0;i<=60;i++){
            double a=(135+4.5*i)*Math.PI/180;
            float dx=(float)Math.Cos(a),dy=(float)Math.Sin(a);int r=i%6==0?215:205;
            Stroke(i*100<=60*pct?col:i%6==0?dim:C("3C495E"),i%6==0?5:3,x+dx*195,cy+dy*195,x+dx*r,cy+dy*r);
        }
        Txt(name,x,132,43,col);
        Txt(V(pct,"%"),x,227,116,paper,"Segoe UI Black",288);
        Txt(temp<0?"LOAD":V(temp,"°C"),x,324,50,temp>=82?amber:col);
        double pos=(135+Math.Max(0,pct)*2.7)*Math.PI/180;
        if(pct>=0)Dot(paper,x+(float)Math.Cos(pos)*178,cy+(float)Math.Sin(pos)*178,10);
        Lines(name=="CPU"?s.cpus:s.loads,x-112,391,224,54,col,100);
    }
    void Dashboard(){
        Dial(263,s.cpu,s.ct,"CPU",ice);Dial(1657,s.gpu,s.gt,"GPU",citrus);
        string date=s.time.ToString("dddd   dd MMMM",en).ToUpperInvariant();
        Ribbon(526,51,121,5,tint(ice,.12f),ice);Ribbon(1273,51,121,5,citrus,tint(citrus,.12f));
        Txt(date,960,51,40,dim,"Segoe UI",582);
        Txt(Clock,960,176,191,paper,"Segoe UI Black",782);
        string[] names={"RAM","VRAM","GPU POWER"};int[] data={s.ram,s.vram,s.power};Color[] colors={ice,violet,citrus};
        for(int i=0;i<3;i++){
            int x=657+i*303;
            Txt(names[i],x,310,34,colors[i]);
            Txt(V(data[i],i==2?" W":"%"),x,380,78,paper,"Segoe UI Black",268);
            Bar(x-120,440,240,11,i==2?(int)(s.power/3.2):data[i],colors[i]);
        }
    }
    void Race(){
        bool timing=s.fps>0;
        var name=game==""?"Game monitor":game;
        Left(Cut(name,25).ToUpperInvariant(),52,52,42,citrus,516);
        Left(timing?s.fps.ToString():"—",43,183,195,paper,371,"Segoe UI Black");
        Left("FPS",423,215,53,citrus,115);
        Left(timing?source.Length>0?source:"Frame rate":source.Length>0?source:"Waiting for a game",57,312,33,dim,475);
        int[] data={s.low,s.gt,s.ct,s.power};Color[] color={ice,citrus,violet,amber};
        for(int i=0;i<4;i++){
            int x=729+322*i;
            string label=new[]{"1% LOW","GPU TEMP","CPU TEMP","GPU POWER"}[i];
            Txt(label,x,52,35,color[i]);
            Txt(V(data[i],i==0?"":i==3?" W":"°"),x,136,98,paper,"Segoe UI Black",296);
        }
        Stroke(line,3,560,30,560,354);
        for(int i=0;i<=3;i++)Stroke(line,2,602,218+41*i,1859,218+41*i);
        var dataLine=timing?s.frames:s.loads;
        int hi=timing?Math.Max(60,s.frames.DefaultIfEmpty(0).Max()+10):100;
        Lines(dataLine,609,216,1246,126,timing?ice:citrus,hi);
        Left(timing?"FPS  /  90 s":"GPU LOAD  /  90 s",609,367,24,dim,390);
        Txt(timing?(1000.0/s.fps).ToString("0.0")+" ms per frame":"",1855,367,28,dim,"Segoe UI",356,1);
        Fill(C("101929"),0,394,1920,86);
        Left("CPU  "+V(s.cpu,"%"),51,436,37,ice,231);
        Left("GPU  "+V(s.gpu,"%"),307,436,37,citrus,246);
        Left("RAM  "+V(s.ram,"%"),565,436,37,violet,249);
        Left("AVG  "+V(d.current==null?-1:d.current.Average)+"    0.1%  "+V(s.pointOne)+"    GOAL  "+d.target,846,436,35,paper,690);
        Txt(Clock,1867,436,48,amber,"Segoe UI",280,1);
    }
    void Custom(){
        string[] val={V(s.cpu,"%"),V(s.ct,"°"),V(s.gpu,"%"),V(s.gt,"°"),V(s.ram,"%"),V(s.power," W"),V(s.vram,"%"),V(s.fps),V(s.low),Activity.Speed(activity.down),Activity.Speed(activity.up),activity.uptime,Clock,V(activity.peak," W"),s.total<=0?"—":s.used.ToString("0.0")+" GB"};
        int[] pct={s.cpu,s.ct,s.gpu,s.gt,s.ram,s.power*100/320,s.vram,s.fps*100/165,s.low*100/165,-1,-1,-1,s.time.Minute*100/60,activity.peak*100/320,s.ram};
        Color[] colors={ice,violet,amber,citrus,Hue.Mix(ice,citrus,.5)};
        for(int i=0;i<5;i++){
            int pos=opt.slots[i],x=192+i*384;Color c=colors[i];
            Fill(Color.FromArgb(25,c),x-172,32,344,337);
            Ribbon(x-172,32,344,8,tint(c,.34f),c);
            Txt(Options.labels[pos].ToUpperInvariant(),x,103,36,c,"Segoe UI",316);
            Txt(val[pos],x,216,111,paper,"Segoe UI Black",315);
            if(pct[pos]>=0)for(int j=0;j<24;j++)Fill(j*100<24*pct[pos]?c:line,x-143+j*12,301,8,37);
            else if(pos==9||pos==10)Txt("NETWORK",x,311,27,c);
            else Txt("SYSTEM",x,311,27,c);
        }
        Left(Day,33,426,37,dim,415);
        Txt(song.playing?Cut(song.title+"    /    "+song.artist,47):"GPU   "+V(s.power," W")+"      •      VRAM   "+V(s.vram,"%"),960,426,36,citrus,"Segoe UI",850);
        Txt(Clock,1881,423,52,paper,"Segoe UI",340,1);
    }
}
