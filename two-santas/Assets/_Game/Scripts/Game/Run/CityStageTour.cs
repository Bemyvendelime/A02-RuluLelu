using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // -fountain -pauseCheck exercises real input events and the title scene reload.
        IEnumerator InspectPauseMenu()
        {
            ScreenshotFolder=System.IO.Path.Combine(Application.temporaryCachePath,"TwoSantasPause");
            System.IO.Directory.CreateDirectory(ScreenshotFolder);
            yield return new WaitForSecondsRealtime(.55f);
            if(FrontEnd)
            {
                VerifyCity(FrontEnd.State==OpeningMenu.ScreenState.Title&&!stageMenu&&Stage==0&&
                    GiftCount==0&&Time.timeScale==1&&Cursor.visible,"clean title after leaving");
                yield return Snap("returned");
                FrontEnd.BeginStory(false);
                yield return null;
                FrontEnd.Skip();
                yield return null;
                yield return null;
                VerifyCity(!FrontEnd&&Playing&&Kg(0)==100&&Kg(1)==100,"restart after title");
                yield return Snap("restarted");
                Debug.Log("City pause check complete");
                Application.Quit();
                yield break;
            }
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            IEnumerator Press(Key key)
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
            }
            int level=Stage;
            yield return Press(Key.Escape);
            float stopped=clock;
            yield return new WaitForSecondsRealtime(.18f);
            VerifyCity(stageMenu&&pauseMenu&&Time.timeScale==0&&clock==stopped&&Cursor.visible,"Esc pauses play");
            yield return Snap("paused");
            yield return Press(Key.Escape);
            VerifyCity(!stageMenu&&Stage==level&&Time.timeScale==1,"Esc resumes the same run");
            yield return Press(Key.M);
            VerifyCity(stageMenu&&!pauseMenu,"stage selection after resume");
            yield return Press(Key.Escape);
            VerifyCity(!stageMenu&&Stage==level,"Esc cancels stage selection");
            yield return Press(Key.Escape);
            yield return Press(Key.DownArrow);
            VerifyCity(pauseMenu&&stageChoice==1,"select title");
            yield return Snap("leave");
            yield return Press(Key.Enter);
            yield return new WaitForSecondsRealtime(3);
            Debug.LogError("City failed to return to title");
            Application.Quit();
        }

        // Exercise the same pause, confirm, cancel and retry paths as the host.
        IEnumerator InspectStageMenu()
        {
            var red=new[]{100,80,80,80,80,100,80,80,150,150,150};
            var green=new[]{100,120,120,120,120,100,120,120,80,80,80};
            var cookies=new[]{0,0,0,1,2,4,4,6,6,6,6};
            var gifts=new[]{0,0,0,1,2,2,3,3,4,4,5};
            float speed=Time.timeScale;
            void CheckStart(int n)
            {
                VerifyCity(Stage==n&&!stageMenu&&Time.timeScale==speed&&!won&&!Cutscene,"stage selection "+n);
                VerifyCity(Kg(0)==red[n]&&Kg(1)==green[n]&&!ThrowPending,"starting mass "+n);
                VerifyCity(CookieCount==cookies[n]&&GiftCount==gifts[n]&&!GiftReady,"starting inventory "+n);
                for(int k=0;k<map.FoodCount;k++)
                    VerifyCity(map.HasFood(k)==(k>=cookies[n]),$"stage {n} cookie {k}");
                VerifyCity(Caller==(n==Inspection?0:-1)&&CargoLoaded==(n>Inspection),"cargo assignment "+n);
                VerifyCity(!RoadOpen&&!roofCheckpoint&&JoinedRoad==(n==Descent),"checkpoint flags "+n);
            }

            // Jump backwards as well as forwards, including across the broken span.
            VerifyCity(CityStageCount==red.Length,"stage menu coverage");
            foreach(int n in new[]{SeesawStage,Descent,HotBridge,Inspection,0,FountainStage,
                                   RelayStage,1,PhoneStage,GateStage,PitStage})
            {
                OpenStageMenu();
                VerifyCity(stageMenu&&stageChoice==Stage&&Time.timeScale==0,"menu opens on current stage");
                if(Stage==SeesawStage)yield return Snap("stage-menu");
                stageChoice=n;
                CloseStageMenu(true);
                CheckStart(n);
                if(Time.timeScale<=0)yield break;
                yield return new WaitForSeconds(.45f);
                for(int i=0;i<2;i++)
                {
                    V feet=actors[i].Feet;
                    VerifyCity(V.Distance(feet,SpawnAt(i))<.8f&&
                        Physics.Raycast(feet+V.up*.18f,V.down,.4f,1,QueryTriggerInteraction.Ignore),
                        $"stage {n} player {i} on solid ground");
                }
                Debug.Log($"City stage menu {Stage} weights {Kg(0)}/{Kg(1)} cookies {CookieCount} gifts {GiftCount}");
                if(n==SeesawStage)yield return Snap("stage-seesaw");
                if(n==HotBridge)
                {
                    started=true;
                    yield return new WaitForSeconds(WarningSeconds+.45f);
                    float elapsed=HeatSeconds,kg=Kg(0),time=clock;
                    VerifyCity(elapsed>WarningSeconds&&kg<red[n],"heat before menu");
                    OpenStageMenu();
                    stageChoice=0;
                    for(int frame=0;frame<8;frame++)yield return null;
                    VerifyCity(stageMenu&&Time.timeScale==0&&HeatSeconds==elapsed&&Kg(0)==kg&&clock==time,
                        "menu pauses heat and run clock");
                    CloseStageMenu(false);
                    VerifyCity(!stageMenu&&Time.timeScale==speed&&Stage==n&&HeatSeconds==elapsed&&Kg(0)==kg,
                        "cancel keeps the active run");
                    if(Time.timeScale<=0)yield break;
                    yield return new WaitForSeconds(.3f);
                    VerifyCity(HeatSeconds>elapsed&&Kg(0)<kg,"heat resumes after cancel");
                }
                ResetRoom();
                CheckStart(n);
                VerifyCity(HeatSeconds==0&&V.Distance(actors[0].Feet,SpawnAt(0))<.01f&&
                    V.Distance(actors[1].Feet,SpawnAt(1))<.01f,"retry returns to chosen checkpoint "+n);
            }
            Debug.Log("City stage menu complete");
        }
    }
}
