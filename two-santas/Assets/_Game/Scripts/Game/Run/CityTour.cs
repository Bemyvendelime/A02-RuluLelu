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
            for(int i=0;i<GiftTotal;i++)
            {
                int gift=i;
                Stage=GiftSteps[i];
                if(Stage==FountainStage)
                {
                    // This shot begins on impact. Use the same route as the full tour.
                    SelectStage(FountainStage);
                    yield return new WaitForSeconds(.4f);
                    yield return TraverseBurrow(false,false);
                    VerifyCity(GiftCount==gift+1&&Stage==RelayStage,"one gift per collapse");
                    continue;
                }
                var goal=GiftSpot(Stage);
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
            int heavy=Kg(0)>Kg(1)?0:1,light=1-heavy;
            focus=light;
            yaw[light]=135;
            pitch[light]=12;
            yield return Walk(light,Brake,1.8f);
            yield return new WaitForSeconds(.32f);
            VerifyCity(BrakeHeld&&BrakeRider==light&&!RoadOpen,"light partner withdraws the pins");
            if(check)yield return Snap("brake");

            focus=heavy;
            yaw[heavy]=135;
            pitch[heavy]=8;
            yield return Walk(heavy,Crest+Downhill*12,3.5f);
            if(check)yield return Snap("roll");
            yield return Walk(heavy,Wall+Downhill*4,9);
            VerifyCity(RoadOpen&&!GiftReady&&Distance(actors[light].Feet,Brake)<1.1f,
                "partner holds brake through the rolling impact");
            Debug.Log($"City speed {lastImpact:F2} at {actors[heavy].Feet}");
            if(check)yield return Snap("break");

            focus=light;
            yield return Walk(light,OnBridge(1,9.65f),1.2f);
            yield return Walk(light,OnBridge(1,-2),3.6f);
            yield return Pair(BalancePad(0),BalancePad(1),17);
            focus=heavy;
            yield return new WaitForSeconds(.45f);
            VerifyCity(AtBalance&&!GiftReady,"coupled scales reject uneven loads");
            if(check)yield return Snap("balance");
            for(int n=0;n<2;n++)
            {
                demo[heavy].Share=true;yield return null;demo[heavy]=default;
                yield return new WaitForSeconds(.81f);
                Debug.Log($"City balancing {Kg(0)} {Kg(1)} {beamTilt} {actors[0].Feet} {actors[1].Feet}");
            }
            VerifyCity(GiftReady&&Kg(0)==115&&Kg(1)==115,"level beam opens lock");
            if(check)yield return Snap("level");
            yield return Walk(heavy,GiftSpot(Descent),1.7f);
            yield return new WaitForSeconds(.55f);
            VerifyCity(won&&GiftCount==GiftTotal,"all chapter gifts");
            if(check)yield return Snap("together");
        }
        IEnumerator CityTour()
        {
            Time.captureFramerate=30;
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-fountainCheck")>=0)
            {
                yield return InspectFountain();
                Debug.Log("City fountain checks complete");
                Application.Quit();
                yield break;
            }
            var middle=(actors[0].Feet+actors[1].Feet)*.5f;
            yield return CityView("pair",middle+new V(3.2f,1.32f,.05f),middle+V.up*.96f);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-stageCheck")>=0)
            {
                yield return InspectStageMenu();
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-seesawCheck")>=0)
            {
                yield return InspectSeesaw();
                yield return new WaitForSeconds(.32f);
                yield return TraverseSeesaw(true);
                if(Stage==Descent)yield return ReturnToTown(true);
                Debug.Log($"City seesaw complete {won}");
                Application.Quit();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-giftShots")>=0)
            {
                yield return PreviewGifts();
                yield break;
            }
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-roofCheck")>=0)
            {
                Stage=RelayStage;
                pool.Restore(100,100);
                SaveCheckpoint();
                ResetRoom();
                started=true;
                actors[0].Teleport(BenchRight+V.up*.1f);
                actors[1].Teleport(Burrow+new V(1.02f,.1f,2.38f));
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
            yield return InspectFountain();
            NewRun();
            yield return InspectBridge();
            NewRun();
            actors[0].Teleport(new V(-245,1,0));
            yield return new WaitForSeconds(.94f);
            VerifyCity(Distance(actors[0].Feet,SpawnAt(0))<.2f,"sea recovery");
            ResetRoom();
            yield return EscapeRun(true);
        }
        // Probe the actual walkable surfaces, including the four corners of the cut.
        void VerifyBurrowFloor(float height)
        {
            for(int i=0;i<5;i++)
            {
                V offset=i==0?V.zero:new V(i<=2?-.88f:.88f,0,i%2==0?-1.22f:1.22f);
                bool found=Physics.Raycast(Burrow+offset+V.up*.32f,V.down,out var hit,1.5f,1,QueryTriggerInteraction.Ignore);
                VerifyCity(found&&Mathf.Abs(hit.point.y-height)<.04f,$"paving sample {i} expected {height} got {hit.point.y}");
            }
        }
        void VerifyIntactPaving(string label)
        {
            VerifyCity(Stage==FountainStage&&GiftCount==1&&!GiftReady&&!Cutscene&&
                OverOpening(actors[0].Feet)&&Planted(0),label);
            VerifyBurrowFloor(Burrow.y);
        }

        IEnumerator InspectFountain()
        {
            SelectStage(FountainStage);
            yield return new WaitForSeconds(.42f);
            VerifyCity(Stage==FountainStage&&Kg(0)==80&&Kg(1)==120&&!GiftReady,"paving checkpoint");
            VerifyBurrowFloor(Burrow.y);
            yield return Snap("burrow-approach");

            // The crack can creak under a heavy player indefinitely.
            pool.Restore(160,40);
            yield return Walk(0,Burrow,1.5f);
            yield return new WaitForSeconds(2);
            VerifyIntactPaving("160 kg standing on the crack");
            yield return Snap("burrow-standing");
            demo[0].Jump=true;yield return null;demo[0]=default;
            yield return new WaitForSeconds(.16f);
            VerifyCity(actors[0].Feet.y>Burrow.y+.14f,"heavy jump took off from street level");
            yield return new WaitForSeconds(.56f);
            VerifyIntactPaving("160 kg jumping on the crack");

            // A high fall with no prior footing on the fountain must also fail.
            actors[0].Teleport(Burrow+V.up*3);
            yield return new WaitForSeconds(1);
            VerifyIntactPaving("160 kg falling from open air");
            ResetRoom();
            yield return new WaitForSeconds(.36f);
            yield return ClimbFountain();
            yield return Walk(0,Burrow,1.4f);
            yield return new WaitForSeconds(.4f);
            VerifyIntactPaving("80 kg dropping from the fountain");
            ResetRoom();
            yield return new WaitForSeconds(.36f);
            VerifyCity(Stage==FountainStage&&GiftCount==1&&!GiftReady,"retry restores intact paving");
            yield return TraverseBurrow(true,true);

            // Practice starts the other player in the hole.
            SelectStage(PitStage);
            yield return new WaitForSeconds(.4f);
            VerifyCity(BurrowPair&&OnBurrowFloor(1)&&Kg(0)==80&&Kg(1)==120&&GiftCount==2,
                "stage 05 starts with the second player below");
            yield return LeaveBurrow(1,false);
        }

        IEnumerator ClimbFountain()
        {
            // Take off from the paving and land on the west lip of the actual fountain mesh.
            yield return Walk(0,Burrow-V.right*.72f,1.14f);
            yield return new WaitForSeconds(.16f);
            yaw[0]=90;
            yield return Walk(0,Fountain-V.right*4.25f,1.2f,true);
            yield return new WaitForSeconds(.36f);
            VerifyCity(Kg(0)==80&&OnFountain(0),"light player lands on the fountain rim");
            yaw[0]=-90;
        }

        IEnumerator PassAtBurrow(int sender,int expectedRed,bool capture)
        {
            demo[sender].Share=true;
            yield return null;
            demo[sender]=default;
            VerifyCity(ThrowPending&&PendingKg(sender)==20,"one 20 kg piece in flight");
            if(capture)
            {
                yield return new WaitForSeconds(.45f);
                yield return CityView("burrow-pass",Burrow+new V(-4.16f,3.22f,-.66f),Burrow+new V(0,1.04f,1.02f));
            }
            float end=Time.time+1.35f;
            while(ThrowPending&&Time.time<end)yield return null;
            VerifyCity(!ThrowPending&&Kg(0)==expectedRed&&Kg(1)==200-expectedRed,
                $"paving pass by {sender} reaches {expectedRed}/{200-expectedRed}");
        }

        // The ordinary tour uses the same inputs as the isolated check, without retries or warps.
        IEnumerator TraverseBurrow(bool check,bool retry)
        {
            focus=0;
            yaw[0]=180;yaw[1]=0;
            pitch[0]=pitch[1]=0;
            V eye=Burrow+new V(-3.36f,4.76f,-1.47f);
            V target=Burrow+new V(0,.25f,.45f);
            VerifyCity(Stage==FountainStage&&OnRim(0)&&OnRim(1)&&Kg(0)==80&&Kg(1)==120,
                "both sides reached before climbing");
            if(check)yield return CityView("burrow-closed",eye,target);
            yield return ClimbFountain();
            yield return Walk(1,Burrow+new V(-.65f,0,2.52f),1.85f);
            yield return new WaitForSeconds(.22f);
            yaw[1]=132;
            if(check)yield return CityView("burrow-fountain",Burrow+new V(-3.2f,4.56f,-3.62f),Burrow+new V(1.7f,1.47f,.6f));
            yield return PassAtBurrow(1,100,false);
            yield return PassAtBurrow(1,120,false);
            yield return new WaitForSeconds(.3f);
            VerifyCity(OnFountain(0)&&OnRim(1)&&GiftCount==1&&!Cutscene,"120 kg on the fountain before dropping");

            var approach=StartCoroutine(Walk(0,Burrow,1.4f));
            float end=Time.time+1.66f;
            while(Stage==FountainStage&&Time.time<end)yield return null;
            VerifyCity(Stage==PitStage&&GiftCount==2&&Cutscene&&ShotTime<.1f&&OverOpening(actors[0].Feet),
                "landing immediately awards the second gift and begins the shot");
            int firstFrame=Time.frameCount;
            while(Cutscene&&ShotTime<.28f)yield return null;
            if(check)yield return Snap("burrow-fall");
            while(Cutscene&&ShotTime<.9f)yield return null;
            VerifyCity(Cutscene&&InBurrow(0)&&GiftCount==2,"player falls during the shot");
            while(Cutscene)yield return null;
            VerifyCity(Mathf.Abs(Time.frameCount-firstFrame-3*Time.captureFramerate)<=3,"three second collapse shot");
            yield return approach;
            yield return new WaitForSeconds(.35f);
            VerifyCity(Stage==PitStage&&BurrowPair&&OnBurrowFloor(0)&&OnRim(1)&&GiftCount==2,
                "one player lands a metre down while the other stays above");
            VerifyBurrowFloor(Burrow.y-1);
            if(check)yield return CityView("burrow-open",eye,target);
            if(retry)
            {
                demo[1].Grab=true;yield return null;demo[1]=default;
                yield return new WaitForSeconds(.45f);
                VerifyCity(IsBelly(1)&&OnBurrowFloor(0)&&Stage==PitStage&&GiftCount==2,
                    "G above the pit lies down without pulling the other player out");
                demo[1].Grab=true;yield return null;demo[1]=default;

                yield return Walk(0,Burrow+V.forward*2.52f,.85f,true);
                yield return new WaitForSeconds(.3f);
                VerifyCity(Stage==PitStage&&BurrowPair&&OnBurrowFloor(0)&&Kg(0)==120&&GiftCount==2,
                    "120 kg cannot jump out");
                if(check)yield return CityView("burrow-blocked",eye,target);
                ResetRoom();
                yield return new WaitForSeconds(.4f);
                VerifyCity(Stage==PitStage&&BurrowPair&&OnBurrowFloor(0)&&OnRim(1)&&GiftCount==2&&
                    Kg(0)==120&&Kg(1)==80&&!GiftReady&&!Cutscene,"retry preserves the hole and the collected gift");
                VerifyBurrowFloor(Burrow.y-1);
            }
            yield return LeaveBurrow(0,check);
        }

        IEnumerator LeaveBurrow(int below,bool capture)
        {
            yaw[below]=0;
            yield return PassAtBurrow(below,100,capture);
            VerifyCity(Stage==PitStage&&BurrowPair&&GiftCount==2&&!Cutscene,"lighter player still needs to jump");
            yield return Walk(below,Burrow+new V(.52f,0,2.52f),1.45f,true);
            yield return new WaitForSeconds(.42f);
            VerifyCity(Stage==RelayStage&&!Cutscene&&GiftCount==2&&OnRim(0)&&OnRim(1)&&
                actors[below].Feet.z>Burrow.z+BurrowZ&&Kg(0)==100&&Kg(1)==100,
                "100 kg jumps north to the street without another gift");
            if(capture)yield return CityView("burrow-exit",Burrow+new V(-3.36f,4.76f,-1.47f),Burrow+V.forward*1.4f);
        }
        IEnumerator InspectBridge()
        {
            actors[1].Teleport(Cookies[2]+V.up*.045f);
            started=true;
            yield return new WaitForSeconds(.26f);
            ResetRoom();
            VerifyCity(CookieCount==1&&Kg(0)==100&&Kg(1)==100,"collection persists across retry");
            Stage=Inspection;
            Caller=1;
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
            var shade=Breach-Forward*14.5f;
            actors[0].Teleport(shade-Across*.58f+V.up*.1f);
            yield return new WaitForSeconds(.5f);
            yield return Snap("shade");
            VerifyCity(InShade(0)&&!InShade(1)&&Kg(0)==80&&Kg(1)<150,"shade applies per Santa");
            actors[1].Teleport(shade+Across*.58f+V.up*.1f);
            yield return new WaitForSeconds(.45f);
            VerifyCity(!HeatActive&&Kg(1)==150&&Stage==SeesawStage&&!heatLight,"post heat");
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
            VerifyCity(Kg(0)==100&&Kg(1)==100,"equal weights carried to the roofs");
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
            focus=0;
            yield return Look(90,34,.55f);
            if(!check)
            {
                framingCity=true;
                var eye=new V(38.5f,25.46f,57.31f);
                cams[0].transform.SetPositionAndRotation(eye,Quaternion.LookRotation(new V(38.5f,22.95f,73.35f)-eye));
                Debug.Log($"City film pass 0 frame {Time.frameCount}");
            }
            demo[0].Share=true;yield return null;demo[0]=default;
            yield return new WaitForSeconds(.92f);
            if(check)yield return CityView("pass0",new V(38.5f,25.46f,58.22f),new V(38.5f,22.95f,73.35f));
            yield return new WaitForSeconds(1.22f);
            framingCity=false;
            VerifyCity(RelayCaught&&RelayCharged&&RelayPowered&&GiftReady&&!ThrowPending&&Kg(0)==80&&Kg(1)==120,
                "upper station sends one parcel to the lower station");
            if(check)
            {
                yield return Walk(1,LowPad+V.back*1.65f,1);
                yield return new WaitForSeconds(.24f);
                VerifyCity(!GiftReady&&RelayCharged,"leaving the low pad cuts power");
                yield return Walk(1,LowPad,1);
                yield return new WaitForSeconds(.28f);
            }
            // Keep the receiver on the live pad while the lighter sender crosses the alley.
            yield return Walk(0,HighPad+V.right*.62f,.85f);
            yield return new WaitForSeconds(.18f);
            yield return Look(90,30,.28f);
            if(check)yield return CityView("condenser",new V(40.5f,19.9f,68.1f),RoofBox-V.right*1.35f);
            yield return Walk(0,RoofBox,2.24f,true);
            yield return new WaitForSeconds(.35f);
            Debug.Log($"City condenser {actors[0].Feet} / {actors[1].Feet}");
            VerifyCity(Stage==PhoneStage&&GiftCount==Chapter(PhoneStage)&&RoofRider(1)==1,
                "high jump reaches the live rooftop gift");
            yield return Look(183,24,.7f);
            yield return Pair(new V(41.72f,0,69.9f),new V(41.72f,0,69.9f),2.7f);
            yield return Pair(new V(41.7f,0,55.1f),new V(41.7f,0,55.1f),4.8f);
            yield return new WaitForSeconds(.24f);
            VerifyCity(actors[0].Feet.y<.5f&&actors[1].Feet.y<.5f,"both descend from the lower roof");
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
            VerifyCity(Stage==1&&LockCount==1&&!GiftReady&&GiftCount==0&&!Cutscene,"one latch, no present on the first catch");
            if(check)yield return Snap("transfer");
            focus=1;
            yield return Look(93,7,.32f);
            yield return Walk(1,Switch,3.1f);
            yield return new WaitForSeconds(.52f);
            Debug.Log($"City switch {actors[1].Feet} {depression} {Stage}");
            VerifyCity(ParkLatched&&Stage==GateStage&&depression>.97f&&GiftCount==0&&!Cutscene,"pressure latch");
            if(check)
            {
                yield return Walk(1,Switch-V.right*2,1);
                yield return new WaitForSeconds(.42f);
                VerifyCity(!ParkLatched&&!GatePassed&&opening<.1f,"leaving early closes the gap");
                yield return Walk(1,Switch,1);
                yield return new WaitForSeconds(.57f);
                yield return PressView("locked");
            }
            focus=0;
            yield return Walk(0,Gate-V.right*1.69f,3.2f);
            yield return Walk(0,Gate+V.right*3,1.66f);
            Debug.Log($"City gate {actors[0].Feet} {opening} {Stage}");
            VerifyCity(Stage==GateStage&&GatePassed,"narrow gate");
            if(check)yield return Snap("gate");
            yield return Look(63,1,.35f);
            var mate=StartCoroutine(Walk(1,new V(15,0,7.03f),2.8f));
            yield return Walk(0,new V(21.45f,0,7.96f),2.5f);
            yield return Walk(0,Rock,1.1f,true);
            yield return new WaitForSeconds(.7f);
            VerifyCity(GiftCount==1&&Stage==FountainStage&&CookieCount==1&&Kg(0)==80&&Kg(1)==120,"rock gift and first cookie");
            yield return Walk(0,new V(23.75f,0,8.14f),1.35f);
            yield return mate;
            mate=StartCoroutine(Walk(1,new V(23.5f,0,8.55f),2.4f));
            yield return Look(12,0,.35f);
            yield return Walk(0,Burrow+new V(-.65f,0,2.52f),3.25f);
            yield return mate;
            yield return Look(179,0,.4f);
            yield return Walk(1,Burrow+new V(-.65f,0,-2.52f),2.36f);
            yield return new WaitForSeconds(.22f);
            VerifyCity(CookieCount==2,"fountain approach cookie");
            yield return TraverseBurrow(check,false);
            yield return Look(4,1,.34f);
            yield return Walk(0,new V(23.96f,0,BenchRight.z),1.16f);
            yield return Look(90,6,.28f);
            yield return Walk(0,BenchRight,1.26f,true);
            yield return new WaitForSeconds(.68f);
            VerifyCity(Stage==RelayStage&&CookieCount==3,"exit cookie after jumping out");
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
            VerifyCity(Stage==Inspection&&CookieCount==5&&Caller==0&&GiftCount==3,"payphone roof");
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
            VerifyCity(AtWeighIn&&!CargoLoaded&&occupant[1]!=Caller,"weights alone cannot sign for the delivery");
            if(check)yield return Snap("wronglane");
            yield return Pair(Pad(1),Pad(0),2.4f);
            yield return new WaitForSeconds(.5f);
            for(int n=0;n<2;n++)
            {
                demo[1].Share=true;yield return null;demo[1]=default;
                yield return new WaitForSeconds(.95f);
            }
            VerifyCity(CargoLoaded&&Stage==Inspection&&Kg(0)==150&&Kg(1)==80,"loaded 30 kg onto the caller");
            yield return Pair(GiftSpot(Inspection)+Across*.52f,GiftSpot(Inspection)-Across*.52f,3);
            yield return new WaitForSeconds(.22f);
            VerifyCity(GiftCount==4&&Stage==HotBridge,"bridge gift");
            if(!check&&siren)ExportClip(siren.clip);
            yield return new WaitForSeconds(1.54f);
            if(check)yield return Snap("sunrise");
            VerifyCity(Kg(0)==150&&Kg(1)==80,"grace period");
            yield return new WaitForSeconds(1.95f);
            if(check)yield return Snap("heat");
            Debug.Log($"City heat {HeatSeconds:F2}s {Kg(0):F2}/{Kg(1):F2}");
            VerifyCity(Kg(0)<150&&Kg(1)<80,"heat starts after warning");
            yield return Pair(Breach-Forward*14.5f-Across*.58f,Breach-Forward*14.5f+Across*.58f,26);
            yield return new WaitForSeconds(.19f);
            VerifyCity(Stage==SeesawStage&&Kg(0)==150&&Kg(1)==80&&GiftCount==4,"summit recovery");
            if(check)yield return Snap("crest");
            yield return TraverseSeesaw(check);
            yield return ReturnToTown(check);
            Debug.Log($"City full run {won} {Kg(0):F1}/{Kg(1):F1}");
            Application.Quit();
        }
    }
}
