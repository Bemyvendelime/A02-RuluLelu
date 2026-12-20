using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V = UnityEngine.Vector3;

namespace TwoSantas.Game
{
    // All the instruments are read-only. Keep them out of line-of-sight tests,
    // jumps, the bridge contact solver and camera collision.
    public sealed partial class SnowRun
    {
        Transform prints, springSign, roadPaint;
        Mesh chevron;
        Material amber, mint, warning, plainPaint;
        int clueStage=-1;

        void BuildClues()
        {
            // One stencil for both the rising strips and the downhill lane.
            chevron=new Mesh {
                name="Painted arrow",
                vertices=new[] {new V(-.5f,0,-.5f),new V(-.5f,0,-.12f),new V(0,0,.5f),
                    new V(.5f,0,-.12f),new V(.5f,0,-.5f),new V(0,0,.12f)},
                triangles=new[] {0,1,2,0,2,5,5,2,3,5,3,4}
            };
            chevron.RecalculateNormals();
            // Use the same unlit, depth-tested shader as the sun. The park
            // lights must remain legible on the shaded side of a prop.
            var unlit=Shader.Find("Sprites/Default");
            Material Lens(Color tint)=>new Material(unlit) {color=tint};
            amber=Lens(new Color32(255,193,64,255));
            mint=Lens(new Color32(37,231,161,255));
            warning=Lens(new Color32(255,57,43,255));
            StampGate();
            BuildBurrow();
            PaintSpring();
            PaintLane();
            plainPaint=risers[0].sharedMaterial; // Owned by the map's palette.
            StepClues();
        }
        void ClearClues()
        {
            if(!chevron)return;
            Destroy(chevron);
            Destroy(amber);
            Destroy(mint);
            Destroy(warning);
        }

        void StepClues()
        {
            if(!chevron)return;
            if(clueStage!=Stage)
            {
                prints.gameObject.SetActive(Stage==GateStage);
                springSign.gameObject.SetActive(Stage==PhoneStage);
                roadPaint.gameObject.SetActive(Stage==Descent);
                for(int i=0;i<2;i++)
                {
                    gateEyes[i].gameObject.SetActive(Stage==GateStage);
                    if(Stage!=GateStage)
                        for(int n=0;n<3;n++)LightCue(gateTeeth[i,n],gateEnamel);
                    if(clueStage==Descent)signs[i].localRotation=Quaternion.identity;
                }
                clueStage=Stage;
            }
            switch(Stage)
            {
                case GateStage: ReadGate(); break;
                case PhoneStage: ReadSpring(); break;
                case Descent: ReadLane(); break;
            }
        }

        static Transform ClueRoot(Transform parent,string name,V at)
        {
            var root=new GameObject(name).transform;
            root.SetParent(parent,false);
            root.localPosition=at;
            return root;
        }
        Renderer Arrow(Transform parent,V at,float width,float depth)
            =>map.Art.Part(parent,"Arrow",chevron,Brass,at,new V(width,1,depth)).GetComponent<Renderer>();
        static void LightCue(Renderer face,Material paint)
        {
            if(face.sharedMaterial!=paint)face.sharedMaterial=paint;
        }

        readonly Transform[] gateEyes=new Transform[2];
        readonly Renderer[] gateLens=new Renderer[2];
        readonly Renderer[,] gateTeeth=new Renderer[2,3];
        Material gateEnamel;
        float jamUntil;
        void StampGate()
        {
            gateEnamel=gateTeeth[0,0].sharedMaterial;
            prints=Fixture("Narrowing boot prints",Gate);
            for(int n=0;n<6;n++)
            {
                int sign=n%2==0?1:-1;
                // The last two prints sit on the higher drain grate.
                float x=n<4?-1.91f+.39f*n:-.2f+.43f*(n-4);
                var boot=ClueRoot(prints,"Boot",new V(x,n<4?-.08f:.01f,sign*(.21f-.023f*n)));
                boot.Rotate(0,-sign*7,0);
                boot.localScale=new V(1-.09f*n,1,1-.09f*n);
                Color ink=n<4?Iron:Enamel;
                Bar(boot,ink,V.left*.115f,new V(.086f,.008f,.122f));
                Bar(boot,ink,V.right*.053f,new V(.174f,.008f,.144f));
                Bar(boot,ink,V.right*.16f,new V(.04f,.008f,.103f));
            }
            for(int i=0;i<2;i++)
            {
                var post=gateEyes[i]=ClueRoot(leaves[i],"Clearance light",new V(-.13f,1.77f,(1-2*i)*.81f));
                Bar(post,Iron,V.zero,new V(.115f,.47f,.28f));
                var eye=gateLens[i]=Arrow(post,V.left*.065f,.34f,.186f);
                eye.transform.localRotation=Quaternion.LookRotation(i==0?V.forward:V.back,V.left);
            }
        }
        void ReadGate()
        {
            // The three enamel teeth on each leaf follow the physical opening.
            bool fits=GatePassed||GateClearance&&opening>=Gap;
            if(!fits)
            {
                for(int i=0;i<2;i++)
                {
                    V p=actors[i].Feet-Gate;
                    if(Mathf.Abs(p.z)<.75f&&Mathf.Abs(p.x)<.95f&&p.y<.57f)jamUntil=Time.time+.4f;
                }
            }
            bool stuck=!fits&&Time.time<jamUntil;
            int lit=fits?3:opening>=SecondGap?2:opening>=FirstGap?1:0;
            for(int i=0;i<2;i++)
            {
                for(int n=0;n<3;n++)LightCue(gateTeeth[i,n],n>=lit?gateEnamel:fits?mint:amber);
                LightCue(gateLens[i],stuck?warning:fits?mint:amber);
                gateEyes[i].localRotation=Quaternion.AngleAxis(fits?180:stuck?13*Mathf.Sin(Time.time*45):0,V.right);
            }
        }

