using System;
using System.Drawing;
using System.Linq;
partial class Options {
    public bool groove=true;
    public int grooveStyle=0,sensitivity=1;
}
sealed class BeatEngine {
    double average,lowPrev,highPrev,elapsed=9,peak=.05,noise;
    public int hits;
    public void Process(Sound s,double dt,int sensitivity){
        dt=Math.Min(.25,Math.Max(.005,dt));elapsed+=dt;
        double low=0,high=0;
        for(int i=0;i<36;i++){
            double p=s.bands[i];if(p<=0||double.IsNaN(p))continue;
            // Undo logarithmic display compression before measuring positive spectral changes.
            double v=Math.Pow(10,(p-1)*3.4);
            if(i<9)low=Math.Max(low,v);
            if(i>=12)high=Math.Max(high,v);
        }
        if(s.volume==0){low=high=0;elapsed=9;}
        peak=Math.Max(.003,Math.Max(low,peak*Math.Exp(-dt/2)));
        double flux=Math.Max(0,low-lowPrev)+.17*Math.Max(0,high-highPrev);
        double scale=sensitivity==0?1.5:sensitivity==2?.67:1.0;
        if(elapsed>.19&&low>.0015&&flux>scale*Math.Max(.001,noise*2.1+peak*.055)&&low>average*(1.06+.07*scale)){
            elapsed=0;hits++;
        }
        noise+=(flux-noise)*(1-Math.Exp(-dt/.48));
        average+=(low-average)*(1-Math.Exp(-dt/.57));
        lowPrev=low;highPrev=high;
        s.beat=Math.Exp(-elapsed/.19);
        s.front=elapsed/.45;
        s.bass=low/peak;
        s.treble=Math.Min(1,high/(peak*.36+.004));
    }
    public static bool Playing(Options o,Song song){
        return o.groove&&song.playing&&song.source=="Spotify"&&o.effect!=0&&o.effect!=7&&o.ledPower>0;
    }
}
partial class Studio {
    bool Dancing{get{return !locked&&!sleeping&&!o.privacy&&BeatEngine.Playing(o,song);}}
    bool Listening{get{return !locked&&!sleeping&&!o.privacy&&(o.react||Dancing);}}
    void Rhythm(){
        if(test||quitting)return;
        output.sensitivity=o.sensitivity;output.enabled=Listening;output.readLevel=o.volumeRing&&!o.privacy&&!locked&&!sleeping&&!o.quietNow;
        if(output.readLevel&&UpdateVolume())RefreshLights();
        if(Dancing||o.effect==9&&Listening||ActiveLight()==3&&Listening||ActiveLight()==8){
            d.sample=output.current;
            RefreshLights();
        }
    }
    void GrooveLights(){
        if(!Dancing)return;
        lights.effect=14;
        lights.a=song.art==null?Color.FromArgb(22,238,151):d.cover;
        lights.b=song.art==null?Color.FromArgb(142,88,255):d.cover2;
        if(Math.Abs(lights.a.GetHue()-lights.b.GetHue())<30)lights.b=Hue.Wheel(lights.a.GetHue()/360.0+.23);
        lights.beat=d.sample.beat;lights.front=d.sample.front;
        lights.treble=d.sample.treble;lights.bass=d.sample.bass;
        lights.style=o.grooveStyle;
    }
}