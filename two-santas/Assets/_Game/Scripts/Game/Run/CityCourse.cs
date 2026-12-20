using TwoSantas.Core;
using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        static readonly string[] Districts={"횡단보도 저울","공원 앞 압력판","철문 사이로","분수의 밸브","비상 전화","대교 검문소","폭염 속 대교","내리막 돌파","섬 밖으로"};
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
            if(Stage==0)AdvanceCity();
        }
        void CityBounced(int baseIndex,int jumper)
        {
            if(Stage==4 && Distance(actors[baseIndex].Feet,Phone)<5)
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
            ResetPress();
            ResetWeighIn();
            SetFixtures(true);
        }
        void AdvanceCity()
        {
            Debug.Log($"City complete {Stage+1} {CityTitle} {Kg(0):F1}/{Kg(1):F1} kg at {CityElapsed:F1}s");
            if(Stage!=1&&Stage!=Inspection&&Stage!=Descent)music.PlayOneShot(ring,.7f);
            if(Stage==CityStageCount-1)
            {
                won=true;
                return;
            }
            Stage++;
            if(Stage==HotBridge)
            {
                HeatSeconds=0;
                ResetHeatSky();
                for(int i=0;i<2;i++)
                {
                    noteEnd[i]=0;
                    yaw[i]=-45;
                    pitch[i]=-6;
                }
                SyncCityGuestView();
            }
            if(Stage==Descent)ResetHeatSky();
            SaveCheckpoint();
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
            StepPress();
            WeighTeam();
            SetFixtures(false);
            if(!started||!Playing)return;

            for(int i=0;i<2;i++)
            {
                V p=actors[i].Feet;
                switch(Stage)
                {
                    case 2:
                        PassGate(i,p);
                        break;
                    case 3:
                        // The narrow octagonal stone lip, not the water or a nearby park bench.
                        float r=Distance(p,Fountain);
                        if(r>3.64f&&r<4.68f&&Mathf.Abs(p.y-Fountain.y)<.115f&&
                            Mathf.Abs(actors[i].Body.linearVelocity.y)<.45f&&Kg(i)<=80)
                        {
                            Announce("분수 밸브 개방   ·   공중전화 전원 복구");
                            AdvanceCity();
                        }
                        break;
                    case 4:
                        if(Time.time<bouncedUntil[i]&&Mathf.Abs(p.x-Phone.x)<1.16f&&
                           Mathf.Abs(p.z-Phone.z)<.96f&&Mathf.Abs(p.y-Phone.y)<.15f&&
                           Mathf.Abs(actors[i].Body.linearVelocity.y)<.6f)
                        {
                            Announce("비상 연락 완료   ·   쿠키 6개를 모아 대교 검문소로!");
                            AdvanceCity();
                        }
                        break;
                    case Shore:
                        if(AtExit(0)&&AtExit(1))AdvanceCity();
                        break;
                }
                if(won)break;
            }
        }
        bool AtExit(int i)
        {
            V p=actors[i].Feet;
            return V.Dot(p-Finish,Forward)>-2.65f && Mathf.Abs(V.Dot(p-Finish,Across))<5.5f&&
                p.y>.12f && Distance(p,Finish)<12f;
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
            {
                Announce("안쪽 걸쇠 해제   ·   둘 다 지나갈 수 있어요");
                AdvanceCity();
            }
        }

        // Called on an actual contact with one of the original roadworks signs.
        void HitBarrier(int who,Collision hit)
        {
            if(!Playing||Stage!=Descent||hit.contactCount==0||
                (hit.collider!=blockers[0]&&hit.collider!=blockers[1]))return;
            var contact=hit.GetContact(0);
            if(V.Dot(-contact.normal,Forward)<.85f)return;
            float speed=V.Dot(actors[who].RollVelocity,Forward);
            lastImpact=speed;
            if(Kg(who)>130&&speed>=Impact)
            {
                shake=.46f;
                foreach(var barrier in blockers)barrier.enabled=false;
                music.PlayOneShot(thump);
                Announce($"정면 충돌  {speed:0.0} m/s   ·   통행로 확보!");
                AdvanceCity();
            }
            else
            {
                shake=.14f;
                CityNotice(who,Kg(who)<=130?"130 kg을 넘어야 굴러요":$"정면 속도 {speed:0.0} / 7.5 m/s   ·   위에서 다시 출발");
                music.PlayOneShot(thump,.4f);
            }
        }

        bool NeedExit(int i)
        {
            var p=actors[i].Feet;
            return p.x>10.5f&&p.z<45;
        }
        // Split the first search. The lighter partner can reach the fountain,
        // while the other explores the rock garden. After the call, track any missed cookie.
        int NextCookie(int i)
        {
            if(Stage==3&&Kg(i)>80&&Kg(1-i)<=80)
            {
                if(map.HasFood(0))return 0;
                if(map.HasFood(2))return 2;
            }
            if(Stage!=4&&Stage!=Inspection)return -1;
            int target=-1;
            float nearest=float.PositiveInfinity;
            for(int k=0;k<CookieTotal;k++)
            {
                if(!map.HasFood(k)||(Stage==4&&k>=4))continue;
                float d=Distance(actors[i].Feet,map.FoodAt(k));
                if(d<nearest){nearest=d;target=k;}
            }
            return target;
        }
        bool ToExit(int i,int cookie)
        {
            return (Stage==4||Stage==Inspection)&&NeedExit(i)&&(cookie<0||cookie>=3);
        }
        string PadGuide(int i)
        {
            if(ThrowPending)return "공이 도착하면 두 저울의 눈금을 다시 확인하세요";
            if(AtWeighIn)
            {
                if(Excess(i)>0)return $"친구에게 B로 {CityTransferLimit(i):0} kg을 던져 눈금을 맞추세요";
                if(Excess(1-i)>0)return $"친구가 B로 {CityTransferLimit(1-i):0} kg을 던지면 돼요";
                return "80 kg + 150 kg   ·   검문소 차단기 해제 중";
            }
            return "둘이 나눠 서세요   ·   초록 80 kg / 노랑 120 kg + 쿠키 30 kg";
        }
        string SearchHint(int i,int k)
        {
            if(ToExit(i,k))return "공원 옆문으로 나가 길 건너 정류장 쿠키를 찾아요";
            if(k==0)return "공원 입구 오른쪽 바위 위 쿠키를 점프로 챙기세요";
            if(k==1)return "분수 돌 테두리 위의 쿠키를 챙겨요   ·   80 kg 이하로 점프";
            if(k==2)return "분수 옆 벤치에 올라 쿠키를 챙기세요";
            if(k==3)return "길 건너 정류장 앞에 쿠키가 있어요";
            if(k==4)return "친구와 G 배 점프로 전화 부스 지붕의 쿠키를 챙겨요";
            return "해안도로 옆 마지막 쿠키까지 모아 검문소로 가세요";
        }
        float CityBearing(int viewer)
        {
            V d=CityTarget(viewer)-actors[viewer].Feet;
            return Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
        }
        V CityTarget(int viewer)
        {
            int cookie=NextCookie(viewer);
            if(ToExit(viewer,cookie))return WestExit+V.up*1.8f;
            if(cookie>=0)return map.FoodAt(cookie)+V.up*1.72f;
            V where=Stage switch
            {
                0=>actors[1-viewer].Feet,
                1=>Switch, 2=>Gate,
                3=>Fountain-V.right*4.12f,
                4=>Phone,
                Inspection=>Pad(AssignedLane(viewer)),
                HotBridge=>Crest, Descent=>Wall, _=>Finish
            };
            return where+V.up*(Stage==2||Stage==Descent?3.25f:Stage==1||Stage==Inspection?2.38f:1.67f);
        }
        string CityLabel(int i)
        {
            int cookie=NextCookie(i);
            if(ToExit(i,cookie))return "공원 옆문";
            if(cookie>=0)return CookieNames[cookie]+" 쿠키";
            return Stage switch
            {
                0=>"", 1=>operatorId<0?"110 kg  압력판":Kg(operatorId)>=Threshold?"걸쇠 잠그는 중":$"{Mathf.Max(0,Threshold-Kg(operatorId)):0.0} kg 부족",
                2=>"폭 82 cm", 3=>"분수 턱   2.4 m", 4=>"전화 지붕  4.1 m",
                Inspection=>AssignedLane(i)==0?"초록  80 kg":"노랑  150 kg",
                HotBridge=>InShade(i)?"정상 도착":"정상 그늘", Descent=>"차단봉   7.5 m/s", _=>"함께 탈출"
            };
        }
        string CityHint(int i)
        {
            int cookie=NextCookie(i);
            if(cookie>=0)return SearchHint(i,cookie);
            return Stage switch
            {
                0=>ThrowPending?"받는 산타가 공중이나 바닥에서 공을 잡아요":"B로 친구에게 20 kg을 던져 두 저울을 비교해 보세요",
                1=>Kg(i)>=Threshold?"노란 테두리 철판을 끝까지 밟아 철문을 열어요":
                    Kg(1-i)>=Threshold?"무거운 친구가 철판을 밟아요   ·   혼자라면 Tab으로 교대":
                    "한 명이 110 kg 필요해요   ·   B로 체중을 더 건네세요",
                2=>Kg(i)<=80?"철문 중앙으로 걸어가면 반대편 잠금이 풀려요":
                    Kg(1-i)<=80?"80 kg 이하인 친구가 먼저 통과하면 문이 열려요":"B로 체중을 덜어 80 kg 이하로 줄여요",
                3=>Kg(i)<=80?"Space로 분수 턱에 올라 쿠키를 챙기세요":"80 kg 이하인 산타가 분수 테두리에 올라야 해요",
                4=>NeedExit(i)?"공원 옆문을 나가 오른쪽 보도를 따라 이동하세요":
                    IsBelly(i)?"친구가 배를 밟고 전화 지붕에 오를 때까지 기다리세요":
                    IsBelly(1-i)?"친구 배 위에서 Space   ·   튀어 오르면 지붕 쪽으로 이동":
                    "전화 앞에서 한 명은 G로 눕고 친구는 배 위에서 점프",
                Inspection=>PadGuide(i),
                HotBridge=>InShade(i)?"정상에서 친구를 기다려요   ·   혼자라면 Tab 교대":"해안 대교를 건너 정상 그늘로! 먼저 닿으면 체중이 돌아와요",
                Descent=>Kg(i)>130?"내리막을 곧게 굴러 차단봉에 정면으로 부딪치세요":
                    Kg(1-i)>130?"친구가 굴러서 차단봉을 깰 때까지 기다려요":
                    "B로 무게를 건네 한 명을 130 kg 넘게 만들어요",
                _=>AtExit(i)?"친구가 다리 끝에 도착하면 탈출 성공!":"두 산타 모두 다리 끝까지 가세요"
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
