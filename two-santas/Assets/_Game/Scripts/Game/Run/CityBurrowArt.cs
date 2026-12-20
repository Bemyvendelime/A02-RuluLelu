using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        readonly Transform[] burrowStones=new Transform[8],burrowChips=new Transform[8];
        readonly V[] burrowCenters=new V[8];
        BoxCollider burrowLid;
        Transform burrowCover,burrowSeams,burrowDebris;
        static readonly Color PavingStone=new Color32(151,147,133,255);

        void BuildBurrowArt(Transform parent)
        {
            float x=BurrowX,z=BurrowZ;
            BoxCollider Block(V center,V size)
            {
                var box=parent.gameObject.AddComponent<BoxCollider>();
                box.center=center;
                box.size=size;
                return box;
            }
            burrowLid=Block(V.down*.08f,new V(x*2,.16f,z*2));
            Block(V.down*1.08f,new V(x*2,.16f,z*2));
            // Keep the entire rectangular cut clear for the rolling capsule.
            // Only the visible edge curls inwards at the corners.
            for(int sign=-1;sign<=1;sign+=2)
            {
                Block(new V((x+.05f)*sign,-.51f,0),new V(.1f,1,z*2));
                Block(new V(0,-.51f,(z+.05f)*sign),new V(x*2,1,.1f));
            }

            var lip=new Fragments();
            var rock=new Fragments();
            var soil=new Fragments();
            var scree=new Fragments();
            var rng=new System.Random(1261);
            float Range(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            V[] corners={new V(-x,0,-z),new V(-x,0,z),new V(x,0,z),new V(x,0,-z)};
            var outer=new V[24];
            var edge=new V[24];
            var strata=new V[24];
            var foot=new V[24];
            for(int i=0;i<24;i++)
            {
                int side=i/6,k=i%6;
                V a=corners[side],b=corners[(side+1)%4];
                V inward=V.Cross(V.up,(b-a).normalized);
                outer[i]=V.Lerp(a,b,k==0?0:(k+Range(-.28f,.28f))/6);
                edge[i]=k==0?a*Range(.79f,.86f):outer[i]+inward*Range(.025f,.108f);
                strata[i]=V.Lerp(edge[i],outer[i],Range(.12f,.9f))+V.down*Range(.12f,.24f);
                foot[i]=outer[i]*Range(.92f,.98f)+V.down;
            }
            for(int i=0;i<24;i++)
            {
                int j=(i+1)%24;
                lip.Quad(outer[i],outer[j],edge[j],edge[i]);
                lip.Quad(outer[i],outer[i]+V.down*.06f,outer[j]+V.down*.06f,outer[j]);
                rock.Quad(edge[i],edge[j],strata[j],strata[i]);
                soil.Quad(strata[i],strata[j],foot[j],foot[i]);
                soil.Tri(V.down,foot[i],foot[j]);
                var rubble=i%3==0?rock:scree;
                rubble.Chip(foot[i]*.84f+V.down*.17f,Range(.076f,.245f),Range(0,6));
                if(i%2==0)rubble.Chip(foot[i]*.69f+V.down*.32f,Range(.04f,.095f),i);
            }
            lip.Install(this,parent,"Broken paving edge",PavingStone);
            rock.Install(this,parent,"Exposed aggregate",new Color32(120,106,91,255));
            soil.Install(this,parent,"Excavated earth",new Color32(86,69,58,255));
            scree.Install(this,parent,"Loose stone",new Color32(155,134,110,255));
            V pipe=new V(x-.15f,-.53f,0);
            Disk(parent,new Color32(71,99,99,255),pipe-V.forward*z,.19f,z*2);
            for(int side=-1;side<=1;side+=2)
                Disk(parent,Iron,pipe+V.forward*(side*.83f),.25f,.13f);

            burrowCover=ClueRoot(parent,"Fractured flagstone",V.zero);
            burrowSeams=ClueRoot(burrowCover,"Snagged ribbon",V.zero);
            burrowDebris=ClueRoot(burrowCover,"Flying fragments",V.zero);
            var cracks=new Fragments();
            var hub=new V(-.14f,0,.19f);
            V Bend(int n)
            {
                V ray=edge[n*3]-hub;
                return hub+ray*(n%2==0?.44f:.58f)+V.Cross(V.up,ray)*(n%3==0?.09f:-.075f);
            }
            for(int i=0;i<8;i++)
            {
                int next=(i+1)%8;
                V e=edge[3*i],f=edge[3*next],bend=Bend(i);
                V[] rim={hub,bend,e,edge[3*i+1],edge[3*i+2],f,Bend(next)};
                V center=burrowCenters[i]=(hub+bend+rim[3]+rim[4]+Bend(next))*.2f;
                var slab=new Fragments();
                V depth=V.down*Range(.11f,.16f);
                for(int k=0;k<rim.Length;k++)
                {
                    V a=rim[k]-center,b=rim[(k+1)%rim.Length]-center;
                    slab.Tri(V.zero,a,b);
                    slab.Quad(a,a+depth,b+depth,b);
                    slab.Tri(depth,b+depth,a+depth);
                }
                burrowStones[i]=slab.Install(this,burrowCover,"Paving shard",PavingStone).transform;
                var chips=new Fragments();
                chips.Chip(V.zero,Range(.055f,.112f),i);
                chips.Chip(new V(.106f,.12f,.03f),Range(.026f,.062f),i);
                burrowChips[i]=chips.Install(this,burrowDebris,"Splinters",PavingStone).transform;

                // Only a few of the shared fracture lines show before the stone flexes.
                if(i!=1&&i!=3&&i!=4&&i!=6)continue;
                V offset=V.up*.004f;
                V across=V.Cross((e-hub).normalized,V.up)*.012f;
                V kink=V.Lerp(bend,e,.36f)+across*4;
                cracks.Quad(hub+offset-across,hub+offset+across,bend+offset+across,bend+offset-across);
                cracks.Quad(bend+offset-across,bend+offset+across,kink+offset+across*.68f,kink+offset-across*.68f);
                cracks.Tri(kink+offset-across*.68f,kink+offset+across*.68f,V.Lerp(kink,e,.81f)+offset);
                cracks.Tri(bend+offset-across,bend+offset+across,bend+offset+(e-bend)*.28f-across*12);
            }
            cracks.Install(this,burrowSeams,"Hairline cracks",new Color32(81,70,62,255));
            var ribbon=new Fragments();
            V start=hub+V.down*.018f,fold=hub+new V(.083f,.111f,-.027f);
            V tail=hub+new V(.264f,.024f,-.134f),w=V.forward*.062f;
            ribbon.Quad(start-w,start+w,fold+w,fold-w);
            ribbon.Quad(fold-w,fold+w,tail+w,tail-w);
            ribbon.Tri(tail-w,tail,tail-w+V.right*.075f);
            ribbon.Tri(tail,tail+w,tail+w+V.right*.075f);
            ribbon.Install(this,burrowSeams,"Ribbon end",new Color32(193,32,44,255));
            PoseBurrow(-1);
        }

        void PoseBurrow(float age)
        {
            if(!burrowLid)return;
            bool closed=age<0;
            burrowLid.enabled=closed;
            burrowCover.gameObject.SetActive(age<.85f);
            if(age>=.85f)return;
            burrowSeams.gameObject.SetActive(closed);
            burrowDebris.gameObject.SetActive(!closed);
            for(int i=0;i<burrowStones.Length;i++)
            {
                var slab=burrowStones[i];
                V center=burrowCenters[i];
                if(closed)
                {
                    slab.localPosition=center;
                    slab.localRotation=Quaternion.identity;
                    slab.localScale=V.one;
                    continue;
                }

                V dir=center.normalized;
                float t=Mathf.Clamp01((age-.025f*(i%4))/.54f);
                slab.localPosition=center-dir*(.19f*t)+V.up*(.22f*t-1.37f*t*t);
                slab.localRotation=Quaternion.AngleAxis(t*(56+13*(i%3)),V.Cross(dir,V.up));
                slab.localScale=V.one*(.953f*(1-Mathf.SmoothStep(0,1,(t-.45f)/.55f)));

                var chip=burrowChips[i];
                float u=Mathf.Clamp01(age/(.59f+.065f*(i%5)));
                chip.localPosition=center*.61f+dir*(u*.59f)+V.up*(u*(1-u)*(1.61f+.34f*(i%4))-u*u);
                chip.localRotation=Quaternion.AngleAxis(321*u,V.Cross(V.up,dir));
                chip.localScale=V.one*(1-u*u*u);
            }
        }
    }
}
