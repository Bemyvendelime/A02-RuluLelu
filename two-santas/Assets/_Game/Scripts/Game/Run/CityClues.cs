using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V = UnityEngine.Vector3;

namespace TwoSantas.Game
{
    // All the instruments are read-only. Keep them out of line-of-sight tests,
    // jumps, the bridge contact solver and camera collision.
    public sealed partial class SnowRun
    {
        Transform prints, rods, seats, springSign, roadPaint;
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
            FitRods();
            FitSeats();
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
                rods.gameObject.SetActive(Stage==FountainStage||FountainFlash);
                seats.gameObject.SetActive(Stage==BenchStage);
                springSign.gameObject.SetActive(Stage==PhoneStage);
                roadPaint.gameObject.SetActive(Stage==Descent);
                for(int i=0;i<2;i++)
                {
                    gateEyes[i].gameObject.SetActive(Stage==GateStage);
                    peaks[i]=peakUntil[i]=0;
                    if(clueStage==Descent)signs[i].localRotation=Quaternion.identity;
                }
                clueStage=Stage;
            }
            switch(Stage)
            {
                case GateStage: ReadGate(); break;
                case FountainStage: ReadRods(); break;
                case BenchStage:
                    if(FountainFlash)ReadRods();
                    else if(rods.gameObject.activeSelf)rods.gameObject.SetActive(false);
                    ReadSeats();
                    break;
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
        float jamUntil;
        void StampGate()
        {
            prints=Fixture("Narrowing boot prints",Gate);
            for(int n=0;n<6;n++)
            {
                int sign=n%2==0?1:-1;
                // The last two prints sit on the higher drain grate.
                float x=n<4?-1.91f+.39f*n:-.2f+.43f*(n-4);
                var boot=ClueRoot(prints,"Boot",new V(x,n<4?-.08f:.01f,sign*(.21f-.023f*n)));
                boot.Rotate(0,-sign*7,0);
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
            bool fits=false;
            float closest=float.PositiveInfinity;
            for(int i=0;i<2;i++)
            {
                V p=actors[i].Feet-Gate;
                if(Mathf.Abs(p.z)>.75f||Mathf.Abs(p.x)>1.3f||p.y>.57f)continue;
                if(p.sqrMagnitude>=closest)continue;
                closest=p.sqrMagnitude;
                fits=Kg(i)<=LightLoad;
                if(!fits&&Mathf.Abs(p.x)<.95f)jamUntil=Time.time+.4f;
            }
            bool stuck=!GatePassed&&!fits&&Time.time<jamUntil;
            for(int i=0;i<2;i++)
            {
                LightCue(gateLens[i],stuck?warning:fits||GatePassed?mint:amber);
                gateEyes[i].localRotation=Quaternion.AngleAxis(stuck?13*Mathf.Sin(Time.time*45):0,V.right);
            }
        }

        // One ruler per Santa. The column follows their soles, while a sliding
        // collar stays at the apex long enough to compare it to the red lip.
        readonly Transform[] water=new Transform[2];
        readonly Renderer[] collars=new Renderer[2];
        readonly float[] peaks=new float[2],peakUntil=new float[2];
        bool FountainFlash=>Stage==BenchStage&&fountainWinner>=0&&Time.time<fountainFlashUntil;
        void FitRods()
        {
            rods=Fixture("Jump rulers",new V(Fountain.x-4.53f,0,Fountain.z));
            for(int i=0;i<2;i++)
            {
                int side=1-2*i;
                var rod=ClueRoot(rods,"Gauge",V.forward*(1.15f*side));
                Bar(rod,Iron,V.up*1.24f,new V(.125f,2.43f,.253f));
                for(int k=1;k<=11;k++)
                    Bar(rod,Enamel,new V(-.068f,k*.2f,.073f*side),new V(.019f,.028f,k%2==0?.115f:.064f));
                Bar(rod,Brass,new V(.076f,.19f,0),new V(.36f,.12f,.31f));
                Bar(rod,i==0?Palette.Red:Palette.Green,new V(.06f,2.28f,0),new V(.33f,.12f,.31f));
                Bar(rod,Palette.Red,new V(.075f,Fountain.y,0),new V(.37f,RedBandHalfHeight*2,.46f));
                water[i]=Bar(rod,Jade,V.zero,V.one);
                collars[i]=Bar(rod,Brass,V.zero,new V(.078f,.083f,.38f)).GetComponent<Renderer>();
            }
        }
        void ReadRods()
        {
            for(int i=0;i<2;i++)
            {
                var actor=actors[i];
                V p=actor.Feet;
                bool triggered=FountainFlash&&i==fountainWinner;
                float high=triggered?Fountain.y:FountainHeight(p);
                if(high>.12f&&actor.Body.linearVelocity.y>.05f)
                {
                    peaks[i]=high;
                    peakUntil[i]=Time.time+1.2f;
                }
                if(Time.time>=peakUntil[i])peaks[i]=Mathf.MoveTowards(peaks[i],high,Time.deltaTime*2);
                float top=Mathf.Max(.14f,Mathf.Max(peaks[i],high));
                water[i].localPosition=new V(-.086f,high*.5f,(2*i-1)*.036f);
                water[i].localScale=new V(.027f,Mathf.Max(.01f,high),.119f);
                collars[i].transform.localPosition=new V(-.13f,top,0);
                LightCue(collars[i],triggered?mint:top>high+.14f&&top>.25f?warning:amber);
            }
        }

        // Both benches repeat the same instrument. A single occupied seat
        // moves one bolt, but the two bolts only meet when the beam is level.
        readonly Renderer[,] seatBolts=new Renderer[2,2];
        readonly Renderer[,] seatBands=new Renderer[2,2];
        readonly Renderer[,] seatPans=new Renderer[2,2];
        readonly Transform[] seatBeams=new Transform[2];
        readonly Transform[] benchLights=new Transform[15];
        Transform benchTrail;
        Material seatDark;
        float seatTilt;
        void FitSeats()
        {
            seats=Fixture("Paired latches",V.zero);
            for(int lane=0;lane<2;lane++)
            {
                int side=lane==0?1:-1;
                var seat=ClueRoot(seats,"Brass seat trim",lane==0?BenchLeft:BenchRight);
                seat.localRotation=Quaternion.Euler(0,45*side,0);
                // On both diagonal benches the near half contains a recessed
                // planter. Fit the shoe mark to the wooden slats beside it.
                var inlay=ClueRoot(seat,"Boot plate",new V(.61f,.028f,0));
                Bar(inlay,Iron,V.down*.015f,new V(.97f,.033f,.828f));
                for(int k=0;k<2;k++)
                {
                    int s=k*2-1;
                    Bar(inlay,Brass,V.right*(.484f*s),new V(.078f,.055f,.944f));
                    Bar(inlay,Iron,V.forward*(.43f*s),new V(.91f,.052f,.089f));
                    seatBands[lane,k]=Bar(inlay,Brass,new V(0,.033f,.43f*s),new V(.884f,.017f,.052f))
                        .GetComponent<Renderer>();
                }
                BootPrints(inlay,Enamel,true);
                var latch=ClueRoot(seat,"Split lock",new V(-1.61f,.39f,0));
                latch.localRotation=Quaternion.Inverse(seat.localRotation);
                Bar(latch,Iron,V.down*.24f,new V(.125f,.43f,.16f));
                Bar(latch,Brass,V.zero,new V(.137f,.421f,.981f));
                Bar(latch,Iron,V.zero,new V(.158f,.36f,.923f));
                for(int k=0;k<2;k++)
                {
                    float z=(2*k-1)*.3f;
                    seatBolts[lane,k]=Bar(latch,Gunmetal,new V(-.09f,0,z),new V(.074f,.211f,.261f))
                        .GetComponent<Renderer>();
                    Bar(latch,Enamel,new V(-.081f,.145f,z),new V(.018f,.041f,.23f));
                }
                MountSeatBeam(latch,lane,side);
            }
            seatDark=seatBolts[0,0].sharedMaterial;
            benchTrail=ClueRoot(seats,"Pass over fountain",V.zero);
            for(int k=0;k<benchLights.Length;k++)
            {
                float fraction=(k+1f)/(benchLights.Length+1);
                var light=benchLights[k]=map.Art.Part(benchTrail,"Pass signal",map.Art.Ball,
                    Brass,BenchArc(fraction),V.one*.085f);
                LightCue(light.GetComponent<Renderer>(),amber);
            }
            benchTrail.gameObject.SetActive(false);
        }
        void MountSeatBeam(Transform latch,int lane,int side)
        {
            // Turn both faces slightly toward the other bench. In this
            // orientation local +X points to the lower-Z seat (lane zero).
            var face=ClueRoot(latch,"Counterbalance",V.up*.57f);
            face.localRotation=Quaternion.Euler(10,90+side*22,0);
            Bar(face,Iron,V.down*.29f,new V(.122f,.24f,.105f));
            Disk(face,Iron,V.zero,.736f,.109f);
            Disk(face,Brass,V.back*.014f,.695f,.023f);
            Disk(face,Enamel,V.back*.027f,.629f,.02f);
            for(int k=-3;k<=3;k++)
            {
                var turn=Quaternion.AngleAxis(8*k,V.forward);
                Bar(face,Iron,turn*V.up*.27f+V.back*.037f,new V(k==0?.028f:.014f,.065f,.014f))
                    .localRotation=turn;
            }
            Bar(face,Palette.Red,new V(0,.335f,-.038f),new V(.076f,.066f,.024f));
            var arm=seatBeams[lane]=ClueRoot(face,"Beam",V.back*.085f);
            Bar(arm,Iron,V.zero,new V(1.03f,.085f,.066f));
            Bar(arm,Brass,V.up*.045f,new V(1.03f,.025f,.055f));
            Bar(arm,Palette.Red,V.up*.117f,new V(.038f,.237f,.038f));
            Disk(arm,Brass,V.back*.047f,.132f,.042f);
            for(int k=0;k<2;k++)
            {
                float x=k==0?.431f:-.431f;
                Bar(arm,Iron,new V(x,-.013f,0),new V(.24f,.142f,.093f));
                seatPans[lane,k]=Bar(arm,Gunmetal,new V(x,-.013f,-.054f),new V(.19f,.088f,.026f))
                    .GetComponent<Renderer>();
            }
        }
        void ReadSeats()
        {
            bool both=OnBothBenches;
            float delta=both?BenchDifference:0;
            bool unequal=both&&Mathf.Abs(delta)>=.01f;
            float tilt=both?Mathf.Clamp(-delta*.55f,-24,24):BenchLit(0)?-24:BenchLit(1)?24:0;
            if(GiftReady||(both&&!unequal))tilt=0;
            seatTilt=Mathf.MoveTowards(seatTilt,tilt,Time.deltaTime*140);
            bool level=GiftReady||both&&!unequal&&!ThrowPending&&seatTilt==0;
            foreach(var arm in seatBeams)arm.localRotation=Quaternion.AngleAxis(seatTilt,V.forward);
            for(int k=0;k<2;k++)
            {
                bool occupied=BenchLit(k);
                Material signal=level?mint:occupied?amber:seatDark;
                float end=(2*k-1)*(level?.135f:occupied?.221f:.302f);
                for(int lane=0;lane<2;lane++)
                {
                    var bolt=seatBolts[lane,k];
                    var pos=bolt.transform.localPosition;
                    pos.z=Mathf.MoveTowards(pos.z,end,Time.deltaTime*1.1f);
                    bolt.transform.localPosition=pos;
                    LightCue(bolt,signal);
                    LightCue(seatPans[lane,k],signal);
                    LightCue(seatBands[k,lane],FountainFlash&&!occupied?amber:signal);
                }
            }
            bool pass=unequal&&!GiftReady;
            if(benchTrail.gameObject.activeSelf!=pass)benchTrail.gameObject.SetActive(pass);
            if(!pass)return;
            float pulse=Mathf.Repeat(Time.time*.76f,1)*(benchLights.Length+3)-2;
            if(delta<0)pulse=benchLights.Length-1-pulse;
            for(int k=0;k<benchLights.Length;k++)
            {
                float glow=Mathf.Clamp01(1-Mathf.Abs(k-pulse)*.42f);
                benchLights[k].localScale=V.one*(ThrowPending?.052f:.083f+.12f*glow);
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
