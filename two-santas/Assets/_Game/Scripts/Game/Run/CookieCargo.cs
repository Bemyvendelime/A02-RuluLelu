using TwoSantas.Core;
using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // Seven locations share six slots. The cargo dial still needs exactly 30 kg.
        const int CookieTotal=CookieSlots;
        int CookieCount=>map.FoodTaken;
        int CookieLoad=>CookieCount*CookieKg;
        bool CargoLoaded=>Stage>Inspection||Stage==Inspection&&GiftReady;
        float CityElapsed=>clock;
        bool HeatActive=>Stage==HotBridge&&!GiftReady&&!Cutscene;
        float HeatSeconds {get;set;}
        bool InShade(int i)=>onBridge[i];

        void CollectCookies()
        {
            if(CargoLoaded||CookieCount>=CookieTotal)return;
            for(int k=0;k<map.FoodCount;k++)
            {
                if(!map.HasFood(k))continue;
                V target=map.FoodAt(k);
                for(int i=0;i<2;i++)
                {
                    var p=actors[i].Feet;
                    if(Mathf.Abs(p.y-target.y)>.42f||Distance(p,target)>(k==4?1.22f:.96f))continue;
                    if(k==RoofCookie&&!Standing(i))continue;
                    map.TakeFood(k);
                    actors[i].GetComponent<SantaVisual>().Snack();
                    map.SaveFood();
                    PlayCitySound(biteSound,.82f);
                    if(CookieCount==CookieTotal)
                    {
                        Announce($"쿠키 가방이 가득 찼다!   {CookieCount}/{CookieTotal}");
                        return;
                    }
                    Announce($"{CookieNames[k]} 쿠키  ·  {CookieCount}/{CookieTotal}");
                    break;
                }
            }
        }

        // Each dial is independent. The yellow lane weighs the shared bag exactly once.
        readonly Dial[] weighScales=new Dial[2];
        readonly Transform[] padCoils=new Transform[2];
        readonly float[] padDepth=new float[2];
        readonly int[] occupant={-1,-1};
        float weighTime;
        bool AtWeighIn=>Stage==Inspection&&!CargoLoaded&&occupant[0]>=0&&occupant[1]>=0;
        int AssignedLane(int i)
        {
            if(occupant[0]==i||occupant[1]==1-i)return 0;
            if(occupant[1]==i||occupant[0]==1-i)return 1;
            return Kg(i)==Kg(1-i)?i:Kg(i)<Kg(1-i)?0:1;
        }
        float Excess(int i)=>Kg(i)-(AssignedLane(i)==0?LightLoad:CargoTarget-CookieKg*CookieTotal);
        float CityTransferLimit(int sender)
        {
            if(AtBalance||Stage==PitStage&&BurrowPair)
            {
                float half=(Kg(sender)-Kg(1-sender))*.5f;
                if(half>0)return Mathf.Min(half,MassPool.ThrowKg);
            }
            if(!AtWeighIn)return MassPool.ThrowKg;
            float extra=Excess(sender);
            return extra>0?Mathf.Min(extra,MassPool.ThrowKg):MassPool.ThrowKg;
        }

        void BuildWeighPad(Transform root,Dial dial,int side,int target)
        {
            int lane=side<0?0:1;
            var support=padCoils[lane]=new GameObject("Suspension").transform;
            support.SetParent(root,false);
            support.localPosition=V.up*.042f;
            for(int n=0;n<4;n++)
            {
                var q=Quaternion.Euler(0,90*n,0);
                map.Art.Part(support,"Steel spring",steelSpring,Silver,q*new V(.77f,.0f,.77f),V.one);
            }
            dial.deck=root.gameObject.AddComponent<BoxCollider>();
            dial.deck.size=new V(1.85f,.082f,1.85f);

            // A split mint feather and a gold bag distinguish the pans from ground level.
            var plate=dial.plate;
            if(target==LightLoad)
            {
                Bar(plate,Enamel,new V(0,.77f,-.29f),new V(.028f,.12f,.21f)).Rotate(0,34,0);
                for(int i=-1;i<=1;i++)
                    Bar(plate,Enamel,new V(i*.035f,.77f,-.29f+i*.046f),new V(.134f,.12f,.029f)).Rotate(0,18,0);
            }
            else
            {
                Bar(plate,Enamel,new V(0,.77f,-.306f),new V(.192f,.12f,.126f));
                Bar(plate,Enamel,new V(0,.77f,-.216f),new V(.103f,.12f,.027f));
                for(int i=-1;i<=1;i+=2)
                    Bar(plate,Enamel,new V(i*.057f,.77f,-.237f),new V(.027f,.12f,.067f));
            }
        }
        void SetPadDepth(int lane,float depth)
        {
            padDepth[lane]=depth;
            float top=.253f-.148f*depth;
            var dial=weighScales[lane];
            dial.plate.localPosition=V.up*(top-.049f);
            dial.deck.center=V.up*(top-.041f);
            padCoils[lane].localScale=new V(1,Mathf.Max(.012f,top-.114f),1);
        }
        void ResetWeighIn()
        {
            weighTime=HeatSeconds=0;
            ResetHeatSky();
            for(int i=0;i<2;i++)
            {
                occupant[i]=-1;
                SetPadDepth(i,CargoLoaded?1:0);
            }
        }
        void WeighTeam()
        {
            if(Stage!=Inspection||CargoLoaded)return;
            bool ready=CookieCount==CookieTotal&&!ThrowPending;
            for(int lane=0;lane<2;lane++)
            {
                V pos=Pad(lane);
                int rider=-1,mask=0;
                float body=0;
                float top=.253f-.148f*padDepth[lane];
                for(int i=0;i<2;i++)
                {
                    var p=actors[i].Feet-pos;
                    if(Mathf.Abs(V.Dot(p,Across))>.93f||Mathf.Abs(V.Dot(p,Forward))>.93f||
                       Mathf.Abs(p.y-top)>.081f||Mathf.Abs(actors[i].Body.linearVelocity.y)>1.2f)continue;
                    mask|=1<<i;
                    if(Kg(i)>body){body=Kg(i);rider=i;}
                }
                if(occupant[lane]<0&&rider>=0)PlayPress(springSound,.6f);
                occupant[lane]=rider;
                int required=lane==0?LightLoad:CargoTarget;
                float load=body+(lane==1&&rider>=0?CookieLoad:0);
                float old=padDepth[lane];
                float depth=Mathf.MoveTowards(old,Mathf.Clamp01(load/required),Time.fixedDeltaTime*4);
                SetPadDepth(lane,depth);
                weighScales[lane].Set(load,false,false);
                for(int i=0;i<2;i++)if((mask&(1<<i))!=0)
                    actors[i].Body.position+=V.up*((old-depth)*.148f);
                ready&=rider>=0&&Mathf.Abs(load-required)<.001f&&depth>=.999f;
            }
            ready&=occupant[1]==Caller;
            weighTime=ready?weighTime+Time.fixedDeltaTime:0;
            if(weighTime<.38f)return;
            // Atomically convert the shared cargo into rolling mass, then release the gift.
            if(pool.Eat((SantaId)occupant[1],CookieLoad)!=CookieLoad)return;
            PlayPress(boltSound,.82f);
            SolveGift();
        }

        void StepHeat()
        {
            if(!HeatActive)return;
            float previous=HeatSeconds;
            HeatSeconds+=Time.fixedDeltaTime;
            float dt=HeatSeconds-Mathf.Max(WarningSeconds,previous);
            for(int i=0;i<2;i++)
            {
                if(InShade(i))continue;
                var p=actors[i].Feet;
                if(p.y>6.1f&&p.y<11f&&Mathf.Abs(V.Dot(p-Shade,Across))<6&&
                    V.Dot(p-Shade,Forward)>-3.5f)
                {
                    pool.Cool((SantaId)i);
                    onBridge[i]=true;
                    music.PlayOneShot(tap,.75f);
                }
                else if(dt>0)pool.Heat((SantaId)i,dt);
            }
            if(!onBridge[0]||!onBridge[1])return;
            Announce("그늘에서 체중이 돌아왔다");
            AdvanceMechanism();
            for(int i=0;i<2;i++){yaw[i]=-45;pitch[i]=4;}
            SyncCityGuestView();
        }
    }
}
