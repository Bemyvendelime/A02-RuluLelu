using TwoSantas.Core;
using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // HasFood is the single source of truth. A pickup belongs to the team even after R.
        int CookieTotal=>map.FoodCount;
        int CookieCount
        {
            get
            {
                int found=0;
                for(int k=0;k<CookieTotal;k++)if(!map.HasFood(k))found++;
                return found;
            }
        }
        int CookieLoad=>CookieCount*CookieKg;
        bool CargoLoaded=>Stage>=HotBridge;
        float CityElapsed=>clock;
        bool HeatActive=>Stage==HotBridge;
        float HeatSeconds {get;set;}
        bool InShade(int i)=>onBridge[i];

        void CollectCookies()
        {
            if(CargoLoaded)return;
            for(int k=0;k<CookieTotal;k++)
            {
                if(!map.HasFood(k))continue;
                V target=map.FoodAt(k);
                for(int i=0;i<2;i++)
                {
                    var p=actors[i].Feet;
                    if(Mathf.Abs(p.y-target.y)>.42f||Distance(p,target)>(k==4?1.22f:.96f))continue;
                    map.TakeFood(k);
                    map.SaveFood();
                    music.PlayOneShot(tap,.85f);
                    Announce(CookieCount==CookieTotal?"쿠키 6개 완성   ·   검문소에서 30 kg을 실을 수 있어요":
                        $"{i+1}P   {CookieNames[k]} 쿠키 발견   ·   팀 화물 +{CookieKg} kg");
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
        bool AtWeighIn=>Stage==Inspection&&occupant[0]>=0&&occupant[1]>=0;
        int AssignedLane(int i)
        {
            if(occupant[0]==i||occupant[1]==1-i)return 0;
            if(occupant[1]==i||occupant[0]==1-i)return 1;
            return Kg(i)==Kg(1-i)?i:Kg(i)<Kg(1-i)?0:1;
        }
        float Excess(int i)=>Kg(i)-(AssignedLane(i)==0?LightLoad:CargoTarget-CookieKg*CookieTotal);
        float CityTransferLimit(int sender)
        {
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

            // Painted digits on the front of the deck face drivers coming up the road.
            string label=target.ToString();
            for(int d=0;d<label.Length;d++)
            {
                int value=label[d]-'0';
                float x=(d-(label.Length-1)*.5f)*.156f;
                void Mark(float dx,float z,float w,float h)=>
                    Bar(dial.plate,Enamel,new V(x+dx,.77f,z-.286f),new V(w,.12f,h));
                if(value==1){Mark(0,0,.025f,.205f);continue;}
                Mark(0,.09f,.12f,.022f);
                Mark(0,-.09f,.12f,.022f);
                if(value!=0)Mark(0,0,.12f,.022f);
                if(value==5)
                {
                    Mark(-.048f,.045f,.024f,.09f);
                    Mark(.048f,-.045f,.024f,.09f);
                }
                else
                    for(int s=-1;s<=1;s+=2)Mark(.048f*s,0,.024f,.18f);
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
            if(Stage!=Inspection)return;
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
            weighTime=ready?weighTime+Time.fixedDeltaTime:0;
            if(weighTime<.38f)return;
            // Atomically convert the shared cargo into rolling mass, then save the checkpoint.
            if(pool.Eat((SantaId)occupant[1],CookieLoad)!=CookieLoad)return;
            PlayPress(boltSound,.82f);
            AdvanceCity();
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
                if(p.y>7.24f&&p.y<10.7f&&Mathf.Abs(V.Dot(p-Crest,Across))<6&&
                    V.Dot(p-Crest,Forward)>-5.5f)
                {
                    pool.Cool((SantaId)i);
                    onBridge[i]=true;
                    music.PlayOneShot(tap,.75f);
                }
                else if(dt>0)pool.Heat((SantaId)i,dt);
            }
            if(!onBridge[0]||!onBridge[1])return;
            Announce("둘 다 그늘 도착   ·   폭염으로 줄어든 체중 회복");
            AdvanceCity();
        }
    }
}