        readonly Renderer[] risers=new Renderer[5];
        Renderer buckle;
        void PaintSpring()
        {
            springSign=Fixture("Spring stencil",V.zero);
            // Seen from the west the head is to the left, the boots point
            // skyward, and the chevron rises out of the belt buckle.
            var stamp=ClueRoot(springSign,"Belly jump",new V(Phone.x-1.88f,.002f,Phone.z));
            stamp.Rotate(0,90,0);
            void Spot(Color ink,float x,float z,float w,float h,float lift)
                =>map.Art.Part(stamp,"Paint",map.Art.Ball,ink,new V(x,lift,z),new V(w,.004f,h));
            Spot(Iron,-.68f,-.104f,.49f,.47f,0);
            Spot(Iron,-.64f,.133f,.115f,.144f,0);
            map.Art.Part(stamp,"Hat",map.Art.Cone,Palette.Red,new V(-.832f,.005f,-.11f),new V(.008f,.43f,.44f))
                .Rotate(0,0,90);
            Bar(stamp,Enamel,new V(-.83f,.011f,-.11f),new V(.078f,.005f,.48f));
            Spot(Enamel,-1.241f,-.11f,.16f,.16f,.012f);
            Spot(Iron,.061f,-.049f,1.28f,.81f,0);
            Bar(stamp,Iron,new V(.801f,0,-.235f),new V(.72f,.004f,.235f));
            Bar(stamp,Iron,new V(1.05f,.005f,-.109f),new V(.235f,.004f,.412f));
            Spot(Iron,1.05f,.086f,.235f,.21f,.01f);
            Bar(stamp,Enamel,new V(.048f,.005f,-.046f),new V(.15f,.004f,.78f));
            buckle=Bar(stamp,Brass,new V(.048f,.011f,.237f),new V(.23f,.005f,.196f)).GetComponent<Renderer>();
            risers[0]=Arrow(stamp,new V(.048f,0,.489f),.56f,.245f);
            for(int side=-1;side<=1;side+=2)
                Bar(stamp,Brass,new V(0,0,side*.657f),new V(2.46f,.005f,.055f));

            // The booth shell widens toward its roof. Follow its taper.
            var panel=ClueRoot(springSign,"Spring indicator",Phone+new V(-.864f,-1.335f,0));
            panel.Rotate(0,0,3.35f);
            Bar(panel,Iron,V.zero,new V(.104f,2.034f,.713f));
            for(int s=-1;s<=1;s+=2)
                Bar(panel,Brass,V.up*(.968f*s),new V(.141f,.085f,.76f));
            for(int k=1;k<risers.Length;k++)
            {
                var arrow=risers[k]=Arrow(panel,new V(-.061f,.425f*(k-2.5f),0),.522f,.284f);
                arrow.transform.localRotation=Quaternion.LookRotation(V.up,V.left);
            }
        }
        void ReadSpring()
        {
            bool belly=false;
            for(int i=0;i<2;i++)
                if(IsBelly(i)&&Distance(actors[i].Feet,Phone)<5)belly=true;
            bool launch=Time.time<Mathf.Max(bouncedUntil[0],bouncedUntil[1])||GiftReady;
            LightCue(buckle,belly||launch?mint:amber);
            int pulse=(int)(Time.unscaledTime*(belly?7:3))%(risers.Length+2);
            for(int k=0;k<risers.Length;k++)
            {
                bool lit=pulse==k||pulse==k+1;
                LightCue(risers[k],launch||belly&&(k==0||lit)?mint:belly||lit?amber:plainPaint);
                risers[k].transform.localScale=new V(pulse==k?.623f:.522f,1,.26f);
            }
        }

