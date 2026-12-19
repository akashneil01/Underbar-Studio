using System;
using System.IO;
class Fake:IServicePair {
    public bool watch=true,main=true,failStop,failRestore;
    public string log="";
    public bool Running(string n){return n==Handover.Watcher?watch:main;}
    public void Stop(string n){
        if(n==Handover.Watcher){watch=false;log+="w";}
        else {log+="s";if(failStop)throw new IOException("Simulated stop");main=false;}
    }
    public void Restore(string n){
        if(n==Handover.Watcher){watch=true;log+="W";}
        else{log+="S";if(failRestore)throw new IOException("Simulated restore");main=true;}
    }
}
class HandoverTest {
    static void Check(bool ok){if(!ok)throw new Exception("Unexpected result");}
    sealed class Sim:IOwnerSettings {
        public int main=2,watch=2;public bool captured,done,fail,restored;
        public int Read(string n){return n==Handover.Watcher?watch:main;}
        public void Write(string n,int v){Check(captured);if(n==Handover.Watcher)watch=v;else{if(fail)throw new IOException();main=v;}}
        public void Capture(){captured=true;}
        public void Commit(){Check(main==4&&watch==4);done=true;}
        public void Restore(){restored=true;main=watch=2;}
    }
    public static void Verify(){
        var free=new Sim();SwitchOwner.Enable(free);Check(free.done&&!free.restored);
        var fail=new Sim{fail=true};try{SwitchOwner.Enable(fail);Check(false);}catch(IOException){}
        Check(fail.restored&&!fail.done&&fail.watch==2&&fail.main==2);
        Console.WriteLine("Standalone switch and partial-failure rollback simulations passed.");
        var a=new Fake();
        Handover.During(a,delegate{Check(!a.watch&&!a.main);a.log+="*";});
        Check(a.log=="ws*SW"&&a.main&&a.watch);
        var b=new Fake{watch=false};
        try{Handover.During(b,delegate{throw new IOException("Simulated USB error");});Check(false);}catch(IOException){}
        Check(b.log=="sS"&&b.main&&!b.watch);
        var c=new Fake{failStop=true};
        try{Handover.During(c,delegate{Check(false);});Check(false);}catch(IOException){}
        Check(c.log=="wsSW"&&c.main&&c.watch);
        var d=new Fake{failRestore=true};
        try{Handover.During(d,delegate{});Check(false);}catch(IOException ex){Check(ex.Message.Contains(Handover.MainService));}
        Check(d.log=="wsSW"&&!d.main&&d.watch);
        var f=new Fake{watch=false,main=false};
        try{Handover.During(f,delegate{Check(false);});Check(false);}catch(IOException){}
        Check(f.log=="");
        Console.WriteLine("Service handover simulation: all 5 scenarios passed.");
    }
}
