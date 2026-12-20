using UnityEngine;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        static AudioClip HollowStep()
        {
            const int rate=24000;
            const float turn=2*Mathf.PI;
            var pcm=new float[rate*62/100];
            var rng=new System.Random(244);
            float low=0,mid=0,peak=0;
            for(int n=0;n<pcm.Length;n++)
            {
                float t=(float)n/rate;
                float noise=2*(float)rng.NextDouble()-1;
                low+=.06f*(noise-low);
                mid+=.47f*(noise-mid);

                // A short gritty contact excites the slab and the air below it.
                float phase=turn*(93*t+1.04f*(1-Mathf.Exp(-64*t)));
                float sound=(.38f*Mathf.Sin(phase)+.39f*low)*Mathf.Exp(-11*t);
                sound+=.23f*Mathf.Sin(turn*173*t)*Mathf.Exp(-17*t);
                sound+=.15f*Mathf.Sin(turn*312*t)*Mathf.Exp(-36*t);
                sound+=.56f*(mid-low)*Mathf.Exp(-52*t);
                sound*=Mathf.Min(1,660*t);

                // A drop hits water out of sight, followed by two small chips.
                float u=t-.162f;
                if(u>0)
                {
                    float bubble=turn*(1020*u-7.8f*(1-Mathf.Exp(-54*u)));
                    sound+=.095f*Mathf.Sin(bubble)*Mathf.Exp(-47*u)*Mathf.Min(1,550*u);
                }
                float chipA=Mathf.Max(0,t-.209f),chipB=Mathf.Max(0,t-.284f);
                sound+=(mid-low)*(.17f*chipA*310*Mathf.Exp(-116*chipA)
                    +.11f*chipB*345*Mathf.Exp(-128*chipB));

                // Uneven reflections keep this distinct from a success chime.
                if(n>=984)sound+=.19f*pcm[n-984];
                if(n>=1632)sound-=.14f*pcm[n-1632];
                pcm[n]=sound*Mathf.SmoothStep(0,1,(pcm.Length-1-n)/(.08f*rate));
                peak=Mathf.Max(peak,Mathf.Abs(pcm[n]));
            }
            float gain=.45f/Mathf.Max(.001f,peak);
            for(int n=0;n<pcm.Length;n++)pcm[n]*=gain;
            var clip=AudioClip.Create("Hollow paving",pcm.Length,1,rate,false);
            clip.SetData(pcm,0);
            return clip;
        }
    }
}
