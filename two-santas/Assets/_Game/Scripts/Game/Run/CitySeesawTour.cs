using System.Collections;
using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        IEnumerator InspectSeesaw()
        {
            // A level hop must kick the rider, but must not unlock the far deck.
            StartAtSeesaw();
            actors[1].Teleport(OnBridge(SawLane,FeatherZ,PlankY(FeatherZ)+.06f));
            yield return new WaitForSeconds(12);
            VerifyCity(passenger==1&&Standing(1),"parked rider waits for solo partner");
            actors[0].Teleport(OnBridge(SawLane,HammerZ,PlankY(HammerZ)+.04f));
            yield return new WaitForSeconds(.35f);
            demo[0].Jump=true;
            yield return null;
            demo[0]=default;
            yield return new WaitForSeconds(1);
            VerifyCity(BridgeFeet(1).z>0&&!latched,"short launch above open water");
            yield return new WaitForSeconds(1.45f);
            VerifyCity(BridgeFeet(1).z<0&&!JoinedRoad&&Kg(1)==80&&Standing(1)&&
                OnEnd(BridgeFeet(0),HammerZ),"water returns only the missed rider");
            ResetRoom();
            VerifyCity(Stage==SeesawStage&&!latched&&passenger<0&&Kg(0)==150,"seesaw retry");
        }

        // Use the same inputs for either assignment of the two Santa roles.
        IEnumerator TraverseSeesaw(bool check)
        {
            int heavy=Kg(0)>Kg(1)?0:1,light=1-heavy;
            V Point(float x,float z,float y=0)=>Breach+Across*x+Forward*z+V.up*y;
            V Local(int i)
            {
                V p=actors[i].Feet-Breach;
                return new V(V.Dot(p,Across),p.y,V.Dot(p,Forward));
            }
            void Trace(string step)=>Debug.Log($"City seesaw {step} heavy {Local(heavy)} light {Local(light)} stage {Stage}");
            bool OnRoad(float z)=>Physics.Raycast(Point(0,z,.48f),V.down,.78f,1,QueryTriggerInteraction.Ignore);
            VerifyCity(Stage==SeesawStage&&!HeatActive&&!Physics.Raycast(Point(0,4.5f,.48f),V.down,7.9f,1,
                QueryTriggerInteraction.Ignore),"open water below broken span");
            Trace("approach");
            focus=light;
            yaw[light]=-45;
            pitch[light]=12;
            yield return Walk(light,Point(1.6f,-13.9f),1.5f);
            yield return Walk(light,Point(1.6f,-1.1f),3.4f);
            yield return new WaitForSeconds(.18f);
            yaw[light]=-135;
            yield return Walk(light,Point(-1.6f,-1.1f),1.2f,true);
            yield return new WaitForSeconds(.8f);
            Trace("boarded");
            VerifyCity(Distance(actors[light].Feet,Point(-1.6f,-1.05f))<.85f&&Standing(light),"rider on the feather");

            focus=heavy;
            yaw[heavy]=-45;
            pitch[heavy]=0;
            yield return Walk(heavy,Point(-1.6f,-15.15f),2.5f);
            yield return new WaitForSeconds(.34f);
            yield return Walk(heavy,Point(-1.6f,-8.45f),4.8f);
            yield return new WaitForSeconds(.4f);
            Trace("top");
            VerifyCity(Local(heavy).y>3.9f&&Standing(heavy)&&Standing(light),"ramp climb while the other rider waits");
            pitch[heavy]=29;
            if(check)
            {
                yield return Snap("seesaw-top");
                yield return CityView("seesaw",Point(11,-3,5.8f),Point(-1.6f,-3,1.9f));
                yield return CityView("fracture",Point(3.35f,2.45f,1.55f),Point(-1,8.65f,-.4f));
            }

            yield return Walk(heavy,Point(-1.6f,-5.85f),1.15f,true);
            float deadline=Time.time+1.6f;
            while(Local(light).z<2&&Time.time<deadline)yield return null;
            Trace("launch");
            VerifyCity(Local(light).z>=2&&Local(light).y>1.5f&&!OnRoad(4.5f),"airborne rider before deck extension");
            if(check)yield return CityView("seesaw-flight",Point(12,-4,7.8f),Point(-1.6f,3,1.6f));
            focus=light;
            yaw[light]=-45;
            pitch[light]=12;
            deadline=Time.time+1.8f;
            while(Time.time<deadline&&!(Local(light).z>9&&Standing(light)))yield return null;
            Trace("landed");
            VerifyCity(Local(light).z>9&&Standing(light),"land across the open span");
            yield return Walk(light,Point(-1.6f,11.3f),1.6f);
            yield return new WaitForSeconds(1.45f);
            Trace("deck");
            VerifyCity(Stage==SeesawStage&&OnRoad(4.5f)&&!GiftReady,"feather restores road before reunion");
            if(check)yield return CityView("seesaw-deck",Point(6,15,8),Point(0,6,0));

            focus=heavy;
            pitch[heavy]=10;
            yield return Walk(heavy,Point(1,-3),1.6f);
            yield return Walk(heavy,Point(1,12.4f),4.5f);
            yield return new WaitForSeconds(.4f);
            Trace("together");
            VerifyCity(Stage==SeesawStage&&OnRoad(4.5f)&&Kg(heavy)==150&&Kg(light)==80&&GiftReady&&GiftCount==4,
                "both across unlock the bridge gift without turning players around");
            if(check)yield return Snap("turn-gift");
            yield return Walk(heavy,GiftSpot(SeesawStage),1.8f);
            yield return new WaitForSeconds(.27f);
            VerifyCity(Stage==Descent&&GiftCount==5&&!GiftReady&&JoinedRoad,"only the fifth gift starts the downhill return");
        }
    }
}
