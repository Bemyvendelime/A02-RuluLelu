using UnityEngine;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        static AudioClip SaucerFlyby()
        {
            const int rate=24000;
            const float turn=2*Mathf.PI;
            var pcm=new float[rate*46/10];
            var rng=new System.Random(731);
            float motor=0,whistle=0,low=0,mid=0;
            for(int n=0;n<pcm.Length;n++)
            {
                float t=(float)n/rate;
                float pass=Mathf.SmoothStep(0,1,(t-.18f)/1.24f);
                float fault=Mathf.SmoothStep(0,1,(t-1.8f)/.95f);
                float fall=Mathf.Clamp01((t-2.75f)/1.85f);
                float spin=Mathf.Sin(turn*(3.4f*t+.42f*t*t));
                float vent=.5f+.5f*Mathf.Cos(turn*(3.6f*fall+3.2f*fall*fall));

                // Keep oscillator phases continuous as the turbine loses speed.
                float rpm=150+23*pass-37*pass*pass+3*spin-63*fault;
                float glide=395+116*pass+62*spin-176*fault;
                if(t>=2.75f)
                {
                    float remaining=1-fall;
                    glide=133+755*remaining*remaining+spin*(19+27*remaining);
                }
                motor+=turn*rpm/rate;
                whistle+=turn*glide/rate;
                if(motor>=turn)motor-=turn;
                if(whistle>=turn)whistle-=turn;
                float engine=.104f*Mathf.Sin(motor)+.043f*Mathf.Sin(2*motor+.76f*spin);
                float whirr=Mathf.Sin(whistle)+.19f*Mathf.Sin(2*whistle);
                float sound=(.48f+.52f*pass)*(engine+(.066f+.024f*spin)*whirr);
                sound*=1-.67f*fault;

                // Two pairs of warning chirps. The last one runs out of breath.
                if(t>=1.8f&&t<2.75f)
                {
                    float age=t-1.8f;
                    int beat=(int)(age/.2375f);
                    float u=age-beat*.2375f;
                    float hz=beat%2==0?587.33f:783.99f;
                    float a=turn*hz*u*(1-(beat==3?1.6f:.08f)*u);
                    float hit=Mathf.SmoothStep(0,1,u/.006f)*Mathf.SmoothStep(1,0,(u-.085f)/.12f);
                    sound+=hit*(.169f*Mathf.Sin(a)+.041f*Mathf.Sin(2*a));
                }

                // A high slide whistle and sputtering jets give way to rushing air.
                float noise=2*(float)rng.NextDouble()-1;
                low+=.043f*(noise-low);
                mid+=.38f*(noise-mid);
                float dive=Mathf.SmoothStep(0,1,fall*15);
                float hiss=.036f*pass+dive*(.085f+.23f*vent*vent+.09f*fall);
                sound+=(mid-low)*hiss+low*(.12f*pass+.48f*fall);
                sound+=dive*(.125f-.047f*fall)*whirr;
                float fade=Mathf.SmoothStep(0,1,t/.18f)*Mathf.SmoothStep(0,1,(pcm.Length-1-n)/(.03f*rate));
                pcm[n]=Mathf.Clamp(sound*fade,-.72f,.72f);
            }
            var clip=AudioClip.Create("Saucer flyby",pcm.Length,1,rate,false);
            clip.SetData(pcm,0);
            return clip;
        }

        static AudioClip SaucerCrash()
        {
            const int rate=24000;
            const float turn=2*Mathf.PI;
            var pcm=new float[rate*245/100];
            var rng=new System.Random(847);
            float low=0,mid=0,spring=0;
            for(int n=0;n<pcm.Length;n++)
            {
                float t=(float)n/rate;
                float noise=2*(float)rng.NextDouble()-1;
                low+=.038f*(noise-low);
                mid+=.46f*(noise-mid);
                // Hollow metal shell hitting soft ground.
                float a=turn*(64*t+2.55f*(1-Mathf.Exp(-52*t)));
                float sound=(.42f*Mathf.Sin(a)+.13f*Mathf.Sin(2*a)+.56f*low)*Mathf.Exp(-10*t);
                sound+=.43f*(mid-low)*Mathf.Exp(-24*t);
                sound*=Mathf.Min(1,t*620);

                // A bent spring wobbles back into tune, then a single late ding.
                float u=t-.56f;
                if(u>=0)
                {
                    float wobble=150*Mathf.Exp(-4.6f*u)*Mathf.Sin(turn*6.6f*u);
                    spring+=turn*(236+85*Mathf.Exp(-8*u)+wobble)/rate;
                    if(spring>=turn)spring-=turn;
                    sound+=(.224f*Mathf.Sin(spring)+.075f*Mathf.Sin(2*spring)+.042f*Mathf.Sin(3*spring))
                        *Mathf.Min(1,u*230)*Mathf.Exp(-4.65f*u);
                }
                u=t-1.62f;
                if(u>=0)
                {
                    a=turn*987.77f*u;
                    float ring=.191f*Mathf.Sin(a)+.044f*Mathf.Sin(1.003f*a);
                    float glint=.101f*Mathf.Sin(2.71f*a)+.044f*Mathf.Sin(4.14f*a);
                    sound+=Mathf.Min(1,u*360)*(ring*Mathf.Exp(-5.3f*u)+glint*Mathf.Exp(-21*u));
                }
                pcm[n]=sound*Mathf.SmoothStep(0,1,(pcm.Length-1-n)/(.08f*rate));
            }

            // A few loose fittings tumble in uneven, increasingly short bounces.
            float[] impacts={.057f,.156f,.20f,.312f,.367f,.409f,.48f};
            for(int k=0;k<impacts.Length;k++)
            {
                int start=(int)(rate*impacts[k]);
                float hz=310+630*(float)rng.NextDouble();
                for(int i=0;i<rate/5;i++)
                {
                    float u=(float)i/rate,a=turn*hz*u;
                    float chip=Mathf.Sin(a)+.45f*Mathf.Sin(2.29f*a)+.34f*Mathf.Sin(3.76f*a);
                    pcm[start+i]+=(.129f-.011f*k)*Mathf.Min(1,u*800)*Mathf.Exp(-31*u)*chip;
                }
            }
            for(int i=0;i<pcm.Length;i++)pcm[i]=Mathf.Clamp(pcm[i],-.76f,.76f);
            var clip=AudioClip.Create("Saucer touchdown",pcm.Length,1,rate,false);
            clip.SetData(pcm,0);
            return clip;
        }

        static AudioClip SaucerParcel()
        {
            const int rate=24000;
            const float turn=2*Mathf.PI;
            var pcm=new float[rate/2];
            for(int n=0;n<pcm.Length;n++)
            {
                float t=(float)n/rate;
                float pop=.088f*Mathf.Sin(turn*t*(395+2450*t))*Mathf.Exp(-34*t);
                float a=turn*1318.51f*t;
                float star=(.107f*Mathf.Sin(a)+.042f*Mathf.Sin(2.73f*a))*Mathf.Exp(-12*t);
                float u=Mathf.Max(0,t-.069f);
                float echo=.083f*Mathf.Sin(turn*1567.98f*u)*Mathf.Exp(-13*u)*Mathf.Min(1,u*440);
                pcm[n]=((pop+star)*Mathf.Min(1,t*460)+echo)*Mathf.Clamp01((pcm.Length-1-n)/(.055f*rate));
            }
            var clip=AudioClip.Create("Parcel sparkle",pcm.Length,1,rate,false);
            clip.SetData(pcm,0);
            return clip;
        }
    }
}
