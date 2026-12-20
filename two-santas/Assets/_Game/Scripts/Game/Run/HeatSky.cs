using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // Keep the island's sky asset intact. Only the bridge borrows the scene's daylight.
        Light heatLight;
        Color daylight, normalFog, normalHorizon;
        float daylightPower, normalFogStart, normalFogEnd;
        Material normalSky, heatSky, sunPaint;
        AudioSource siren;
        Mesh solarDisc;

        void BeginHeatSky()
        {
            heatLight=RenderSettings.sun;
            daylight=heatLight.color;
            daylightPower=heatLight.intensity;
            normalHorizon=RenderSettings.ambientEquatorColor;
            normalFog=RenderSettings.fogColor;
            normalFogStart=RenderSettings.fogStartDistance;
            normalFogEnd=RenderSettings.fogEndDistance;
            normalSky=RenderSettings.skybox;

            if(!solarDisc)
            {
                solarDisc=MakeSunDisc();
                sunPaint=new Material(Shader.Find("Sprites/Default")) {name="Sun over the strait"};
                siren=gameObject.AddComponent<AudioSource>();
                siren.playOnAwake=false;
                siren.clip=HeatWarning();
                if(normalSky && normalSky.HasProperty("_SkyTint") && normalSky.HasProperty("_SunSize"))
                {
                    heatSky=new Material(normalSky);
                    // Replace the procedural sky's previous disk with the one rising behind the hills.
                    heatSky.SetFloat("_SunSize",.0001f);
                }
            }
            if(heatSky)RenderSettings.skybox=heatSky;
            if(HeatSeconds<.5f)siren.Play();
        }

        void UpdateHeatSky()
        {
            if(!HeatActive || !Playing)
            {
                if(heatLight)ResetHeatSky();
                return;
            }
            if(!heatLight)BeginHeatSky();
            float t=Mathf.Clamp01(HeatSeconds/3f);
            float warmth=Mathf.SmoothStep(0,1,t);
            heatLight.color=Color.Lerp(daylight,new Color(1,.78f,.54f),warmth);
            heatLight.intensity=daylightPower*(1+.13f*warmth);
            RenderSettings.ambientEquatorColor=Color.Lerp(normalHorizon,new Color(.52f,.39f,.48f),warmth);
            RenderSettings.fogColor=Color.Lerp(normalFog,new Color(1,.76f,.48f),warmth);
            RenderSettings.fogStartDistance=Mathf.Lerp(normalFogStart,54,warmth);
            RenderSettings.fogEndDistance=Mathf.Lerp(normalFogEnd,336,warmth);
            if(heatSky)
            {
                heatSky.SetColor("_SkyTint",Color.Lerp(normalSky.GetColor("_SkyTint"),new Color(.59f,.43f,.34f),warmth));
                heatSky.SetFloat("_Exposure",normalSky.GetFloat("_Exposure")*(1-.12f*warmth));
            }

            // Constant angular size for both cameras, depth-tested behind the bridge and mountains.
            float altitude=Mathf.Lerp(-3,12,1-(1-t)*(1-t));
            var facing=Quaternion.Euler(-altitude,-21f,0);
            var spin=Quaternion.AngleAxis(HeatSeconds*2.2f,V.forward);
            foreach(var view in cams)
            {
                if(!view || !view.enabled)continue;
                V centre=view.transform.position+facing*V.forward*420;
                var pose=Matrix4x4.TRS(centre,facing*spin,V.one*30);
                Graphics.DrawMesh(solarDisc,pose,sunPaint,0,view,0,null,ShadowCastingMode.Off,false);
            }
        }

        void ResetHeatSky()
        {
            if(!heatLight)return;
            if(siren)siren.Stop();
            heatLight.color=daylight;
            heatLight.intensity=daylightPower;
            RenderSettings.ambientEquatorColor=normalHorizon;
            RenderSettings.fogColor=normalFog;
            RenderSettings.fogStartDistance=normalFogStart;
            RenderSettings.fogEndDistance=normalFogEnd;
            RenderSettings.skybox=normalSky;
            heatLight=null;
        }

        void DisposeHeatSky()
        {
            ResetHeatSky();
            if(heatSky)Destroy(heatSky);
            if(sunPaint)Destroy(sunPaint);
            if(solarDisc)Destroy(solarDisc);
            if(siren)
            {
                Destroy(siren.clip);
                Destroy(siren);
            }
        }

        // Transparent, vertex-coloured rings keep the glow, alternating rays and rim in one draw.
        static Mesh MakeSunDisc()
        {
            const int sides=24;
            var vertices=new List<V>();
            var colors=new List<Color>();
            var indices=new List<int>();
            int Add(float radius,float angle,Color tint)
            {
                vertices.Add(new V(Mathf.Cos(angle),Mathf.Sin(angle),0)*radius);
                colors.Add(QualitySettings.activeColorSpace==ColorSpace.Linear?tint.linear:tint);
                return vertices.Count-1;
            }
            void Ring(float radius,Color tint)
            {
                int first=vertices.Count;
                for(int i=0;i<sides;i++)
                {
                    Add(radius,i*2*Mathf.PI/sides,tint);
                    int a=first+i,b=first+(i+1)%sides;
                    if(first==1)
                    {
                        indices.Add(0);indices.Add(b);indices.Add(a);
                    }
                    else
                    {
                        indices.Add(a-sides);indices.Add(b);indices.Add(a);
                        indices.Add(a-sides);indices.Add(b-sides);indices.Add(b);
                    }
                }
            }
            Add(0,0,new Color(1,1,.95f));
            Ring(.84f,new Color(1,.99f,.64f));
            Ring(.94f,new Color(1,.89f,.28f));
            Ring(1,new Color(1,.64f,.09f));
            Ring(1.02f,new Color(1,.57f,.04f,.88f));
            Ring(1.38f,new Color(1,.74f,.18f,.5f));
            Ring(2.25f,new Color(1,.63f,.18f,.22f));
            Ring(4.8f,new Color(1,.55f,.12f,0));
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI/8;
                var baseColor=new Color(1,.87f,.36f,.95f);
                indices.Add(Add(1.1f,a-.091f,baseColor));
                indices.Add(Add(1.1f,a+.091f,baseColor));
                indices.Add(Add(i%2==0?1.78f:1.46f,a,new Color(1,.67f,.16f,.35f)));
            }
            var mesh=new Mesh {name="Solar corona"};
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetTriangles(indices,0);
            return mesh;
        }

        static AudioClip HeatWarning()
        {
            const int rate=22050;
            var samples=new float[rate*3];
            float phase=0;
            for(int i=0;i<samples.Length;i++)
            {
                // Three rising calls with a quiet tail. The last pulse ends before weight starts falling.
                float t=(i%rate)/(float)rate;
                float envelope=Mathf.SmoothStep(0,1,t/.045f)*Mathf.SmoothStep(1,0,(t-.42f)/.38f);
                phase+=2*Mathf.PI*Mathf.SmoothStep(460,775,t/.48f)/rate;
                samples[i]=envelope*(.16f*Mathf.Sin(phase)+.041f*Mathf.Sin(phase*2));
            }
            var clip=AudioClip.Create("Heat advisory",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }
    }
}
