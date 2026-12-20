using TwoSantas.Core;
using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        static readonly string[] Districts={
            "마주 선 저울","잠든 철판","바늘구멍","분수의 물결","한 쌍의 벤치",
            "두 지붕 사이","전화 부스 위로","해안 검문소","폭염 속 대교","끊어진 대교","돌아온 저울"
        };
        int CityStageCount=>Districts.Length;
        string CityTitle=>Districts[Stage];
        readonly string[] cityNotes=new string[2];
        readonly float[] noteEnd=new float[2],bouncedUntil=new float[2];
        readonly bool[] entering=new bool[2],onBridge=new bool[2];
        float lastImpact;
        int operatorId=-1;

        void CityNotice(int who,string message,float seconds=1.6f)
        {
            noteEnd[who]=Time.time+seconds;
            cityNotes[who]=message;
        }
        string CityMessage(int who)=>Time.time<noteEnd[who]?cityNotes[who]:"";
        void Announce(string text)
        {
            for(int i=0;i<2;i++)CityNotice(i,text,2);
        }
        void CityCaught(int sender,int catcher,float kg)
        {
            CityTransfer(sender,kg);
            if(Stage==0)AdvanceMechanism();
        }
        void CityBounced(int baseIndex,int jumper)
        {
            if(Stage==PhoneStage && Distance(actors[baseIndex].Feet,Phone)<5)
                bouncedUntil[jumper]=Time.time+2;
        }
        // Checkpoint transitions within a puzzle keep both players in control.
        // The lid, reward and 3-second shot belong only to the chapter boundary.
        void AdvanceMechanism()
        {
            if(Stage>=GiftSteps[Chapter(Stage)])return;
            Stage++;
            SaveCheckpoint();
            music.PlayOneShot(tap,.45f);
            if(tour)Debug.Log($"City checkpoint {Stage} gifts {GiftCount} frame {Time.frameCount}");
        }
        void ResetCity()
        {
            ResetThrows();
            ResetBelly();
            for(int i=0;i<2;i++)
            {
                noteEnd[i]=bouncedUntil[i]=0;
                entering[i]=onBridge[i]=false;
            }
            if(Stage!=Descent)RoadOpen=false;
            if(Stage!=Inspection)Caller=-1;
            BrakeRider=-1;
            RelayCaught=RelayCharged=pressHeld=false;
            benchSettle=0;
            fountainWinner=-1;
            if(Stage!=RelayStage)roofCheckpoint=false;
            ResetHoists();
            ResetGifts();
            ResetPress();
            ResetWeighIn();
            ResetSeesaw();
            SetFixtures(true);
        }
        bool RoadOpen {get;set;}
        bool pressHeld;
        bool ParkLatched=>GatePassed||Stage==GateStage&&pressHeld;
        bool GatePassed=>Stage>GateStage||Stage==GateStage&&GiftReady;
        int Caller=-1;
        int BrakeRider=-1;
        bool BrakeHeld=>RoadOpen||BrakeRider>=0&&Kg(BrakeRider)<=100;
        void ParkPressed()
        {
            pressHeld=true;
            if(Stage==1)AdvanceMechanism();
        }
        void ReleasePress()
        {
            if(!pressHeld||GatePassed)return;
            pressHeld=false;
            music.PlayOneShot(thump,.46f);
            // Release a boot in the gap before the leaves close. A partial
            // crossing can only be retried from the entrance.
            for(int i=0;i<2;i++)
            {
                entering[i]=false;
                V p=actors[i].Feet-Gate;
                if(Mathf.Abs(p.x)<.67f&&Mathf.Abs(p.z)<.85f&&p.y<2.85f)
                    actors[i].Teleport(Gate-V.right*.91f+V.up*.06f);
            }
        }
        // The ruler's lower red edge is the switch. Use the same sample for
        // the visible height and the trigger, including jumps past the rim.
        int fountainWinner=-1;
        float fountainFlashUntil;
        const float RedBandHalfHeight=.038f;
        static float FountainHeight(V feet)=>Distance(feet,Fountain)<7.8f
            ? Mathf.Clamp(feet.y,0,Fountain.y) : 0;
        void CheckFountain(int i,V feet)
        {
            if(FountainHeight(feet)<Fountain.y-RedBandHalfHeight)return;
            fountainWinner=i;
            fountainFlashUntil=Time.time+1.15f;
            AdvanceMechanism();
            Announce("양쪽 벤치에 저울이 나타났다");
        }

        float benchSettle;
        bool OnBothBenches=>Stage==BenchStage&&!GiftReady&&seated[0]>=0&&seated[1]>=0;
        float BenchDifference=>OnBothBenches?Kg(seated[0])-Kg(seated[1]):0;
        readonly int[] seated={-1,-1};
        bool BenchLit(int lane)=>Stage>BenchStage||Stage==BenchStage&&(GiftReady||seated[lane]>=0);
        float LastMissTime {get;set;}=-10;

        int RiderAt(V target,float radius,float height)
        {
            for(int i=0;i<2;i++)
            {
                var p=actors[i].Feet;
                if(Distance(p,target)<radius&&Mathf.Abs(p.y-target.y)<height&&
                    Mathf.Abs(actors[i].Body.linearVelocity.y)<1.1f&&Standing(i))return i;
            }
            return -1;
        }
        bool Standing(int i)=>Physics.Raycast(actors[i].Feet+V.up*.055f,V.down,.15f,1,QueryTriggerInteraction.Ignore);
        void CheckBenches()
        {
            for(int lane=0;lane<2;lane++)
            {
                int rider=RiderAt(lane==0?BenchLeft:BenchRight,1.16f,.15f);
                if(rider!=seated[lane])music.PlayOneShot(rider<0?thump:tap,.6f);
                seated[lane]=rider;
            }
            bool level=OnBothBenches&&!ThrowPending&&Mathf.Abs(BenchDifference)<.01f;
            benchSettle=level?benchSettle+Time.fixedDeltaTime:0;
            if(benchSettle>=.32f)SolveGift();
        }
        bool OnPlate(int i,V pos,float radius)
        {
            var p=actors[i].Feet;
            return Mathf.Abs(p.x-pos.x)<radius&&Mathf.Abs(p.z-pos.z)<radius&&
                p.y>pos.y-.08f&&p.y<pos.y+.26f&&Mathf.Abs(actors[i].Body.linearVelocity.y)<1.5f;
        }
        void StepCity()
        {
            for(int i=0;i<2;i++)
            {
                var scale=Scale(i);
                int owner=OnPlate(i,scale,.98f)?i:OnPlate(1-i,scale,.98f)?1-i:-1;
                meters[i].Set(owner<0?0:Kg(owner),false,false);
            }
            StepHoists();
            StepPress();
            WeighTeam();
            SetFixtures(false);
            if(!started||!Playing)return;
            if(Stage==SeesawStage&&!GiftReady)StepSeesaw();
            if(Stage==BenchStage&&!GiftReady)CheckBenches();
            if(Stage==RelayStage)CheckRelay();
            if(Stage==Descent&&!RoadOpen)
            {
                int rider=RiderAt(Brake,1.1f,.17f);
                if(rider!=BrakeRider)music.PlayOneShot(rider<0?thump:tap,.6f);
                BrakeRider=rider;
            }
            if(RoadOpen&&!GiftReady)CheckBalance();
            for(int i=0;i<2&&!GiftReady;i++)
            {
                V p=actors[i].Feet;
                switch(Stage)
                {
                    case GateStage:
                        if(pressHeld)PassGate(i,p);
                        break;
                    case FountainStage:
                        CheckFountain(i,p);
                        break;
                    case PhoneStage:
                        if(Time.time<bouncedUntil[i]&&Mathf.Abs(p.x-Phone.x)<1.16f&&
                           Mathf.Abs(p.z-Phone.z)<.96f&&Mathf.Abs(p.y-Phone.y)<.15f&&
                           Mathf.Abs(actors[i].Body.linearVelocity.y)<.6f&&Standing(i))
                        {
                            Caller=i;
                            AdvanceMechanism();
                        }
                        break;
                }
            }
            TouchGift();
        }

        void PassGate(int i,V feet)
        {
            float x=feet.x-Gate.x,z=feet.z-Gate.z;
            if(Mathf.Abs(z)>1.15f||Mathf.Abs(x)>1.9f||feet.y>.66f)
            {
                entering[i]=false;
                return;
            }
            var santa=actors[i];
            if(Kg(i)>80)
            {
                if(Mathf.Abs(x)<.45f && Mathf.Abs(z)<.52f)
                {
                    // A pickup or punch can enlarge a capsule before the leaves finish opening.
                    santa.Teleport(Gate+V.right*(x<=0?-.99f:.99f)+V.up*.05f);
                    CityNotice(i,"몸이 커져서 문 밖으로 나왔어요");
                }
                entering[i]=false;
                return;
            }
            if(x<-.4f)entering[i]=true;
            // Guide the last few centimetres without moving anyone through the gate.
            if(entering[i] && x<0 && Mathf.Abs(z)<.61f && santa.FixedInput.Move.x>.28f)
            {
                V current=santa.Body.position;
                current.z=Mathf.MoveTowards(current.z,Gate.z,.095f);
                santa.Body.position=current;
            }
            if(entering[i]&&x>.56f&&Mathf.Abs(z)<.77f)
                SolveGift();
        }

        // Called on an actual contact with one of the original roadworks signs.
        void HitBarrier(int who,Collision hit)
        {
            if(!Playing||RoadOpen||Stage!=Descent||hit.contactCount==0||
                (hit.collider!=blockers[0]&&hit.collider!=blockers[1]))return;
            var contact=hit.GetContact(0);
            if(V.Dot(-contact.normal,Downhill)<.85f)return;
            float speed=V.Dot(actors[who].RollVelocity,Downhill);
            lastImpact=speed;
            if(BrakeHeld&&BrakeRider!=who&&Kg(who)>130&&speed>=Impact)
            {
                shake=.46f;
                foreach(var barrier in blockers)barrier.enabled=false;
                music.PlayOneShot(thump);
                RoadOpen=true;
                SaveCheckpoint();
            }
            else
            {
                shake=.14f;
                LastMissTime=Time.time;
                music.PlayOneShot(thump,.4f);
            }
        }

        bool NeedExit(int i)
        {
            var p=actors[i].Feet;
            return p.x>10.5f&&p.z<45&&p.y<6;
        }
        int NextCookie(int i)
        {
            if(Stage!=Inspection||CookieCount==CookieTotal)return -1;
            int target=-1;
            float nearest=float.PositiveInfinity;
            for(int k=0;k<CookieTotal;k++)
            {
                if(!map.HasFood(k))continue;
                float d=Distance(actors[i].Feet,map.FoodAt(k));
                if(d<nearest){nearest=d;target=k;}
            }
            return target;
        }
        bool ToExit(int i)=>Stage==RelayStage&&NeedExit(i);
        float CityBearing(int viewer)
        {
            V d=CityTarget(viewer)-actors[viewer].Feet;
            return Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
        }
        int BenchLane(int viewer)
        {
            // Point at the remaining seat regardless of which Santa arrived first.
            if(seated[0]<0&&seated[1]<0)return 1-viewer;
            if(seated[0]<0)return 0;
            if(seated[1]<0)return 1;
            return seated[0]==viewer?1:0;
        }
        static V BenchTarget(int lane)=>(lane==0?BenchLeft:BenchRight)+V.up*2.05f;

        V CityTarget(int i)
        {
            if(ToExit(i))return NorthExit+V.up*1.8f;
            if(Stage==RelayStage&&!GiftReady)return RoofTarget(i)+V.up*1.62f;
            if(Stage==0)return actors[1-i].Feet+V.up*1.82f;
            if(Stage==1||Stage==GateStage&&!ParkLatched)return Switch+V.up*2.25f;
            if(Stage==FountainStage)return Fountain-V.right*4.12f+V.up*.86f;
            if(Stage==PhoneStage)return Phone+V.up*.84f;
            if(Stage==HotBridge)return Shade+V.up*2.4f;
            if(Stage==SeesawStage&&!GiftReady)return SawTarget(i).point;
            if(Stage==Descent&&!BrakeHeld&&Kg(i)<=100)return Brake+V.up*1.57f;
            int cookie=NextCookie(i);
            if(cookie>=0)return map.FoodAt(cookie)+V.up*1.52f;
            if(!GiftReady)
            {
                if(Stage==GateStage&&actors[i].Feet.x<Gate.x)return Gate+V.up*2.9f;
                if(Stage==Inspection)return WeighIn+V.up*2.6f;
                if(Stage==Descent)return RoadOpen?WeighIn+V.up*1.8f:Wall+V.up*3.2f;
                if(Stage==BenchStage)return BenchTarget(BenchLane(i));
            }
            return GiftSpot(Stage)+V.up*1.84f;
        }
        string CityLabel(int i)
        {
            if(ToExit(i))return "공원 북문";
            if(Stage==RelayStage&&!GiftReady)return RoofLabel(i);
            if(Stage==0)return "";
            if(Stage==1||Stage==GateStage&&!ParkLatched)return "공원 철판";
            if(Stage==FountainStage)return "분수 눈금";
            if(Stage==PhoneStage)return "전화 부스";
            if(Stage==SeesawStage&&!GiftReady)return SawTarget(i).label;
            if(Stage==Descent&&!BrakeHeld&&Kg(i)<=100)return "깃털 표식";
            int cookie=NextCookie(i);
            if(cookie>=0)return CookieNames[cookie]+" 쿠키";
            if(!GiftReady)
            {
                if(Stage==GateStage&&actors[i].Feet.x<Gate.x)return "공원 철문";
                if(Stage==Descent)return RoadOpen?"검문소":"바리케이드";
                if(Stage==BenchStage)return "벤치 저울";
                if(Stage==Inspection)return "검문소";
                if(Stage==HotBridge)return "그늘막";
            }
            return GiftReady?"선물 상자":"잠긴 선물";
        }
        string CityHint(int i)
        {
            if(GiftReady)return "찰칵!  자물쇠가 풀렸다";
            return Stage switch
            {
                0=>ThrowPending?"바늘 하나만 움직였다":Kg(0)==Kg(1)?"두 바늘이 같은 곳을 가리킨다":"두 저울 사이를 오가는 건 뭘까?",
                1=>"철판 아래서 용수철 소리가 난다",
                GateStage=>ParkLatched?"문이 조금 열린 채 멈췄다":"발을 떼자 문이 다시 닫혔다",
                FountainStage=>"발이 뜨면 눈금도 따라 올라간다",
                BenchStage=>OnBothBenches?(Mathf.Abs(BenchDifference)<.01f?"두 바늘이 나란히 섰다":"저울이 한쪽으로 기울었다"):
                    BenchLit(0)||BenchLit(1)?"한쪽에만 불이 들어왔다":"두 벤치에 같은 발자국이 있다",
                RelayStage=>RoofHint(i),
                PhoneStage=>"바닥에 누군가의 흔적이 남아 있다",
                Inspection=>CookieCount<CookieTotal?"둥근 홈 몇 개가 비어 있다":
                    occupant[1]>=0&&occupant[1]!=Caller?"바늘은 맞아도 우편함이 잠겨 있다":"전화 부스에서 본 문양이 보인다",
                HotBridge=>InShade(i)?"여기는 시원하다":"아스팔트가 달아오른다",
                SeesawStage=>SawHint(i),
                Descent=>RoadOpen?"아까는 따로 움직이던 저울이 이어졌다":
                    BrakeHeld?"아래쪽 빗장이 움직였다":Time.time-LastMissTime<4?"잠금핀이 버티고 있다":"그늘막과 차단봉에 같은 표식이 있다",
                _=>""
            };
        }

        void ListenForImpact(int i)
        {
            var observer=actors[i].gameObject.AddComponent<BridgeContact>();
            observer.Hit=hit=>HitBarrier(i,hit);
        }
    }

    internal sealed class BridgeContact : MonoBehaviour
    {
        internal System.Action<Collision> Hit;
        void OnCollisionEnter(Collision hit)=>Hit?.Invoke(hit);
    }
}
