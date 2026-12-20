using System.Collections;
using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;
namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        void VerifyCity(bool expected,string label)
        {
            if(!expected)Debug.LogError($"City failed {label} stage {Stage} feet {actors[0].Feet} {actors[1].Feet}");
        }
        void ExportClip(AudioClip effect)
        {
            var samples=new float[effect.samples];
            effect.GetData(samples,0);
            var bytes=new byte[samples.Length*sizeof(float)];
            System.Buffer.BlockCopy(samples,0,bytes,0,bytes.Length);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(ScreenshotFolder,effect.name+".f32"),bytes);
        }
        // Close-up captured with the same deck, contacts and player controls as a real run.
        IEnumerator ShowPress()
        {
            Stage=1;
            // Export the two dry sounds for matching to the captured deck animation.
            ExportClip(springSound);
            ExportClip(boltSound);
            framingCity=true;
            var eye=Switch+new V(-3.95f,1.9f,2.08f);
            var target=Switch+new V(.36f,.94f,.06f);
            var view=cams[0].transform;
            view.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            yield return new WaitForSeconds(.5f);
            actors[0].Teleport(Switch+new V(.05f,.06f,2.15f));
            actors[1].Teleport(Switch+new V(-4.3f,.06f,0));
            yaw[0]=177;yaw[1]=90;
            float begin=Time.time;
            yield return new WaitForSeconds(.75f);
            yield return Walk(1,Switch,1.6f);
            yield return new WaitForSeconds(1.05f);
            Debug.Log($"City preview below threshold {depression:F2} at {Time.time-begin:F2}");
            yield return Walk(1,Switch-V.right*2.16f,1);
            yield return new WaitForSeconds(.58f);
            yaw[0]=-134;
            yield return new WaitForSeconds(.24f);
            demo[0].Share=true;yield return null;demo[0]=default;
            yield return new WaitForSeconds(.81f);
            yield return Walk(1,Switch,1.5f);
            yield return new WaitForSeconds(.97f);
            VerifyCity(ParkLatched&&depression==1,"lock in preview");
            framingCity=false;
            yield return Walk(1,GiftSpot(1),1.1f);
            yield return new WaitForSeconds(.21f);
            yaw[0]=145;
            yield return Walk(0,Gate-V.right*1.6f,1.25f);
            yaw[0]=90;
            yield return Walk(0,Gate+V.right*4.7f,1.8f);
            yield return new WaitForSeconds(.6f);
            VerifyCity(GatePassed,"preview gate");
            Application.Quit();
        }
        IEnumerator PressView(string name)
        {
            yield return CityView(name,Switch+new V(-3.29f,1.34f,1.73f),Switch+V.up*.62f);
        }
        // Inspect every composition and test the lock → pickup boundary independently
        // of the unassisted traversal. Only used by -santaTour -giftShots.
        IEnumerator PreviewGifts()
        {
            started=true;
            for(int i=0;i<CityStageCount;i++)
            {
                int gift=i;
                var goal=GiftSpot(i);
                actors[0].Teleport(goal+V.up*.12f);
                actors[1].Teleport(SpawnAt(1));
                yield return new WaitForSeconds(.13f);
                VerifyCity(GiftCount==gift&&!Cutscene,"locked gift");
                SolveGift();
                actors[0].Teleport(goal+V.up*.05f);
                yield return new WaitForSeconds(.23f);
                VerifyCity(GiftCount==gift+1,"one gift per contact");
            }
            VerifyCity(won,"final shot");
            NewRun();
            VerifyCity(!won&&GiftCount==0&&cams[0].fieldOfView==66&&cams[1].fieldOfView==66,"camera on replay");
            Stage=Descent;
            pool.Restore(80,150);
            SaveCheckpoint();
            ResetRoom();
            started=true;
            yield return ReturnToTown(true);
            Application.Quit();
        }
        IEnumerator ReturnToTown(bool check)
        {
            focus=1;
            yaw[1]=135;
            pitch[1]=8;
            var friend=StartCoroutine(Walk(0,BalancePad(0),16));
            yield return Walk(1,Crest+Downhill*12,3.5f);
            if(check)yield return Snap("roll");
            yield return Walk(1,Wall+Downhill*4,6);
            VerifyCity(RoadOpen&&!GiftReady,"rolling impact is not a victory");
            Debug.Log($"City speed {lastImpact:F2} at {actors[1].Feet}");
            if(check)yield return Snap("break");
            yield return Walk(1,BalancePad(1),5);
            yield return friend;
            yield return Pair(BalancePad(0),BalancePad(1),2);
            yield return new WaitForSeconds(.45f);
            VerifyCity(AtBalance&&!GiftReady,"coupled scales reject uneven loads");
            if(check)yield return Snap("balance");
            for(int n=0;n<2;n++)
            {
                demo[1].Share=true;yield return null;demo[1]=default;
                yield return new WaitForSeconds(.81f);
                Debug.Log($"City balancing {Kg(0)} {Kg(1)} {beamTilt} {actors[0].Feet} {actors[1].Feet}");
            }
            VerifyCity(GiftReady&&Kg(0)==115&&Kg(1)==115,"level beam opens lock");
            if(check)yield return Snap("level");
            yield return Walk(1,GiftSpot(Descent),1.7f);
            yield return new WaitForSeconds(.55f);
            VerifyCity(won&&GiftCount==10,"all ten gifts");
            if(check)yield return Snap("together");
        }
        IEnumerator CityTour()
        {
            Time.captureFramerate=30;
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-giftShots")>=0)
            {
                yield return PreviewGifts();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-roofCheck")>=0)
            {
                Stage=RelayStage;
                pool.Restore(80,120);
                SaveCheckpoint();
                ResetRoom();
                started=true;
                for(int i=0;i<2;i++)
                    actors[i].Teleport(new V(23.76f,.11f,i==0?21.65f:13.2f));
                yield return new WaitForSeconds(.28f);
                yield return Rooftops(true);
                NewRun();
                Stage=Descent;
                pool.Restore(80,150);
                SaveCheckpoint();
                ResetRoom();
                started=true;
                yield return new WaitForSeconds(.43f);
                yield return ReturnToTown(true);
                Application.Quit();
                yield break;
            }
            yield return CityView("park",new V(42,28,33),new V(12,0,8));
            yield return CityView("crossing",new V(-5,7,12),Gate);
            yield return CityView("bridge",new V(-62,19,92),Wall);
            yield return PressView("press");
            VerifyCity(Kg(0)==100&&!map.lift,"no winter props or passive startup drain");
            // Two people below 110 must never add up. Test rebound, rescue and knockout.
            Stage=1;started=true;
            for(int i=0;i<2;i++)actors[i].Teleport(Switch+new V(0,.38f,i==0?.55f:-.55f));
            yield return new WaitForSeconds(.72f);
            Debug.Log($"City partial {depression:F3} {actors[0].Feet} {actors[1].Feet}");
            VerifyCity(Stage==1&&depression>.74f&&depression<.88f,"individual pressure");
            yield return PressView("partial");
            actors[0].Teleport(Scale(0)+V.up*.12f);
            actors[1].Teleport(Scale(1)+V.up*.12f);
            yield return new WaitForSeconds(.55f);
            VerifyCity(Stage==1&&depression<.01f,"spring return");
            clock=301;
            yield return new WaitForSeconds(.28f);
            VerifyCity(!expired&&clock>301&&Kg(0)==100&&Kg(1)==100,"untimed city with no passive drain");
            pool.Restore(0,100);
            yield return new WaitForSeconds(.27f);
            VerifyCity(starved==0,"zero kg");
            yield return Snap("death");
            NewRun();
            yield return InspectBridge();
            NewRun();
            actors[0].Teleport(new V(-245,1,0));
            yield return new WaitForSeconds(.94f);
            VerifyCity(Distance(actors[0].Feet,SpawnAt(0))<.2f,"sea recovery");
            ResetRoom();
            yield return EscapeRun(true);
        }
        // Isolated negative checks, followed by a complete fresh run without warps.
        IEnumerator InspectBridge()
        {
            actors[1].Teleport(Cookies[2]+V.up*.045f);
            started=true;
            yield return new WaitForSeconds(.26f);
            ResetRoom();
            VerifyCity(CookieCount==1&&Kg(0)==100&&Kg(1)==100,"collection persists across retry");
            Stage=Inspection;
            pool.Restore(80,120);
            started=true;
            for(int i=0;i<5;i++)map.TakeFood(i);
            for(int i=0;i<2;i++)actors[i].Teleport(Pad(i)+V.up*.36f);
            yield return new WaitForSeconds(.94f);
            VerifyCity(AtWeighIn&&CookieLoad==25&&!CargoLoaded,"five cookies cannot open gate");
            map.TakeFood(5);
            pool.Restore(85,115);
            yield return new WaitForSeconds(.62f);
            VerifyCity(AtWeighIn&&!CargoLoaded&&CityTransferLimit(0)==5,"unbalanced scales");
            demo[0].Share=true;yield return null;demo[0]=default;
            yield return new WaitForSeconds(1.1f);
            VerifyCity(Stage==Inspection&&CargoLoaded&&Kg(0)==80&&Kg(1)==150,"exact five kg transfer and single load");
            actors[0].Teleport(GiftSpot(Inspection)+V.up*.05f);
            yield return new WaitForSeconds(.1f);
            VerifyCity(Stage==HotBridge&&HeatSeconds<.2f,"no heat during flight");
            yield return new WaitForSeconds(3.6f);
            VerifyCity(CookieCount==6&&Kg(0)<80&&Kg(1)<150,"both draining");
            ResetRoom();
            VerifyCity(Kg(0)==80&&Kg(1)==150&&CookieCount==6&&HeatSeconds==0,"heat retry without double load");
            yield return new WaitForSeconds(3.6f);
            actors[0].Teleport(Crest+V.up*.1f);
            yield return new WaitForSeconds(.5f);
            yield return Snap("shade");
            VerifyCity(InShade(0)&&!InShade(1)&&Kg(0)==80&&Kg(1)<150,"shade applies per Santa");
            actors[1].Teleport(GiftSpot(HotBridge)+V.up*.1f);
            yield return new WaitForSeconds(.45f);
            VerifyCity(!HeatActive&&Kg(1)==150&&Stage==Descent&&!heatLight,"post heat");
        }
        IEnumerator Pair(V red,V green,float limit)
        {
            var other=StartCoroutine(Walk(1,green,limit));
            yield return Walk(0,red,limit);
            yield return other;
            Debug.Log($"City path {red} reached {actors[0].Feet} / {actors[1].Feet}");
        }
        IEnumerator Rooftops(bool check)
        {
            focus=0;
            yaw[0]=0;
            yield return Pair(new V(23.55f,0,24.6f),new V(23.67f,0,24.52f),3.2f);
            yield return Look(87,4,.26f);
            yield return Pair(new V(31.84f,0,24.6f),new V(32.2f,0,24.68f),2.5f);
            yield return Look(0,1,.38f);
            yield return Pair(new V(31.84f,0,47.2f),new V(32.43f,0,47.1f),6.2f);
            yield return Pair(HoistBase+new V(-.76f,0,-3.64f),HoistBase+new V(.76f,0,-3.64f),3.7f);
            if(check)yield return Snap("hoist");
            yield return Pair(HoistBase-V.right*.76f,HoistBase+V.right*.76f,1.5f);
            yield return new WaitForSeconds(4.96f);
            Debug.Log($"City lift {actors[0].Feet} / {actors[1].Feet}");
            VerifyCity(actors[0].Feet.y>25&&actors[1].Feet.y>25,"two lift riders");
            if(check)yield return Snap("loft");
            yield return Pair(HighPad,HighPad+V.right*.6f,4);
            yield return Look(90,26,.54f);
            focus=1;
            yaw[1]=90;
            pitch[1]=27;
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-roofCheck")>=0)
            {
                ResetRoom();
                yield return new WaitForSeconds(.32f);
                VerifyCity(actors[0].Feet.y>25.9f&&actors[1].Feet.y>25.9f&&!RelayCaught,"retry at the roof");
                yield return Pair(HighPad,HighPad+V.right*.6f,1.75f);
                yield return new WaitForSeconds(.3f);
                yaw[1]=90;
                pitch[1]=27;
            }
            yield return Walk(1,LowPad,2.14f,true);
            yield return new WaitForSeconds(.48f);
            yield return Walk(1,LowPad,1.18f);
            yield return new WaitForSeconds(.28f);
            Debug.Log($"City roofs {actors[0].Feet} / {actors[1].Feet}");
            VerifyCity(BothRoofs&&!GiftReady,"mere occupancy cannot unlock relay");
            if(check)yield return CityView("relay",new V(38.5f,25.46f,58.22f),new V(38.5f,22.95f,73.35f));
            for(int n=1;n>=0;n--)
            {
                focus=n;
                yield return Look(n==1?-90:90,n==1?-49:34,.55f);
                // The optional film shows a side view of each arc. Normal
                // play and the control test keep the individual shoulder views.
                if(!check)
                {
                    framingCity=true;
                    var eye=new V(38.5f,25.46f,57.31f);
                    cams[0].transform.SetPositionAndRotation(eye,Quaternion.LookRotation(new V(38.5f,22.95f,73.35f)-eye));
                    Debug.Log($"City film pass {n} frame {Time.frameCount}");
                }
                demo[n].Share=true;
                yield return null;
                demo[n]=default;
                yield return new WaitForSeconds(.92f);
                if(check)yield return CityView("pass"+n,new V(38.5f,25.46f,58.22f),new V(38.5f,22.95f,73.35f));
                yield return new WaitForSeconds(1.22f);
                framingCity=false;
                Debug.Log($"City parcel {RelayCaught} {Kg(0)}/{Kg(1)} {actors[0].Feet} / {actors[1].Feet}");
                VerifyCity(RelayCaught&&GiftReady==(n==0)&&!ThrowPending,"roof handoff "+n);
            }
            focus=1;
            yield return Look(90,8,.48f);
            yield return Walk(1,GiftSpot(RelayStage),1.7f);
            yield return new WaitForSeconds(.31f);
            VerifyCity(Stage==PhoneStage,"relay gift");
            focus=0;
            yield return Look(183,24,.7f);
            yield return Pair(new V(29.09f,0,68.25f),new V(41.72f,0,69.9f),2.7f);
            yield return Pair(new V(28.88f,0,55.15f),new V(41.75f,0,54.83f),4.8f);
            yield return Look(-90,3,.53f);
            yield return Pair(new V(5.1f,0,55.1f),new V(5.2f,0,55.25f),9.7f);
            yield return Look(0,0,.4f);
            yield return Pair(new V(5.05f,0,58.3f),new V(5.2f,0,58.55f),2.5f);
        }
        IEnumerator EscapeRun(bool check)
        {
            if(!check)
            {
                ExportClip(springSound);
                ExportClip(boltSound);
                ExportClip(ring);
            }
            // Continuous controller inputs from the starting scales to the far shore.
            yield return new WaitForSeconds(.75f);
            demo[0].Share=true; yield return null; demo[0]=default;
            yield return new WaitForSeconds(.63f);
            VerifyCity(GiftReady&&GiftCount==0,"a catch unlocks without advancing");
            if(check)yield return Snap("transfer");
            focus=1;
            yield return Walk(1,GiftSpot(0),1.65f);
            yield return new WaitForSeconds(.24f);
            VerifyCity(GiftCount==1&&!Cutscene,"first gift");
            if(tour)Debug.Log($"City camera restored {cams[0].fieldOfView} {cams[1].fieldOfView}");
            yield return Look(93,7,.32f);
            yield return Walk(1,Switch,3.1f);
            yield return new WaitForSeconds(.52f);
            Debug.Log($"City switch {actors[1].Feet} {depression} {Stage}");
            VerifyCity(ParkLatched&&Stage==1&&depression==1,"pressure latch");
            yield return Walk(1,GiftSpot(1),1.6f);
            yield return new WaitForSeconds(.26f);
            VerifyCity(GiftCount==2,"park gift");
            if(check)yield return PressView("locked");
            focus=0;
            yield return Walk(0,Gate+V.right*3,3.8f);
            Debug.Log($"City gate {actors[0].Feet} {opening} {Stage}");
            VerifyCity(Stage==GateStage&&GatePassed,"narrow gate");
            if(check)yield return Snap("gate");
            yield return Look(63,1,.35f);
            var mate=StartCoroutine(Walk(1,new V(15,0,7.03f),2.8f));
            yield return Walk(0,new V(21.45f,0,7.96f),2.5f);
            yield return Walk(0,Rock,1.1f,true);
            yield return new WaitForSeconds(.7f);
            VerifyCity(Stage==FountainStage&&CookieCount==1&&Kg(0)==80&&Kg(1)==120,"rock gift and first cookie");
            yield return Walk(0,new V(23.75f,0,8.14f),1.35f);
            yield return mate;
            mate=StartCoroutine(Walk(1,new V(23.5f,0,8.55f),2.4f));
            yield return Look(12,0,.35f);
            yield return Walk(0,new V(23.75f,0,16.8f),2.1f);
            yield return mate;
            yield return Look(89,-5,.4f);
            mate=StartCoroutine(Walk(1,new V(23.8f,0,17.6f),2.8f));
            if(check)yield return Snap("jump");
            yield return Walk(0,Fountain-V.right*4.14f,1.2f,true);
            yield return new WaitForSeconds(.4f);
            VerifyCity(Stage==BenchStage&&CookieCount==2,"fountain jump");
            if(check)yield return Snap("rim");
            yield return mate;
            yield return Look(-4,12,.49f);
            yield return Walk(0,BenchRight,1.26f,true);
            yield return new WaitForSeconds(.68f);
            VerifyCity(CookieCount==3&&BenchLit(1)&&!BenchLit(0)&&!GiftReady,"one bench cannot release the lock");
            yield return Walk(1,new V(23.84f,0,12.65f),1.8f);
            yield return Walk(1,BenchLeft,1.6f,true);
            yield return new WaitForSeconds(.54f);
            VerifyCity(GiftReady&&Stage==BenchStage,"paired latches");
            if(check)yield return CityView("seats",new V(20.56f,5.6f,16.2f),new V(26,1.5f,17));
            yield return Walk(0,GiftSpot(BenchStage),1.36f);
            yield return new WaitForSeconds(.33f);
            VerifyCity(Stage==RelayStage,"bench gift");
            yield return Walk(1,new V(23.76f,0,13.2f),1.24f);
            yield return Rooftops(check);
            VerifyCity(CookieCount==5,"north gate and phone cookies");
            yield return Pair(new V(4.26f,0,63.95f),new V(4.22f,0,64.04f),3.65f);
            yaw[1]=90;
            yield return Look(90,-14,.54f);
            demo[1].Grab=true;yield return null;demo[1]=default;
            yield return new WaitForSeconds(.43f);
            if(check)yield return CityView("belly",new V(4.89f,2.65f,59.85f),Phone+V.down*2.55f);
            demo[0].Jump=true;yield return null;demo[0]=default;
            float end=Time.time+1.35f;
            while(Time.time<end&&Time.time>bouncedUntil[0])yield return null;
            yield return new WaitForSeconds(.18f);
            VerifyCity(bouncedUntil[0]>Time.time,"belly jump");
            yield return Walk(0,Phone,.83f);
            // Horizontal arrival may precede a stable roof contact by a physics tick.
            float landingDeadline=Time.time+1.15f;
            while(Stage==PhoneStage&&Time.time<landingDeadline)yield return null;
            yield return new WaitForSeconds(.24f);
            VerifyCity(Stage==Inspection&&CookieCount==5,"payphone roof");
            if(check)yield return Snap("phone");
            yield return Look(-72,1,.62f);
            yield return Pair(new V(-10,0,65.15f),new V(-9.6f,0,65.9f),4.55f);
            yield return Look(-45,1,.3f);
            yield return Pair(Cookies[5],WeighIn-Forward*5+Across,10.4f);
            Debug.Log($"City collected {CookieCount}/{CookieTotal} mass {Kg(0)}/{Kg(1)}");
            VerifyCity(CookieCount==6&&Kg(0)==80&&Kg(1)==120,"all six, unchanged body weights");
            yield return Pair(WeighIn-Forward*4-Across*1.2f,WeighIn-Forward*4+Across*1.2f,5.2f);
            if(check)yield return Snap("entrance");
            else yield return new WaitForSeconds(1.05f);
            yield return Pair(Pad(0),Pad(1),2.4f);
            yield return new WaitForSeconds(.68f);
            VerifyCity(CargoLoaded&&Stage==Inspection&&Kg(0)==80&&Kg(1)==150,"loaded 30 kg");
            yield return Pair(GiftSpot(Inspection)-Across*.52f,GiftSpot(Inspection)+Across*.52f,3);
            yield return new WaitForSeconds(.22f);
            VerifyCity(Stage==HotBridge,"bridge gift");
            if(!check&&siren)ExportClip(siren.clip);
            yield return new WaitForSeconds(1.54f);
            if(check)yield return Snap("sunrise");
            VerifyCity(Kg(0)==80&&Kg(1)==150,"grace period");
            yield return new WaitForSeconds(1.95f);
            if(check)yield return Snap("heat");
            Debug.Log($"City heat {HeatSeconds:F2}s {Kg(0):F2}/{Kg(1):F2}");
            VerifyCity(Kg(0)<80&&Kg(1)<150,"heat starts after warning");
            yield return Pair(Crest-Forward*2-Across*.58f,Crest-Forward*2+Across*.58f,26);
            yield return new WaitForSeconds(.19f);
            VerifyCity(Stage==Descent&&Kg(0)==80&&Kg(1)==150,"summit recovery");
            if(check)yield return Snap("crest");
            yield return ReturnToTown(check);
            Debug.Log($"City full run {won} {Kg(0):F1}/{Kg(1):F1}");
            Application.Quit();
        }
    }
}
