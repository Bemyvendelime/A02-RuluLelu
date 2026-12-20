using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        int GiftTotal=>GiftSteps.Length;
        int GiftCount=>finalShot||won?GiftTotal:Chapter(Stage);
        int LockTotal=>Stage switch
        {
            FountainStage=>1,
            HotBridge or SeesawStage=>4,
            _=>3
        };
        int LockCount=>GiftReady||won||finalShot?LockTotal:Stage switch
        {
            0 or PhoneStage=>0,
            FountainStage=>0,
            1=>1,
            GateStage=>ParkLatched?2:1,
            PitStage=>0,
            RelayStage=>RelayCharged?2:BothRoofs||RelayCaught?1:0,
            Inspection=>CookieCount==CookieTotal?2:1,
            HotBridge=>0,
            SeesawStage=>1+lockedPanels,
            Descent=>RoadOpen?2:BrakeHeld?1:0,
            _=>0
        };
        bool GiftReady {get;set;}
        bool Cutscene {get;set;}
        float ShotTime {get;set;}
        string PreviewTitle=>finalShot?"마지막 선물":Stage==HotBridge?"균열이 번지는 대교":Stage==Descent?"도시로 돌아가는 길":CityTitle;

        Transform present,lid,padlock,shackle,burst;
        readonly Transform[] flecks=new Transform[32];
        readonly V[] eyes=new V[2];
        readonly Quaternion[] views=new Quaternion[2];
        float released,knock,normalRate;
        bool finalShot,wasNear;
        static readonly Color Wrap=new Color32(220,30,62,255),Ribbon=new Color32(255,201,50,255);

        void BuildGifts()
        {
            BuildBalance();
            present=Fixture("Delivery",V.zero);
            Bar(present,Wrap,new V(0,.34f,0),new V(.84f,.68f,.84f));
            Bar(present,Ribbon,new V(0,.34f,0),new V(.15f,.69f,.86f));
            Bar(present,Ribbon,new V(0,.34f,0),new V(.86f,.69f,.15f));
            lid=Fixture("Ribbon",V.zero);
            lid.SetParent(present,false);
            Bar(lid,new Color32(143,25,48,255),V.down*.09f,new V(.87f,.045f,.87f));
            Bar(lid,new Color32(247,48,76,255),V.zero,new V(.94f,.18f,.94f));
            Bar(lid,Ribbon,V.zero,new V(.16f,.2f,.95f));
            Bar(lid,Ribbon,V.zero,new V(.95f,.2f,.16f));
            for(int sign=-1;sign<=1;sign+=2)
            {
                // Faceted ribbon loops seen edge-on from the road.
                V a=new V(0,.16f,0);
                for(int n=1;n<=10;n++)
                {
                    float angle=n*Mathf.PI*.2f;
                    float x=.17f*(1-Mathf.Cos(angle));
                    V b=new V(sign*x,.16f+.48f*x+.10f*Mathf.Sin(angle),0);
                    var strip=Bar(lid,Ribbon,(a+b)*.5f,new V(.045f,(a-b).magnitude+.017f,.15f));
                    strip.localRotation=Quaternion.FromToRotation(V.up,b-a);
                    a=b;
                }
            }
            map.Art.Part(lid,"Knot",map.Art.Ball,Ribbon,V.up*.19f,V.one*.23f);
            padlock=Fixture("Lock",V.zero);
            padlock.SetParent(present,false);
            padlock.localPosition=new V(0,.31f,-.465f);
            Bar(padlock,Iron,V.zero,new V(.33f,.24f,.081f));
            Bar(padlock,Enamel,new V(0,.015f,-.05f),new V(.075f,.078f,.025f));
            Bar(padlock,Enamel,new V(0,-.042f,-.05f),new V(.04f,.065f,.025f));
            shackle=Fixture("Shackle",V.zero);
            shackle.SetParent(padlock,false);
            Bar(shackle,Iron,new V(0,.24f,0),new V(.225f,.05f,.048f));
            for(int s=-1;s<=1;s+=2)
                Bar(shackle,Iron,new V(s*.09f,.17f,0),new V(.045f,.15f,.048f));
            burst=Fixture("Paper stars",V.zero);
            for(int j=0;j<flecks.Length;j++)
                flecks[j]=Bar(burst,j%3==0?Wrap:j%3==1?Enamel:Ribbon,V.zero,V.one);
        }

        void ResetGifts()
        {
            GiftReady=finalShot=wasNear=false;
            knock=LastMissTime=-10;
            ResetBalance();
            foreach(var camera in cams)camera.fieldOfView=66;
            present.gameObject.SetActive(Stage!=FountainStage);
            burst.gameObject.SetActive(false);
        }
        void SolveGift()
        {
            if(GiftReady||Stage!=GiftSteps[Chapter(Stage)])return;
            GiftReady=true;
            released=Time.time;
            music.PlayOneShot(tap,.76f);
            if(tour)Debug.Log($"City unlocked {Stage+1} frame {Time.frameCount}");
        }
        void TouchGift()
        {
            bool near=false;
            V at=GiftSpot(Stage);
            for(int i=0;i<2;i++)
            {
                V p=actors[i].Feet;
                if(Mathf.Abs(p.y-at.y)>.56f||Distance(p,at)>.99f)continue;
                near=true;
                if(!GiftReady)continue;
                if(Stage==RelayStage&&(!Standing(i)||Mathf.Abs(p.y-at.y)>.14f))continue;
                BeginShot(at);
                return;
            }
            if(near&&!wasNear)
            {
                knock=Time.time;
                music.PlayOneShot(thump,.55f);
            }
            wasNear=near;
        }
        void AnimateGift()
        {
            if(won)return;
            bool pickup=Cutscene&&ShotTime<.5f;
            // The previous gift still opens during the first half-second of the plaza shot.
            bool show=pickup||!finalShot&&Stage!=FountainStage;
            present.gameObject.SetActive(show);
            burst.gameObject.SetActive(pickup||finalShot);
            if(pickup||finalShot)
            {
                float t=ShotTime;
                for(int j=0;j<flecks.Length;j++)
                {
                    float a=j*2.4f,s=1.3f+(j%6)*(finalShot?.26f:.68f);
                    var flake=flecks[j];
                    if(finalShot&&ShotTime>.5f)t=(ShotTime+j*.11f)%1.56f;
                    flake.localPosition=new V(Mathf.Sin(a)*s*t,1+(finalShot?3+j%4:5+j%7)*t-6*t*t,Mathf.Cos(a)*s*t);
                    flake.localRotation=Quaternion.Euler(j*12+t*560,a*40,t*415);
                    flake.localScale=new V(.074f,.135f,.024f)*(finalShot?1.55f:1);
                }
            }
            if(!show)return;
            float p=pickup?ShotTime*2:0;
            float open=pickup?1:GiftReady?Mathf.SmoothStep(0,1,(Time.time-released)*3.5f):0;
            float rattle=Mathf.Clamp01(1-(Time.time-knock)*2.3f)*Mathf.Sin((Time.time-knock)*55);
            int location=GiftSteps[pickup?GiftCount-1:Chapter(Stage)];
            float angle=location==FountainStage||location==Descent?135:(location==Inspection||location==SeesawStage)?-45:90;
            float bob=Mathf.Sin(Time.unscaledTime*3);
            V basePoint=GiftSpot(location);
            present.position=basePoint+V.up*(.14f+open*.14f+.044f*bob+p*.88f);
            present.rotation=Quaternion.Euler(0,angle+8*bob+7*rattle+p*128,4*rattle);
            present.localScale=V.one*(1+.18f*Mathf.Sin(p*Mathf.PI)-Mathf.SmoothStep(0,1,p*p));
            lid.localPosition=V.up*(.73f+.055f*open+.98f*p);
            lid.localRotation=Quaternion.Euler(-52*p,0,7*open);
            shackle.localPosition=V.up*(open*.21f);
            padlock.localScale=V.one*(1-open*open);
        }

        // The broken slab needs a short physics window for the actual fall.
        // Both players lose input during every shot.
        void BeginShot(V at)
        {
            Debug.Log($"City complete {GiftCount+1} {CityTitle} {Kg(0):F1}/{Kg(1):F1} kg at {CityElapsed:F1}s frame {Time.frameCount}");
            finalShot=Stage==CityStageCount-1;
            Cutscene=true;
            ShotTime=0;
            normalRate=Time.timeScale;
            Time.timeScale=Stage==FountainStage?normalRate*.65f:0;
            link?.SetCutscene(true);
            music.PlayOneShot(ring,.85f);
            burst.position=at;
            for(int i=0;i<2;i++)
            {
                actors[i].GetComponent<SantaVisual>().Cheer(finalShot);
                eyes[i]=cams[i].transform.position;
                views[i]=cams[i].transform.rotation;
                controls[i].next=default;
                noteEnd[i]=0;
            }
            GiftReady=wasNear=false;
            knock=-10;
            if(finalShot)return;
            Stage++;
            if(Stage==HotBridge)HeatSeconds=0;
            SaveCheckpoint();
        }
        void TickShot()
        {
            float before=ShotTime;
            ShotTime+=Time.captureFramerate>0?1f/Time.captureFramerate:Time.unscaledDeltaTime;
            if(Stage==PitStage&&before<.95f)
            {
                PoseBurrow(ShotTime);
                if(ShotTime>=.95f)Time.timeScale=0;
            }
            if(Stage==HotBridge)
            {
                if(before<.85f&&ShotTime>=.85f)music.PlayOneShot(collapseAudio,.83f);
                if(before<1.83f&&ShotTime>=1.83f)music.PlayOneShot(splashAudio,.94f);
                PresentSpan(Mathf.Clamp01((ShotTime-.85f)/1.45f));
                FilmCollapse(ShotTime-.85f);
                PoseSeesaw(10,false,false,false,true);
            }
            if(before<.5f&&ShotTime>=.5f)
            {
                music.PlayOneShot(tap,.65f);
                SetFixtures(true);
                if(finalShot)balanceStand.gameObject.SetActive(false);
                else if(Stage==Descent)ResetSeesaw();
            }
            if(tour&&ScreenshotFolder.EndsWith("TwoSantasTour")&&before<1.7f&&ShotTime>=1.7f)
                StartCoroutine(Snap("reveal"+GiftCount));
            if(ShotTime<2.9999f)return;
            Time.timeScale=normalRate;
            Cutscene=false;
            link?.SetCutscene(false);
            for(int i=0;i<2;i++)
            {
                cams[i].fieldOfView=66;
                if(Stage==HotBridge){yaw[i]=-45;pitch[i]=-6;}
                if(Stage==Descent&&!finalShot){yaw[i]=135;pitch[i]=8;}
            }
            SyncCityGuestView();
            if(finalShot)
            {
                won=true;
                FilmGift();
                present.gameObject.SetActive(false);
                burst.gameObject.SetActive(false);
            }
        }
        void OnDisable()
        {
            if(Cutscene)Time.timeScale=normalRate;
            else if(stageMenu)Time.timeScale=menuRate;
        }

        void FilmGift()
        {
            if(ShotTime<.5f&&!won&&Stage!=PitStage)
            {
                for(int i=0;i<2;i++)
                {
                    cams[i].transform.SetPositionAndRotation(eyes[i],views[i]);
                    cams[i].fieldOfView=66-7*Mathf.SmoothStep(0,1,ShotTime*2);
                }
                return;
            }
            // Compose each cut in its own local space so the camera never
            // interpolates through the blocks between the park and the seafront.
            float t=Mathf.SmoothStep(0,1,(ShotTime-.5f)/2.5f);
            V goal=GiftSpot(Stage);
            V eye,look;
            float lens=50;
            if(finalShot)
            {
                look=WeighIn+V.up*1.17f;
                eye=look+Downhill*(4.5f+t*2.8f)+V.up*(1.1f+t*1.8f)+Across*(2.6f-3*t);
            }
            else switch(Stage)
            {
                case FountainStage:
                    // Establish the whole plaza. Let the hollow footfall give away the spot.
                    eye=V.Lerp(new V(18.6f,5.3f,11.7f),new V(19.7f,4.1f,15.2f),t);
                    look=V.Lerp(Fountain-V.up*.7f,Fountain-V.right*1.65f-V.up*1.16f,t);
                    lens=67;
                    break;
                case PitStage when ShotTime<1.25f:
                    eye=Burrow+new V(-3.36f,4.76f,-1.47f);
                    look=Burrow+new V(.2f,.48f-.63f*ShotTime,.2f);
                    lens=55;
                    break;
                case PitStage:
                case RelayStage:
                    eye=new V(38+5.1f*t,31.8f-2.85f*t,51.6f+4.6f*t);
                    look=V.Lerp(new V(34.2f,22,66.5f),new V(39.5f,22.9f,73.35f),t);
                    lens=58;
                    break;
                case PhoneStage:
                    eye=new V(-2.18f+.65f*t,4.22f-.6f*t,64.65f-.68f*t);
                    look=new V(5.09f,2.23f+.32f*t,64.04f);
                    lens=65;
                    break;
                case HotBridge:
                    float jolt=.14f*Mathf.Exp(-4*Mathf.Abs(ShotTime-.97f));
                    eye=Breach-Forward*(5.7f-3.2f*t)+Across*(13-3*t)+V.up*(7.5f-2.3f*t);
                    eye+=jolt*(V.up*Mathf.Sin(ShotTime*51)+Across*Mathf.Cos(ShotTime*37));
                    look=Breach+Forward*(3.8f-3.6f*t)-Across*1.05f-V.up*(1.3f*Mathf.Sin(t*Mathf.PI));
                    lens=65;
                    break;
                case Descent:
                    // Follow the painted lane from the feather lock to the roadblock.
                    float slide=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.13f,1,t));
                    eye=V.Lerp(Brake+Forward*4.85f-Across*2.4f+V.up*2.9f,
                        Wall+Forward*10.5f+Across*2.5f+V.up*6.5f,slide);
                    look=V.Lerp(Brake+V.up*.92f,Wall+V.up*1.36f,
                        Mathf.SmoothStep(0,1,Mathf.Clamp01(t*1.6f)));
                    lens=60;
                    break;
                default:return;
            }
            foreach(var camera in cams)
            {
                camera.cullingMask=finalShot||Stage==PitStage&&ShotTime<1.25f?~0:~((1<<8)|(1<<9));
                camera.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));
                camera.fieldOfView=lens-3*t;
            }
        }
    }
}
