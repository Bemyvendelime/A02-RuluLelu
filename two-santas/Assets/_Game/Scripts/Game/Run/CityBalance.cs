using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // The matching mats are flush with the two facets of the far hillside.
        // At the start two needles move apart. Here one beam must settle level.
        Transform beam,balanceStand;
        readonly Transform[] footprints=new Transform[2];
        readonly V[] mats=new V[2];
        readonly int[] balanceRider={-1,-1};
        float settleTime,beamTilt;
        bool AtBalance=>Stage==Shore&&!GiftReady&&balanceRider[0]>=0&&balanceRider[1]>=0;
        void BuildBalance()
        {
            var support=balanceStand=Fixture("Horizon",Summit+Forward*2.25f);
            support.rotation=Quaternion.LookRotation(Forward);
            Bar(support,Iron,V.up*1.33f,new V(.18f,2.96f,.2f));
            Bar(support,Brass,V.up*2.52f,new V(.48f,.48f,.42f)).Rotate(0,0,45);
            Bar(support,Enamel,V.up*3.27f,new V(1.14f,.66f,.12f));
            Bar(support,Wrap,new V(0,3.29f,-.08f),new V(.072f,.58f,.05f));
            beam=Fixture("Balance",V.zero);
            beam.SetParent(support,false);
            beam.localPosition=new V(0,2.50f,-.26f);
            Bar(beam,Iron,V.zero,new V(4.1f,.18f,.21f));
            Bar(beam,Brass,new V(0,.084f,0),new V(4.17f,.05f,.26f));
            Bar(beam,Iron,V.up*.45f,new V(.08f,.98f,.12f));
            Bar(beam,Enamel,new V(0,0,-.16f),new V(.29f,.29f,.14f)).Rotate(0,0,45);
            for(int lane=0;lane<2;lane++)
            {
                float x=lane==0?-1.62f:1.62f;
                Bar(beam,Brass,new V(x,-.13f,0),new V(.8f,.14f,.34f));
                Bar(beam,Enamel,new V(x,0,-.13f),new V(.57f,.11f,.08f));
                var plate=Fixture("Summit tread",BalancePad(lane));
                V normal=V.up;
                if(Physics.Raycast(plate.position+V.up*1.8f,V.down,out var ground,4,1,QueryTriggerInteraction.Ignore))
                {
                    normal=ground.normal;
                    plate.position=ground.point;
                }
                mats[lane]=plate.position;
                plate.rotation=Quaternion.LookRotation(V.ProjectOnPlane(Forward,normal),normal);
                Bar(plate,Iron,V.zero,new V(1.9f,.13f,1.9f));
                Bar(plate,Brass,V.up*.065f,new V(1.79f,.03f,1.79f));
                Bar(plate,Iron,V.up*.081f,new V(1.68f,.026f,1.68f));
                BootPrints(Bar(plate,Iron,V.up*.094f,new V(1.55f,.021f,1.55f)),Enamel,false);
                footprints[lane]=Bar(plate,Jade,V.up*.118f,new V(1.65f,.038f,.24f));
            }
        }
        void ResetBalance()
        {
            beamTilt=settleTime=0;
            balanceStand.gameObject.SetActive(true);
            beam.localRotation=Quaternion.identity;
            for(int lane=0;lane<2;lane++)
            {
                footprints[lane].gameObject.SetActive(false);
                balanceRider[lane]=-1;
            }
        }
        void CheckBalance()
        {
            float delta=0;
            for(int lane=0;lane<2;lane++)
            {
                int rider=RiderAt(mats[lane],1.03f,.44f);
                if(balanceRider[lane]!=rider)music.PlayOneShot(thump,.55f);
                balanceRider[lane]=rider;
                footprints[lane].gameObject.SetActive(rider>=0);
                if(rider>=0)delta+=Kg(rider)*(lane==0?1:-1);
            }
            float angle=Mathf.Clamp(delta*.34f,-23,23);
            beamTilt=Mathf.MoveTowards(beamTilt,angle,Time.fixedDeltaTime*70);
            beam.localRotation=Quaternion.AngleAxis(beamTilt,V.forward);
            bool level=AtBalance&&!ThrowPending&&Mathf.Abs(delta)<.01f&&beamTilt==0;
            settleTime=level?settleTime+Time.fixedDeltaTime:0;
            if(settleTime<.34f)return;
            PlayPress(boltSound,.82f);
            SolveGift();
        }
    }
}
