using System.Collections.Generic;
using TwoSantas.Core;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        float metabolism;
        readonly List<Transform> cookies=new List<Transform>();
        readonly List<float> refill=new List<float>();
        readonly List<(Rigidbody body,int key,int owner,float born)> shots=new List<(Rigidbody,int,int,float)>();
        readonly bool[] chimneyJump=new bool[2];
        float Kg(int i)=>pool.Weight[(SantaId)i];
        string Amount(int i)=>Kg(i)>0 && Kg(i)<.1f?"<0.1":Kg(i).ToString("0.0",System.Globalization.CultureInfo.InvariantCulture);
        int Limit(int j)=>j==0?100+20*Stage:80-20*Stage;
        string Target(int j)=>(j==0?">":"<=")+Limit(j);
        bool Matches(Santa s,int j)=>j==0?pool.Weight[s.Id]>Limit(j):pool.Weight[s.Id]<=Limit(j);

        void SetupFood()
        {
            metabolism=GetComponent<GameRoot>().kgPerSecond;
            var art=map.Art;
            foreach(var point in new[]{
                new V(-2,0,-14),new V(2,0,-11),new V(-4,0,-9),new V(4,0,-3),
                new V(-3,0,-2),new V(5,0,1),new V(-5,0,1),new V(0,-5,6),
                new V(-4,0,12),new V(3,0,13),new V(-2,0,16),new V(1,0,18),
                new V(9,0,17),new V(1,0,22),new V(-6,0,20)}){
                var cookie=art.Part(map.transform,"Cookie +20 kg",art.Ball,new Color(1,.55f,.12f),
                    point+V.up*.68f,new V(.76f,.76f,.22f));
                for(int k=0;k<6;k++){
                    float angle=k*2.4f;
                    foreach(int side in new[]{-1,1})
                        art.Part(cookie,"Chocolate",art.Ball,Palette.Leather,
                            new V(.29f*Mathf.Cos(angle),.29f*Mathf.Sin(angle),side*.38f),V.one*.145f);
                }
                cookies.Add(cookie);refill.Add(0);
            }
        }

        void ResetWeight()
        {
            pool.ResetWeight();
            foreach(var shot in shots)Destroy(shot.body.gameObject);
            shots.Clear();
            for(int i=0;i<cookies.Count;i++){
                cookies[i].gameObject.SetActive(true);refill[i]=0;
            }
            for(int i=0;i<2;i++){
                actors[i].Punch.enabled=true;
                chimneyJump[i]=false;
            }
        }

        void ThrowBall(int i)
        {
            var s=actors[i];
            int key=pool.Weight.Release(s.Id);
            if(key==0||Kg(i)<=0)return;
            var art=map.Art;
            V dir=Quaternion.Euler(pitch[i],yaw[i],0)*V.forward;
            V p=s.Center+V.up*.21f;
            var ball=art.Part(map.transform,"Snowball",art.Ball,i==0?Palette.Red:Palette.Green,p,V.one*.42f);
            ball.gameObject.layer=2;
            var col=ball.gameObject.AddComponent<SphereCollider>();
            col.radius=.5f;
            foreach(var a in actors)Physics.IgnoreCollision(col,a.Capsule);
            var body=ball.gameObject.AddComponent<Rigidbody>();
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            var d=actors[1-i].Center-p;
            float t=Mathf.Clamp(d.magnitude/11,.15f,.85f);
            body.linearVelocity=d.magnitude<10 && V.Dot(dir,d.normalized)>.82f?
                d/t-Physics.gravity*(.5f*t):dir*12+V.up*4;
            shots.Add((body,key,i,Time.time));
            s.GetComponent<SantaVisual>().Swing();
            music.PlayOneShot(tap);
        }

        void UpdateFood()
        {
            for(int j=shots.Count-1;j>=0;j--){
                var shot=shots[j];V p=shot.body.position;
                float age=Time.time-shot.born;
                Santa receiver=null;
                for(int i=0;i<2;i++){
                    if(i==shot.owner && age<.25f)continue;
                    if(V.Distance(p,actors[i].Capsule.ClosestPoint(p))<.28f){receiver=actors[i];break;}
                }
                if(!receiver&&age<12&&p.y>-8)continue;
                pool.Weight.Collect(shot.key,receiver?receiver.Id:(SantaId?)null);
                if(receiver)receiver.GetComponent<SantaVisual>().Squash();
                Destroy(shot.body.gameObject);shots.RemoveAt(j);music.PlayOneShot(ring,.55f);
            }
            for(int j=0;j<cookies.Count;j++){
                if(Time.time<refill[j])continue;
                var cookie=cookies[j];
                cookie.gameObject.SetActive(true);
                cookie.Rotate(0,65*Time.deltaTime,0);
                foreach(var s in actors){
                    if(V.Distance(cookie.position,s.Capsule.ClosestPoint(cookie.position))>.39f)continue;
                    pool.Weight.Eat(s.Id);
                    cookie.gameObject.SetActive(false);
                    refill[j]=Time.time+16;
                    music.PlayOneShot(ring,.78f);break;
                }
            }
        }
    }
}
