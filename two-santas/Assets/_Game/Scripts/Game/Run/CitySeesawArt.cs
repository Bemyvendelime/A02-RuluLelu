using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        Transform sawRig,sawPlank,sawPan;
        Renderer sawAnvil,sawFeather,sawBeacon,sawRing;

        void BuildSeesawArt()
        {
            // Local Z points across the gap. Leave the centre lane free for the return.
            sawRig=Fixture("Bridge maintenance crew",Breach-Across*1.6f);
            sawRig.rotation=Quaternion.LookRotation(Forward);
            BuildSawStair();
            var axle=ClueRoot(sawRig,"Trunnion",new V(0,.73f,-3.45f));
            for(int s=-1;s<=1;s+=2)
            {
                var hub=ClueRoot(axle,"Bearing",V.right*(s*1.335f));
                Bar(hub,Iron,V.down*.65f,new V(.31f,.16f,1.69f));
                for(int side=-1;side<=1;side+=2)
                    Bar(hub,Palette.Red,new V(0,-.34f,side*.32f),new V(.19f,.95f,.19f))
                        .Rotate(side*43,0,0);
                Disk(hub,Iron,V.left*(s*.08f),.67f,.21f).Rotate(0,90*s,0);
                Disk(hub,Brass,V.right*(s*.13f),.54f,.07f).Rotate(0,90*s,0);
                Disk(hub,Gunmetal,V.right*(s*.2f),.32f,.07f).Rotate(0,90*s,0);
                Disk(hub,Silver,V.right*(s*.27f),.16f,.025f).Rotate(0,90*s,0);
            }

            sawPlank=ClueRoot(axle,"Counterweight lever",V.zero);
            // The moving collision surface and the marked tread share the same pivot.
            var surface=sawPlank.gameObject.AddComponent<BoxCollider>();
            surface.size=new V(2.55f,.16f,6);
            surface.center=V.down*.08f;
            Bar(sawPlank,Iron,V.down*.085f,surface.size);
            Bar(sawPlank,Gunmetal,V.down*.01f,new V(2.44f,.021f,5.88f));
            for(int s=-1;s<=1;s+=2)
            {
                Bar(sawPlank,Palette.Red,new V(.92f*s,-.194f,0),new V(.18f,.125f,4.69f));
                Bar(sawPlank,Brass,new V(1.224f*s,-.02f,0),new V(.096f,.068f,6));
                for(int n=0;n<7;n++)
                    Bar(sawPlank,Iron,new V(1.22f*s,.018f,n*.87f-2.61f),new V(.117f,.012f,.17f))
                        .Rotate(0,s*24,0);
            }
            for(int i=-1;i<=1;i++)
                SawChevron(sawPlank,new V(0,.014f,i*.49f),i==0?Enamel:Brass);
            sawAnvil=SawMark(-2.4f,false);
            sawFeather=SawMark(2.4f,true);
            BuildSawPad();
            sawRig.gameObject.SetActive(false);
        }

        void SawChevron(Transform parent,V at,Color tint)
        {
            for(int s=-1;s<=1;s+=2)
                Bar(parent,tint,at+V.right*(s*.26f),new V(.64f,.019f,.146f)).Rotate(0,s*28,0);
        }

        Renderer SawMark(float z,bool light)
        {
            var at=ClueRoot(sawPlank,light?"Launch":"Drop",V.forward*z);
            var band=Bar(at,Brass,new V(0,.009f,-.22f*Mathf.Sign(z)),new V(2.21f,.013f,1.53f));
            Bar(at,Iron,new V(0,.017f,-.22f*Mathf.Sign(z)),new V(2.07f,.01f,1.39f));
            var medal=ClueRoot(at,"Insignia",new V(0,.03f,-.18f*Mathf.Sign(z)));
            medal.Rotate(90,0,0);
            Disk(medal,light?Jade:Brass,V.back*.018f,1.27f,.025f);
            if(light)BrakeFeather(medal,V.back*.048f,2.48f);
            else
            {
                Disk(medal,Iron,new V(0,.158f,-.049f),.472f,.023f);
                Disk(medal,Brass,new V(0,.158f,-.065f),.24f,.02f);
                Bar(medal,Iron,new V(0,-.105f,-.071f),new V(.71f,.382f,.024f));
                Bar(medal,Iron,new V(0,-.305f,-.071f),new V(.85f,.095f,.024f));
            }
            return band.GetComponent<Renderer>();
        }

        // The rolling capsule follows one continuous slope instead of catching each riser.
        void BuildSawStair()
        {
            var climb=ClueRoot(sawRig,"Arch maintenance stair",V.zero);
            const float start=-14.25f,top=-9.3f,end=-7.55f,h=4.2f,width=2.35f;
            const float run=top-start,rise=h+.035f;
            var incline=ClueRoot(climb,"Rolling surface",new V(0,h-rise*.5f,(top+start)*.5f));
            incline.localRotation=Quaternion.Euler(-Mathf.Atan2(rise,run)*Mathf.Rad2Deg,0,0);
            var slope=incline.gameObject.AddComponent<BoxCollider>();
            slope.center=V.down*.105f;
            slope.size=new V(width,.21f,Mathf.Sqrt(run*run+rise*rise));
            const int steps=10;
            for(int i=0;i<steps;i++)
            {
                float t=(i+.5f)/steps;
                var point=new V(0,h-rise*(1-t),start+run*t);
                Bar(climb,Gunmetal,point-V.up*.089f,new V(width,.18f,run/steps+.01f));
                Bar(climb,i%3==0?Brass:Silver,point+new V(0,-.051f,-run/steps*.5f),new V(width,.125f,.06f));
            }
            var landing=Bar(climb,Iron,new V(0,h-.11f,(top+end)*.5f),new V(width,.22f,end-top));
            landing.gameObject.AddComponent<BoxCollider>();
            Bar(climb,Brass,new V(0,h-.02f,end-.067f),new V(width,.07f,.15f));
            SawChevron(climb,new V(0,h+.014f,end-.65f),Brass);
            SawChevron(climb,new V(0,h+.014f,end-1.16f),Enamel);
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*1.115f;
                Bar(incline,Palette.Red,new V(x,-.21f,0),new V(.19f,.46f,slope.size.z));
                Bar(incline,Brass,new V(x,.033f,0),new V(.148f,.034f,slope.size.z));
                for(int k=0;k<2;k++)
                {
                    float z=k==0?top:end-.19f;
                    Bar(climb,Palette.Red,new V(x,h*.5f,z),new V(.204f,h,.214f));
                    Bar(climb,Iron,new V(x,.143f,z),new V(.38f,.286f,.36f));
                    Bar(climb,Brass,new V(x,.32f,z),new V(.255f,.1f,.255f));
                    Bar(climb,Palette.Red,new V(x,1.06f+k*1.94f,(top+end-.19f)*.5f),new V(.132f,2.38f,.137f))
                        .Rotate(42*(k*2-1),0,0);
                }
                Bar(climb,Iron,new V(x,2.05f,(top+end)*.5f),new V(.235f,.195f,end-top+.29f));
                Bar(climb,Palette.Red,new V(-2.32f,h-.33f,(top+end)*.5f+.61f*s),new V(2.47f,.216f,.232f));
            }
            Bar(climb,Palette.Red,new V(-2.27f,h-1.22f,end-.25f),new V(2.96f,.158f,.153f))
                .Rotate(0,0,37);
        }

        void BuildSawPad()
        {
            var station=ClueRoot(sawRig,"Emergency deck release",V.forward*11.3f);
            Disk(station,Iron,V.up*.037f,3.1f,.078f).Rotate(90,0,0);
            sawPan=ClueRoot(station,"Feather pan",V.up*.096f);
            var ring=Disk(sawPan,Brass,V.down*.007f,2.93f,.065f);
            ring.Rotate(90,0,0);
            sawRing=ring.GetComponent<Renderer>();
            Disk(sawPan,Gunmetal,V.zero,2.71f,.035f).Rotate(90,0,0);
            BootPrints(sawPan,Enamel,true);
            for(int i=0;i<12;i++)
            {
                var turn=Quaternion.AngleAxis(i*30,V.up);
                Bar(sawPan,Silver,turn*V.forward*1.13f+V.up*.009f,new V(.106f,.023f,.258f))
                    .localRotation=turn*Quaternion.Euler(0,28,0);
            }
            Bar(station,Iron,new V(-1.56f,.92f,1.28f),new V(.17f,1.84f,.17f));
            var sign=ClueRoot(station,"Feather",new V(-1.56f,1.89f,1.28f));
            sign.Rotate(10,-9,0);
            Disk(sign,Iron,V.zero,1.55f,.18f);
            sawBeacon=Disk(sign,Brass,V.back*.036f,1.41f,.045f).GetComponent<Renderer>();
            BrakeFeather(sign,V.back*.094f,2.82f);
        }

        void PoseSeesaw(float angle,bool ready,bool hit,bool padHeld,bool visible)
        {
            if(sawRig.gameObject.activeSelf!=visible)sawRig.gameObject.SetActive(visible);
            if(!visible)return;
            sawPlank.localRotation=Quaternion.Euler(angle,0,0);
            sawPan.localPosition=V.up*(padHeld ? .054f : .096f);
            if(!amber)return;
            LightCue(sawAnvil,hit?mint:ready?amber:warning);
            LightCue(sawFeather,ready||hit?mint:amber);
            LightCue(sawRing,padHeld?mint:amber);
            LightCue(sawBeacon,padHeld?mint:amber);
        }
    }
}
