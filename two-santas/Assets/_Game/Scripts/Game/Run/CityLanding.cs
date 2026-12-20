using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        internal OpeningMenu FrontEnd {get;set;}
        static readonly V Skid=new V(-.8f,.014f,-.67f);
        const float ImpactAt=4.60f,LaunchAt=2.65f;
        Transform wreck,scar,saucer,cast,button,beacon;
        readonly Transform[] pilots=new Transform[2],pilotEyes=new Transform[2],pilotCaps=new Transform[2];
        readonly SantaTailor[] pilotArt=new SantaTailor[2];
        readonly Transform[] cargo=new Transform[6],dust=new Transform[30],crashConfetti=new Transform[22];
        readonly Transform[] exhaust=new Transform[4];
        AudioSource flightSpeaker;
        AudioClip flyby,collisionChime,eject;
        float previousFlight;
        int parcelSounds;
        float titleTime;
        static float Soft(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

        void BuildLanding()
        {
            wreck=Fixture("Polar Express • 1224",Skid);
            scar=BuildCrashSite(wreck);
            saucer=BuildSaucer(wreck);
            // The capsule and skirt are solid in the playable city, even on a direct stage launch.
            var hull=saucer.gameObject.AddComponent<BoxCollider>();
            hull.size=new V(4.27f,.78f,4.27f);
            hull.center=V.down*.05f;
            var rail=ClueRoot(saucer,"Skirt",V.zero);
            rail.localRotation=Quaternion.Euler(0,45,0);
            rail.gameObject.AddComponent<BoxCollider>().size=new V(4.27f,.70f,4.27f);
            var cabin=saucer.gameObject.AddComponent<SphereCollider>();
            cabin.radius=1.51f;
            cabin.center=V.down*.26f;
            var panel=ClueRoot(saucer,"Dispatch console",new V(0,1.02f,1.12f));
            Bar(panel,Iron,V.zero,new V(1.15f,.23f,.42f));
            for(int j=0;j<4;j++)
                Bar(panel,j==2?Ribbon:Jade,new V(-.445f+j*.09f,.12f,.01f),new V(.058f,.024f,.19f));
            button=map.Art.Part(panel,"Express delivery",map.Art.Ball,Wrap,new V(.24f,.15f,0),new V(.39f,.27f,.37f));
            beacon=map.Art.Part(panel,"Warning",map.Art.Ball,new Color32(255,77,30,255),V.zero,V.one*.16f);
            Backlight(beacon,1.6f);
            if(!FrontEnd){ParkSaucer();return;}
            scar.gameObject.SetActive(false);
            BuildFlightCast();
        }
        void BuildFlightCast()
        {
            cast=Fixture("Flight cast",V.zero);
            for(int i=0;i<2;i++)BuildPilot(i);
            for(int j=0;j<cargo.Length;j++)
            {
                var pack=cargo[j]=ClueRoot(cast,"Parcel "+(j+1),V.zero);
                Bar(pack,Wrap,V.zero,new V(.84f,.74f,.84f));
                Bar(pack,new Color32(255,54,66,255),V.up*.32f,new V(.91f,.18f,.91f));
                Bar(pack,Ribbon,V.zero,new V(.93f,.85f,.145f));
                Bar(pack,Ribbon,V.zero,new V(.145f,.85f,.93f));
                for(int s=-1;s<=1;s+=2)
                {
                    var bow=map.Art.Part(pack,"Bow",map.Art.Ball,Ribbon,new V(s*.158f,.50f,0),new V(.44f,.15f,.18f));
                    bow.localRotation=Quaternion.Euler(0,0,s*32);
                }
            }
            for(int j=0;j<dust.Length;j++)
                dust[j]=map.Art.Part(cast,"Puff",map.Art.Ball,j%3==1?new Color32(184,158,133,255):new Color32(235,218,181,255),V.zero,V.one);
            if(!departing)for(int j=0;j<crashConfetti.Length;j++)
                crashConfetti[j]=map.Art.Part(cast,"Confetti",j%4==0?map.Art.Star:map.Art.Cube,j%3==0?Wrap:j%3==1?Ribbon:Enamel,V.zero,V.one);
            for(int j=0;j<4;j++)
                exhaust[j]=map.Art.Part(cast,"Thruster",map.Art.Ball,j%2==1?Enamel:new Color32(53,248,249,255),V.zero,V.one);
            flightSpeaker=gameObject.AddComponent<AudioSource>();
            flyby=departing?SaucerLift():SaucerFlyby();
            collisionChime=departing?null:SaucerCrash();
            eject=SaucerParcel();
            for(int i=0;i<2;i++)actors[i].gameObject.SetActive(false);
        }
        internal void DumpFlightAudio(string folder)
        {
            const int hz=24000;
            float[] soundtrack=new float[Mathf.CeilToInt(OpeningMenu.FlightLength*hz)];
            void Mix(AudioClip clip,float at,float volume)
            {
                var mono=new float[clip.samples];
                clip.GetData(mono,0);
                int first=Mathf.RoundToInt(hz*at);
                for(int n=0;n<mono.Length&&first+n<soundtrack.Length;n++)soundtrack[first+n]+=mono[n]*volume;
            }
            Mix(flyby,0,.78f);
            for(int j=0;j<6;j++)Mix(eject,LaunchAt+.107f*j,.55f);
            Mix(collisionChime,ImpactAt,.92f);
            using var writer=new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(folder,"flight.pcm")));
            foreach(var sample in soundtrack)writer.Write((short)(Mathf.Clamp(sample,-1,1)*32767));
        }
        void ParkSaucer()
        {
            saucer.localPosition=V.up*.38f;
            saucer.localRotation=Quaternion.Euler(13,-4,-11);
            scar.gameObject.SetActive(true);
            button.localPosition=new V(.24f,.086f,0);
            beacon.gameObject.SetActive(false);
        }
        internal void LaunchFlight()
        {
            previousFlight=-1;
            parcelSounds=0;
            if(flightSpeaker)flightSpeaker.PlayOneShot(flyby,.78f);
        }
        internal void StopFlightAudio(){if(flightSpeaker)flightSpeaker.Stop();}
        internal void ReleaseFlight(bool choose)
        {
            FrontEnd=null;
            StopFlightAudio();
            ParkSaucer();
            DisposeLanding();
            for(int i=0;i<2;i++)actors[i].gameObject.SetActive(true);
            Physics.SyncTransforms();
            ResetRoom();
            for(int i=0;i<2;i++)Follow(cams[i],i);
            if(choose)OpenStageMenu();
        }
        void DisposeLanding()
        {
            if(cast){cast.gameObject.SetActive(false);Destroy(cast.gameObject);cast=null;}
            for(int i=0;i<2;i++){pilotArt[i]?.Release();pilotArt[i]=null;}
            if(flightSpeaker){Destroy(flightSpeaker);flightSpeaker=null;}
            if(flyby){Destroy(flyby);Destroy(collisionChime);Destroy(eject);flyby=null;}
        }
        void BuildPilot(int i)
        {
            var pilot=pilots[i]=ClueRoot(cast,"Courier",V.zero);
            var art=pilotArt[i]=new SantaTailor(map.Art,i==0);
            var body=art.Body(pilot);
            body.localPosition=V.up*.74f;
            body.localScale=new V(1.24f,1.28f,1.18f);
            var face=ClueRoot(pilot,"Smile",new V(0,1.035f,.53f));
            pilotEyes[i]=art.Face(face);
            face.localRotation=Quaternion.Euler(-26,0,0);
            face.localScale=V.one*.87f;
            pilotCaps[i]=ClueRoot(pilot,"Flight cap",V.up*1.34f);
            pilotCaps[i].localScale=V.one*.72f;
            art.Cap(pilotCaps[i]);
            for(int j=0;j<4;j++)
                art.Piece(pilot,"Toe",SantaTailor.Dough,new V(.24f,.34f,.36f)).localPosition=new V((j-1.5f)*.23f,.16f,0);
        }

        // The approach lines up with the avenue. The final bounce only travels
        // along the scored strip of road, ending in exactly the playable pose.
        static V FlightPath(float t)
        {
            float u=Mathf.Clamp01((t-2.52f)/(ImpactAt-2.52f));
            // The tall hotel occupies the west side of the approach until z = -37.5.
            float east=10f*(1-Soft(1.68f,3.63f,t));
            if(t<ImpactAt)return Skid+new V(east+1.35f*Mathf.Sin(t*1.45f)*(1-u),
                23.7f-1.05f*t-17.79f*u*u,-5.15f+(t-ImpactAt)*12.65f);
            float s=t-ImpactAt;
            float hop=s<.45f?Mathf.Sin(Mathf.PI*s/.45f)*.8f:s<.74f?Mathf.Sin(Mathf.PI*(s-.45f)/.29f)*.23f:0;
            float slow=Mathf.Clamp01(1-s/1.03f);
            return Skid+new V(0,.38f+.7f*slow+hop,-5.15f*slow*slow);
        }
        static Quaternion Bank(float t)
        {
            if(t<ImpactAt)
            {
                float spin=Soft(2.55f,4.28f,t);
                return Quaternion.Euler(2+19*spin,6*Mathf.Cos(1.45f*t),6*Mathf.Sin(2.5f*t)+spin*36*Mathf.Sin(t*8));
            }
            float bounce=1-Soft(ImpactAt,5.77f,t);
            return Quaternion.Euler(13+17*bounce*Mathf.Cos((t-ImpactAt)*15),-4*bounce-4,-11+27*bounce*Mathf.Sin(t*18));
        }
        void FrameLanding(float t)
        {
            bool title=t<0;
            if(present.gameObject.activeSelf)present.gameObject.SetActive(false);
            if(title)titleTime+=Time.unscaledDeltaTime;
            float beat=title?titleTime:t;
            saucer.position=title?new V(.7f,19+.26f*Mathf.Sin(beat*1.72f),-8):FlightPath(t);
            saucer.rotation=title?Quaternion.Euler(-4,4+Mathf.Sin(beat*.56f)*8,Mathf.Sin(beat*1.6f)*4):Bank(t);
            saucerRotor.localRotation=Quaternion.Euler(0,Mathf.Min(beat,title?1e7f:5.65f)*82f,0);
            bool impact=t>=ImpactAt;
            if(scar.gameObject.activeSelf!=impact)scar.gameObject.SetActive(impact);
            button.localPosition=new V(.24f,.15f-.094f*Soft(2.33f,2.54f,t),0);
            beacon.gameObject.SetActive(t>=2.48f&&t<5.1f&&Mathf.Repeat(t,.3f)<.17f);
            beacon.localPosition=new V(-.47f,.21f,0);
            if(impact&&previousFlight<ImpactAt)flightSpeaker.PlayOneShot(collisionChime,.92f);
            if(t>=LaunchAt&&parcelSounds<6&&t>=LaunchAt+.107f*parcelSounds)
            {
                flightSpeaker.PlayOneShot(eject,.55f);
                parcelSounds++;
            }
            PoseCrew(t,beat);
            ScatterCargo(t);
            LandingEffects(t,beat);
            FlightCamera(t);
            previousFlight=t;
        }

        void PoseCrew(float t,float beat)
        {
            for(int i=0;i<2;i++)
            {
                int side=i==0?-1:1;
                float push=i==1?Mathf.Sin(Mathf.PI*Soft(2.05f,2.94f,t)):0;
                float fear=Soft(2.62f,2.78f,t);
                float bounce=.028f*Mathf.Sin(beat*4.6f+side);
                float launch=ImpactAt+i*.12f;
                float u=Mathf.Clamp01((t-launch)/1.56f);
                float land=Mathf.Clamp01((t-launch-1.56f)/.42f);
                float recoil=.29f*Mathf.Sin(land*8)*Mathf.Exp(-land*3);
                var seat=new V(side*.675f,.53f,.29f);
                var start=saucer.TransformPoint(seat);
                var orient=saucer.rotation*Quaternion.Euler(6+push*29,-side*(11+21*Soft(.8f,1.7f,t)),4*Mathf.Sin(beat*3+side));
                if(t>=launch)
                {
                    var origin=FlightPath(launch)+Bank(launch)*seat;
                    start=V.Lerp(origin,Scale(i),u)+V.up*((17f+i)*u*(1-u)+.17f*Mathf.Sin(land*Mathf.PI))
                        +new V(side*1.38f,0,-side*.63f)*Mathf.Sin(Mathf.PI*u);
                    orient=Quaternion.Euler(360*side*Soft(.04f,.92f,u),(90-side*38*(1-Soft(7.36f,8.38f,t)))*Soft(.58f,.99f,u),side*29*Mathf.Sin(Mathf.PI*u));
                }
                float h=1+bounce-.19f*push+.12f*fear*(1-u)-recoil;
                float w=1/Mathf.Sqrt(h);
                var p=pilots[i];
                p.SetPositionAndRotation(start,orient);
                p.localScale=new V(w,h,w);
                float blink=Mathf.Clamp01(Mathf.Abs(Mathf.Repeat(beat+i*.69f,2.6f)-1.39f)*14);
                pilotEyes[i].localScale=new V(1,.09f+blink*(.91f+.55f*fear*(1-u)),1);
                pilotCaps[i].localPosition=V.up*(1.34f+.39f*Mathf.Sin(Mathf.PI*u)+.19f*Mathf.Sin(land*Mathf.PI));
                pilotCaps[i].localRotation=Quaternion.Euler(-13*push,0,side*(Mathf.Sin(beat*6)*6+u*(1-u)*110));
                pilotArt[i].ShapeBody(push,fear*(1-u),0,0,0);
            }
        }
        void ScatterCargo(float t)
        {
            for(int i=0;i<cargo.Length;i++)
            {
                float at=LaunchAt+i*.107f;
                float u=Mathf.Clamp01((t-at)/3.45f);
                V seat=new V((i%3-1)*.93f,1.16f+i/3*.84f,-.87f);
                var gift=cargo[i];
                if(t<at)
                {
                    gift.position=saucer.TransformPoint(seat);
                    gift.rotation=saucer.rotation*Quaternion.Euler(0,i*9,0);
                    gift.localScale=V.one*.84f;
                }
                else
                {
                    V origin=FlightPath(at)+Bank(at)*seat;
                    var goal=GiftSpot(GiftSteps[i])+V.up*.34f;
                    V fan=new V((i%3-1)*8f,20+i*1.4f,-4);
                    gift.position=V.Lerp(origin,goal,u*u)+fan*(4*u*(1-u));
                    gift.rotation=Quaternion.Euler(570*u,789*u,421*u+i*33);
                    gift.localScale=V.one*(1.23f*(1-Soft(.72f,.99f,u)));
                }
            }
        }
        void LandingEffects(float t,float beat)
        {
            for(int j=0;j<4;j++)
            {
                var e=exhaust[j];
                float power=1-Soft(3.3f,4.59f,t);
                e.position=saucer.TransformPoint(new V((j-1.5f)*.69f,-.48f,-2));
                e.rotation=saucer.rotation*Quaternion.Euler(-4,0,0);
                e.localScale=new V(.21f,.16f,2.75f+.64f*Mathf.Sin(beat*26+j))*power;
            }
            for(int j=0;j<dust.Length;j++)
            {
                float a=j*2.4f;
                float u=Mathf.Clamp01((t-ImpactAt-.022f*j)/1.69f);
                var n=new V(Mathf.Cos(a),0,Mathf.Sin(a));
                dust[j].position=FlightPath(ImpactAt+.022f*j)+n*(1.7f+u*(1.57f+j%5*.36f))+V.up*(u*(.55f+j%4*.43f)-.46f);
                dust[j].localScale=V.one*(Mathf.Sin(Mathf.PI*u)*(1.34f+.23f*(j%4)));
            }
            for(int j=0;j<crashConfetti.Length;j++)
            {
                float u=Mathf.Clamp01((t-ImpactAt)/1.37f);
                var c=crashConfetti[j];
                c.position=Skid+new V(Mathf.Cos(j*2.4f)*(1+u*5),.45f+(10+j%7)*u*(1-u),-4+u*(j%8+2));
                c.localRotation=Quaternion.Euler(j*51,530*u,240*u+j*56);
                c.localScale=new V(.13f,.27f,.08f)*(1-u)*(u>0?1:0);
            }
        }
        void FlightCamera(float t)
        {
            var cam=cams[0];
            V p=saucer.position;
            V eye,aim;
            float fov,roll=0;
            if(t<0)
            {
                eye=p+new V(2.65f,3.34f,6.57f);
                aim=p+V.up*.55f;
                fov=49;
            }
            else if(t<1.48f)
            {
                eye=p+V.Lerp(new V(7.3f,4.8f,9),new V(3.5f,3.44f,6.9f),Soft(0,1.7f,t));
                aim=p+V.up*.56f; fov=45;
            }
            else if(t<2.68f)
            {
                eye=saucer.TransformPoint(new V(.26f,2.75f,3.7f));
                aim=saucer.TransformPoint(new V(.06f,1.35f,.39f));
                fov=40-6*Soft(1.53f,2.5f,t);
            }
            else if(t<3.74f)
            {
                float u=Soft(2.68f,3.74f,t);
                eye=p+new V(4.2f+u*6,5+u*10,9.5f+u*12);
                aim=p+V.up*(1.5f+u*5.6f);
                fov=60;roll=-6*u;
            }
            else if(t<6.5f)
            {
                float u=Soft(3.74f,5.76f,t);
                float kick=t<ImpactAt?0:Mathf.Exp(-(t-ImpactAt)*6);
                eye=V.Lerp(new V(5.62f,3.12f,4.06f),new V(5.18f,3.33f,9.48f),u);
                aim=V.Lerp(p+V.up*.58f,new V(-1,2.05f,4.6f),Soft(4.63f,6.12f,t));
                aim+=new V(.24f*Mathf.Sin(84*t),.39f*Mathf.Cos(74*t),0)*kick;
                fov=57+u*7;roll=-kick*4;
            }
            else
            {
                eye=new V(2.4f,2.08f,6.78f);
                aim=Crossing+V.up*.81f;
                fov=43;
                if(t>7.58f)
                {
                    // Go above the scale faces when arcing back to the player's shoulder.
                    float u=Soft(7.58f,OpeningMenu.FlightLength,t);
                    Follow(cam,0);
                    var goal=cam.transform.position;
                    V offset=eye-aim;
                    var radial=Quaternion.Euler(0,-178*u,0)*offset;
                    eye=V.Lerp(aim+radial+V.up*(3.9f*Mathf.Sin(u*Mathf.PI)),goal,u*u);
                    aim=V.Lerp(aim,goal+cam.transform.forward*3.25f,u*u);
                    fov=Mathf.Lerp(43,66,u);
                }
            }
            var rotation=Quaternion.LookRotation(aim-eye)*Quaternion.Euler(0,t<0?-17.35f:0,roll);
            cam.fieldOfView=fov;
            cam.transform.SetPositionAndRotation(eye,rotation);
        }
    }
}
