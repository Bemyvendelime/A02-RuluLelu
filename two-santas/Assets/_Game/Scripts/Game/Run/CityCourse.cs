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
            "두 지붕 사이","전화 부스 위로","해안 검문소","폭염 속 대교","돌아온 저울"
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
            if(Stage==0)SolveGift();
        }
        void CityBounced(int baseIndex,int jumper)
        {
            if(Stage==PhoneStage && Distance(actors[baseIndex].Feet,Phone)<5)
                bouncedUntil[jumper]=Time.time+2;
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
            RoadOpen=RelayCaught=false;
            if(Stage!=RelayStage)roofCheckpoint=false;
            ResetHoists();
            ResetGifts();
            ResetPress();
            ResetWeighIn();
            SetFixtures(true);
        }
        bool RoadOpen {get;set;}
        bool ParkLatched=>Stage>1||Stage==1&&GiftReady;
        bool GatePassed=>Stage>GateStage||Stage==GateStage&&GiftReady;
        void ParkPressed()=>SolveGift();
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
            if(seated[0]>=0&&seated[1]>=0)SolveGift();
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
            if(Stage==BenchStage&&!GiftReady)CheckBenches();
            if(Stage==RelayStage&&!GiftReady)CheckRelay();
            if(RoadOpen&&!GiftReady)CheckBalance();
            for(int i=0;i<2&&!GiftReady;i++)
            {
                V p=actors[i].Feet;
                switch(Stage)
                {
                    case GateStage:
                        PassGate(i,p);
                        break;
                    case FountainStage:
                        // The narrow octagonal stone lip, not the water or a nearby park bench.
                        float r=Distance(p,Fountain);
                        if(r>3.64f&&r<4.68f&&Mathf.Abs(p.y-Fountain.y)<.115f&&
                            Mathf.Abs(actors[i].Body.linearVelocity.y)<.45f&&Kg(i)<=LightLoad&&Standing(i))
                            SolveGift();
                        break;
                    case PhoneStage:
                        if(Time.time<bouncedUntil[i]&&Mathf.Abs(p.x-Phone.x)<1.16f&&
                           Mathf.Abs(p.z-Phone.z)<.96f&&Mathf.Abs(p.y-Phone.y)<.15f&&
                           Mathf.Abs(actors[i].Body.linearVelocity.y)<.6f)
                            SolveGift();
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
            if(Kg(who)>130&&speed>=Impact)
            {
                shake=.46f;
                foreach(var barrier in blockers)barrier.enabled=false;
                music.PlayOneShot(thump);
                RoadOpen=true;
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
        V CityTarget(int i)
        {
            if(ToExit(i))return NorthExit+V.up*1.8f;
            if(Stage==RelayStage&&!GiftReady)return RoofTarget(i)+V.up*1.62f;
            int cookie=NextCookie(i);
            if(cookie>=0)return map.FoodAt(cookie)+V.up*1.52f;
            if(!GiftReady)
            {
                if(Stage==GateStage&&actors[i].Feet.x<Gate.x)return Gate+V.up*2.9f;
                if(Stage==Inspection)return WeighIn+V.up*2.6f;
                if(Stage==Descent)return RoadOpen?WeighIn+V.up*1.8f:Wall+V.up*3.2f;
                if(Stage==BenchStage)return (BenchLeft+BenchRight)*.5f+V.up*1.35f;
            }
            return GiftSpot(Stage)+V.up*1.84f;
        }
        string CityLabel(int i)
        {
            if(ToExit(i))return "공원 북문";
            if(Stage==RelayStage&&!GiftReady)return RoofLabel(i);
            int cookie=NextCookie(i);
            if(cookie>=0)return CookieNames[cookie]+" 쿠키";
            if(!GiftReady)
            {
                if(Stage==GateStage&&actors[i].Feet.x<Gate.x)return "공원 철문";
                if(Stage==Descent)return RoadOpen?"검문소":"바리케이드";
                if(Stage==BenchStage)return "분수 광장";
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
                GateStage=>"문이 조금 열린 채 멈췄다",
                FountainStage=>"물가에 낯선 눈금이 있다",
                BenchStage=>BenchLit(0)||BenchLit(1)?"한쪽에만 불이 들어왔다":"낯익은 문양이 두 곳에 있다",
                RelayStage=>RoofHint(i),
                PhoneStage=>"바닥에 누군가의 흔적이 남아 있다",
                Inspection=>CookieCount<CookieTotal?"둥근 홈 몇 개가 비어 있다":"두 바늘의 목적지가 다르다",
                HotBridge=>InShade(i)?"여기는 시원하다":"아스팔트가 달아오른다",
                Descent=>RoadOpen?"아까는 따로 움직이던 저울이 이어졌다":"올라온 길에 새 표식이 생겼다",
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
