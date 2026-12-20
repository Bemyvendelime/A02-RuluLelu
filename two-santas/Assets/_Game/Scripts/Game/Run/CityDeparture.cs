using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        const string Mission="흩어진 선물 6개를 모아 우주선으로 돌아오자!";
        const float BoardingRadius=5.5f,DepartureLength=8.4f;
        // The two scale heads sit between the avenue camera and the cockpit.
        const int FlightMask=~((1<<DialLayer)|(1<<(DialLayer+1)));
        bool Returning,departing;
        readonly V[] boardingFrom=new V[2];
        string DepartureTitle=>ShotTime<2.75f?"하나, 둘… 여섯! 다 찾았다!":
            ShotTime<5.3f?"이번엔 빨간 버튼 누르지 마!":"은하 특송 1224편, 배달 재개!";

        void BeginReturn()
        {
            Returning=true;
            present.gameObject.SetActive(false);
            burst.gameObject.SetActive(false);
            ShowBalance(false);
            SaveCheckpoint();
            for(int i=0;i<2;i++){yaw[i]=CityBearing(i);pitch[i]=5;}
        }
        void ResetDeparture()
        {
            if(!Returning)return;
            if(departing)
            {
                StopFlightAudio();
                DisposeLanding();
                for(int i=0;i<2;i++)actors[i].gameObject.SetActive(true);
            }
            departing=Returning=false;
            ShotTime=0;
            ParkSaucer();
            Physics.SyncTransforms();
        }

        // Pick a point down the road for each player's own camera. No invisible
        // checkpoint is required to board if they find a shortcut.
        int HomeLeg(int i)
        {
            V feet=actors[i].Feet;
            for(int j=0;j<HomeRoute.Length-1;j++)
                if(feet.z>HomeRoute[j].z+3.8f)return j;
            return HomeRoute.Length-1;
        }
        bool AtShip(int i)
        {
            V feet=actors[i].Feet;
            return Distance(feet,Skid)<=BoardingRadius&&Mathf.Abs(feet.y-Skid.y)<3;
        }
        V HomeTarget(int i)
        {
            int leg=HomeLeg(i);
            return leg==HomeRoute.Length-1?Skid+V.up*2.75f:HomeRoute[leg]+V.up*2.2f;
        }
        string HomeLabel(int i)=>AtShip(i)?"":HomeLeg(i)==HomeRoute.Length-1?"우주선":"우주선 가는 길";
        string HomeHint(int i)=>AtShip(i)?(Remote?"친구가 오면 함께 이륙해요":"친구를 기다리는 중    Tab으로 교대"):
            AtShip(1-i)?"친구가 우주선에서 기다리고 있어요":"선물 회수 완료!   두 산타 모두 우주선으로 돌아가자";

        void StepReturn()
        {
            if(!AtShip(0)||!AtShip(1))return;
            normalRate=Time.timeScale;
            Time.timeScale=0;
            departing=Cutscene=true;
            ShotTime=0;
            link?.SetCutscene(true);
            for(int i=0;i<2;i++)
            {
                boardingFrom[i]=actors[i].Feet;
                controls[i].next=default;
                noteEnd[i]=0;
            }
            BuildFlightCast();
            PlayCitySound(latchSound,.65f);
        }
        void TickDeparture()
        {
            float previous=ShotTime;
            ShotTime=Mathf.Min(DepartureLength,ShotTime+(Time.captureFramerate>0?1f/Time.captureFramerate:Time.unscaledDeltaTime));
            for(int i=0;i<cargo.Length;i++)
            {
                float at=.18f+i*.16f;
                if(previous<at&&ShotTime>=at)flightSpeaker.PlayOneShot(eject,.35f);
            }
            if(previous<2.7f&&ShotTime>=2.7f)PlayCitySound(cheerSound,.54f);
            if(previous<3.5f&&ShotTime>=3.5f)flightSpeaker.PlayOneShot(flyby,.84f);
            if(ShotTime<DepartureLength)return;
            Time.timeScale=normalRate;
            Cutscene=false;
            won=true;
            link?.SetCutscene(false);
            PlayCitySound(clearSound,.79f);
        }

        void FrameDeparture()
        {
            float t=ShotTime,level=Soft(.16f,1.68f,t);
            float rise=Mathf.Max(0,t-4.1f);
            float dash=Mathf.Max(0,t-6.36f);
            float bank=Soft(5.9f,7.48f,t);
            V lift=new V(0,.38f+level*.97f+rise*rise*3.15f,0);
            V flight=new V(8.8f,0,15.8f)*(dash*dash);
            saucer.position=Skid+lift+flight;
            saucer.rotation=Quaternion.Euler(13*(1-level)-10*bank,-4+35*bank,-11*(1-level)-14*Mathf.Sin(bank*Mathf.PI));
            saucerRotor.localRotation=Quaternion.Euler(0,t*t*23f,0);
            button.localPosition=new V(.24f,.086f+level*.064f,0);
            PoseCrew(-1,t);
            ScatterCargo(-1);
            for(int i=0;i<cargo.Length;i++)
            {
                float start=.18f+i*.16f;
                float u=Soft(start,start+1.18f,t);
                var pack=cargo[i];
                pack.position=V.Lerp(boardingFrom[i%2]+V.up,pack.position,u)+V.up*(13*u*(1-u));
                pack.rotation*=Quaternion.Euler(0,360*u,0);
                pack.localScale*=Soft(0,.27f,u);
            }
            for(int i=0;i<2;i++)
            {
                float start=1.28f+i*.38f;
                float u=Soft(start,start+1.15f,t);
                var p=pilots[i];
                V direction=V.ProjectOnPlane(p.position-boardingFrom[i],V.up);
                Quaternion facing=direction.sqrMagnitude>.01f?Quaternion.LookRotation(direction):p.rotation;
                p.position=V.Lerp(boardingFrom[i],p.position,u)+V.up*(10*u*(1-u));
                p.rotation=Quaternion.Slerp(facing,p.rotation,Soft(.18f,.93f,u))*
                    Quaternion.Euler(-16*Mathf.Sin(2*Mathf.PI*u),0,(i==0?-1:1)*16*Mathf.Sin(Mathf.PI*u));
                pilotCaps[i].localPosition+=V.up*(1.4f*u*(1-u));
                // Green glances at the launch button, then shakes their head.
                float nod=Mathf.Sin(Mathf.PI*Soft(3.02f,4.2f,t));
                if(i==1)p.rotation*=Quaternion.Euler(20*nod,19*nod*Mathf.Sin(t*15),0);
            }
            LaunchEffects(t);
            DepartureCamera(t);
        }

        void LaunchEffects(float t)
        {
            float power=Soft(3.5f,4.55f,t);
            for(int j=0;j<exhaust.Length;j++)
            {
                var jet=exhaust[j];
                float height=power*(1.57f+.3f*Mathf.Sin(t*22+j)+Soft(4.7f,6.45f,t)*3.4f);
                jet.rotation=saucer.rotation*Quaternion.Euler(52*Soft(6.1f,7.47f,t),0,0);
                jet.position=saucer.TransformPoint(new V((j-1.5f)*.33f,-.5f,0))-jet.up*(height*.47f);
                jet.localScale=new V(.37f*power,height,.4f*power);
            }
            for(int j=0;j<dust.Length;j++)
            {
                float angle=j*2.4f;
                float u=Mathf.Clamp01((t-3.96f-.016f*j)/1.56f);
                V dir=new V(Mathf.Cos(angle),0,Mathf.Sin(angle));
                dust[j].position=Skid+dir*(.5f+u*(4+j%4*.36f))+V.up*(u*(.49f+j%4*.3f));
                dust[j].localScale=V.one*(Mathf.Sin(Mathf.PI*u)*(1.12f+.22f*(j%4)));
            }
        }
        void DepartureCamera(float t)
        {
            V eye,look;
            float lens;
            if(t<2.94f)
            {
                float u=Soft(0,3,t);
                eye=Skid+V.Lerp(new V(6.3f,6.18f,10.32f),new V(3.7f,5.23f,8.02f),u);
                look=Skid+new V(0,1.85f+.37f*u,1.99f*(1-u));
                lens=56-9*u;
            }
            else if(t<4.52f)
            {
                eye=saucer.TransformPoint(new V(-.38f,2.4f,4.64f-.42f*Soft(3,4.4f,t)));
                look=saucer.TransformPoint(new V(0,1.41f,.34f));
                lens=37;
            }
            else if(t<6.48f)
            {
                float u=Soft(4.52f,6.48f,t);
                eye=saucer.position+new V(-4.4f+2*u,1.4f-4.4f*u,8.8f+3.6f*u);
                look=saucer.position+V.up*.55f;
                lens=49+6*u;
            }
            else
            {
                // Let the ship run ahead of the camera and clear the skyline.
                float u=Soft(6.48f,DepartureLength,t);
                eye=Skid+new V(-6.8f+2*u,20.2f+13*u,-8.6f+7*u);
                look=saucer.position+V.up*(.55f-17*u);
                lens=53;
            }
            foreach(var cam in cams)
            {
                cam.cullingMask=FlightMask;
                cam.orthographic=false;
                cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));
                cam.fieldOfView=lens;
            }
        }

        static AudioClip SaucerLift()
        {
            const int hz=24000;
            var samples=new float[hz*46/10];
            float phase=0;
            for(int i=0;i<samples.Length;i++)
            {
                float t=(float)i/hz;
                float thrust=Soft(0,3.4f,t);
                phase+=2*Mathf.PI*(76+241*thrust+6*Mathf.Sin(t*11))/hz;
                float pulse=1+.2f*Mathf.Sin(t*(17+8*t));
                float gain=Soft(0,.42f,t)*(1-Soft(2.74f,4.6f,t));
                samples[i]=gain*pulse*(.13f*Mathf.Sin(phase)+.052f*Mathf.Sin(phase*2)+.024f*Mathf.Sin(phase*3));
            }
            var sound=AudioClip.Create("Liftoff",samples.Length,1,hz,false);
            sound.SetData(samples,0);
            return sound;
        }
    }
}
