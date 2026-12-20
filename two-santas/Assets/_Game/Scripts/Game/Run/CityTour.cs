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
            Stage=Shore;
            pool.Restore(80,150);
            SaveCheckpoint();
            ResetRoom();
            started=true;
            Debug.Log($"City mats {mats[0]} {mats[1]}");
            yield return Finale(true);
            Application.Quit();
        }
        IEnumerator Finale(bool check)
        {
            yield return Pair(Finish-Across*1.35f,Finish+Across*1.35f,8.8f);
            yield return Pair(BalancePad(0),BalancePad(1),6.8f);
            yield return new WaitForSeconds(.45f);
            VerifyCity(AtBalance&&!GiftReady,"unequal summit");
            if(check)yield return Snap("balance");
            for(int n=0;n<2;n++)
            {
                demo[1].Share=true;yield return null;demo[1]=default;
                yield return new WaitForSeconds(.81f);
                Debug.Log($"City balancing {Kg(0)} {Kg(1)} {beamTilt} {actors[0].Feet} {actors[1].Feet}");
            }
            VerifyCity(GiftReady&&Kg(0)==115&&Kg(1)==115,"level beam opens lock");
            if(check)yield return Snap("level");
            yield return Walk(1,GiftSpot(Shore),1.7f);
            yield return new WaitForSeconds(.55f);
            VerifyCity(won&&GiftCount==10,"escape");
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
            yield return CityView("park",new V(42,28,33),new V(12,0,8));
            yield return CityView("crossing",new V(-5,7,12),Gate);
            yield return CityView("bridge",new V(-124,19,151),Wall);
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
        IEnumerator EscapeRun(bool check)
        {
            if(!check)
            {
                ExportClip(springSound);
                ExportClip(boltSound);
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
            VerifyCity(Stage==PhoneStage,"bench gift");
            yield return Walk(1,new V(23.76f,0,13.2f),1.24f);
            yield return Look(-98,4,.55f);
            yield return Pair(new V(23.3f,0,19.35f),new V(23.45f,0,20.5f),1.35f);
            yield return Look(-80,6,.35f);
            yield return Pair(WestExit+V.right*1.9f,WestExit+new V(1.9f,0,.73f),3.35f);
            yield return Pair(new V(6.2f,0,21.53f),new V(7.2f,0,22.2f),1.65f);
            yield return Look(0,0,.51f);
            // Use both sides of the lamp post at the next crossing.
            yield return Look(-47,0,.45f);
            yield return Pair(Cookies[3],new V(8.78f,0,43.9f),6);
            VerifyCity(CookieCount==4,"bus stop cookie");
            yield return Look(27,0,.4f);
            yield return Pair(new V(5.93f,0,51.9f),new V(9.1f,0,51.9f),5.8f);
            yield return Pair(new V(5.05f,0,58.3f),new V(5.2f,0,58.55f),2.5f);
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
            yield return new WaitForSeconds(.54f);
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
            int side=1;
            focus=side;yaw[side]=-45;pitch[side]=6;
            yield return Walk(side,Crest+Forward*7,2.7f);
            if(check)yield return Snap("roll");
            yield return Walk(side,Finish,6);
            VerifyCity(Stage==Shore,"rolling impact");
            Debug.Log($"City speed {lastImpact:F2} at {actors[side].Feet}");
            if(check)yield return Snap("break");
            yield return Finale(check);
            Debug.Log($"City full run {won} {Kg(0):F1}/{Kg(1):F1}");
            Application.Quit();
        }
    }
}
