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

        // Use the actual throw and catch on both legs of the bridge puzzle.
        IEnumerator BridgeHandOff(int sender,int expectedReceiverKg)
        {
            int receiver=1-sender;
            focus=sender;
            V toFriend=actors[receiver].Feet-actors[sender].Feet;
            yaw[sender]=Mathf.Atan2(toFriend.x,toFriend.z)*Mathf.Rad2Deg;
            pitch[sender]=0;
            demo[sender].Share=true;
            yield return null;
            demo[sender]=default;
            VerifyCity(ThrowPending&&PendingKg(sender)==20&&Kg(receiver)==expectedReceiverKg-20,
                "bridge weight stays in flight until caught");
            float deadline=Time.time+3.6f;
            while(ThrowPending&&Time.time<deadline)yield return null;
            yield return new WaitForSeconds(.24f);
            VerifyCity(!ThrowPending&&Kg(receiver)==expectedReceiverKg&&Kg(sender)==230-expectedReceiverKg,
                $"bridge transfer to player {receiver} reaches {expectedReceiverKg} kg");
        }

        // Drive the crane through the normal input path, including off-centre
        // drops and leaving the controls with the first panel suspended.
        IEnumerator CraneRun(int who,bool check)
        {
            IEnumerator Use(bool exit=false)
            {
                demo[who]=new InputFrame {Jump=!exit,Grab=exit};
                yield return null;
                demo[who]=default;
                yield return new WaitForSeconds(.12f);
            }
            IEnumerator MoveTo(V point)
            {
                float deadline=Time.time+5;
                while(Time.time<deadline&&Distance(magnet,point)>.27f)
                {
                    V diff=point-magnet;
                    demo[who].Move=new Vector2(diff.z,-diff.x).normalized;
                    yield return null;
                }
                demo[who]=default;
                yield return new WaitForSeconds(.28f);
            }
            bool Floor(int k)=>Physics.Raycast(OnBridge(0,Socket(k).z,.4f),V.down,.63f,1,QueryTriggerInteraction.Ignore);

            // The seesaw's light passenger cannot take the controls until the
            // partner has sent two pieces of clay across the open water.
            yaw[who]=135;
            pitch[who]=19;
            V parked=magnet;
            for(int kg=80;kg<=100;kg+=20)
            {
                focus=who;
                VerifyCity(Kg(who)==kg&&NearConsole(BridgeFeet(who))&&Standing(who),
                    $"{kg} kg rider is standing at the controls");
                yield return Use();
                VerifyCity(craneDriver<0&&Standing(who)&&!cams[0].orthographic&&magnet==parked&&
                    !carrying&&lockedPanels==0,$"{kg} kg cannot drive or move the crane");
                if(check&&kg==80)yield return Snap("crane-light");
                yield return BridgeHandOff(1-who,kg+20);
            }
            focus=who;
            VerifyCity(Kg(who)==120&&craneDriver<0&&magnet==parked,"receiving enough clay still requires Space");
            if(check)
            {
                yield return new WaitForSeconds(1.5f);
                yield return Snap("crane-ready");
            }
            yield return Use();
            VerifyCity(craneDriver==who&&!Floor(0)&&!Floor(1),"crane engagement leaves two open bays");
            if(check)yield return Snap("crane-start");
            for(int k=0;k<2;k++)
            {
                int bay=selectedStart==SeesawStage?k:1-k; // full route tries the opposite end first
                if(k==1)yield return MoveTo(Rack(k));
                yield return Use();
                yield return new WaitForSeconds(1.35f);
                VerifyCity(carrying&&hoisting==HoistMotion.Free&&!Floor(bay),"picked up panel "+k);
                if(k==0&&check)
                {
                    yield return Use(true);
                    VerifyCity(craneDriver<0&&carrying&&!JoinedRoad,"suspended load on exit");
                    yield return Use();
                    yield return MoveTo(new V(-1.66f,0,7.5f));
                    yield return Use();
                    VerifyCity(craneDriver==who&&carrying&&hoisting==HoistMotion.Free&&!Floor(0)&&!Floor(1),
                        "missed alignment holds the load");
                    focus=1-who;
                    yield return null;
                    yield return Snap("crane-partner");
                    yield return CityView("crane-side",OnBridge(16,1.5f,7f),OnBridge(0,6,3.5f));
                    VerifyCity(!cams[0].orthographic&&carrying&&craneDriver==who,"switching away preserves the load");
                    focus=who;
                    yield return null;
                }
                if(k==0&&check)
                {
                    V suspended=magnet;
                    OpenStageMenu();
                    for(int j=0;j<5;j++)yield return null;
                    VerifyCity(magnet==suspended&&carrying&&craneDriver==who,"menu pauses the crane");
                    CloseStageMenu(false);
                }
                yield return MoveTo(Socket(bay));
                if(check)yield return Snap("crane-align"+k);
                yield return Use();
                yield return new WaitForSeconds(1.55f);
                Debug.Log($"City crane dock {bay} panel {k} locked {lockedPanels} head {magnet}");
                VerifyCity(!carrying&&Floor(bay)&&lockedPanels==k+1&&!GiftReady,"locked panel "+k);
                if(k==0)
                {
                    VerifyCity(!Floor(1-bay)&&!JoinedRoad,"one panel leaves an open bay");
                    if(check)yield return Snap("crane-first");
                }
            }
            VerifyCity(craneDriver<0&&JoinedRoad&&Floor(0)&&Floor(1),"completed deck returns controls");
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
            VerifyCity(Local(light).z>=2&&Local(light).y>1.5f&&!OnRoad(4.5f),"airborne rider over open water");
            if(check)yield return CityView("seesaw-flight",Point(12,-4,7.8f),Point(-1.6f,3,1.6f));
            focus=light;
            yaw[light]=-45;
            pitch[light]=12;
            deadline=Time.time+1.8f;
            while(Time.time<deadline&&!(Local(light).z>9&&Standing(light)))yield return null;
            Trace("landed");
            VerifyCity(Local(light).z>9&&Standing(light),"land across the open span");
            yield return Walk(light,Point(-1.6f,11.3f),1.6f);
            yield return new WaitForSeconds(.36f);
            VerifyCity(!JoinedRoad&&!OnRoad(4.5f),"arrival alone cannot restore the road");
            if(check)yield return Snap("crane-arrival");
            yield return CraneRun(light,check);
            Trace("deck");
            VerifyCity(Stage==SeesawStage&&OnRoad(4.5f)&&!GiftReady,"two sections restore the road before reunion");
            if(check)yield return CityView("seesaw-deck",Point(2.88f,14,5.75f),Point(0,5.6f,0));

            focus=heavy;
            pitch[heavy]=10;
            yield return Walk(heavy,Point(1,-3),1.6f);
            yield return Walk(heavy,Point(1,12.4f),4.5f);
            yield return new WaitForSeconds(.4f);
            Trace("together");
            VerifyCity(Stage==SeesawStage&&OnRoad(4.5f)&&Kg(heavy)==110&&Kg(light)==120&&GiftReady&&GiftCount==4,
                "both across unlock the bridge gift without turning players around");
            // Return the borrowed clay before the downhill brake and wall.
            yield return BridgeHandOff(light,130);
            yield return BridgeHandOff(light,150);
            focus=heavy;
            VerifyCity(JoinedRoad&&GiftReady&&Kg(heavy)==150&&Kg(light)==80,"return clay on the repaired bridge");
            if(check)yield return Snap("turn-gift");
            yield return Walk(heavy,GiftSpot(SeesawStage),1.8f);
            yield return new WaitForSeconds(.27f);
            VerifyCity(Stage==Descent&&GiftCount==5&&!GiftReady&&JoinedRoad,"only the fifth gift starts the downhill return");
        }
    }
}
