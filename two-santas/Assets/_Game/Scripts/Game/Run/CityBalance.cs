using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // Return to the same two weigh pads, facing the city this time.
        Transform balanceStation,beam,balanceStand;
        readonly Transform[] footprints=new Transform[2],idlePrints=new Transform[2],panLights=new Transform[2];
        readonly V[] mats=new V[2];
        readonly int[] balanceRider={-1,-1};
        float settleTime,beamTilt;
        bool AtBalance=>RoadOpen&&!GiftReady&&balanceRider[0]>=0&&balanceRider[1]>=0;
        static readonly Color BalanceGlow=new Color32(65,244,174,255);

        void BuildBalance()
        {
            balanceStation=Fixture("Return weighbridge",WeighIn);
            balanceStation.rotation=Quaternion.LookRotation(Downhill);
            var support=balanceStand=Fixture("Horizon",WeighIn+Downhill*3.38f);
            support.SetParent(balanceStation,true);
            support.localRotation=Quaternion.identity;
            Bar(support,Iron,V.up*1.18f,new V(.18f,2.36f,.2f));
            Bar(support,Iron,V.up*.10f,new V(.56f,.20f,.52f));
            Bar(support,Brass,V.up*.25f,new V(.24f,.10f,.26f));

            // The index sits above the needle tip, so both marks remain visible at equilibrium.
            V pivot=V.up*2.36f;
            Disk(support,Iron,pivot+V.back*.12f,1.62f,.24f);
            Disk(support,Brass,pivot+V.back*.14f,1.56f,.03f);
            Backlight(Disk(support,new Color32(255,252,227,255),pivot+V.back*.158f,1.45f,.023f),.46f);
            for(int n=-4;n<=4;n++)
            {
                var turn=Quaternion.AngleAxis(n*6,V.forward);
                var pos=pivot+turn*V.up*.65f+V.back*.18f;
                var tick=Bar(support,Iron,pos,new V(n==0?.06f:.029f,n%2==0?.113f:.076f,.022f));
                tick.localRotation=turn;
            }
            Backlight(Bar(support,BalanceGlow,pivot+new V(0,.758f,-.18f),new V(.124f,.084f,.05f)),.55f);

            beam=Fixture("Balance",V.zero);
            beam.SetParent(support,false);
            beam.localPosition=pivot+V.back*.25f;
            Bar(beam,Iron,V.zero,new V(3.98f,.17f,.11f));
            Bar(beam,Brass,new V(0,.084f,0),new V(4.04f,.048f,.13f));
            Bar(beam,Iron,new V(0,.306f,.022f),new V(.115f,.548f,.035f));
            Backlight(Bar(beam,new Color32(235,38,55,255),new V(0,.32f,-.008f),new V(.073f,.519f,.03f)),.58f);
            Disk(beam,Iron,V.back*.078f,.332f,.05f);
            Disk(beam,Brass,V.back*.101f,.255f,.03f);
            Disk(beam,Enamel,V.back*.12f,.113f,.024f);
            for(int lane=0;lane<2;lane++)
            {
                // Use the exact inspection coordinates. Raycasts here would pick up the
                // raised cargo decks that are still active while the scene is being built.
                mats[lane]=BalancePad(lane);
                float x=balanceStation.InverseTransformPoint(mats[lane]).x;
                Bar(beam,Brass,new V(x,-.13f,0),new V(.82f,.14f,.28f));
                Bar(beam,Enamel,new V(x,0,-.066f),new V(.58f,.08f,.025f));
                panLights[lane]=Bar(beam,BalanceGlow,new V(x,0,-.085f),new V(.58f,.08f,.018f));

                var plate=Fixture("Balance tread",mats[lane]);
                plate.SetParent(balanceStation,true);
                plate.localRotation=Quaternion.identity;
                Bar(plate,Iron,V.up*.008f,new V(1.94f,.024f,1.94f));
                Bar(plate,Brass,V.up*.02f,new V(1.85f,.014f,1.85f));
                Bar(plate,Iron,V.up*.028f,new V(1.74f,.012f,1.74f));

                // Keep the prints on the outer, approach-side corners, clear of the boots.
                // Swap the actual paint rather than putting a solid light across the tread.
                Transform Prints(Color ink)
                {
                    var marks=Fixture("Boot inlay",V.zero);
                    marks.SetParent(plate,false);
                    marks.localPosition=new V(Mathf.Sign(x)*.53f,.032f,-.56f);
                    marks.localScale=new V(.78f,1,.78f);
                    BootPrints(marks,ink,true);
                    return marks;
                }
                idlePrints[lane]=Prints(Enamel);
                footprints[lane]=Prints(BalanceGlow);
                LightTread(lane,false);
            }
            ShowBalance(false);
        }

        void ShowBalance(bool active)
        {
            if(balanceStation.gameObject.activeSelf!=active)balanceStation.gameObject.SetActive(active);
        }

        void LightTread(int lane,bool occupied)
        {
            idlePrints[lane].gameObject.SetActive(!occupied);
            footprints[lane].gameObject.SetActive(occupied);
            panLights[lane].gameObject.SetActive(occupied);
        }

        void ResetBalance()
        {
            beamTilt=settleTime=0;
            balanceStand.gameObject.SetActive(true);
            beam.localRotation=Quaternion.identity;
            for(int lane=0;lane<2;lane++)
            {
                LightTread(lane,false);
                balanceRider[lane]=-1;
            }
        }

        void CheckBalance()
        {
            float delta=0;
            for(int lane=0;lane<2;lane++)
            {
                int rider=RiderAt(mats[lane],1.03f,.15f);
                if(balanceRider[lane]!=rider)
                {
                    music.PlayOneShot(thump,.55f);
                    balanceRider[lane]=rider;
                    LightTread(lane,rider>=0);
                }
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
