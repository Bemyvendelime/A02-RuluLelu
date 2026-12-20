using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // The scale head faces the street. Its press has a 25 cm stroke, two catches
        // and one physical moving deck. Read feet on the deck, never overlapping masses.
        const float Raised=.365f,Stroke=.25f;
        readonly Transform[] catches=new Transform[2],lights=new Transform[6];
        Transform coils;
        float depression,loadTime,pressSpeed;
        AudioClip springSound,boltSound;
        static readonly Color Steel=new Color32(117,141,151,255),Silver=new Color32(194,206,200,255),
            Gunmetal=new Color32(61,78,88,255);

        Mesh steelSpring;
        // Wind the wire once in a one-metre space. Its parent follows the actual stroke.
        static Mesh WindSpring()
        {
            const int rings=54, sides=6;
            var points=new V[(rings+1)*sides];
            var triangles=new int[rings*sides*6];
            int index=0;
            for(int ring=0;ring<=rings;ring++)
            {
                float t=ring/(float)rings, a=t*7*Mathf.PI;
                var radial=new V(Mathf.Cos(a),0,Mathf.Sin(a));
                for(int side=0;side<sides;side++)
                {
                    int i=ring*sides+side;
                    float b=side*2*Mathf.PI/sides;
                    points[i]=radial*(.105f+.021f*Mathf.Cos(b))+
                        V.up*(.095f+.81f*t+.09f*Mathf.Sin(b));
                    if(ring==rings)continue;
                    int j=ring*sides+(side+1)%sides;
                    triangles[index++]=i;triangles[index++]=j;triangles[index++]=i+sides;
                    triangles[index++]=j;triangles[index++]=j+sides;triangles[index++]=i+sides;
                }
            }
            var result=new Mesh{name="Compression spring",vertices=points,triangles=triangles};
            result.RecalculateNormals();
            return result;
        }

        void BuildPress(Transform root,Dial dial)
        {
            Transform Metal(Transform parent,Color color,V at,V size)
            {
                var metal=Bar(parent,color,at,size);
                var surface=metal.GetComponent<Renderer>().sharedMaterial;
                surface.SetFloat("_Metallic",.48f);
                surface.SetFloat("_Smoothness",.45f);
                return metal;
            }
            Bar(root,Iron,V.up*.018f,new V(2.56f,.054f,2.56f));
            Metal(root,Gunmetal,V.up*.046f,new V(2.45f,.055f,2.45f));
            coils=new GameObject("Return springs").transform;
            coils.SetParent(root,false);
            coils.localPosition=V.up*.045f;
            var plate=dial.plate=new GameObject("Steel tread plate").transform;
            plate.SetParent(root,false);
            var deck=plate.gameObject.AddComponent<BoxCollider>();
            deck.size=new V(2.24f,.106f,2.24f);
            deck.center=V.down*.053f;
            Metal(plate,Gunmetal,V.down*.069f,new V(2.21f,.075f,2.21f));
            Metal(plate,Steel,V.down*.029f,new V(2.24f,.053f,2.24f));
            Bar(plate,Brass,V.down*.003f,new V(2.16f,.01f,2.16f));
            Metal(plate,Gunmetal,V.up*.003f,new V(1.94f,.011f,1.94f));
            for(int i=-3;i<=3;i++)
            for(int j=-3;j<=3;j++)
            {
                if(Mathf.Abs(i)<3 && Mathf.Abs(j)<2)continue;
                Metal(plate,Steel,new V(i*.267f,.013f,j*.264f),new V(.054f,.014f,.174f))
                    .Rotate(0,(i+j)%2==0?45:-45,0);
            }
            // Stencilled load rating faces the approach.
            for(int n=0;n<3;n++)
            {
                float x=(n-1)*.375f;
                void StrokeMark(float dx,float z,float w,float d)=>
                    Bar(plate,Enamel,new V(x+dx,.016f,z),new V(w,.012f,d));
                StrokeMark(.093f,0,.073f,.547f);
                if(n<2)StrokeMark(.035f,.237f,.146f,.073f);
                else
                {
                    StrokeMark(-.115f,0,.073f,.547f);
                    StrokeMark(0,.237f,.21f,.073f);StrokeMark(0,-.237f,.21f,.073f);
                }
            }
            steelSpring=WindSpring();
            for(int n=0;n<4;n++)
            {
                var rot=Quaternion.Euler(0,n*90,0);
                V corner=rot*new V(.91f,0,.91f);
                foreach(var point in new[]{corner,rot*new V(0,0,.94f)})
                {
                    map.Art.Part(coils,"Steel coil",steelSpring,Silver,point,V.one);
                    Metal(coils,Gunmetal,point+V.up*.46f,new V(.096f,.92f,.096f));
                }
                Metal(plate,Silver,corner+V.up*.013f,new V(.075f,.034f,.075f)).Rotate(0,45,0);
                var pos=rot*new V(0,.064f,1.2f);
                Bar(root,Brass,pos,new V(2.46f,.054f,.114f)).localRotation=rot;
                for(int k=-5;k<=5;k++)
                    Bar(root,Iron,pos+rot*new V(k*.213f,.026f,0),new V(.107f,.01f,.113f))
                        .localRotation=rot*Quaternion.Euler(0,-22,0);
            }
            for(int i=0;i<2;i++)
            {
                float x=(i*2-1)*1.19f;
                Metal(root,Iron,new V(x,.138f,0),new V(.192f,.22f,.515f));
                catches[i]=Metal(root,Silver,new V(x,.164f,0),new V(.25f,.078f,.328f));
            }
            for(int k=0;k<6;k++)
            {
                var pos=new V(1.62f,.55f+.084f*k,.726f);
                Bar(root,Iron,pos,new V(.38f,.089f,.102f));
                lights[k]=Bar(root,k<5?Brass:Jade,pos+V.back*.056f,new V(.29f,.052f,.027f));
            }
            springSound=MetalSound(false);boltSound=MetalSound(true);
        }

        static AudioClip MetalSound(bool lockIn)
        {
            const int rate=22050;
            var data=new float[rate/2];
            uint bits=847;
            for(int i=0;i<data.Length;i++)
            {
                float t=i/(float)rate;
                // Two short bolt strikes on the latch, a lower resonating spring on approach.
                float dt=lockIn&&t>.108f?t-.108f:t;
                bits=unchecked(bits*1664525u+1013904223u);
                float noise=(bits>>16)/32768f-1;
                float p=dt*2*Mathf.PI*(lockIn?(t>.108f?113:182):90+140*dt);
                data[i]=.42f*Mathf.Exp(-dt*(lockIn?19:11))*
                    (Mathf.Sin(p)+.36f*Mathf.Sin(3.17f*p)+.24f*Mathf.Sin(7.81f*p)+noise*Mathf.Exp(-dt*37));
            }
            var clip=AudioClip.Create(lockIn?"Lock bolts":"Compression",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        void PlacePress()
        {
            meters[2].plate.localPosition=V.up*(Raised-Stroke*depression);
            coils.localScale=new V(1,Mathf.Max(.01f,Raised-.14f-Stroke*depression),1);
            for(int i=0;i<2;i++)
                catches[i].localPosition=new V((i*2-1)*(Stage>=2?1.03f:1.26f),.165f,0);
            for(int i=0;i<6;i++)lights[i].gameObject.SetActive(i==5?Stage>=2:depression>=(i+1)*.16f);
        }
        void PlayPress(AudioClip effect,float volume)
        {
            music.PlayOneShot(effect,volume);
            if(tour)Debug.Log($"City sound {effect.name} frame {Time.frameCount}");
        }
        void ResetPress()
        {
            operatorId=-1;loadTime=pressSpeed=cityTransferUntil=0;
            depression=Stage>=2?1:0;
            PlacePress();
        }
        void StepPress()
        {
            bool locked=Stage>=2;
            float height=Switch.y+Raised-Stroke*depression;
            int previous=operatorId;
            operatorId=-1;
            float load=0;
            int riding=0;
            for(int i=0;i<2;i++)
            {
                var p=actors[i].Feet;
                if(Mathf.Abs(p.x-Switch.x)>1.115f||Mathf.Abs(p.z-Switch.z)>1.18f||
                   Mathf.Abs(p.y-height)>.057f||actors[i].Body.linearVelocity.y>.75f)continue;
                riding|=1<<i;
                if(Kg(i)>load){load=Kg(i);operatorId=i;}
            }
            meters[2].Set(locked?Mathf.Max(Threshold,load):load,locked,true);
            if(locked)return;
            if(previous<0&&operatorId>=0)PlayPress(springSound,.74f);
            float target=load>=Threshold?1:.91f*load/Threshold;
            float old=depression;
            depression=Mathf.SmoothDamp(depression,target,ref pressSpeed,.106f,6,Time.fixedDeltaTime);
            loadTime=load>=Threshold&&Stage==1?loadTime+Time.fixedDeltaTime:0;
            if(loadTime>=.21f&&depression>.955f)
            {
                depression=1;
                shake=.19f;
                PlayPress(boltSound,1);
                Announce("철판 잠금 완료   ·   가벼운 친구가 먼저 통과하세요");
                AdvanceCity();
            }
            PlacePress();
            for(int i=0;i<2;i++)if((riding&(1<<i))!=0)
                actors[i].Body.position+=V.up*((old-depression)*Stroke);
        }
    }
}