        readonly Renderer[] stripes=new Renderer[7];
        readonly Transform[] signs=new Transform[2],sparks=new Transform[12];
        Transform impactBurst;
        float missStamp=-10;
        // Intervals widen from 2.75 to 5.25 m as the slope accelerates a roll.
        static float StripeDistance(int i)=>27-i*(2.5f+.25f*i);
        void PaintLane()
        {
            roadPaint=Fixture("Downhill paint",V.zero);
            for(int i=0;i<stripes.Length;i++)
            {
                V at=Wall-Downhill*StripeDistance(i);
                // Sample each strip once, including the transition off the flat deck.
                at.y=Crest.y+1;
                if(!Physics.Raycast(at,V.down,out var hit,10,1,QueryTriggerInteraction.Ignore))continue;
                var arrow=stripes[i]=Arrow(roadPaint,hit.point+hit.normal*.028f,2.96f,.994f);
                arrow.transform.rotation=Quaternion.LookRotation(V.ProjectOnPlane(Downhill,hit.normal),hit.normal);
            }
            for(int i=0;i<2;i++)signs[i]=barricades[i].GetChild(0);
            impactBurst=ClueRoot(roadPaint,"Impact sparks",Wall);
            impactBurst.rotation=Quaternion.LookRotation(Downhill);
            for(int i=0;i<sparks.Length;i++)
            {
                var spark=sparks[i]=Bar(impactBurst,Brass,V.zero,V.one);
                LightCue(spark.GetComponent<Renderer>(),i%3==0?warning:amber);
            }
            impactBurst.gameObject.SetActive(false);
        }
        void ReadLane()
        {
            float age=Time.time-LastMissTime;
            bool knocked=age>=0&&age<.52f;
            int roller=actors[0].RollSpeed>=actors[1].RollSpeed?0:1;
            var santa=actors[roller];
            float speed=santa.IsRolling?V.Dot(santa.Body.linearVelocity,Downhill):0;
            float run=V.Dot(Wall-santa.Feet,Downhill);
            int preview=Cutscene?(int)(ShotTime*7)%(stripes.Length+2):-1;
            for(int i=0;i<stripes.Length;i++)
            {
                var stripe=stripes[i];
                if(!stripe)continue;
                float lead=run-StripeDistance(i);
                // Project the current speed one stripe ahead so a rolling
                // player also sees the effect before it passes underfoot.
                bool passing=speed>.5f&&lead<2.75f+.5f*i&&lead>-5;
                Material ink=passing||preview==i?amber:plainPaint;
                if(passing&&speed>=Impact||GiftReady)ink=mint;
                else if(knocked&&i>=5)ink=warning;
                LightCue(stripe,ink);
                stripe.transform.localScale=new V(2.96f,1,passing&&Mathf.Abs(lead)<2?1.38f:.994f);
            }
            if(knocked&&missStamp!=LastMissTime)
            {
                missStamp=LastMissTime;
                V p=Distance(actors[0].Feet,Wall)<Distance(actors[1].Feet,Wall)?actors[0].Feet:actors[1].Feet;
                impactBurst.position=Wall+Across*Mathf.Clamp(V.Dot(p-Wall,Across),-3,3)+V.up*1.12f-Downhill*.58f;
            }
            if(impactBurst.gameObject.activeSelf!=knocked)impactBurst.gameObject.SetActive(knocked);
            float kick=knocked?Mathf.Sin(age*40)*6*(1-age/.52f):0;
            for(int i=0;i<2;i++)signs[i].localRotation=Quaternion.Euler(kick,0,(2*i-1)*kick);
            if(!knocked)return;
            float t=age/.52f;
            for(int i=0;i<sparks.Length;i++)
            {
                var spark=sparks[i];
                float a=i*2*Mathf.PI/sparks.Length;
                V ray=new V(Mathf.Cos(a),Mathf.Sin(a),-.3f);
                spark.localPosition=ray*(.2f+t*(1.43f+.23f*(i%3)))+V.up*(t*(2.4f-2.8f*t));
                spark.localRotation=Quaternion.AngleAxis(a*Mathf.Rad2Deg,V.forward);
                spark.localScale=new V(.35f,.054f,.054f)*(1-t);
            }
        }
    }
}
