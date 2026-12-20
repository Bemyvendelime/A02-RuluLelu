using TwoSantas.Core;
using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        AudioClip hollow;
        readonly float[] rimUntil=new float[2],descentSpeed=new float[2],hollowAt=new float[2];
        readonly bool[] onPaving=new bool[2];

        void BuildBurrow()
        {
#if UNITY_EDITOR
            CityBurrowBake.Cut(GetComponent<GameRoot>());
#endif
            BuildBurrowArt(Fixture("Hollow paving",Burrow));
            hollow=HollowStep();
        }

        void ResetBurrow()
        {
            for(int i=0;i<2;i++)
            {
                rimUntil[i]=descentSpeed[i]=hollowAt[i]=0;
                onPaving[i]=false;
            }
            PoseBurrow(Stage>=PitStage?1:-1);
        }

        bool InBurrow(int i)=>Stage>=PitStage&&OverOpening(actors[i].Feet)&&actors[i].Feet.y<-.45f;
        bool Settled(int i)=>actors[i].State==SantaState.Normal&&
            Mathf.Abs(actors[i].Body.linearVelocity.y)<1f&&Standing(i);
        bool Planted(int i)=>!IsBelly(i)&&Settled(i);
        bool OnRim(int i)
        {
            V p=actors[i].Feet;
            return (Stage==FountainStage||!OverOpening(p))&&Mathf.Abs(p.y-Burrow.y)<.15f&&
                Distance(p,Burrow)<=4.6f&&Settled(i);
        }
        bool OnFountain(int i)
        {
            V p=actors[i].Feet;
            float radius=Distance(p,Fountain);
            return Mathf.Abs(p.y-Fountain.y)<.09f&&radius>=3.64f&&radius<=4.65f&&Planted(i);
        }
        bool OnBurrowFloor(int i)=>InBurrow(i)&&Mathf.Abs(actors[i].Feet.y-(Burrow.y-1))<.14f&&Planted(i);
        bool BurrowPair=>Stage==FountainStage
            ? (OnFountain(0)&&OnRim(1)||OnFountain(1)&&OnRim(0))&&Distance(actors[0].Feet,actors[1].Feet)<=5
            : Stage==PitStage&&(OnBurrowFloor(0)&&OnRim(1)||OnBurrowFloor(1)&&OnRim(0));

        // Clear the stone lip in either direction, both before and after the collapse.
        MassFlight BurrowPass(int i)=>ArcPass(i,.85f,.4f);

        float BurrowView(int who)
        {
            if(Stage!=FountainStage&&Stage!=PitStage)return 0;
            float near=1-Mathf.InverseLerp(3.1f,7.2f,Distance(actors[who].Feet,Burrow));
            return Mathf.SmoothStep(0,1,near);
        }

        void StepBurrow()
        {
            if(Stage==PitStage)
            {
                if(ThrowPending)return;
                for(int i=0;i<2;i++)
                {
                    V p=actors[i].Feet;
                    if(OverOpening(p)||p.y<-.05f||!Settled(i))return;
                }
                AdvanceMechanism();
                return;
            }

            for(int i=0;i<2;i++)
            {
                V feet=actors[i].Feet;
                if(OnFountain(i))
                {
                    rimUntil[i]=Time.time+1.8f;
                    descentSpeed[i]=0;
                    onPaving[i]=false;
                    continue;
                }
                if(!Planted(i))
                {
                    onPaving[i]=false;
                    descentSpeed[i]=Mathf.Max(descentSpeed[i],-actors[i].Body.linearVelocity.y);
                    continue;
                }

                // Only the first landing after leaving this player's rim can break the slab.
                bool drop=Time.time<rimUntil[i]&&descentSpeed[i]>5f;
                rimUntil[i]=descentSpeed[i]=0;
                bool step=OverOpening(feet)&&Mathf.Abs(feet.y-Burrow.y)<.1f;
                bool entered=step&&!onPaving[i];
                onPaving[i]=step;
                if(!step)continue;
                if(drop&&Kg(i)>=Threshold)
                {
                    PoseBurrow(0);
                    var inward=V.ProjectOnPlane(Burrow-feet,V.up);
                    actors[i].Assist(V.ClampMagnitude(inward*3,3)+V.down*1.25f,.25f);
                    shake=.46f;
                    music.PlayOneShot(collapseAudio,.58f);
                    music.PlayOneShot(thump,.86f);
                    BeginShot(GiftSpot(FountainStage));
                    return;
                }
                if(entered||Moving(i)&&Time.time>=hollowAt[i])
                {
                    hollowAt[i]=Time.time+.43f;
                    music.PlayOneShot(hollow,drop?1:.82f);
                }
                if(drop)CityNotice(i,"쿵!  조금 더 무거웠다면…",2.3f);
            }
        }

        string BurrowHint(int i)
        {
            if(Stage==FountainStage)
            {
                if(!BurrowPair||OverOpening(actors[i].Feet))return "";
                return OnFountain(i)?"이 높이에서 더 묵직하게 떨어진다면…":"B로 분수 위 친구에게 점토 보내기";
            }
            if(ThrowPending)return "";
            if(InBurrow(i))return Kg(i)<Threshold?"방향을 잡고 Space로 뛰어오르기":"B로 점토를 던져 몸을 가볍게";
            if(InBurrow(1-i)&&Kg(1-i)>=Threshold)return OnRim(i)?"친구가 던지는 점토를 받아 주자":"구덩이 가장자리로 다가가자";
            return "";
        }
    }
}
