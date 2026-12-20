using TwoSantas.Core;
using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // Distances are in the bridge's own frame. Positive Z points away from town.
        const float SawLane=-1.6f, PivotZ=-3.45f, SawTilt=11.54f;
        const float FeatherZ=-1.05f, HammerZ=-5.85f, RescueZ=11.3f;
        static V OnBridge(float x,float z,float h=0)=>Breach+Across*x+Forward*z+V.up*h;
        V BridgeFeet(int who)
        {
            V d=actors[who].Feet-Breach;
            return new V(V.Dot(d,Across),d.y,V.Dot(d,Forward));
        }

        float sawAngle,strokeTime,launchSpeed,slideProgress;
        int passenger=-1,hammer=-1;
        bool latched;
        readonly float[] guideUntil=new float[2];
        bool JoinedRoad=>slideProgress>=1;
        bool OnFarSide(int i)
        {
            V p=BridgeFeet(i);
            return p.z>=9 && p.y>-.2f && Mathf.Abs(p.x)<6 && Standing(i);
        }

        void StartAtSeesaw()
        {
            SelectStage(SeesawStage);
            started=true;
        }

        void ResetSeesaw()
        {
            sawAngle=10f;
            strokeTime=0;
            passenger=hammer=-1;
            latched=Stage>=Descent;
            slideProgress=latched?1:0;
            for(int i=0;i<2;i++)guideUntil[i]=0;
            PresentSpan(Stage>=HotBridge?1:0,slideProgress);
            bool show=Stage==HotBridge||Stage==SeesawStage;
            PoseSeesaw(sawAngle,false,false,false,show);
        }

        float PlankY(float z)=>.73f-(z-PivotZ)*Mathf.Tan(sawAngle*Mathf.Deg2Rad);
        static bool OnEnd(V p,float end)=>Mathf.Abs(p.x-SawLane)<1.39f && Mathf.Abs(p.z-end)<1.05f;
        bool Waiting(int i)
        {
            V p=BridgeFeet(i);
            return OnEnd(p,FeatherZ)&&Mathf.Abs(p.y-PlankY(p.z))<.115f&&
                Mathf.Abs(actors[i].Body.linearVelocity.y)<1.8f&&actors[i].State==SantaState.Normal;
        }

        // Keep a fast rolling Santa from skipping the entire strike plate on takeoff.
        // Only steer launches aimed down this short, painted run-up. Gravity stays live.
        void GuideDrop(int i,V p)
        {
            if(Mathf.Abs(p.x-SawLane)>1.22f||p.z< -9.42f||p.z> -7.28f||p.y<4.1f||
                Time.fixedTime<guideUntil[i])return;
            var s=actors[i];
            V v=s.Body.linearVelocity;
            if(s.State!=SantaState.Normal||V.Dot(v,Forward)<.12f||
                (p.z< -7.84f&&v.y<3.2f))return;
            float g=-Physics.gravity.y;
            float duration=(v.y+Mathf.Sqrt(v.y*v.y+2*g*(p.y-PlankY(HammerZ))))/g;
            V planar=(Forward*(HammerZ-p.z)+Across*(SawLane-p.x))/duration;
            s.Assist(planar+V.up*v.y,duration+.02f);
            guideUntil[i]=Time.fixedTime+duration+.1f;
        }

        bool Strike(int i)
        {
            V p=BridgeFeet(i);
            var s=actors[i];
            float down=-s.Body.linearVelocity.y;
            float distance=p.y-PlankY(p.z);
            if(!OnEnd(p,HammerZ)||s.State!=SantaState.Normal||down<1.8f||
                distance<-.1f||distance>down*Time.fixedDeltaTime+.055f)return false;
            // Kinetic energy at the actual strike, with a 45 degree launch and
            // small bearing losses. Both masses and the drop influence distance.
            float energy=.5f*down*down-Physics.gravity.y*Mathf.Max(0,distance);
            launchSpeed=Mathf.Min(10.78f,Mathf.Sqrt(.89f*energy*Kg(i)/Mathf.Max(1,Kg(passenger))));
            hammer=i;
            strokeTime=0;
            shake=.65f;
            music.PlayOneShot(thump,.95f);
            PlayPress(boltSound,.75f);
            if(tour)Debug.Log($"City seesaw hit {i} at {p} falling {down:F2} launch {launchSpeed:F2}");
            return true;
        }

        void MovePlank(float angle)
        {
            float before=sawAngle;
            sawAngle=angle;
            PoseSeesaw(sawAngle,passenger>=0,hammer>=0,latched,true);
            if(Mathf.Approximately(before,angle))return;
            for(int i=0;i<2;i++)
            {
                V p=BridgeFeet(i);
                if(Mathf.Abs(p.x-SawLane)>1.4f||Mathf.Abs(p.z-PivotZ)>3.05f)continue;
                float old=.73f-(p.z-PivotZ)*Mathf.Tan(before*Mathf.Deg2Rad);
                if((i!=hammer&&i!=passenger)&&Mathf.Abs(p.y-old)>.09f)continue;
                actors[i].Body.position+=V.up*(PlankY(p.z)-p.y+.016f);
            }
        }

        void FlipSeesaw()
        {
            strokeTime+=Time.fixedDeltaTime;
            float u=Mathf.Clamp01(strokeTime/.12f);
            MovePlank(Mathf.SmoothStep(SawTilt,-SawTilt,u));
            if(u<1)return;
            int rider=passenger;
            var santa=actors[rider];
            V p=BridgeFeet(rider);
            float g=-Physics.gravity.y;
            float duration=(launchSpeed+Mathf.Sqrt(launchSpeed*launchSpeed+2*g*Mathf.Max(.1f,p.y)))/g;
            V v=Forward*launchSpeed+Across*((SawLane-p.x)/duration)+V.up*(launchSpeed+.5f*g*Time.fixedDeltaTime);
            santa.Assist(v,duration);
            yaw[rider]=-45;pitch[rider]=8;
            if(rider==1)SyncCityGuestView();
            if(!bellySpring)bellySpring=MakeSpringSound();
            music.PlayOneShot(bellySpring,.94f);
            actors[hammer].GetComponent<SantaVisual>().Spring();
            hammer=passenger=-1;
            strokeTime=-.42f;
        }

        void StepSeesaw()
        {
            for(int i=0;i<2;i++)
            {
                V p=BridgeFeet(i);
                if(!latched&&Distance(p,new V(SawLane,0,RescueZ))<=1.5f&&p.y>=-.1f&&p.y<.2f&&Standing(i))
                {
                    latched=true;
                    PlayPress(boltSound,.94f);
                    Announce("깃털 발판이 내려갔다  ·  다리가 연결된다");
                }
            }
            if(latched)
            {
                if(!JoinedRoad)
                {
                    slideProgress=Mathf.MoveTowards(slideProgress,1,Time.fixedDeltaTime);
                    PresentSpan(1,Mathf.SmoothStep(0,1,slideProgress));
                    if(JoinedRoad)
                    {
                        music.PlayOneShot(thump,.93f);
                    }
                }
                PoseSeesaw(sawAngle,false,false,true,true);
                if(!JoinedRoad||!OnFarSide(0)||!OnFarSide(1))return;
                SolveGift();
                Announce("둘이 다시 만났다  ·  다리 끝 선물이 열렸다");
                return;
            }
            if(hammer>=0){FlipSeesaw();return;}
            if(strokeTime<0){strokeTime+=Time.fixedDeltaTime;return;}
            int previous=passenger;
            passenger=Waiting(0)?0:Waiting(1)?1:-1;
            if(passenger>=0)
            {
                if(passenger!=previous)PlayPress(springSound,.65f);
                // The capsule has no friction. Resting boots settle on the painted
                // tread, so an unattended rider stays put through a solo handoff.
                var rider=actors[passenger];
                if(rider.FixedInput.Move.sqrMagnitude<.001f&&!rider.FixedInput.Jump)
                {
                    V center=OnBridge(SawLane,FeatherZ,PlankY(FeatherZ));
                    rider.Body.position+=V.ClampMagnitude(center-rider.Feet,1.6f*Time.fixedDeltaTime);
                }
            }
            for(int i=0;i<2;i++)GuideDrop(i,BridgeFeet(i));
            if(passenger>=0&&Strike(1-passenger)){FlipSeesaw();return;}
            float goal=passenger>=0?SawTilt:10f;
            if(passenger<0)
                for(int i=0;i<2;i++)
                {
                    V p=BridgeFeet(i);
                    if(OnEnd(p,HammerZ)&&Mathf.Abs(p.y-PlankY(p.z))<.1f)
                        goal=-SawTilt;
                }
            MovePlank(Mathf.MoveTowards(sawAngle,goal,Time.fixedDeltaTime*57));
        }

        (V point,string label) SawTarget(int i)
        {
            V p=BridgeFeet(i);
            if(latched)return (OnBridge(1,11.6f,1.8f),JoinedRoad?"건너편 합류":"비상 교량");
            if(p.z>0||i==passenger)return (OnBridge(SawLane,RescueZ,1.6f),"깃털 발판");
            if(passenger==1-i||Kg(i)>Kg(1-i))
                return p.y>3.5f?(OnBridge(SawLane,HammerZ,1.5f),"시소 쇠판"):
                    (OnBridge(SawLane,-8.45f,5.2f),"아치 정비로");
            if(p.z< -5.1f)return (OnBridge(1.15f,-2.1f,1.2f),"시소 옆");
            return (OnBridge(SawLane,FeatherZ,1.35f),"시소 끝");
        }

        string SawHint(int i)=>latched?"다리가 이어지면 건너편에서 만나자":
            OnFarSide(i)?"시소에 있던 깃털 문양이다":
            passenger>=0?"높은 곳에서 떨어질수록 더 멀리 튕긴다":
            "시소 끝에 발자국이 새겨져 있다";
    }
}
