using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // The roofs are separated by both an alley and a ten-metre change in height.
        // Unlike the street throw, launch above the cornice and let the normal
        // swept flight, gravity and catch logic do the rest in both directions.
        const float RelaySeconds=1.78f;
        const float BenchSeconds=1.31f;
        V BenchArc(float t)=>V.Lerp(BenchLeft,BenchRight,t)+V.up*1.1f
            -Physics.gravity*(.5f*BenchSeconds*BenchSeconds*t*(1-t));
        bool roofCheckpoint;
        bool RelayCharged;
        bool RelayPowered
        {
            get
            {
                int rider=RoofRider(1);
                return RelayCharged&&rider>=0&&Kg(rider)>=120&&!ThrowPending;
            }
        }
        bool RelayCaught {get;set;}
        bool Relaying
        {
            get
            {
                foreach(var p in parcels)if(p.relay)return true;
                return false;
            }
        }
        V RelayArc(float fraction)=>V.Lerp(HighPad,LowPad,fraction)+V.up*1.1f
            -Physics.gravity*(.5f*RelaySeconds*RelaySeconds*fraction*(1-fraction));
        int RoofRider(int lane)=>RiderAt(lane==0?HighPad:LowPad,1.12f,.22f);
        bool BothRoofs=>Stage==RelayStage&&!GiftReady&&RoofRider(0)>=0&&RoofRider(1)>=0;

        MassFlight ArcPass(int who,float seconds)
        {
            V from=actors[who].Center+V.up*.2f;
            V velocity=(actors[1-who].Center-from)/seconds-Physics.gravity*(seconds*.5f);
            return new MassFlight(from,velocity);
        }
        void CheckRelay()
        {
            // Once either player has climbed out on the roof, a missed jump
            // can be retried there without repeating the lift trip.
            if(!roofCheckpoint)
            {
                foreach(var actor in actors)
                {
                    var at=actor.Feet;
                    if(at.y>25.8f&&at.z>67&&Distance(at,HighPad)<8)
                        roofCheckpoint=true;
                }
            }
            if(!RelayCharged)
            {
                if(!RelayCaught||ThrowPending)return;
                int high=RoofRider(0),low=RoofRider(1);
                if(high<0||low<0||Kg(high)>LightLoad||Kg(low)<120)return;
                RelayCharged=true;
                PlayPress(boltSound,.78f);
            }
            if(RelayPowered)SolveGift();
            else if(GiftReady)
            {
                GiftReady=false;
                music.PlayOneShot(thump,.55f);
            }
        }
        V RoofTarget(int i)
        {
            V p=actors[i].Feet;
            if(p.y<12||p.z<63&&p.y<25.9f)return HoistBase+V.up*hoists[0].height;
            if(RelayCharged)return LowPad;
            if(RoofRider(0)==i)return LowPad;
            if(RoofRider(1)==i)return HighPad;
            if(p.x>38||RoofRider(0)==1-i)return LowPad;
            return HighPad;
        }
        string RoofLabel(int i)
        {
            V goal=RoofTarget(i);
            return goal==HighPad?"높은 지붕":goal==LowPad?"낮은 지붕":"화물 승강기";
        }
        string RoofHint(int i)
        {
            if(RelayCharged)return "아래 저울에서 전기가 끊겼다";
            if(Relaying)return "옥상 사이로 빛이 흐른다";
            if(BothRoofs)return RelayCaught?"두 저울의 빨간 선이 다르다":"두 발판 사이에 반짝이는 궤적이 보인다";
            if(actors[i].Feet.y<12)return "건물 꼭대기에 익숙한 발자국이 있다";
            return "건너편에도 저울이 있다";
        }
    }
}
