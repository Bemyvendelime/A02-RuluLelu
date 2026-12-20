using TwoSantas.Core;
using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // The trolley runs on the bridge axes. A deck is either on the stack,
        // hanging from the shoe, or locked to one of two independent supports.
        enum HoistMotion { Free, Picking, Placing, Raising }
        const float LiftY=3.05f,SocketY=.022f,ShoeGap=.027f;
        readonly Transform[] panels=new Transform[2];
        readonly BoxCollider[] panelFloors=new BoxCollider[2];
        readonly int[] panelSlot={-1,-1};
        Transform repairKit;
        readonly Renderer[] socketLights=new Renderer[2];
        AudioSource gearMotor;
        int craneDriver=-1,lockedPanels,dropSlot;
        bool carrying;
        bool JoinedRoad=>lockedPanels==2;
        InputFrame craneInput;
        V magnet,railSpeed;
        HoistMotion hoisting;
        static V Rack(int panel)=>new V(2.1f,.488f*(2-panel),12.35f);
        static V Socket(int slot)=>new V(0,SocketY,SpanLength*(.25f+.5f*slot));
        static bool NearConsole(V p)=>Distance(p,new V(SawLane,0,RescueZ))<=1.55f&&p.y>=-.1f&&p.y<.2f;

        bool CanDriveCrane(int who)=>Kg(who)>=Threshold;
        bool AtCranePad(int i)=>actors[i]&&actors[i].State==SantaState.Normal&&
            NearConsole(BridgeFeet(i))&&Standing(i);

        int ConsoleRider
        {
            get
            {
                if(craneDriver>=0)return craneDriver;
                if(Stage!=SeesawStage||JoinedRoad)return -1;
                bool first=AtCranePad(0),second=AtCranePad(1);
                if(first&&second)return Kg(0)>=Kg(1)?0:1;
                return first?0:second?1:-1;
            }
        }

        // The launched Santa is too light to work the controls. A throw from
        // the seesaw bank follows an arc to the pad, with a real catch at the end.
        bool CanPassToConsole(int sender)
        {
            if(Stage!=SeesawStage||JoinedRoad||craneDriver>=0||!AtCranePad(1-sender))return false;
            V p=BridgeFeet(sender);
            return p.z>=-8&&p.z<=.7f&&Mathf.Abs(p.x)<4.6f&&p.y>=-.1f&&p.y<2;
        }

        void BuildCrane()
        {
            BuildCraneArt();
            repairKit=Fixture("Bridge repair kit",Breach);
            repairKit.rotation=Quaternion.LookRotation(Forward);
            for(int k=0;k<2;k++)
            {
                var support=ClueRoot(repairKit,"Receiving shoes",Socket(k));
                socketLights[k]=BuildSocketArt(support,k);
                var panel=panels[k]=ClueRoot(repairKit,"Steel roadway",Rack(k));
                BuildPanelArt(panel,k);
                var floor=panelFloors[k]=panel.gameObject.AddComponent<BoxCollider>();
                floor.size=new V(4.6f,.46f,SpanLength*.5f);
                floor.center=V.down*.23f;
            }
            repairKit.gameObject.SetActive(false);
        }

        void ResetCrane(bool complete)
        {
            ReleaseCrane();
            if(gearMotor)gearMotor.Stop();
            lockedPanels=complete?2:0;
            carrying=false;
            hoisting=HoistMotion.Free;
            magnet=new V(2.1f,LiftY,12.35f);
            for(int k=0;k<2;k++)
            {
                panelSlot[k]=complete?k:-1;
                panels[k].localPosition=complete?Socket(k):Rack(k);
                panelFloors[k].enabled=true;
                panelFloors[k].center=V.down*(.23f+(complete?SocketY:0));
            }
        }

        // Use screen-relative WASD for the operator only. Consume action edges
        // before the regular avatar controller transforms movement by camera yaw.
        bool ReadCrane(int who,InputFrame input)
        {
            if(JoinedRoad||GiftReady)return false;
            if(craneDriver<0&&input.Jump&&AtCranePad(who))
            {
                if(!CanDriveCrane(who))
                {
                    CityNotice(who,"발판이 덜 눌렸다  ·  친구의 점토가 필요해",1.8f);
                    CityNotice(1-who,"시소 쪽에서 B로 조종대에 점토 보내기",1.8f);
                    PlayCitySound(deniedSound,.42f);
                    return true;
                }
                latched=true;
                craneDriver=who;
                actors[who].Teleport(OnBridge(SawLane,RescueZ,.035f));
                actors[who].Face(Downhill);
                actors[who].SetState(SantaState.Parked);
                PlayPress(boltSound,.77f);
                noteEnd[who]=0;
                return true;
            }
            if(craneDriver!=who)return false;
            craneInput.Move=input.Move;
            craneInput.Jump|=input.Jump;
            craneInput.Grab|=input.Grab;
            return true;
        }

        void ReleaseCrane()
        {
            int who=craneDriver;
            craneDriver=-1;
            railSpeed=V.zero;
            craneInput=default;
            if(who<0)return;
            if(actors[who].State==SantaState.Parked)actors[who].SetState(SantaState.Normal);
            yaw[who]=135;pitch[who]=12;
            if(who==1)SyncCityGuestView();
        }

        void CraneView(Camera view)
        {
            // The bridge is horizontal in the shot. W goes to the opposite
            // railing and D goes towards the spare decks on the far bank.
            // Parallel projection keeps the lifting point directly above its
            // socket even at the ends of the runway on a narrow guest screen.
            view.orthographic=true;
            view.orthographicSize=Mathf.Max(6.5f,10.6f/view.aspect);
            V eye=OnBridge(1.25f,6.8f,11.6f);
            V sight=OnBridge(0,6.8f,.6f);
            view.cullingMask=~((1<<CraneRailLayer)|(1<<CraneDialLayer));
            view.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(sight-eye));
        }

        int MatchingSite()
        {
            if(JoinedRoad)return -1;
            if(!carrying)return Distance(magnet,Rack(lockedPanels))<.86f?0:-1;
            for(int k=0;k<2;k++)
                if(panelSlot[0]!=k&&panelSlot[1]!=k&&Distance(magnet,Socket(k))<.86f)return k;
            return -1;
        }

        void ShowCrane(bool visible)
        {
            if(repairKit.gameObject.activeSelf!=visible)repairKit.gameObject.SetActive(visible);
            int site=MatchingSite();
            for(int k=0;k<2;k++)
            {
                bool lit=panelSlot[0]==k||panelSlot[1]==k||carrying&&site==k;
                LightCue(socketLights[k],lit?mint:amber);
            }
            PoseCraneArt(visible,magnet,carrying,site>=0&&hoisting==HoistMotion.Free,craneDriver>=0);
        }

        void SteerHoist(float dt,bool use)
        {
            Vector2 stick=craneInput.Move;
            V targetSpeed=new V(-stick.y,0,stick.x)*(carrying?4.25f:5.7f);
            railSpeed=V.MoveTowards(railSpeed,targetSpeed,dt*24);
            magnet+=railSpeed*dt;
            magnet.x=Mathf.Clamp(magnet.x,-2.1f,2.1f);
            magnet.z=Mathf.Clamp(magnet.z,2.25f,12.35f);
            int site=MatchingSite();
            if(site<0)
            {
                if(use)
                {
                    CityNotice(craneDriver,carrying?"빈 받침 양쪽의 화살표를 맞춰 보자":"강판의 자석 표식에 맞춰 보자",1.15f);
                    PlayPress(springSound,.37f);
                }
                return;
            }
            V point=carrying?Socket(site):Rack(lockedPanels);
            if(stick.sqrMagnitude<.01f)
            {
                railSpeed=V.zero;
                magnet=V.MoveTowards(magnet,new V(point.x,LiftY,point.z),dt*3.8f);
            }
            if(!use)return;
            dropSlot=site;
            hoisting=carrying?HoistMotion.Placing:HoistMotion.Picking;
            railSpeed=V.zero;
            noteEnd[craneDriver]=0;
            PlayPress(springSound,.69f);
        }

        void Winch(float dt)
        {
            if(hoisting==HoistMotion.Raising)
            {
                magnet.y=Mathf.MoveTowards(magnet.y,LiftY,dt*4.3f);
                if(magnet.y>=LiftY)hoisting=HoistMotion.Free;
                return;
            }
            V aim=carrying?Socket(dropSlot):Rack(lockedPanels);
            V target=aim+V.up*ShoeGap;
            // Finish centering the load before lowering the cable.
            if(Distance(magnet,target)>.001f)target.y=LiftY;
            magnet=V.MoveTowards(magnet,target,dt*4.65f);
            if(magnet.y>aim.y+ShoeGap+.0001f)return;
            int panel=lockedPanels;
            PlayPress(boltSound,.84f);
            hoisting=HoistMotion.Raising;
            if(!carrying)
            {
                carrying=true;
                panelFloors[panel].enabled=false;
                return;
            }
            carrying=false;
            panelSlot[panel]=dropSlot;
            panels[panel].localPosition=Socket(dropSlot);
            panelFloors[panel].center=V.down*(.23f+SocketY);
            panelFloors[panel].enabled=true;
            lockedPanels++;
            shake=.28f;
            music.PlayOneShot(thump,.89f);
            if(JoinedRoad)
            {
                ReleaseCrane();
                ShowWreckage(1,true);
                Announce("두 칸 고정 완료  ·  건너편에서 만나자");
            }
            else if(craneDriver>=0)CityNotice(1-craneDriver,"첫 번째 강판이 고정됐다");
        }

        void StepCrane()
        {
            float dt=Time.fixedDeltaTime;
            if(craneDriver<0)
            {
                // Leave the seesaw available if both players end up back on
                // the starting bank. Previously placed pieces stay attached.
                if(!JoinedRoad)latched=OnFarSide(0)||OnFarSide(1);
            }
            else if(craneInput.Grab||!CanDriveCrane(craneDriver))ReleaseCrane();

            if(hoisting!=HoistMotion.Free)Winch(dt);
            else if(craneDriver>=0)SteerHoist(dt,craneInput.Jump);
            craneInput.Jump=craneInput.Grab=false;
            if(carrying)panels[lockedPanels].localPosition=magnet-V.up*ShoeGap;
            ShowCrane(true);
            DriveSound();
        }

        // A geared motor with a slow drum pulse and higher cable whine.
        // Fade to silence at rest, including when the load hangs unattended.
        void DriveSound()
        {
            bool winching=hoisting!=HoistMotion.Free;
            float power=winching?1:Mathf.Clamp01(railSpeed.magnitude*.27f);
            if(!gearMotor)
            {
                if(power<=0)return;
                const int rate=24000;
                var samples=new float[rate];
                for(int n=0;n<rate;n++)
                {
                    float t=2*Mathf.PI*n/rate;
                    float shaft=.29f*Mathf.Sin(t*61)+.16f*Mathf.Sin(t*122)+.065f*Mathf.Sin(t*367);
                    samples[n]=shaft*(.81f+.19f*Mathf.Cos(t*9))+.05f*Mathf.Sin(t*503+Mathf.Cos(t*26));
                }
                gearMotor=craneRig.gameObject.AddComponent<AudioSource>();
                gearMotor.playOnAwake=false;
                gearMotor.loop=true;
                gearMotor.volume=0;
                gearMotor.clip=AudioClip.Create("Geared winch",rate,1,rate,false);
                gearMotor.clip.SetData(samples,0);
            }
            gearMotor.pitch=Mathf.MoveTowards(gearMotor.pitch,winching?1.29f:.72f+.27f*power,.052f);
            gearMotor.volume=Mathf.MoveTowards(gearMotor.volume,power*.22f,.024f);
            if(gearMotor.volume<=0)gearMotor.Stop();
            else if(!gearMotor.isPlaying)gearMotor.Play();
        }

        string CraneHint(int who)
        {
            if(craneDriver!=who)
            {
                if(craneDriver<0&&OnFarSide(who))
                {
                    if(!AtCranePad(who))return "조종대 옆 쇠발판에 올라서자";
                    if(!CanDriveCrane(who))return "발판의 바늘이 빨간 선에 닿지 않는다";
                    return "Space  크레인 조종";
                }
                if(craneDriver<0&&AtCranePad(1-who)&&!CanDriveCrane(1-who))
                    return CanPassToConsole(who)?"B로 건너편 친구에게 점토 보내기":"시소 쪽으로 가서 점토를 보내자";
                return lockedPanels==0?"건너편 조종대에 크레인이 연결돼 있다":"한 칸이 더 필요하다";
            }
            if(hoisting!=HoistMotion.Free)return carrying?"강판을 옮기는 중":"자석이 움직이는 중";
            if(carrying)return MatchingSite()>=0?"Space  강판 내려놓기     G  조종 종료":"WASD  빈 받침에 맞추기     G  조종 종료";
            return MatchingSite()>=0?"Space  강판 들어 올리기     G  조종 종료":"WASD  자석을 강판 위로     G  조종 종료";
        }
    }
}
