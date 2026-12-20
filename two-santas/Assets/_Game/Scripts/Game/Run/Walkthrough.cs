using System.Collections;
using System.IO;
using UnityEngine;
using V=UnityEngine.Vector3;
namespace TwoSantas.Game
{
    // Optional local capture harness. Walk, look and punch via the normal controller.
    public sealed partial class SnowRun
    {
        IEnumerator Capture(int frames)
        {
            var tex=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            for(int n=0;n<frames;n++)
            {
                yield return new WaitForEndOfFrame();
                tex.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0,false);
                File.WriteAllBytes(Path.Combine(ScreenshotFolder,n.ToString("D4")+".jpg"),tex.EncodeToJPG(91));
            }
            Destroy(tex);Application.Quit();
        }
        // Punch, take the optional food detour, then activate the lift together.
        IEnumerator DemoSurvival()
        {
            if(IslandCity){yield return EscapeRun(false);yield break;}
            yield return new WaitForSeconds(.85f);
            help=false;
            demo[0].Punch=true;
            yield return null;
            demo[0]=default;
            yield return new WaitForSeconds(.76f);
            Debug.Log($"Survival punch {Kg(0):F1}/{Kg(1):F1}");
            yield return Look(-34,10,.55f);
            StartCoroutine(Walk(1,map.goals[1],4));
            yield return Walk(0,map.FoodAt(0),1.45f);
            yield return new WaitForSeconds(.5f);
            Debug.Log($"Survival food {foodGain[0]} kg, now {Kg(0):F1}");
            yield return Look(2,6,.53f);
            StartCoroutine(Walk(0,map.goals[0],2.25f));
            yield return new WaitForSeconds(.78f);
            Debug.Log($"Survival rolling {actors[0].IsRolling} speed {actors[0].RollSpeed:F1}");
            yield return Look(86,-8,.92f);
            yield return new WaitForSeconds(2.9f);
            Debug.Log($"Survival stage {Stage} carry {Kg(0):F1}/{Kg(1):F1}");
            if(Stage!=1){Debug.LogError("Lift not cleared");Application.Quit();yield break;}
            demo[0].Share=true; yield return null; demo[0]=default;
            var green=StartCoroutine(LeaveLift());
            yield return Look(-26,4,1.03f);
            yield return Walk(0,new V(-4.63f,0,-4.25f),1);
            yield return Walk(0,new V(-8.55f,2,.35f),2.2f,true);
            yield return Walk(0,map.goals[0],1);
            yield return Look(62,13,.8f);
            yield return green;
            focus=1;
            yaw[1]=-39;pitch[1]=3;
            // Pass weight back to the anchor for the higher jumps.
            for(int i=0;i<2;i++)
            {
                demo[1].Share=true;yield return null;demo[1]=default;
                yield return new WaitForSeconds(.24f);
            }
            yield return Walk(1,new V(-8.55f,2,.35f),1.9f);
            yield return Look(0,10,.48f);
            yield return Walk(1,new V(-9,2,3.5f),1);
            yield return Look(69,17,.7f);
            Debug.Log($"Survival bridge {actors[0].Feet} {actors[1].Feet} {Kg(0):F1}/{Kg(1):F1}");
            yield return CrossGorge();
            if(Stage!=2){Debug.LogError("Bridge not cleared");Application.Quit();yield break;}
            focus=0;
            yield return Look(0,12,.65f);
            yield return Walk(0,new V(-9,0,17.75f),4.5f);
            yield return Look(87,5,.7f);
            yield return Walk(0,map.goals[0],2.6f);
            yield return new WaitForSeconds(.45f);
            Debug.Log($"Survival chimney {actors[0].Feet} {actors[1].Feet} {Kg(0):F1}/{Kg(1):F1}");
            focus=1;
            yaw[1]=-23;pitch[1]=9;
            // From the high side of the gorge the light player can reach gift three directly.
            yield return Walk(1,new V(5.45f,3.8f,10.12f),.7f);
            yield return JumpTo(map.summitSteps[2]);
            yield return Look(0,1,.45f);
            yield return JumpTo(map.summitSteps[3]);
            yield return Look(22,3,.42f);
            yield return JumpTo(map.goals[1]);
            yield return new WaitForSeconds(2.45f);
            Debug.Log($"Survival full run {won} {Kg(0):F1}/{Kg(1):F1}");
            Application.Quit();
        }
        IEnumerator LeaveLift()
        {
            yield return Walk(1,new V(.4f,0,-8.35f),1.45f);
            yield return Walk(1,new V(-3.8f,0,-7.2f),1.25f);
            yield return Walk(1,new V(-4.63f,0,-4.25f),1);
        }
        IEnumerator CrossGorge()
        {
            for(int k=0;k<3;k++)yield return JumpTo(new V(-5.5f+3.7f*k,2.1f+.55f*k,4.1f+1.87f*k));
            yield return JumpTo(map.goals[1]);
            yield return new WaitForSeconds(1.8f);
        }
        IEnumerator JumpTo(V point)
        {
            yield return Walk(1,point,1.25f,true);
            yield return new WaitForSeconds(.56f);
            Debug.Log($"Tour jump {actors[1].Feet} target {point}");
            if(V.Distance(actors[1].Feet,point)>.6f)Debug.LogError("Missed platform "+point);
        }
        bool framingCity;
        IEnumerator CityView(string name,V eye,V target)
        {
            framingCity=true;
            cams[0].transform.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            yield return null;
            yield return Snap(name);
            framingCity=false;
        }
        // Integration checks: place the pair at each section, then traverse the jumps with real inputs.
        IEnumerator Tour()
        {
            yield return new WaitForSeconds(.65f);
            if(IslandCity&&System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-seesaw")>=0)
                for(int i=0;i<2;i++)VerifyCity(V.Distance(actors[i].Feet,SpawnAt(i))<.8f,"initial bridge spawn "+i);
            yield return Snap("start");
            if(IslandCity)
            {
                yield return CityTour();
                yield break;
            }
            started=true;
            yield return new WaitForSeconds(1);
            Debug.Log($"Tour idle {Kg(0):F2}/{Kg(1):F2}");
            if(Mathf.Abs(Kg(0)-99.75f)>.05f)Debug.LogError("Idle drain failed");
            yield return Walk(0,map.FoodAt(0),1.8f);
            yield return new WaitForSeconds(.3f);
            Debug.Log($"Tour food {Kg(0):F1}/{Kg(1):F1}");
            if(map.HasFood(0)||foodGain[0]!=FoodKg||Kg(0)>=119||Kg(0)<115)Debug.LogError("Food or movement failed");
            yield return Snap("food");
            ResetRoom();
            if(!map.HasFood(0))Debug.LogError("Pickup restore failed");
            pool.Restore(100,12.5f);
            yield return new WaitForSeconds(.2f);
            demo[0].Punch=true;yield return null;demo[0]=default;
            yield return new WaitForSeconds(.59f);
            Debug.Log($"Tour lethal punch {starved} {Kg(0):F1}/{Kg(1):F1}");
            if(starved!=1||Kg(1)!=0)Debug.LogError("Lethal punch failed");
            yield return Snap("death");
            yield return new WaitForSeconds(2.6f);
            if(starved!=-1||Kg(0)<99||Kg(1)<99)Debug.LogError("Team reset failed");
            pool.Restore(.05f,100);
            yield return new WaitForSeconds(.35f);
            if(starved!=0)Debug.LogError("Passive death failed");
            ResetRoom();
            demo[0].Punch=true;yield return null;demo[0]=default;
            yield return new WaitForSeconds(.65f);
            Debug.Log($"Tour punch {Kg(0):F1}/{Kg(1):F1}");
            actors[0].Teleport(map.FoodAt(0));
            yield return new WaitForSeconds(.24f);
            actors[0].Teleport(map.goals[0]);actors[1].Teleport(map.goals[1]);
            yaw[0]=90;pitch[0]=-8;
            yield return new WaitForSeconds(1.45f);
            yield return Snap("lift");
            yield return new WaitForSeconds(2);
            Debug.Log($"Tour carry {Stage} {Kg(0):F1}/{Kg(1):F1}");
            if(Stage!=1||Kg(0)<130||Kg(1)>85){Debug.LogError("Lift or carry failed");Application.Quit();yield break;}
            ResetRoom();
            if(map.HasFood(0)||Kg(0)<130)Debug.LogError("Stage checkpoint failed");
            pool.Restore(95,73);
            actors[0].Teleport(map.goals[0]);
            actors[1].Teleport(new V(-9,2.04f,3.5f));
            focus=1;yaw[1]=72;pitch[1]=14;
            yield return new WaitForSeconds(.4f);
            yield return Snap("bridge");
            yield return CrossGorge();
            if(Stage!=2){Debug.LogError("Bridge failed");Application.Quit();yield break;}
            actors[0].Teleport(map.goals[0]);actors[1].Teleport(map.summitStart);
            demo[1].Share=true;yield return null;demo[1]=default;
            yaw[1]=64;pitch[1]=0;
            yield return new WaitForSeconds(.35f);
            yield return Snap("steps");
            foreach(V point in map.summitSteps)
            {
                yaw[1]=Quaternion.LookRotation(point-actors[1].Feet).eulerAngles.y;
                yield return JumpTo(point);
            }
            yaw[1]=22;
            yield return Snap("summit");
            yield return JumpTo(map.goals[1]);
            yield return new WaitForSeconds(1.8f);
            Debug.Log($"Tour result {won} {Kg(0):F1}/{Kg(1):F1}");
            yield return Snap("finish");
            Application.Quit();
        }
        IEnumerator Look(float heading,float tilt,float time)
        {
            int i=focus;
            float x=yaw[i],y=pitch[i];
            for(float t=0;t<time;t+=Time.deltaTime)
            {
                float a=Mathf.SmoothStep(0,1,t/time);
                yaw[i]=Mathf.LerpAngle(x,heading,a);pitch[i]=Mathf.Lerp(y,tilt,a);
                yield return null;
            }
            yaw[i]=heading;pitch[i]=tilt;
        }
        IEnumerator Walk(int i,V target,float timeout,bool jump=false)
        {
            float end=Time.time+timeout;
            while(end>Time.time)
            {
                var v=target-actors[i].Feet;v.y=0;
                // Release the stick before the pad to allow for the ball's stopping distance.
                float speed=actors[i].RollSpeed;
                if(v.magnitude<.16f+speed*speed/(2*SantaMotor.RollBrake))break;
                var dir=Quaternion.Euler(0,-yaw[i],0)*v.normalized;
                demo[i].Move=new Vector2(dir.x,dir.z);
                demo[i].Jump=jump;
                jump=false;
                yield return null;
            }
            demo[i]=default;
        }
        IEnumerator DemoWalk()
        {
            if(IslandCity){yield return ShowPress();yield break;}
            help=false;
            yield return new WaitForSeconds(.8f);
            Debug.Log("Demo start "+actors[0].Feet+" "+actors[1].Feet);
            yield return Look(37,8,.55f);
            demo[0].Punch=true;yield return null;demo[0]=default;
            yield return new WaitForSeconds(.58f);
            StartCoroutine(Walk(1,map.goals[1],3));
            StartCoroutine(Walk(0,map.goals[0],3.55f));
            yield return Look(13,2,.85f);
            yield return Look(-15,16,1.24f);
            yield return Look(88,-9,1.1f);
            yield return new WaitForSeconds(2.1f);
            Debug.Log("Demo after elevator "+Stage+" "+actors[0].Feet+" "+actors[1].Feet);
            yield return Look(-35,5,1.12f);
            yield return Walk(0,new V(-4.63f,0,-4.25f),.8f);
            yield return Walk(0,new V(-8.55f,2,.35f),1.85f,true);
            yield return Look(-4,10,.6f);
            yield return Walk(0,new V(-9,2,5.7f),1.65f);
            Debug.Log("Demo bridge "+actors[0].Feet);
            yield return Look(82,12,1.1f);
            yield return new WaitForSeconds(.55f);
            yield return Walk(0,new V(-5.5f,2.1f,4.1f),1.1f,true);
            yield return Look(72,21,.63f);
            Debug.Log("Demo land "+actors[0].Feet);
            yield return Walk(0,new V(-1.8f,2.65f,5.97f),1.1f,true);
            yield return Look(143,5,1.2f);
            Debug.Log("Demo end "+actors[0].Feet);
            yield return Look(216,-18,1.55f);
            yield return new WaitForSeconds(.5f);
            Application.Quit();
        }
    }
}
