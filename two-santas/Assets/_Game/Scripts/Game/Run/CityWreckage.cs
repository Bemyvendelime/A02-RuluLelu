using System.Collections.Generic;
using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        Transform roadScars,tornSteel;

        // Group the small, flat-shaded pieces by material. None take part in
        // collision queries, and no individual stone needs its own renderer.
        sealed class Fragments
        {
            readonly List<V> points=new();
            public void Tri(V a,V b,V c)
            {
                points.Add(a);points.Add(b);points.Add(c);
            }
            public void Quad(V a,V b,V c,V d)
            {
                Tri(a,b,c);Tri(a,c,d);
            }
            public void Beam(V a,V b,float width,float depth)
            {
                V axis=(b-a).normalized;
                V u=V.Cross(V.up,axis).normalized*width*.5f;
                V v=V.Cross(axis,u).normalized*depth*.5f;
                Quad(a-u-v,a-u+v,a+u+v,a+u-v);
                Quad(b-u-v,b+u-v,b+u+v,b-u+v);
                Quad(a+u-v,a+u+v,b+u+v,b+u-v);
                Quad(a-u-v,b-u-v,b-u+v,a-u+v);
                Quad(a-u+v,b-u+v,b+u+v,a+u+v);
                Quad(a-u-v,a+u-v,b+u-v,b-u-v);
            }
            public void Chip(V p,float radius,float phase)
            {
                V Ridge(int i,float scale)
                {
                    float a=phase+i*Mathf.PI*.4f;
                    return p+new V(Mathf.Sin(a),0,.7f*Mathf.Cos(a))*
                        (radius*scale*(i%2==0?1:.78f));
                }
                V Peak(int i)=>Ridge(i,.64f)+V.up*radius*(.34f+.29f*Mathf.Sin(i+phase));
                for(int i=0;i<5;i++)
                {
                    int next=(i+1)%5;
                    Quad(Ridge(i,1),Ridge(next,1),Peak(next),Peak(i));
                    Tri(Peak(i),Peak(next),p+V.up*(radius*.66f));
                }
            }
            public Renderer Install(SnowRun run,Transform parent,string name,Color color)
            {
                int[] indices=new int[points.Count];
                for(int i=0;i<indices.Length;i++)indices[i]=i;
                var mesh=new Mesh{name=name};
                mesh.SetVertices(points);
                mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();
                run.dialMeshes.Add(mesh);
                return run.map.Art.Part(parent,name,mesh,color,V.zero,V.one).GetComponent<Renderer>();
            }
        }

        void BuildWreckage()
        {
            roadScars=Fixture("Shattered pavement",Breach);
            roadScars.rotation=Quaternion.LookRotation(Forward);
            tornSteel=ClueRoot(roadScars,"Torn reinforcement",V.zero);
            var cracks=new Fragments();
            var concrete=new Fragments();
            var tar=new Fragments();
            var bars=new Fragments();
            var rust=new Fragments();
            var parapet=new Fragments();
            var rng=new System.Random(7169);
            float Pick(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            for(int end=0;end<2;end++)
            {
                bool far=end==1;
                V gap=far?V.back:V.forward;
                V Edge(float x,float y)=>new V(x,y,FractureZ(x,far));
                V Inland(V p,float margin)
                {
                    float edge=FractureZ(p.x,far);
                    p.z=far?Mathf.Max(p.z,edge+margin):Mathf.Min(p.z,edge-margin);
                    return p;
                }
                // Anchor each broken rod inside the concrete, then bend it
                // independently at the point where its surrounding slab tore off.
                for(int k=0;k<19;k++)
                {
                    float x=-4.5f+k*.5f+Pick(-.12f,.12f);
                    V a=Edge(x,Pick(-.46f,-.17f));
                    V b=a+gap*Pick(.19f,.65f)+V.down*Pick(.01f,.15f);
                    V tip=b+gap*Pick(.08f,.58f)+V.down*Pick(.12f,.92f)+V.right*Pick(-.19f,.19f);
                    var rod=k%3==1?bars:rust;
                    float thickness=Pick(.049f,.082f);
                    rod.Beam(a-gap*.24f,b,thickness,thickness);
                    rod.Beam(b-(tip-b).normalized*.03f,tip,thickness,thickness);
                    if(k%4==1)bars.Beam(b-gap*.13f,b+gap*.04f+V.right*.54f,.047f,.047f);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    V outward=V.right*side;
                    V start=Edge(side*4.69f,.604f)-gap*.14f;
                    V snap=start+gap*Pick(.62f,1.12f)+outward*Pick(.12f,.37f)-V.up*Pick(.09f,.52f);
                    parapet.Beam(start,snap,.46f,.376f);
                    parapet.Beam(start+V.up*.12f,snap+V.up*.12f+gap*.1f,.497f,.096f);
                    bars.Beam(snap-gap*.17f,snap+outward*.15f+gap*.31f-V.up*.22f,.077f,.08f);
                    rust.Beam(snap-gap*.17f+V.up*.09f,snap+gap*.39f+V.up*.045f,.063f,.063f);

                    for(int group=0;group<3;group++)
                    {
                        float hub=Pick(2.28f,3.47f);
                        float inset=.38f+group*1.04f;
                        for(int k=0;k<9;k++)
                        {
                            float r=k==0?Pick(.21f,.37f):Pick(.044f,.181f);
                            float clearance=side>0?1.95f:far?3.18f:2.94f;
                            float x=side*Mathf.Clamp(hub+Pick(-.64f,.64f),clearance+r,3.91f-r);
                            V p=Edge(x,-.008f)-gap*Mathf.Max(r*1.8f,inset+Pick(-.42f,.56f));
                            (k%3==1?concrete:tar).Chip(p,r,Pick(0,6.28f));
                        }
                    }
                    for(int k=0;k<3;k++)
                    {
                        float x=side*(.58f+k*1.23f+Pick(-.25f,.28f));
                        float width=Pick(.037f,.071f);
                        V p=Edge(x,.012f)-gap*width;
                        for(int n=0;n<5;n++)
                        {
                            V q=p-gap*Pick(.22f,.58f)+outward*Pick(-.43f,.43f);
                            q.x=Mathf.Clamp(q.x,-3.8f,3.8f);
                            q=Inland(q,.12f);
                            V w=V.right*width*(far?-1:1);
                            cracks.Quad(p-w,p+w,q+w*.69f,q-w*.69f);
                            if(n==1||n==3)
                                cracks.Tri(q-w*.6f,q+w*.6f,Inland(q+outward*Pick(.26f,.56f)-gap*.21f,.07f));
                            p=q;
                            width*=.69f;
                        }
                    }
                }
            }
            cracks.Install(this,roadScars,"Stress cracks",new Color32(30,28,30,255));
            concrete.Install(this,roadScars,"Spalled concrete",new Color32(155,149,136,255));
            tar.Install(this,roadScars,"Asphalt shards",new Color32(67,65,64,255));
            bars.Install(this,tornSteel,"Broken ties",new Color32(59,54,51,255));
            rust.Install(this,tornSteel,"Bent rebar",new Color32(153,74,41,255));
            parapet.Install(this,tornSteel,"Snapped rails",new Color32(184,54,38,255));
            ShowWreckage(0,false);
        }

        void ShowWreckage(float fall,bool joined)
        {
            if(!roadScars)return;
            roadScars.gameObject.SetActive(fall>0);
            tornSteel.gameObject.SetActive(!joined);
        }
    }
}
