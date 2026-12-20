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
    internal sealed partial class GuestLink : IDisposable
    {
        readonly TcpListener listener;
        readonly byte[] page;
        readonly Stopwatch timer=Stopwatch.StartNew();
        readonly object gate=new object();
        readonly SemaphoreSlim quota=new SemaphoreSlim(6);
        volatile bool closed;
        byte[] image;
        string state="",client;
        int serial,requested=1,streamVersion;
        long lastSlow=-10000;
        public int Quality
        {
            // Lower the payload on congested links. Increase only after a stable period.
            get { lock(gate)return timer.ElapsedMilliseconds-lastSlow<6000?0:requested; }
        }
        long seen=-10000,blocked;
        int failures,keys;
        bool cutscene;
        float yaw,pitch;
        public readonly string Address,Code;
        public bool Active { get { lock(gate)return timer.ElapsedMilliseconds-seen<2400; } }
        public GuestLink(bool loopback,string html,float heading,float tilt)
        {
            yaw=heading;pitch=tilt;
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
            lock(gate)
            {
                if(closed)return;
                image=jpeg;
                state=hud;
                serial++;
                Monitor.PulseAll(gate);
            }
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
                    Jump=(mask&16)!=0,Punch=(mask&32)!=0,Grab=(mask&64)!=0,Share=(mask&128)!=0};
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
        public void Dispose()
        {
            lock(gate){closed=true;Monitor.PulseAll(gate);}
            listener.Stop();
        }
    }

    public sealed partial class SnowRun
    {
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
                cams[1].allowMSAA=false;
                if(IslandCity) SyncCityGuestView();
                link=new GuestLink(loopback,Resources.Load<TextAsset>("Guest").text.Replace("빙하 협곡",locations[1]),yaw[1],pitch[1]);
                if(IslandCity)link.SetCutscene(Cutscene||stageMenu);
                StartCoroutine(StreamFrames(link));
            }
            catch(Exception e){error="Wi-Fi와 8787 포트를 확인하세요"; Debug.LogWarning(e.Message);}
        }
        IEnumerator StreamFrames(GuestLink session)
        {
            var wait=new WaitForEndOfFrame();
            double next=0;
            while(link==session)
            {
                // Decide BEFORE the render, then carry fractional time forward.
                // Re-arming at the end of a capture costs a whole extra host frame.
                double now=Time.realtimeSinceStartupAsDouble;
                bool send=session.Active&&now+.001>=next&&PrepareGuestCapture(session.Quality);
                if(send)next=(now-next>.016?now:next)+1.0/30;
                cams[1].enabled=send;
                yield return wait;
                if(!send||session!=link)continue;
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
                    hud+=$",{GiftTotal},{Field(CityTitle)}";
                    hud+=shot?",,,":$",{Field(CityHint(1))},{Field(CityLabel(1))},{Field(CityToast(1))}";
                    hud+=$",{cityViewSerial},{cityGuestYaw},{cityGuestPitch},{(shot?0:Mathf.RoundToInt(CityBearing(1)))}";
                    hud+=FormattableString.Invariant($",{CityDelta(0):0.0}");
                    hud+=$",{CookieCount},{CookieTotal},{CookieLoad},{(CargoLoaded?1:0)},{(HeatActive?1:0)}";
                    hud+=FormattableString.Invariant($",{HeatSeconds:0.000},{(InShade(1)?1:0)},{CityElapsed:0.0}");
                    hud+=FormattableString.Invariant($",{GiftCount},{(shot?1:0)},{ShotTime:0.000},{(shot?Field(PreviewTitle):"")},{(GiftReady?1:0)}");
                    // Optional field 50. End-of-frame capture keeps running during the host pause.
                    hud+=$",{LockCount},{LockTotal},{(stageMenu?1:0)},{(pauseMenu?1:0)},{(departing?1:0)}";
                }
                CaptureGuestFrame(session,hud);
            }
        }
        static string Field(string text)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(text??""));
    }
}
