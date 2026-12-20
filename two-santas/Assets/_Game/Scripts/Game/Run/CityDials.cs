using System.Collections.Generic;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // Identical graduations let the two street balances teach the later instruments.
        // There is enough travel for the right pan even with all the cookies aboard.
        static Quaternion DialAngle(float kg)=>Quaternion.AngleAxis(125-1.25f*kg,V.forward);

        sealed class Dial
        {
            public Transform needle,plate;
            public BoxCollider deck;
            public GameObject low,high,aligned;
            public AudioSource source;
            public AudioClip click;
            public float target;
            float shown,desired,from,elapsed,nextClick;
            int lamp=-1;

            public void ResetCargo(bool loaded)
            {
                from=shown=desired=loaded?target:0;
                elapsed=nextClick=0;
                Set(desired,loaded,false);
            }

            public void Set(float mass,bool latch,bool pressure)
            {
                if(mass!=desired)
                {
                    from=shown;
                    desired=mass;
                    elapsed=0;
                }
                // Damped step response. Keep the mechanical bounce out of the lock test.
                float before=shown;
                elapsed+=Time.fixedDeltaTime;
                float a=elapsed*16;
                shown=elapsed>.46f?desired:desired+(from-desired)*Mathf.Exp(-21*elapsed)*
                    (Mathf.Cos(a)+21f/16*Mathf.Sin(a));
                needle.localRotation=DialAngle(Mathf.Clamp(shown,0,200));

                // A dry ratchet on major divisions, then a closer pair near the red index.
                float step=target>0&&Mathf.Abs(shown-target)<19?5:20;
                if(!latch&&mass>0&&Time.time>=nextClick&&(int)(before/step)!=(int)(shown/step))
                {
                    source.PlayOneShot(click,.38f);
                    nextClick=Time.time+.043f;
                }
                if(target==0)
                {
                    plate.localPosition=V.up*(.065f-.023f*Mathf.Clamp01(shown/145));
                    return;
                }
                bool match=latch||(!pressure&&Mathf.Abs(mass-target)<.001f&&Mathf.Abs(shown-mass)<3);
                int status=mass==0?0:match?2:!pressure&&mass>target?3:1;
                if(status==lamp)return;
                lamp=status;
                low.SetActive(lamp==1);
                aligned.SetActive(lamp==2);
                high.SetActive(lamp==3);
            }
        }

        readonly List<Mesh> dialMeshes=new List<Mesh>();
        Mesh roundCase,divisions;
        AudioClip ratchet;
        GameObject[] cookieSockets;

        void DisposeDials()
        {
            foreach(var mesh in dialMeshes)Destroy(mesh);
            if(ratchet)Destroy(ratchet);
        }

        // Build each static arc as one strip. Local -Z faces the approaching players.
        Mesh DialStrip(string name,float start,float end,bool marks=false,bool cylinder=false)
        {
            var vertices=new List<V>();
            var indices=new List<int>();
            void Quad(V a,V b,V c,V d)
            {
                int n=vertices.Count;
                vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
                indices.Add(n);indices.Add(n+1);indices.Add(n+2);
                if(d==a)return;
                indices.Add(n);indices.Add(n+2);indices.Add(n+3);
            }
            int steps=cylinder?48:marks?41:Mathf.CeilToInt((end-start)/4);
            for(int i=0;i<steps;i++)
            {
                if(cylinder)
                {
                    V a=Quaternion.AngleAxis(-360f*i/steps,V.forward)*V.up*.5f;
                    V b=Quaternion.AngleAxis(-360f*(i+1)/steps,V.forward)*V.up*.5f;
                    Quad(a,a+V.forward,b+V.forward,b);
                    Quad(V.zero,a,b,V.zero);
                    Quad(V.forward,b+V.forward,a+V.forward,V.forward);
                }
                else if(marks)
                {
                    Quaternion r=DialAngle(i*5);
                    V x=r*V.right*(i%4==0?.014f:.008f);
                    V tip=r*V.up*.523f;
                    V foot=r*V.up*(i%4==0?.396f:i%2==0?.44f:.47f);
                    Quad(foot-x,tip-x,tip+x,foot+x);
                }
                else
                {
                    V a=DialAngle(Mathf.Lerp(start,end,i/(float)steps))*V.up;
                    V b=DialAngle(Mathf.Lerp(start,end,(i+1f)/steps))*V.up;
                    Quad(a*.534f,a*.598f,b*.598f,b*.534f);
                }
            }
            var result=new Mesh{name=name};
            result.SetVertices(vertices);
            result.SetTriangles(indices,0);
            result.RecalculateNormals();
            dialMeshes.Add(result);
            return result;
        }

        static AudioClip Ratchet()
        {
            const int rate=22050;
            var samples=new float[rate/25];
            for(int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate,w=t*Mathf.PI*2;
                samples[i]=.5f*Mathf.Exp(-164*t)*(Mathf.Sin(w*890)+.6f*Mathf.Sin(w*2183)+.39f*Mathf.Sin(w*3797));
            }
            var clip=AudioClip.Create("Scale ratchet",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        void BootPrints(Transform plate,Color ink,bool large)
        {
            float y=large?.017f:.72f;
            float s=large?1.82f:1,h=large?.012f:.156f;
            for(int side=-1;side<=1;side+=2)
            {
                float x=.135f*side*s;
                Bar(plate,ink,new V(x,y,.035f*s),new V(.135f*s,h,.196f*s)).Rotate(0,side*8,0);
                Bar(plate,ink,new V(x*1.09f,y,.132f*s),new V(.102f*s,h,.045f*s)).Rotate(0,side*8,0);
                Bar(plate,ink,new V(x*.88f,y,-.136f*s),new V(.115f*s,h,.083f*s)).Rotate(0,side*8,0);
            }
        }

        // Use a small emissive contribution on the face so the street's shadowed side
        // stays readable. These pigments are unique to the dial in Palette's color cache.
        static void Backlight(Transform part,float strength)
        {
            var mat=part.GetComponent<Renderer>().sharedMaterial;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",mat.color*strength);
        }
        Transform Disk(Transform parent,Color color,V at,float width,float depth)
            =>map.Art.Part(parent,"Bezel",roundCase,color,at,new V(width,width,depth));

        // Reserve one visual layer per dial so a close-up can be hidden
        // for one camera without taking away the other player's clue.
        readonly List<Transform> dialFaces=new List<Transform>(5);
        const int DialLayer=10;
        int VisibleDials(V eye,V pivot)
        {
            var segment=pivot-eye;
            float length=segment.sqrMagnitude;
            int mask=~0;
            if(length<.01f)return mask;
            for(int i=0;i<dialFaces.Count;i++)
            {
                V offset=dialFaces[i].position-eye;
                float t=V.Dot(offset,segment)/length;
                if(t>=-.06f&&t<.94f&&(offset-segment*t).sqrMagnitude<.95f)
                    mask&=~(1<<(DialLayer+i));
            }
            return mask;
        }

        void MountDial(Transform root,Dial dial,int side,Color tint,float target,bool pressure)
        {
            if(!roundCase)
            {
                roundCase=DialStrip("Turned steel",0,0,cylinder:true);
                divisions=DialStrip("Etched marks",0,200,marks:true);
                ratchet=Ratchet();
            }
            dial.source=music;
            dial.click=ratchet;
            dial.target=target;
            float x=side*(pressure?1.62f:target>0?1.24f:1.16f);
            var post=Bar(root,Iron,new V(x,.93f,1.02f),new V(.14f,1.86f,.15f));
            Bar(root,Steel,new V(x,.13f,1.02f),new V(.29f,.26f,.28f));
            Bar(root,tint,new V(x,.28f,1.02f),new V(.17f,.07f,.18f));
            var face=new GameObject("Spring balance").transform;
            face.SetParent(root,false);
            face.localPosition=new V(x,pressure?1.88f:1.86f,1.02f);
            face.localRotation=Quaternion.Euler(10,side*13,0);
            var black=new Color32(21,32,43,255);
            var aqua=new Color32(53,173,218,255);
            var stop=new Color32(236,40,44,255);
            var ready=new Color32(45,226,132,255);
            var amber=new Color32(255,119,49,255);
            Disk(face,Iron,V.back*.085f,1.50f,.27f);
            Disk(face,tint,V.back*.110f,1.453f,.042f);
            Disk(face,black,V.back*.127f,1.323f,.034f);
            Backlight(Disk(face,new Color32(255,252,227,255),V.back*.138f,1.255f,.026f),.46f);
            map.Art.Part(face,"Tick marks",divisions,black,V.back*.147f,V.one);
            void Band(float from,float to,Color color)
            {
                var strip=DialStrip("Enamel band",from,to);
                Backlight(map.Art.Part(face,"Inlay",strip,color,V.back*.146f,V.one),.34f);
            }
            if(target>0)
            {
                Band(0,target-3,aqua);
                Band(target-3,pressure?200:target+3,ready);
                if(!pressure)Band(target+3,200,amber);
                var index=DialAngle(target);
                var mark=Bar(face,stop,index*V.up*.495f+V.back*.158f,new V(.057f,.405f,.019f));
                mark.localRotation=index;
                Backlight(mark,.62f);
                var tab=Bar(face,stop,index*V.up*.665f+V.back*.162f,new V(.14f,.113f,.026f));
                tab.localRotation=index;
                var led=V.down*.391f;
                Disk(face,black,led+V.back*.154f,.245f,.02f);
                GameObject Lamp(Color c)
                {
                    var lamp=Disk(face,c,led+V.back*.162f,.191f,.012f);
                    Backlight(lamp,.72f);
                    return lamp.gameObject;
                }
                dial.low=Lamp(aqua);
                dial.high=Lamp(amber);
                dial.aligned=Lamp(ready);
                var light=dial.aligned.transform;
                Bar(light,black,new V(-.16f,-.049f,-.4f),new V(.12f,.32f,.6f)).Rotate(0,0,42);
                Bar(light,black,new V(.09f,.038f,-.4f),new V(.12f,.54f,.6f)).Rotate(0,0,-36);
            }
            else
            {
                Band(0,200,new Color32(124,148,162,255));
                map.Art.Part(face,"Counterweight seal",map.Art.Star,tint,new V(0,-.398f,-.16f),new V(.264f,.264f,.09f));
            }
            for(int i=0;i<4;i++)
                Disk(face,Silver,Quaternion.AngleAxis(i*90+45,V.forward)*V.up*.692f+V.back*.128f,.053f,.023f);
            var hand=dial.needle=new GameObject("Pointer").transform;
            hand.SetParent(face,false);
            hand.localPosition=V.back*.184f;
            Bar(hand,black,V.up*.131f,new V(.047f,.604f,.026f));
            map.Art.Part(hand,"Tip",map.Art.Cone,black,V.up*.397f,new V(.079f,.188f,.031f));
            Disk(hand,black,V.down*.158f+V.back*.01f,.102f,.025f);
            Disk(face,black,V.back*.205f,.193f,.036f);
            Disk(face,Brass,V.back*.225f,.126f,.029f);
            Disk(face,Enamel,V.back*.231f,.058f,.01f);
            dial.Set(0,false,pressure);
            if(target>0&&!pressure&&side>0)CookieRack(face);
            int layer=DialLayer+dialFaces.Count;
            dialFaces.Add(face);
            post.gameObject.layer=layer;
            foreach(var renderer in face.GetComponentsInChildren<Renderer>(true))
                renderer.gameObject.layer=layer;
        }

        void CookieRack(Transform face)
        {
            cookieSockets=new GameObject[CookieTotal];
            float width=.227f*CookieTotal+.092f;
            Bar(face,Iron,new V(0,-.904f,0),new V(width,.31f,.162f));
            Bar(face,Brass,new V(0,-.904f,-.086f),new V(width-.033f,.275f,.028f));
            for(int k=0;k<CookieTotal;k++)
            {
                V seat=new V((k-(CookieTotal-1)*.5f)*.227f,-.904f,-.124f);
                Disk(face,Iron,seat,.212f,.033f);
                var snack=Disk(face,new Color32(255,187,84,255),seat+V.back*.022f,.173f,.029f);
                cookieSockets[k]=snack.gameObject;
                for(int i=0;i<3;i++)
                {
                    var pos=Quaternion.AngleAxis(i*120+k*41,V.forward)*V.up*.231f+V.back*.2f;
                    Disk(snack,new Color32(82,38,35,255),pos,.205f,.3f);
                }
            }
        }
        void UpdateCargoDials(bool snap)
        {
            int filled=CookieCount;
            for(int k=0;k<cookieSockets.Length;k++)
            {
                bool collected=k<filled;
                if(cookieSockets[k].activeSelf!=collected)cookieSockets[k].SetActive(collected);
            }
            // WeighTeam drives the live pairs. A retry may return to an earlier
            // district where the weighing routine no longer runs to settle a needle.
            if(snap)foreach(var dial in weighScales)dial.ResetCargo(CargoLoaded);
        }
    }
}
