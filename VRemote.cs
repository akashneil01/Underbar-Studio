using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Globalization;
using System.Runtime.InteropServices;

using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

sealed class Handset {
    TcpListener server;
    public string address="",pin="";
    public bool Active{get{return server!=null;}}
    static bool Private(IPAddress ip){
        var b=ip.GetAddressBytes();return b.Length==4&&(b[0]==10||(b[0]==192&&b[1]==168)||(b[0]==172&&b[1]>=16&&b[1]<=31));
    }
    public static string[] Addresses(){
        return NetworkInterface.GetAllNetworkInterfaces().Where(x=>x.OperationalStatus==OperationalStatus.Up).SelectMany(x=>x.GetIPProperties().UnicastAddresses).Where(x=>Private(x.Address)).Select(x=>x.Address.ToString()).Distinct().ToArray();
    }
    public void Start(IPAddress ip,Action<int> run){
        if(!Private(ip)&&!IPAddress.IsLoopback(ip))return;Stop();
        var listen=new TcpListener(ip,0);listen.Start(6);server=listen;
        address="http://"+listen.LocalEndpoint.ToString()+"/";
        var bytes=new byte[10];using(var rand=RandomNumberGenerator.Create())rand.GetBytes(bytes);
        var key=pin=new string(bytes.Select(x=>"23456789ABCDEFGHJKLMNPQRSTUVWXYZ"[x%32]).ToArray());
        var host=listen.LocalEndpoint.ToString();
        var thread=new Thread(()=>{
            int failed=0;
            while(server==listen){
                try{using(var client=listen.AcceptTcpClient()){
                    var from=((IPEndPoint)client.Client.RemoteEndPoint).Address;if(!Private(from)&&!IPAddress.IsLoopback(from))continue;
                    client.ReceiveTimeout=1800;client.SendTimeout=1800;
                    using(var stream=client.GetStream()){
                        var buf=new byte[6144];int size=0;string data="";
                        while(size<buf.Length&&!data.Contains("\r\n\r\n")){
                            int n=stream.Read(buf,size,buf.Length-size);if(n<=0)break;size+=n;data=Encoding.ASCII.GetString(buf,0,size);
                        }
                        var list=data.Split(new[]{"\r\n\r\n"},StringSplitOptions.None)[0].Split(new[]{"\r\n"},StringSplitOptions.None);
                        var req=list[0].Split(' ');if(req.Length!=3||!list.Any(x=>x.Equals("Host: "+host,StringComparison.OrdinalIgnoreCase)))continue;
                        string body="Denied",status="403 Forbidden";int cmd;
                        if(req[0]=="GET"&&req[1]=="/"){body=Html();status="200 OK";}
                        else if(req[0]=="POST"&&req[1].StartsWith("/go/")&&int.TryParse(req[1].Substring(4),out cmd)&&cmd>=-1&&cmd<36&&
                            list.Any(x=>x.Equals("X-Underbar: "+key,StringComparison.OrdinalIgnoreCase))&&
                            !list.Any(x=>x.StartsWith("Origin:",StringComparison.OrdinalIgnoreCase)&&x!="Origin: http://"+host)&&server==listen){
                            body="Sent";status="200 OK";failed=0;run(cmd);
                        }else if(++failed>=5){Thread.Sleep(900);}
                        byte[] payload=Encoding.UTF8.GetBytes(body);var header=Encoding.ASCII.GetBytes("HTTP/1.1 "+status+"\r\nConnection: close\r\nContent-Type: text/html; charset=utf-8\r\nCache-Control: no-store\r\nX-Frame-Options: DENY\r\nContent-Length: "+payload.Length+"\r\n\r\n");
                        stream.Write(header,0,header.Length);stream.Write(payload,0,payload.Length);
                    }
                }}catch{if(server!=listen)return;}
            }
        }){IsBackground=true};thread.Start();
    }
    public void Stop(){var old=server;server=null;pin=address="";if(old!=null)old.Stop();}
    static string Html(){
        return @"<!doctype html><meta name='viewport' content='width=device-width, initial-scale=1'><title>Underbar</title>
<style>body{background:#0a0e16;color:#eff4ff;font:16px system-ui;margin:26px auto;padding:0 18px;max-width:520px}h1{letter-spacing:-1px}b{color:#77ebc4}main{display:grid;grid-template-columns:1fr 1fr;gap:10px}input,button{background:#1b2331;color:white;border:1px solid #344058;border-radius:14px;padding:16px;font:600 16px system-ui}button:active,button.sel{background:#a992fe;color:#101421}input{box-sizing:border-box;width:100%;text-transform:uppercase;letter-spacing:3px}</style>
<h1><b>▥</b> Underbar</h1><input id='code' placeholder='Pairing code' maxlength='10' autocomplete='off'><p id='status'>Use the code shown on your PC.</p><main>
<button onclick='go(-1,this)'>Auto</button><button onclick='go(27,this)'>Timer ▷Ⅱ</button><button onclick='go(24,this)'>Previous track</button><button onclick='go(25,this)'>Play / Pause</button><button onclick='go(26,this)'>Next track</button>"+
            String.Join("",Options.titles.Select((title,i)=>"<button onclick='go("+(i>=24?i+4:i)+",this)'>"+title+"</button>"))+
            @"</main><script>async function go(i,b){try{let r=await fetch('/go/'+i,{method:'POST',headers:{'X-Underbar':document.querySelector('input').value.toUpperCase()}});document.querySelector('p').textContent=r.ok?'Sent · '+b.textContent:'Check the pairing code';if(r.ok&&(i<24||i>=28)){document.querySelectorAll('button').forEach(v=>v.className='');b.className='sel'}}catch(e){document.querySelector('p').textContent='Connection lost'}}</script>";
    }
}
partial class Studio{
    readonly Handset remote=new Handset();
    int addr;
    void PhonePage(){
        string[] addresses=Handset.Addresses();if(addr>=addresses.Length)addr=0;
        if(addresses.Length>0)ChooseMenu("Private network",addresses,addr,0,1,257,v=>addr=v);
        else LabelAt(body,"No private network",4,3,254,52,15,Ink.muted);
        Btn(remote.Active?"Stop remote":"Start remote",1,0,()=>{
            if(remote.Active)remote.Stop();
            else{
                if(o.privacy||addresses.Length==0){Notice("Switch privacy off and connect to a private network.");return;}
                if(MessageBox.Show(this,"Start a temporary HTTP remote on "+addresses[addr]+"? Use trusted home Wi-Fi only. The pairing code and commands travel unencrypted. Anyone with the code on your network can change dashboards, start or pause a timer, or control playback. No firewall changes are made.","Phone remote",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
                remote.Start(IPAddress.Parse(addresses[addr]),cmd=>BeginInvoke(new Action(()=>{
                    if(quitting||o.privacy||!remote.Active||!Enabled)return;
                    if(cmd>=28)Pin(cmd-4);else if(cmd<24)Pin(cmd);else if(cmd<27)Command(cmd-25);else ToggleTimer();
                })));
            }Page(11);
        },!remote.Active);
        LabelAt(body,remote.Active?"Connected to your network":"Off   /   Session only",551,3,493,51,18,remote.Active?Ink.green:Ink.muted);
        LabelAt(body,remote.Active?remote.address+"       Code   "+remote.pin:"Open the local address on your phone after starting the remote.",4,68,1040,56,23,Ink.text);
        LabelAt(body,"Both devices must be on the same trusted network. Privacy mode or exiting Studio stops the server.",4,135,1043,43,14,Ink.muted);
    }
}
