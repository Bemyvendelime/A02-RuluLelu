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
        // Replay a rescue and a missed rescue using player actions and the normal checkpoint.
        IEnumerator DemoSurvival()
        {
            help=false;
            for(int attempt=0;attempt<2;attempt++)
            {
                yield return new WaitForSeconds(.55f);
                demo[0].Move=new Vector2(.51f,.86f);
                yield return new WaitForSeconds(.16f);
                demo[0]=default;
                for(int n=0;n<2+attempt;n++)
                {
                    demo[0].Punch=true;
                    yield return null;
                    demo[0]=default;
                    yield return new WaitForSeconds(.62f);
                }
                Debug.Log($"Survival split {actors[0].Mass}/{actors[1].Mass}");
                if(attempt==1)break;
                demo[0].Move=Vector2.up;
                yield return new WaitForSeconds(.85f);
                Debug.Log($"Survival rolling {actors[0].IsRolling} speed {actors[0].RollSpeed}");
                demo[0].Move=new Vector2(-.8f,.6f);
                yield return new WaitForSeconds(.47f);
                demo[0]=default;
                yield return new WaitForSeconds(.6f);
                demo[0].Share=true;
                yield return null;
                demo[0]=default;
                yield return new WaitForSeconds(.65f);
                Debug.Log($"Survival fed {actors[0].Mass}/{actors[1].Mass} reserve {hunger[1].Remaining}");
                ResetRoom();
            }
            focus=1;
            pitch[1]=27;
            yield return new WaitForSeconds(15.6f);
            Debug.Log($"Survival death {actors[1].State} height {actors[1].Feet.y}");
            yield return new WaitForSeconds(2.7f);
            Debug.Log($"Survival respawn {actors[1].State} {actors[0].Mass}/{actors[1].Mass} reserve {hunger[1].Remaining}");
            Application.Quit();
        }
        IEnumerator Look(float heading,float tilt,float time)
        {
            float x=yaw[0],y=pitch[0];
            for(float t=0;t<time;t+=Time.deltaTime)
            {
                float a=Mathf.SmoothStep(0,1,t/time);
                yaw[0]=Mathf.LerpAngle(x,heading,a);pitch[0]=Mathf.Lerp(y,tilt,a);
                yield return null;
            }
            yaw[0]=heading;pitch[0]=tilt;
        }
        IEnumerator Walk(int i,V target,float timeout,bool jump=false)
        {
            float end=Time.time+timeout;
            while(end>Time.time)
            {
                var v=target-actors[i].Feet;v.y=0;
                if(v.magnitude<.16f)break;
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
