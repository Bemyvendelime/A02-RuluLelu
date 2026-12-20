using UnityEngine;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        Transform BuildCrashSite(Transform parent)
        {
            var site=ClueRoot(parent,"Saucer landing scar",V.zero);
            var soot=new Fragments();
            var soil=new Fragments();
            var tar=new Fragments();
            var stone=new Fragments();
            var metal=new Fragments();
            var ribbon=new Fragments();
            var rng=new System.Random(25012);
            float Pick(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());

            // The starboard rim touched first. The two thin scratches broaden
            // into ruts with a low, torn lip of road on either side.
            for(int side=-1;side<=1;side+=2)
            {
                float start=side>0?-6.79f:-5.86f;
                V Center(float t)=>new V(side*1.48f-.48f*(1-t)*(1-t),.014f,Mathf.Lerp(start,.55f,t));
                V a=Center(0);
                float width=.012f;
                for(int i=1;i<=15;i++)
                {
                    float t=i/15f;
                    V b=Center(t)+V.right*Pick(-.047f,.047f);
                    float next=(side>0?.48f:.33f)*Mathf.Sqrt(t)*Pick(.73f,1.16f);
                    V u=V.right*width,v=V.right*next;
                    soot.Quad(a-u,b-v,b+v,a+u);
                    if(i>2)
                    {
                        V lift=V.up*.006f;
                        soil.Quad(a-u*.41f+lift,b-v*.48f+lift,b+v*.38f+lift,a+u*.29f+lift);
                        for(int edge=-1;edge<=1;edge+=2)
                        {
                            V outer=V.right*edge;
                            V p=a+u*edge,q=b+v*edge;
                            V crest=V.Lerp(p,q,.6f)+V.up*next*Pick(.15f,.44f);
                            V l=p+outer*.12f,r=q+outer*.12f;
                            if(edge<0){(p,q)=(q,p);(l,r)=(r,l);}
                            tar.Tri(p,q,crest);
                            soil.Tri(q,r,crest);
                            soil.Tri(r,l,crest);
                            tar.Tri(l,p,crest);
                        }
                    }
                    if(i!=4&&i!=9&&i!=10&&i!=14)
                    {
                        V streak=V.right*(side*.63f);
                        V scratch=V.right*Pick(.012f,.046f);
                        soot.Tri(a+streak,b+streak-scratch,b+streak+scratch);
                    }
                    if(i>1)
                    {
                        V chip=b+V.right*side*Pick(.44f,.94f)-V.up*.014f;
                        (i%3==0?stone:tar).Chip(chip,Pick(.045f,.175f),Pick(0,6));
                    }
                    a=b;width=next;
                }
            }

            // Displaced soil piles up along the low quadrant of the disc.
            // Slabs tilt inward off their intact edge, exposing pale aggregate.
            V inner=V.zero,ridge=V.zero,toe=V.zero;
            const int slices=17;
            for(int i=0;i<=slices;i++)
            {
                float t=i/(float)slices;
                float angle=Mathf.Lerp(-54,107,t)*Mathf.Deg2Rad;
                V radial=new V(Mathf.Sin(angle),0,Mathf.Cos(angle));
                float bulge=Mathf.Sin(t*Mathf.PI);
                V lip=radial*Pick(2.63f,2.88f)+V.up*(bulge*Pick(.27f,.56f));
                V foot=radial*Pick(3.12f,3.35f);
                V heel=radial*1.88f;
                V along=V.Cross(V.up,radial);
                if(i>0)
                {
                    V charred=V.up*.011f;
                    soot.Tri(charred+V.back*.8f,inner*1.2f+charred,heel*1.2f+charred);
                    soil.Quad(inner,ridge,lip,heel);
                    soil.Quad(ridge,toe,foot,lip);
                    if(i%4!=1)
                    {
                        V left=V.Lerp(ridge,lip,.07f)+V.up*Pick(.04f,.17f);
                        V right=V.Lerp(ridge,lip,.84f)+V.up*Pick(.07f,.22f);
                        V end=V.Lerp(toe,foot,.98f)+V.up*.034f;
                        V start=V.Lerp(toe,foot,.14f)+V.up*.048f;
                        V cut=V.Lerp(left,start,.46f)-along*.063f;
                        V depth=V.down*.135f;
                        tar.Quad(cut,start,end,right);
                        tar.Tri(cut,right,left);
                        stone.Quad(cut,left,left+depth,cut+depth);
                        stone.Quad(left,right,right+depth,left+depth);
                        stone.Quad(right,end,end+depth,right+depth);
                        stone.Quad(end,start,start+depth,end+depth);
                        stone.Quad(start,cut,cut+depth,start+depth);
                    }
                }
                for(int j=0;j<3;j++)
                {
                    float radius=Pick(.048f,.194f);
                    V p=radial*Pick(3.04f,3.24f)+along*Pick(-.19f,.19f);
                    (j==0?stone:j==1?tar:soil).Chip(p,radius,Pick(0,6));
                }
                inner=heel;ridge=lip;toe=foot;
            }

            // A folded strip of trim snagged a torn, forked ribbon on the way in.
            V joint=new V(2.81f,.054f,-2.12f);
            metal.Beam(new V(2.46f,.065f,-2.42f),joint,.165f,.092f);
            metal.Beam(joint,new V(3.03f,.32f,-1.93f),.16f,.075f);
            V fold=new V(2.28f,.14f,-2.75f);
            V tailEdge=V.right*.123f;
            V endTail=new V(2.56f,.024f,-3.34f);
            V notch=V.Lerp(endTail,fold,.29f)-V.up*.032f;
            void Silk(V a,V b,V c,V d)
            {
                ribbon.Quad(a,b,c,d);
                ribbon.Quad(d,c,b,a);
            }
            Silk(joint-tailEdge,joint+tailEdge,fold+tailEdge,fold-tailEdge);
            Silk(fold-tailEdge,fold+tailEdge,endTail+tailEdge,notch);
            ribbon.Tri(fold-tailEdge,notch,endTail-tailEdge);
            ribbon.Tri(endTail-tailEdge,notch,fold-tailEdge);

            soot.Install(this,site,"Scorched tracks",new Color32(32,29,32,255));
            soil.Install(this,site,"Churned earth",new Color32(135,83,53,255));
            tar.Install(this,site,"Buckled asphalt",new Color32(67,65,64,255));
            stone.Install(this,site,"Split roadbed",new Color32(155,149,136,255));
            metal.Install(this,site,"Torn trim",Silver);
            ribbon.Install(this,site,"Ribbon tail",Palette.Red);
            return site;
        }
    }
}
