using System;
using System.Threading.Tasks;
using Windows.Media.Control;
using Windows.Foundation;
using Windows.Storage.Streams;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Diagnostics;
using Session=Windows.Media.Control.GlobalSystemMediaTransportControlsSession;
using Manager=Windows.Media.Control.GlobalSystemMediaTransportControlsSessionManager;

sealed class Song {
    public string title="",artist="",source="",error="";
    public bool playing,video;
    public int elapsed,total;
    public Bitmap art;
    public bool present {get{return source.Length>0;}}
    public string Key {get{return source+"\n"+title+"\n"+artist;}}
    public static string Stamp(int n){return (n/60)+":"+(n%60).ToString("00");}
}
sealed class Player {
    Manager manager;
    Session target;
    DateTime retryArt;
    int rank(Session x,bool spotifyOnly) {
        bool spotify=x.SourceAppUserModelId.IndexOf("spotify",StringComparison.OrdinalIgnoreCase)>=0;
        if(!spotify&&!spotifyOnly && x.SourceAppUserModelId.Length==0)return 0;
        if(!spotify&&spotifyOnly)return 0;
        var st=x.GetPlaybackInfo().PlaybackStatus;
        return (st==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing?4:0)+(spotify?2:1);
    }
    static async Task WaitFor(IAsyncInfo op){
        var clock=Stopwatch.StartNew();
        while(op.Status==AsyncStatus.Started){
            if(clock.ElapsedMilliseconds>2500){op.Cancel();throw new TimeoutException();}
            await Task.Delay(20).ConfigureAwait(false);
        }
    }
    internal static async Task<T> Result<T>(IAsyncOperation<T> op){
        try{await WaitFor(op).ConfigureAwait(false);return op.GetResults();}finally{op.Close();}
    }
    static async Task<Bitmap> Cover(IRandomAccessStreamReference source){
        if(source==null)return null;
        using(var file=await Result(source.OpenReadAsync()).ConfigureAwait(false)){
            if(file.Size==0||file.Size>8*1024*1024)return null;
            using(var reader=new DataReader(file)){
                var op=reader.LoadAsync((uint)file.Size);
                await WaitFor(op).ConfigureAwait(false);uint n=op.GetResults();op.Close();
                var bytes=new byte[n];reader.ReadBytes(bytes);
                using(var buf=new MemoryStream(bytes))
                using(var image=Image.FromStream(buf,true,true)){
                    if(image.Width>6000||image.Height>6000)return null;
                    int d=Math.Min(image.Width,image.Height);
                    bool wide=image.Width>1.4*image.Height;var thumb=new Bitmap(wide?724:408,408);
                    using(var g=Graphics.FromImage(thumb)){
                        g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        if(wide)g.DrawImage(image,new Rectangle(0,0,724,408));else g.DrawImage(image,new Rectangle(0,0,408,408),(image.Width-d)/2,(image.Height-d)/2,d,d,GraphicsUnit.Pixel);
                    }
                    return thumb;
                }
            }
        }
    }
    public async Task<Song> Read(bool spotifyOnly,Song prev){
        try{
            if(manager==null)manager=await Result(Manager.RequestAsync()).ConfigureAwait(false);
            Session best=null;int score=0;
            foreach(var x in manager.GetSessions()){
                try{int r=rank(x,spotifyOnly);if(r>score){best=x;score=r;}}catch{}
            }
            target=best;
            if(best==null)return new Song();
            var info=best.GetPlaybackInfo();
            var p=await Result(best.TryGetMediaPropertiesAsync()).ConfigureAwait(false);
            string app=best.SourceAppUserModelId.ToLowerInvariant();
            bool browser=new[]{"zen","firefox","chrome","browser","msedge","youtube","opera","brave"}.Any(x=>app.Contains(x));
            var song=new Song{source=app.Contains("spotify")?"Spotify":app.Contains("applemusic")?"Apple Music":browser?"Web player":"Windows media",video=browser||p.PlaybackType==Windows.Media.MediaPlaybackType.Video,
                title=p.Title??"",artist=p.Artist??"",playing=info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing};
            try{
                var time=best.GetTimelineProperties();
                double pos=(time.Position-time.StartTime).TotalSeconds;
                double delta=(DateTimeOffset.UtcNow-time.LastUpdatedTime).TotalSeconds;
                song.total=Math.Max(0,(int)(time.EndTime-time.StartTime).TotalSeconds);
                if(song.playing&&delta>0&&delta<song.total)pos+=delta*(info.PlaybackRate??1.0);
                song.elapsed=Math.Min(song.total,Math.Max(0,(int)pos));
            }catch{}
            if(prev.Key==song.Key)song.art=prev.art;
            if(song.art==null&&(prev.Key!=song.Key||DateTime.UtcNow>=retryArt)){
                retryArt=DateTime.UtcNow.AddSeconds(8);
                try{song.art=await Cover(p.Thumbnail).ConfigureAwait(false);}catch{}
            }
            return song;
        } catch(Exception e){manager=null;target=null;return new Song{error="Windows media unavailable ("+e.HResult.ToString("X")+")"};}
    }
    public async Task<bool> Command(int direction){
        var x=target;if(x==null)return false;
        try{return await Result(direction==0?x.TryTogglePlayPauseAsync():direction<0?x.TrySkipPreviousAsync():x.TrySkipNextAsync());}
        catch{return false;}
    }
}
