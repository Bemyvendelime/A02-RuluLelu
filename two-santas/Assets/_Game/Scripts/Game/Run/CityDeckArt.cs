using UnityEngine;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // The sections have the same lifting point, edge keys and running surface.
        // Group small parts by finish so each complete section moves as five meshes.
        void BuildPanelArt(Transform panel,int index)
        {
            var frame=new Fragments();
            var plate=new Fragments();
            var steel=new Fragments();
            var paint=new Fragments();
            var enamel=new Fragments();

            // The flanges are continuous. Recess the web between the square ribs.
            const float end=2.25f;
            frame.Beam(new V(0,-.23f,-end),new V(0,-.23f,end),4.25f,.34f);
            plate.Beam(new V(0,-.43f,-end),new V(0,-.43f,end),4.58f,.06f);
            plate.Beam(new V(0,-.043f,-end),new V(0,-.043f,end),4.6f,.086f);
            for(int s=-1;s<=1;s+=2)
            {
                float x=2.19f*s;
                for(int i=-3;i<=3;i++)
                {
                    float z=i*.717f;
                    steel.Beam(new V(x,-.243f,z-.052f),new V(x,-.243f,z+.052f),.18f,.314f);
                }
                float lip=(end-.064f)*s;
                steel.Beam(new V(-1.82f,-.024f,lip),new V(1.82f,-.024f,lip),.114f,.058f);
                enamel.Beam(new V(-1.57f,.004f,lip-.113f*s),new V(1.57f,.004f,lip-.113f*s),.05f,.008f);
                // Chevron hatching on the two outer rub rails.
                var rail=V.right*(2.048f*s);
                frame.Beam(rail+V.back*end,rail+V.forward*end,.398f,.008f);
                for(int i=-4;i<=4;i++)
                {
                    var at=rail+new V(0,.008f,i*.485f);
                    var skew=new V(.19f,0,.108f*s);
                    var length=V.forward*.111f;
                    paint.Quad(at-skew-length,at-skew+length,at+skew+length,at+skew-length);
                }
                // Rows of rivets follow the load members under the deck.
                for(int i=-5;i<=5;i++)
                {
                    var p=new V(s*1.729f,.011f,i*.371f);
                    for(int j=0;j<6;j++)
                    {
                        V Corner(int k)=>p+new V(Mathf.Sin(k*Mathf.PI/3)*.047f,-.007f,Mathf.Cos(k*Mathf.PI/3)*.047f);
                        steel.Tri(p,Corner(j),Corner(j+1));
                    }
                }
                // Stamped treads in the two wheel paths. Leave the centre for the lifting shoe.
                for(int i=-7;i<=7;i++)
                {
                    var p=new V(s*1.24f,.002f,i*.247f);
                    frame.Beam(p+new V(-.274f,0,-s*.045f),p+new V(.274f,0,s*.045f),.054f,.006f);
                }
                // Notches line up with the painted marks on the receiver jaws.
                for(int t=-1;t<=1;t+=2)
                    enamel.Beam(new V(s*.98f,.007f,t*.31f),new V(s*.805f,.007f,0),.089f,.009f);
            }

            // Flush octagonal strike plate and a stencilled horseshoe magnet.
            void Arc(Fragments layer,float inner,float outer,float y,int sides,float halfAngle)
            {
                V Radial(int k)
                {
                    float angle=(2f*k/sides-1)*halfAngle;
                    return new V(Mathf.Sin(angle),0,Mathf.Cos(angle));
                }
                V center=V.up*y;
                for(int i=0;i<sides;i++)
                {
                    V a=Radial(i),b=Radial(i+1);
                    if(inner==0)layer.Tri(center,center+a*outer,center+b*outer);
                    else layer.Quad(center+a*inner,center+a*outer,center+b*outer,center+b*inner);
                }
            }
            Arc(steel,0,.79f,.004f,8,Mathf.PI);
            Arc(frame,0,.704f,.008f,24,Mathf.PI);
            Arc(paint,.528f,.634f,.012f,24,Mathf.PI);
            Arc(enamel,.162f,.334f,.018f,12,Mathf.PI*.5f);
            for(int sign=-1;sign<=1;sign+=2)
            {
                var p=new V(sign*.248f,.014f,0);
                enamel.Beam(p,p+V.back*.16f,.172f,.008f);
                paint.Beam(p+V.back*.195f,p+V.back*.317f,.172f,.008f);
            }

            frame.Install(this,panel,"Recessed tread",Iron);
            plate.Install(this,panel,"Bridge section "+(index+1),Gunmetal);
            steel.Install(this,panel,"Splice bars",Steel);
            paint.Install(this,panel,"Rub rails",Brass);
            enamel.Install(this,panel,"Lifting mark",Enamel);
        }

        // Each pair of brackets cantilevers from its own bank. The water and
        // broken edges stay visible through the entire empty centre of the gap.
        Renderer BuildSocketArt(Transform socket,int index)
        {
            var anchor=new Fragments();
            var jaws=new Fragments();
            var guides=new Fragments();
            var tips=new Fragments();
            int bank=index==0?-1:1;
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*2.61f;
                anchor.Beam(new V(x,-.453f,bank*2.78f),new V(x,-.453f,-bank*.59f),.282f,.27f);
                anchor.Beam(new V(x,-.651f,bank*2.28f),new V(x,-.434f,bank*.28f),.193f,.133f);
                // A fixed lip takes the underside of the .46 m section.
                jaws.Beam(new V(s*1.87f,-.552f,0),new V(s*2.91f,-.552f,0),1.14f,.158f);
                jaws.Beam(new V(x,-.219f,-.791f),new V(x,-.219f,.791f),.591f,.426f);
                for(int t=-1;t<=1;t+=2)
                {
                    float z=t*.69f;
                    guides.Beam(new V(x,-.219f,z-.072f),new V(x,-.219f,z+.072f),.606f,.436f);
                }
                // A pair of cream and ochre arrows point toward the landing centre.
                for(int i=0;i<2;i++)
                {
                    var point=new V(s*(2.376f+.242f*i),-.002f,0);
                    var color=i==0?tips:guides;
                    for(int t=-1;t<=1;t+=2)
                        color.Beam(point,point+new V(s*.207f,0,t*.464f),.128f,.009f);
                }
            }
            anchor.Install(this,socket,"Cantilever",Gunmetal);
            jaws.Install(this,socket,"Receiving shoes",Iron);
            guides.Install(this,socket,"Guide bands",Brass);
            return tips.Install(this,socket,"Landing chevrons",Enamel);
        }
    }
}
