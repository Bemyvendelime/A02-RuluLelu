using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // The sea plane in the aligned island scene sits just below street level.
        const float SeaLevel=-.22f;
        readonly Transform[] spalls=new Transform[30],foam=new Transform[32];
        Transform fallingChips,spray;
        float sprayAt=-100;
        AudioClip collapseAudio,splashAudio;

        void BuildBridgeEffects()
        {
            fallingChips=Fixture("Fracture spray",Breach);
            fallingChips.rotation=Quaternion.LookRotation(Forward);
            for(int j=0;j<spalls.Length;j++)
            {
                float s=.13f+(j*7%13)*.028f;
                spalls[j]=Bar(fallingChips,j%7==0?Palette.Red:j%3==0?Steel:Gunmetal,V.zero,
                    new V(s*1.28f,s*.48f,s*.93f));
            }
            spray=Fixture("Sea foam",V.zero);
            for(int i=0;i<foam.Length;i++)
                foam[i]=map.Art.Part(spray,"Spray",map.Art.Ball,i%3==0?new Color32(126,224,231,255):Palette.Snow,V.zero,V.one);
            fallingChips.gameObject.SetActive(false);
            spray.gameObject.SetActive(false);
            collapseAudio=BridgeNoise(false);
            splashAudio=BridgeNoise(true);
        }

        void PresentSpan(float drop,float reach)
        {
            SetSpan(drop,reach);
            ShowWreckage(drop,reach);
            if(!Cutscene)
            {
                fallingChips.gameObject.SetActive(false);
                if(reach==0||reach==1)
                {
                    sprayAt=-100;
                    spray.gameObject.SetActive(false);
                }
            }
        }

        void FilmCollapse(float elapsed)
        {
            bool falling=elapsed>=0&&elapsed<1.48f;
            fallingChips.gameObject.SetActive(falling);
            if(falling)
                for(int i=0;i<spalls.Length;i++)
                {
                    bool far=i%2==0;
                    float age=elapsed-(i*13%19)*.012f;
                    float x=(i*17%31-15)*.31f;
                    float y=age*(1.15f+.36f*(i%8)-9.8f*age);
                    var chip=spalls[i];
                    chip.gameObject.SetActive(age>0&&y>SeaLevel-Breach.y);
                    chip.localPosition=new V(x+age*Mathf.Sin(2*i),y,FractureZ(x,far)+
                        (far?-1:1)*age*(.74f+i%5*.49f));
                    chip.localRotation=Quaternion.Euler(i*13+age*250,i*48+age*152,age*387);
                }
            SprayAt(OnBridge(0,4.8f,SeaLevel-Breach.y),elapsed-.97f,true);
        }

        void SprayAt(V center,float age,bool large)
        {
            bool active=age>=0&&age<(large?1.12f:.75f);
            spray.gameObject.SetActive(active);
            if(!active)return;
            spray.position=center;
            for(int i=0;i<foam.Length;i++)
            {
                float angle=i*2.4f,t=age-(i%7)*.023f;
                float up=large?6.7f+i%7*.56f:3.1f+i%5*.58f;
                float radius=(large?3.6f:.22f)+t*(1.2f+i%4*.56f);
                float s=(large?.47f:.17f)*(1.3f-t)*(.6f+i%4*.21f);
                var dot=foam[i];
                float y=(up-10*t)*t;
                dot.gameObject.SetActive(t>=0&&y>=0);
                dot.localPosition=new V(radius*Mathf.Sin(angle),y,radius*Mathf.Cos(angle));
                dot.localScale=new V(s,s*(1.6f+.6f*Mathf.Cos(t*6)),s);
            }
        }

        void UpdateBridgeSpray()
        {
            if(!Cutscene&&sprayAt>=0)
            {
                float elapsed=Time.time-sprayAt;
                SprayAt(spray.position,elapsed,false);
                if(elapsed>=.75f)sprayAt=-100;
            }
        }

        void RescueSwimmer(int i)
        {
            var santa=actors[i];
            sprayAt=Time.time;
            var at=santa.Feet;
            at.y=SeaLevel;
            SprayAt(at,0,false);
            music.PlayOneShot(splashAudio,.63f);
            santa.SetState(SantaState.Normal);
            santa.Teleport(OnBridge(1.2f,-2.4f,.08f));
            guideUntil[i]=0;
            yaw[i]=-107;pitch[i]=12;
            if(i==1)SyncCityGuestView();
            if(!JoinedRoad)CityNotice(i,"첨벙!  ·  더 높은 곳에서 다시 해 보자");
        }

        static AudioClip BridgeNoise(bool water)
        {
            const int hz=24000;
            float[] pcm=new float[water?15600:29760];
            var rng=new System.Random(water?311:429);
            float low=0,mid=0;
            for(int n=0;n<pcm.Length;n++)
            {
                float t=(float)n/hz,noise=(float)rng.NextDouble()*2-1;
                low+=.025f*(noise-low);mid+=.31f*(noise-mid);
                float envelope=Mathf.Min(1,t*135)*Mathf.Exp(-(water?6:3.4f)*t);
                float crack=Mathf.Exp(-55*Mathf.Abs(t-.033f))+.74f*Mathf.Exp(-43*Mathf.Abs(t-.24f));
                float sample=water?(mid-low)*.79f+low*.95f:
                    low*2.3f+.49f*crack*noise+.18f*Mathf.Sin(t*(463-135*t));
                pcm[n]=Mathf.Clamp(sample*envelope,-1,1);
            }
            var clip=AudioClip.Create(water?"Spray":"Road fracture",pcm.Length,1,hz,false);
            clip.SetData(pcm,0);
            return clip;
        }
    }
}
