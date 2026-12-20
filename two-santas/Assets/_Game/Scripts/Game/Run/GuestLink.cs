using System;
using System.Collections;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace TwoSantas.Game
{
    // One browser controller. Only the host simulates physics. Never serve a file path.
    internal sealed class GuestLink : IDisposable
    {
        readonly TcpListener listener;
        readonly byte[] page;
        readonly Stopwatch timer=Stopwatch.StartNew();
        readonly object gate=new object();
        readonly SemaphoreSlim quota=new SemaphoreSlim(6);
        volatile bool closed;
        byte[] image;
        string state="",client;
        long seen=-10000,blocked;
        int failures,keys;
        bool cutscene;
        float yaw,pitch;
        public readonly string Address,Code;
        public bool Active { get { lock(gate)return timer.ElapsedMilliseconds-seen<2400; } }
        public GuestLink(bool loopback,string html)
        {
            page=Encoding.UTF8.GetBytes(html);
            var local=IPAddress.Loopback;
            if(!loopback)
            {
                using(var probe=new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp))
                {
                    probe.Connect("192.0.2.1",80);
                    local=((IPEndPoint)probe.LocalEndPoint).Address;
                }
                byte[] b=local.GetAddressBytes();
                if(!(b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<=31))
                    throw new InvalidOperationException("Use a private network");
            }
            Code=UnityEngine.Random.Range(100000,1000000).ToString();
            listener=new TcpListener(local,8787);
            listener.Start(6);
            Address="http://"+local+":8787";
            new Thread(Listen){IsBackground=true,Name="Two Santas LAN"}.Start();
        }
        public void Publish(byte[] jpeg,string hud)
        {
            lock(gate){image=jpeg;state=hud;}
        }
        // Keep streaming, but never queue a tap or adopt a camera angle from a cinematic.
        public void SetCutscene(bool active)
        {
            lock(gate)
            {
                if(cutscene==active)return;
                cutscene=active;
                keys=0;
            }
        }
        public InputFrame Read(out float heading,out float tilt)
        {
            lock(gate)
            {
                heading=yaw;tilt=pitch;
                int mask=!cutscene&&timer.ElapsedMilliseconds-seen<360?keys:0;
                keys&=15;
                return new InputFrame {Move=new Vector2(((mask>>1)&1)-(mask&1),((mask>>3)&1)-((mask>>2)&1)).normalized,
                    Jump=(mask&16)!=0,Punch=(mask&32)!=0,Grab=(mask&64)!=0,Share=(mask&128)!=0,
                    Gesture=(mask&256)!=0?1:(mask&512)!=0?2:(mask&1024)!=0?3:(mask&2048)!=0?4:0};
            }
        }
        void Listen()
        {
            try
            {
                while(!closed)
                {
                    var socket=listener.AcceptTcpClient();
                    if(!quota.Wait(0)){socket.Close();continue;}
                    ThreadPool.QueueUserWorkItem(_=>{
                        try{Serve(socket);}
                        catch(IOException){}catch(SocketException){}catch(ObjectDisposedException){}
                        finally{socket.Close();quota.Release();}
                    });
                }
            }
            catch(SocketException){}catch(ObjectDisposedException){}
        }
        static void Send(NetworkStream io,string status,string mime,byte[] data,string header="")
        {
            var head=Encoding.ASCII.GetBytes("HTTP/1.1 "+status+"\r\nContent-Type: "+mime+"\r\nContent-Length: "+data.Length+
                "\r\nCache-Control: no-store\r\nConnection: close\r\nX-Frame-Options: DENY\r\n"+header+"\r\n");
            io.Write(head,0,head.Length);
            if(data.Length>0)io.Write(data,0,data.Length);
        }
        void Serve(TcpClient peer)
        {
            peer.NoDelay=true;peer.ReceiveTimeout=1600;peer.SendTimeout=1500;
            using var io=peer.GetStream();
            var raw=new byte[4096];
            int n=0;
            string request="";
            long start=timer.ElapsedMilliseconds;
            while(n<raw.Length && timer.ElapsedMilliseconds-start<1800)
            {
                int count=io.Read(raw,n,raw.Length-n);
                if(count==0)return;
                n+=count; request=Encoding.ASCII.GetString(raw,0,n);
                if(request.Contains("\r\n\r\n"))break;
            }
            var lines=request.Split(new[]{"\r\n"},StringSplitOptions.None);
            if(lines[0]=="GET / HTTP/1.1"){Send(io,"200 OK","text/html; charset=utf-8",page);return;}
            if(lines[0]!="POST /play HTTP/1.1")return;
            string control=null;
            foreach(var line in lines)
            {
                if(line.Length==0)break;
                if(line.StartsWith("X-Santa:",StringComparison.OrdinalIgnoreCase))control=line.Substring(8).Trim();
                if(line.StartsWith("Origin:",StringComparison.OrdinalIgnoreCase)&&line.Substring(7).Trim()!=Address)return;
            }
            var args=control?.Split(',');
            if(args==null||args.Length!=5||args[1].Length>52||args[1].Length<8||
               !int.TryParse(args[2],out int mask)||mask<0||mask>4095||
               !int.TryParse(args[3],out int angle)||!int.TryParse(args[4],out int tilt))return;
            string id=peer.Client.RemoteEndPoint is IPEndPoint ep?ep.Address+"-"+args[1]:args[1];
            string status,hud;
            byte[] data;
            lock(gate)
            {
                long now=timer.ElapsedMilliseconds;
                data=Array.Empty<byte>();hud="";
                if(now<blocked)status="429 Slow";
                else if(args[0]!=Code)
                {
                    if(++failures>=6){failures=0;blocked=now+5000;}
                    status="403 Forbidden";
                }
                else if(client!=id&&now-seen<2400)status="409 Busy";
                else
                {
                    if(client!=id)keys=0;
                    client=id;seen=now;
                    if(!cutscene)
                    {
                        keys=(keys&0xff0)|mask;
                        yaw=angle%360;pitch=Math.Min(84,Math.Max(-84,tilt));
                    }
                    status=image==null?"204 Empty":"200 OK";
                    data=image??data;hud=state;
                }
            }
            Send(io,status,"image/jpeg",data,"X-Game: "+hud+"\r\n");
        }
        public void Dispose(){closed=true;listener.Stop();}
    }

    public sealed partial class SnowRun
    {
        RenderTexture surface;
        Texture2D buffer;
        int cityViewSerial,cityGuestYaw,cityGuestPitch;

        // The browser owns its camera between checkpoints. Reset it once on each retry.
        void SyncCityGuestView()
        {
            cityViewSerial++;
            cityTransferUntil=0;
            cityGuestYaw=Mathf.RoundToInt(yaw[1])%360;
            cityGuestPitch=Mathf.RoundToInt(pitch[1]);
        }
        void ToggleLink(bool loopback)
        {
            error="";
            if(link!=null){link.Dispose();link=null;cams[1].enabled=false;return;}
            try
            {
                if(!surface)
                {
                    surface=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);
                    buffer=new Texture2D(960,540,TextureFormat.RGB24,false);
                    cams[1].targetTexture=surface;
                    cams[1].allowMSAA=false;
                }
                if(IslandCity)SyncCityGuestView();
                link=new GuestLink(loopback,Resources.Load<TextAsset>("Guest").text.Replace("빙하 협곡",locations[1]));
                if(IslandCity)link.SetCutscene(Cutscene);
                StartCoroutine(StreamFrames(link));
            }
            catch(Exception e){error="Wi-Fi와 8787 포트를 확인하세요"; Debug.LogWarning(e.Message);}
        }
        IEnumerator StreamFrames(GuestLink session)
        {
            var wait=new WaitForEndOfFrame();
            float next=0;
            while(link==session)
            {
                bool send=session.Active&&Time.realtimeSinceStartup>=next;
                cams[1].enabled=send;
                yield return wait;
                if(!send||session!=link)continue;
                next=Time.realtimeSinceStartup+.028f;
                var old=RenderTexture.active;
                RenderTexture.active=surface;
                buffer.ReadPixels(new Rect(0,0,960,540),0,0,false);
                RenderTexture.active=old;
                int status=won?2:expired?3:starved>=0?4:transition>0?1:0;
                // X-Game always uses decimal points, regardless of the host OS locale.
                int a=IslandCity?CityProfile(0):map.need[0],b=IslandCity?CityProfile(1):map.need[1];
                string hud=FormattableString.Invariant($"{Stage+1},{ClockText},{ShownKg(0):0.0},{ShownKg(1):0.0},{a},{b},{status}");
                bool shot=IslandCity&&Cutscene;
                if(shot)
                {
                    for(int i=0;i<markers.Length;i++)markers[i].arrow=2;
                }
                else if(IslandCity)PlaceCityMarkers(cams[1],1,1280,720);
                else PlaceMarkers(cams[1],1,1280,720,.75f);
                foreach(var marker in markers)
                    hud+=$",{(int)marker.x},{(int)marker.y},{marker.arrow}";
                hud+=$",{starved},{Mathf.CeilToInt(respawn)},{(started?1:0)},{(Moving(0)?1:0)},{(Moving(1)?1:0)}";
                hud+=FormattableString.Invariant($",{FoodBonus(0):0.0},{FoodBonus(1):0.0},{actors[0].RollSpeed:0.0},{actors[1].RollSpeed:0.0}");
                if(IslandCity)
                {
                    // Preserve the first 25 fields for the winter client. Encode Korean text as comma-safe ASCII.
                    hud+=$",{CityStageCount},{Field(CityTitle)}";
                    hud+=shot?",,,":$",{Field(CityHint(1))},{Field(CityLabel(1))},{Field(CityToast(1))}";
                    hud+=$",{cityViewSerial},{cityGuestYaw},{cityGuestPitch},{(shot?0:Mathf.RoundToInt(CityBearing(1)))}";
                    hud+=FormattableString.Invariant($",{CityDelta(0):0.0}");
                    hud+=$",{CookieCount},{CookieTotal},{CookieLoad},{(CargoLoaded?1:0)},{(HeatActive?1:0)}";
                    hud+=FormattableString.Invariant($",{HeatSeconds:0.000},{(InShade(1)?1:0)},{CityElapsed:0.0}");
                    hud+=FormattableString.Invariant($",{GiftCount},{(shot?1:0)},{ShotTime:0.000},{(shot?Field(PreviewTitle):"")},{(GiftReady?1:0)}");
                }
                session.Publish(buffer.EncodeToJPG(74),hud);
            }
        }
        static string Field(string text)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(text??""));
    }
}
