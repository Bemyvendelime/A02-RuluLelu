using UnityEngine;
using static TwoSantas.Game.CityRoute;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        AudioSource winterTheme,heatTheme;
        AudioClip tossSound,catchSound,biteSound,rollSound,landSound,cheerSound;
        AudioClip clickSound,deniedSound,confirmSound,latchSound,wrapSound,clearSound;
        readonly bool[] rollingSoundActive=new bool[2];
        readonly float[] landingSpeed=new float[2],nextRollSound=new float[2];

        static AudioClip CityClip(string path)
        {
            var clip=Resources.Load<AudioClip>("Audio/"+path);
            if(!clip)Debug.LogError("Missing city audio "+path);
            return clip;
        }

        AudioSource Theme(string name)
        {
            var source=gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.loop=true;
            source.volume=0;
            source.clip=CityClip("Music/"+name);
            return source;
        }

        void BuildCityAudio()
        {
            winterTheme=Theme("Wintery_loop");
            heatTheme=Theme("Christmas_synths");
            tossSound=CityClip("SFX/01_toss");
            catchSound=CityClip("SFX/02_catch");
            biteSound=CityClip("SFX/03_bite");
            rollSound=CityClip("SFX/09_roll");
            landSound=CityClip("SFX/10_land");
            cheerSound=CityClip("SFX/11_cheer");
            clickSound=CityClip("SFX/12_point");
            deniedSound=CityClip("SFX/13_no");
            confirmSound=CityClip("SFX/14_yes");
            latchSound=CityClip("SFX/15_scale");
            wrapSound=CityClip("SFX/18_gift");
            clearSound=CityClip("SFX/20_clear");
        }

        void PlayCitySound(AudioClip effect,float volume)
        {
            if(!effect)return;
            music.PlayOneShot(effect,volume);
            if(tour)Debug.Log($"City cue {effect.name} frame {Time.frameCount}");
        }

        // The synth track is mastered much louder. Leave space for the warning siren
        // and for the hollow footstep that reveals the plaza puzzle.
        void MixCityAudio()
        {
            bool rush=Stage==HotBridge&&!FrontEnd&&!Cutscene;
            float winter=FrontEnd?(FrontEnd.State==OpeningMenu.ScreenState.Story?0:.21f):
                won?.12f:Cutscene||starved>=0?.03f:rush?0:Stage==FountainStage?.055f:.125f;
            float heat=rush?(HeatSeconds<WarningSeconds?.017f:.062f):0;
            float attenuation=stageMenu?.24f:1;
            FadeTheme(winterTheme,winter*attenuation,.25f);
            FadeTheme(heatTheme,heat*attenuation,.081f);
        }

        void FadeTheme(AudioSource source,float target,float speed)
        {
            if(!source.clip)return;
            if(target>0&&source.volume==0)
            {
                source.Play();
                if(tour)Debug.Log($"City theme {source.clip.name}");
            }
            source.volume=Mathf.MoveTowards(source.volume,target,speed*Time.unscaledDeltaTime);
            if(target==0&&source.volume==0&&source.isPlaying)source.Stop();
        }

        void StepMotionAudio()
        {
            for(int i=0;i<2;i++)
            {
                var actor=actors[i];
                float volume=i==focus?1:.55f;
                bool rolling=actor.RollSpeed>2.3f;
                if(rolling&&!rollingSoundActive[i]&&Time.time>=nextRollSound[i])
                {
                    PlayCitySound(rollSound,.46f*volume);
                    nextRollSound[i]=Time.time+.72f;
                }
                rollingSoundActive[i]=rolling;
                float speed=-actor.Body.linearVelocity.y;
                landingSpeed[i]=Mathf.Max(speed,landingSpeed[i]);
                if(speed>1)continue;
                float fallSpeed=landingSpeed[i];
                landingSpeed[i]=0;
                if(fallSpeed<4||!Standing(i)||Stage==FountainStage&&OverOpening(actor.Feet))continue;
                PlayCitySound(landSound,volume*Mathf.Lerp(.32f,.83f,Mathf.InverseLerp(4,11,fallSpeed)));
            }
        }
    }
}
