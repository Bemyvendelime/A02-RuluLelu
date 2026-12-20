using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        const float CondenserWidth=2.15f,CondenserDepth=2.4f;
        const int LouverCount=6,WireLamps=6;
        readonly Transform[] louvers=new Transform[LouverCount*2],impellers=new Transform[2];
        readonly Renderer[] feedLights=new Renderer[WireLamps*2],ventLights=new Renderer[2];
        readonly Transform[] jumpLevels=new Transform[2];
        readonly Renderer[] jumpStops=new Renderer[2];
        Material ventDark;
        float ventTravel,ventRpm,ventRotation,ventPeak,ventHold;
        bool condenserActive;

        // One permanent, flush collider. The moving louvres, cables and grating
        // cannot snag a jump from the lower roof or deflect a descending parcel.
        void BuildCondenser()
        {
            float height=RoofBox.y-LowPad.y;
            var unit=Fixture("Rooftop condenser",RoofBox-V.up*height);
            var block=unit.gameObject.AddComponent<BoxCollider>();
            block.size=new V(CondenserWidth,height,CondenserDepth);
            block.center=V.up*(height*.5f);
            var baseRail=Bar(unit,Iron,V.up*.117f,new V(CondenserWidth,.234f,CondenserDepth));
            ventDark=baseRail.GetComponent<Renderer>().sharedMaterial;
            Bar(unit,Silver,V.up*(height*.5f),block.size-new V(.16f,.19f,.16f));
            Bar(unit,Gunmetal,V.up*(height-.092f),new V(CondenserWidth,.136f,CondenserDepth));
            Bar(unit,Steel,V.up*(height-.022f),new V(CondenserWidth-.04f,.033f,CondenserDepth-.04f));
            // Recessed top grille and yellow corner cleats are visible from the upper roof.
            for(int i=-5;i<=5;i++)
                Bar(unit,Iron,new V(0,height-.005f,i*.148f),new V(1.41f,.009f,.077f));
            for(int i=0;i<4;i++)
            {
                int x=(i&1)==0?-1:1,z=i<2?-1:1;
                Bar(unit,Gunmetal,new V(.983f*x,height*.5f,1.11f*z),new V(.123f,height-.107f,.122f));
                Bar(unit,Brass,new V(.965f*x,height-.068f,.982f*z),new V(.185f,.136f,.398f));
                Bar(unit,Brass,new V(.822f*x,height-.064f,1.085f*z),new V(.356f,.127f,.191f));
                Bar(unit,Iron,new V(.97f*x,height-.002f,1.078f*z),new V(.068f,.008f,.068f)).Rotate(0,45,0);
            }
            for(int i=0;i<2;i++)
            {
                bool west=i==0;
                var face=ClueRoot(unit,"Intake",west?V.left*(CondenserWidth*.5f):V.back*(CondenserDepth*.5f));
                if(west)face.localRotation=Quaternion.Euler(0,90,0);
                BuildIntake(face,i,west?CondenserDepth:CondenserWidth,height);

                // Two low cable ducts leave the pressure plate's east rim and
                // terminate in ferrules at the foot of the west grille.
                float start=LowPad.x+.994f-RoofBox.x,end=-CondenserWidth*.5f;
                float z=(i*2-1)*.393f;
                Bar(unit,Iron,new V((start+end)*.5f,.049f,z),new V(end-start,.081f,.137f));
                Bar(unit,Steel,new V((start+end)*.5f,.078f,z),new V(end-start,.04f,.089f));
                for(int k=0;k<2;k++)
                    Bar(unit,Brass,new V(k==0?start:end,.093f,z),new V(.117f,.139f,.20f));
                for(int k=0;k<WireLamps;k++)
                {
                    float t=(k+1f)/(WireLamps+1);
                    var light=map.Art.Part(unit,"Relay",map.Art.Ball,Iron,
                        new V(Mathf.Lerp(start,end,t),.101f,z),V.one*.126f);
                    feedLights[2*k+i]=light.GetComponent<Renderer>();
                }
            }
        }

        void BuildIntake(Transform face,int side,float width,float height)
        {
            int sign=side==0?1:-1;
            var grille=ClueRoot(face,"Air damper",new V(-sign*.164f,1.034f,0));
            Bar(grille,Iron,V.forward*.066f,new V(1.515f,1.466f,.061f));
            var rotor=impellers[side]=ClueRoot(grille,"Impeller",V.forward*.021f);
            for(int i=0;i<5;i++)
            {
                var bearing=Quaternion.AngleAxis(i*72,V.forward);
                Bar(rotor,Steel,bearing*V.up*.38f,new V(.245f,.453f,.022f))
                    .localRotation=bearing*Quaternion.AngleAxis(-28,V.forward);
            }
            Disk(grille,Silver,V.zero,.317f,.044f);
            Disk(grille,Gunmetal,V.back*.008f,.188f,.02f);
            for(int i=0;i<LouverCount;i++)
            {
                var pivot=louvers[side*LouverCount+i]=ClueRoot(grille,"Shutter hinge",
                    new V(0,.627f-i*.212f,-.047f));
                Bar(pivot,Brass,V.down*.102f,new V(1.313f,.196f,.037f));
                Bar(pivot,new Color32(170,93,34,255),V.down*.191f,new V(1.307f,.029f,.043f));
            }
            for(int s=-1;s<=1;s+=2)
            {
                Bar(grille,Gunmetal,new V(.706f*s,0,-.012f),new V(.106f,1.396f,.131f));
                Bar(grille,Gunmetal,new V(0,.673f*s,-.007f),new V(1.397f,.092f,.10f));
                for(int k=-1;k<=1;k++)
                    Disk(grille,Silver,new V(.706f*s,.564f*k,-.09f),.056f,.02f);
            }
            Bar(grille,Iron,new V(0,.847f,0),new V(1.197f,.149f,.072f));
            ventLights[side]=Bar(grille,Iron,new V(0,.847f,-.044f),new V(1.093f,.078f,.027f))
                .GetComponent<Renderer>();

            // Read the same red index and sliding peak collar from either approach.
            var gauge=ClueRoot(face,"Jump ruler",new V(sign*(width*.5f-.185f),0,-.052f));
            Bar(gauge,Iron,V.up*(height*.5f),new V(.286f,height-.04f,.098f));
            for(int k=1;k<=10;k++)
                Bar(gauge,Enamel,new V(-sign*.061f,k*.2f,-.061f),new V(k%2==0?.133f:.071f,.027f,.026f));
            var index=Bar(gauge,Palette.Red,new V(0,height-.049f,-.064f),new V(.369f,.098f,.047f));
            LightCue(index.GetComponent<Renderer>(),warning);
            jumpLevels[side]=Bar(gauge,Jade,new V(sign*.069f,.044f,-.064f),new V(.066f,.088f,.023f));
            jumpStops[side]=Bar(gauge,Brass,new V(0,.122f,-.094f),new V(.322f,.08f,.057f))
                .GetComponent<Renderer>();
        }

        void StepCondenser()
        {
            bool active=Stage==RelayStage;
            if(!active&&!condenserActive)return;
            condenserActive=active;
            bool powered=active&&RelayPowered;
            bool charged=active&&(RelayCharged||GiftReady);
            // Momentum carries the fan briefly after the weight leaves the pan.
            float dt=Time.deltaTime;
            ventTravel=active?Mathf.MoveTowards(ventTravel,powered?1:0,dt*3.2f):0;
            ventRpm=active?Mathf.MoveTowards(ventRpm,powered?91:0,dt*(powered?138:65)):0;
            ventRotation=Mathf.Repeat(ventRotation+dt*ventRpm*6,360);
            for(int i=0;i<louvers.Length;i++)
            {
                float progress=Mathf.Clamp01(ventTravel*1.25f-.05f*(i%LouverCount));
                louvers[i].localRotation=Quaternion.Euler(Mathf.SmoothStep(0,82,progress),0,0);
            }
            float pulse=Mathf.Repeat(Time.unscaledTime*(powered?9:4),WireLamps+2);
            for(int i=0;i<feedLights.Length;i++)
            {
                float light=active?Mathf.Clamp01(1-Mathf.Abs(i/2-pulse)*.73f):0;
                LightCue(feedLights[i],powered?mint:light>.12f?amber:ventDark);
                feedLights[i].transform.localScale=V.one*(.116f+.083f*light);
            }

            // Only the nearby approach counts. A partner still on the upper
            // station would otherwise peg the ruler at its maximum.
            float high=0,limit=RoofBox.y-LowPad.y;
            if(active)foreach(var santa in actors)
            {
                V p=santa.Feet;
                if(Distance(p,RoofBox)<3.35f&&p.y<RoofBox.y+2.64f)
                    high=Mathf.Max(high,Mathf.Clamp(p.y-LowPad.y,0,limit));
            }
            if(!active)ventPeak=ventHold=0;
            if(high>=ventPeak){ventPeak=high;ventHold=Time.time+1;}
            else if(Time.time>ventHold)ventPeak=Mathf.MoveTowards(ventPeak,high,dt*2.5f);
            for(int i=0;i<2;i++)
            {
                impellers[i].localRotation=Quaternion.AngleAxis(-ventRotation,V.forward);
                LightCue(ventLights[i],powered?mint:charged?warning:active?amber:ventDark);
                var level=jumpLevels[i];
                float h=Mathf.Max(.093f,high);
                level.localPosition=new V((i==0?1:-1)*.069f,h*.5f,-.064f);
                level.localScale=new V(.066f,h,.023f);
                jumpStops[i].transform.localPosition=new V(0,Mathf.Clamp(ventPeak,.122f,limit-.136f),-.094f);
                LightCue(jumpStops[i],ventPeak>=limit-.04f?mint:ventPeak>high+.14f?warning:active?amber:ventDark);
            }
        }
    }
}
