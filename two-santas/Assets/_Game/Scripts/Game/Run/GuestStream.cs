using System;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace TwoSantas.Game
{
    internal sealed partial class GuestLink
    {
        // A slow video download must not hold up key releases or the look direction.
        // There is one input connection and one downstream stream. At most two
        // images can be on the wire. Any older unsent image is replaced by Publish.
        readonly int[] unconfirmed=new int[2];
        readonly long[] sentAt=new long[2];
        int inFlight,slowFrames;
        static readonly byte[] Accepted=Encoding.ASCII.GetBytes(
            "HTTP/1.1 204 No Content\r\nCache-Control: no-store\r\nConnection: keep-alive\r\n\r\n");
        static readonly byte[] StreamHead=Encoding.ASCII.GetBytes(
            "HTTP/1.1 200 OK\r\nContent-Type: application/octet-stream\r\nCache-Control: no-store, no-transform\r\n"+
            "X-Content-Type-Options: nosniff\r\nConnection: close\r\n\r\n");

        static void Send(NetworkStream io,string status,string mime,byte[] data,string header="")
        {
            var head=Encoding.ASCII.GetBytes("HTTP/1.1 "+status+"\r\nContent-Type: "+mime+"\r\nContent-Length: "+data.Length+
                "\r\nCache-Control: no-store\r\nConnection: close\r\nX-Frame-Options: DENY\r\n"+header+"\r\n");
            io.Write(head,0,head.Length);
            if(data.Length>0)io.Write(data,0,data.Length);
        }

        void Serve(TcpClient peer)
        {
            peer.NoDelay=true;peer.ReceiveTimeout=2400;peer.SendTimeout=1500;
            using var io=peer.GetStream();
            string ip=((IPEndPoint)peer.Client.RemoteEndPoint).Address.ToString();
            var raw=new byte[4096];
            while(!closed)
            {
                // Only accept sequential requests with empty bodies. Do not carry
                // ambiguous payloads across requests on the reused control socket.
                int n=0;
                long start=timer.ElapsedMilliseconds;
                while(true)
                {
                    if(n==raw.Length||timer.ElapsedMilliseconds-start>=2600)return;
                    int count=io.Read(raw,n,raw.Length-n);
                    if(count==0)return;
                    n+=count;
                    if(n>=4&&raw[n-4]==13&&raw[n-3]==10&&raw[n-2]==13&&raw[n-1]==10)break;
                }
                var lines=Encoding.ASCII.GetString(raw,0,n-4).Split(new[]{"\r\n"},StringSplitOptions.None);
                if(lines[0]=="GET / HTTP/1.1"){Send(io,"200 OK","text/html; charset=utf-8",page);return;}
                bool stream=lines[0]=="POST /stream HTTP/1.1";
                bool legacy=lines[0]=="POST /play HTTP/1.1";
                if(!stream&&!legacy&&lines[0]!="POST /input HTTP/1.1")return;
                string control=null;
                for(int i=1;i<lines.Length;i++)
                {
                    string line=lines[i];
                    if(line.Length==0||line.StartsWith("Transfer-Encoding:",StringComparison.OrdinalIgnoreCase))return;
                    if(line.StartsWith("Content-Length:",StringComparison.OrdinalIgnoreCase)&&line.Substring(15).Trim()!="0")return;
                    if(line.StartsWith("Origin:",StringComparison.OrdinalIgnoreCase)&&line.Substring(7).Trim()!=Address)return;
                    if(line.StartsWith("X-Santa:",StringComparison.OrdinalIgnoreCase))control=line.Substring(8).Trim();
                }
                string[] args=control?.Split(',');
                if(args==null||args.Length!=(stream?2:legacy?5:7)||args[1].Length>52||args[1].Length<8)return;
                string id=ip+"-"+args[1];
                int mask=0,ack=0,quality=1,version=0;
                float angle=0,tilt=0;
                if(!stream)
                {
                    if(!int.TryParse(args[2],out mask)||mask<0||mask>255||
                       !Degrees(args[3],out angle)||!Degrees(args[4],out tilt))return;
                    if(!legacy&&(!int.TryParse(args[5],out ack)||ack<0||
                       !int.TryParse(args[6],out quality)||quality<0||quality>2))return;
                }
                string error=null,hud=null;
                byte[] jpeg=null;
                lock(gate)
                {
                    long now=timer.ElapsedMilliseconds;
                    if(now<blocked)error="429 Slow";
                    else if(args[0]!=Code)
                    {
                        if(++failures>=6){failures=0;blocked=now+5000;}
                        error="403 Forbidden";
                    }
                    else if((id!=client&&now-seen<2400)||(stream&&(client!=id||now-seen>=2400)))
                        error="409 Busy";
                    else if(stream)
                    {
                        version=++streamVersion;
                        inFlight=0;
                        Monitor.PulseAll(gate);
                    }
                    else
                    {
                        if(client!=id||now-seen>=2400)
                        {
                            streamVersion++;
                            keys=inFlight=slowFrames=0;
                            lastSlow=-10000;
                        }
                        client=id;seen=now;
                        if(!cutscene)
                        {
                            keys=(keys&240)|mask;
                            // Before the first HUD arrives the browser has no
                            // camera heading, so preserve the current viewpoint.
                            if(legacy||ack!=0)
                            {
                                yaw=angle%360;
                                pitch=Math.Min(84,Math.Max(-84,tilt));
                            }
                        }
                        if(legacy){jpeg=image;hud=state;}
                        else
                        {
                            if(quality!=requested){requested=quality;lastSlow=-10000;slowFrames=0;}
                            Confirm(ack,now);
                        }
                    }
                }
                if(error!=null){Send(io,error,"text/plain",Array.Empty<byte>());return;}
                if(stream){StreamVideo(io,version);return;}
                if(legacy)
                {
                    if(jpeg==null)Send(io,"204 No Content","image/jpeg",Array.Empty<byte>());
                    else Send(io,"200 OK","image/jpeg",jpeg,"X-Game: "+hud+"\r\n");
                    return;
                }
                io.Write(Accepted,0,Accepted.Length);
            }
        }

        static bool Degrees(string s,out float result)=>
            float.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out result)&&float.IsFinite(result);

        void Confirm(int ack,long now)
        {
            if(inFlight==0||ack<unconfirmed[0]||ack>serial)return;
            // Measure the time from writing to the socket until JS has the JPEG,
            // including its input heartbeat. Hysteresis prevents constant resizing.
            if(now-sentAt[0]>110)slowFrames++;
            else slowFrames=0;
            if(slowFrames>=3)lastSlow=now;
            while(inFlight>0&&ack>=unconfirmed[0])
            {
                inFlight--;
                unconfirmed[0]=unconfirmed[1];
                sentAt[0]=sentAt[1];
            }
            Monitor.PulseAll(gate);
        }

        static void Put32(byte[] header,int offset,int value)
        {
            for(int i=0;i<4;i++)header[offset+i]=(byte)(value>>(8*i));
        }
        void StreamVideo(NetworkStream io,int version)
        {
            io.Write(StreamHead,0,StreamHead.Length);
            int last=0;
            var packet=new byte[128*1024];
            while(true)
            {
                string hud;
                byte[] jpeg;
                lock(gate)
                {
                    while(true)
                    {
                        long now=timer.ElapsedMilliseconds;
                        if(closed||version!=streamVersion||now-seen>=2400)return;
                        if(serial!=last&&inFlight<2)break;
                        Monitor.Wait(gate,250);
                    }
                    last=serial;
                    jpeg=image;
                    hud=state;
                    unconfirmed[inFlight]=last;
                    sentAt[inFlight++]=timer.ElapsedMilliseconds;
                }
                // One write per frame, avoiding separate tiny TCP packets on Wi-Fi.
                int length=12+hud.Length+jpeg.Length;
                if(length>packet.Length)packet=new byte[length];
                Put32(packet,0,last);
                Put32(packet,4,hud.Length);
                Put32(packet,8,jpeg.Length);
                Encoding.ASCII.GetBytes(hud,0,hud.Length,packet,12);
                Buffer.BlockCopy(jpeg,0,packet,12+hud.Length,jpeg.Length);
                io.Write(packet,0,length);
            }
        }
    }
}
