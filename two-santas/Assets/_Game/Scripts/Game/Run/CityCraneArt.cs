using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // The overhead camera looks through the rails. The other Santa still
        // sees the complete machine, including the travelling cable drums.
        const int CraneRailLayer=16;
        int CraneDialLayer=>craneDial.aligned.layer;
        const float RailY=7.55f;
        Transform craneRig,craneBeam,craneTrolley,craneShoe,craneWires,craneLever;
        Renderer shoeLens,consoleLens,craneBeacon,operatorLamp;

        static void GantryBox(Fragments batch,V center,float w,float h,float d)
        {
            V offset=V.forward*(d*.5f);
            batch.Beam(center-offset,center+offset,w,h);
        }

        void BuildCraneArt()
        {
            craneRig=Fixture("Bridge repair gantry",Breach);
            craneRig.rotation=Quaternion.LookRotation(Forward);
            Transform overhead=ClueRoot(craneRig,"Runways",V.zero);
            craneBeam=ClueRoot(overhead,"Travelling girder",V.up*RailY);
            craneTrolley=ClueRoot(craneBeam,"Hoist",V.zero);
            craneWires=ClueRoot(craneTrolley,"Wire ropes",V.zero);
            BuildCraneRunways(overhead);
            BuildCraneBridge();
            foreach(var part in overhead.GetComponentsInChildren<Transform>(true))
                part.gameObject.layer=CraneRailLayer;
            BuildCraneMagnet();
            BuildCraneControls();
            craneRig.gameObject.SetActive(false);
        }

        void BuildCraneRunways(Transform runways)
        {
            var paint=new Fragments();
            var bases=new Fragments();
            var steel=new Fragments();
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*4.45f;
                var center=new V(x,RailY,7.12f);
                GantryBox(paint,center-V.up*.27f,.28f,.38f,16.42f);
                GantryBox(bases,center-V.up*.47f,.47f,.085f,16.46f);
                GantryBox(steel,center-V.up*.05f,.49f,.1f,16.46f);
                for(int end=-1;end<=1;end+=2)
                {
                    float z=center.z+end*7.85f;
                    var foot=new V(x,0,z);
                    GantryBox(bases,foot+V.up*.61f,.78f,1.19f,.88f);
                    GantryBox(steel,foot+V.up*1.24f,.84f,.13f,.91f);
                    GantryBox(paint,foot+V.up*4.17f,.43f,5.82f,.46f);
                    GantryBox(bases,foot+V.up*1.71f,.49f,.77f,.52f);
                    GantryBox(paint,foot+V.up*1.71f,.51f,.19f,.54f);
                    GantryBox(bases,foot+V.up*RailY,.56f,.95f,.36f);
                    paint.Beam(foot+V.up*5.16f,foot+V.up*7.15f-V.forward*(end*1.95f),.23f,.26f);
                    GantryBox(bases,foot+V.up*5.19f,.48f,.44f,.52f);
                    // Pairs of exposed bolts on the inboard bearing plates.
                    for(int k=-1;k<=1;k+=2)
                        GantryBox(steel,foot+new V(-side*.246f,5.19f,k*.134f),.047f,.084f,.084f);
                }
            }
            paint.Install(this,runways,"Ochre I beams",Brass);
            bases.Install(this,runways,"Base shoes",Iron);
            steel.Install(this,runways,"Rail heads",Steel);
        }

        void BuildCraneBridge()
        {
            var paint=new Fragments();
            var iron=new Fragments();
            var edge=new Fragments();
            // Open-web truss across the bridge. The two drums pass below it.
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*4.45f;
                GantryBox(iron,new V(x,.24f,0),.56f,.28f,1.87f);
                GantryBox(paint,new V(x,.49f,0),.64f,.33f,1.95f);
                for(int k=-1;k<=1;k+=2)
                {
                    var axle=new V(x,.205f,k*.631f);
                    Disk(craneBeam,Iron,axle-V.right*.34f,.418f,.68f).Rotate(0,90,0);
                    Disk(craneBeam,Silver,axle-V.right*(s*.34f),.216f,.042f).Rotate(0,-s*90,0);
                }
                var line=new V(0,.32f,s*.36f);
                GantryBox(iron,line,9.08f,.13f,.23f);
                GantryBox(paint,line+V.up*.16f,9.35f,.21f,.19f);
                GantryBox(paint,line+V.up*.94f,9.35f,.17f,.19f);
                for(int i=0;i<12;i++)
                {
                    V a=line+new V((i-6)*.75f,i%2==0?.2f:.94f,0);
                    V b=line+new V((i-5)*.75f,i%2==0?.94f:.2f,0);
                    paint.Beam(a,b,.138f,.132f);
                }
                GantryBox(edge,new V(x,.905f,0),.28f,.82f,.728f);
                GantryBox(paint,new V(x,1.24f,0),.52f,.23f,1.04f);
                GantryBox(iron,new V(x,1.4f,0),.36f,.094f,.5f);
                GantryBox(edge,new V(x,1.523f,0),.207f,.182f,.215f);
            }
            paint.Install(this,craneBeam,"Travelling truss",Brass);
            iron.Install(this,craneBeam,"Underslung rails",Iron);
            edge.Install(this,craneBeam,"Safety orange",new Color32(229,92,28,255));

            Bar(craneTrolley,Iron,new V(0,.038f,0),new V(1.62f,.38f,1.23f));
            Bar(craneTrolley,Brass,new V(0,-.222f,0),new V(1.54f,.25f,1.17f));
            for(int s=-1;s<=1;s+=2)
            {
                float x=.51f*s;
                Disk(craneTrolley,Iron,new V(x,-.31f,-.4f),.52f,.8f);
                Disk(craneTrolley,Silver,new V(x,-.31f,-.422f),.32f,.84f);
                Bar(craneWires,Iron,new V(x,-.5f,0),new V(.056f,1,.056f));
            }
            craneWires.localPosition=V.down*.39f;
            craneBeacon=map.Art.Part(craneTrolley,"Beacon",map.Art.Ball,Brass,
                new V(0,.328f,0),new V(.35f,.41f,.35f)).GetComponent<Renderer>();
        }

        void BuildCraneMagnet()
        {
            craneShoe=ClueRoot(craneRig,"Lifting magnet",V.zero);
            // A striped rectangular body makes the working face visible from
            // below. The flat lamp above it reads from the operator's camera.
            Bar(craneShoe,Iron,V.up*.061f,new V(1.56f,.122f,.861f));
            Bar(craneShoe,Brass,V.up*.232f,new V(1.68f,.27f,.93f));
            var stripes=new Fragments();
            for(int s=-1;s<=1;s+=2)
            {
                for(int n=-2;n<=2;n++)
                {
                    V at=new V(n*.315f,.23f,.464f*s);
                    stripes.Beam(at-new V(.072f*s,.134f,0),at+new V(.072f*s,.134f,0),.02f,.129f);
                }
                float x=s*.51f;
                GantryBox(stripes,new V(x,.382f,0),.24f,.056f,.87f);
                Disk(craneShoe,Iron,new V(x,.455f,-.154f),.384f,.308f);
                Disk(craneShoe,Silver,new V(x,.455f,-.166f),.227f,.332f);
            }
            stripes.Install(this,craneShoe,"Hazard bands",Iron);
            Disk(craneShoe,Iron,V.up*.405f,.73f,.057f).Rotate(90,0,0);
            shoeLens=Disk(craneShoe,Brass,V.up*.429f,.585f,.035f).GetComponent<Renderer>();
            shoeLens.transform.Rotate(90,0,0);
            Disk(craneShoe,Iron,V.up*.435f,.28f,.014f).Rotate(90,0,0);
        }

        void BuildCraneControls()
        {
            var console=ClueRoot(craneRig,"Gantry controls",new V(-2.6f,0,10));
            console.localRotation=Quaternion.Euler(0,37,0);
            Bar(console,Iron,V.up*.157f,new V(.52f,.31f,.51f));
            Bar(console,Brass,V.up*.571f,new V(.35f,.71f,.36f));
            // The driver sees the desk light. The sender sees its twin across the gap.
            Bar(console,Iron,new V(0,.667f,-.2f),new V(.69f,.29f,.113f));
            operatorLamp=Bar(console,Brass,new V(0,.667f,-.264f),new V(.578f,.184f,.044f)).GetComponent<Renderer>();
            var desk=ClueRoot(console,"Console",V.up*.925f);
            desk.localRotation=Quaternion.Euler(16,0,0);
            Bar(desk,Brass,V.zero,new V(.94f,.225f,.553f));
            Bar(desk,Iron,V.up*.116f,new V(.865f,.042f,.485f));
            consoleLens=Bar(desk,Jade,new V(0,.144f,-.168f),new V(.71f,.02f,.07f)).GetComponent<Renderer>();
            for(int s=-1;s<=1;s+=2)
            {
                V foot=new V(.271f*s,.171f,.057f);
                Disk(desk,Steel,foot,.18f,.046f).Rotate(90,0,0);
                var stick=ClueRoot(desk,"Joystick",foot);
                if(s==-1)craneLever=stick;
                Bar(stick,Silver,V.up*.11f,new V(.047f,.23f,.047f));
                map.Art.Part(stick,"Hand grip",map.Art.Ball,s<0?Palette.Red:Brass,V.up*.252f,V.one*.148f);
            }
        }

        void PoseCraneArt(bool visible,V magnet,bool loaded,bool aligned,bool active)
        {
            if(craneRig.gameObject.activeSelf!=visible)craneRig.gameObject.SetActive(visible);
            if(!visible)return;
            var delta=magnet-craneShoe.localPosition;
            craneLever.localRotation=active?Quaternion.Euler(Mathf.Clamp(delta.z*195,-24,24),0,
                Mathf.Clamp(-delta.x*195,-24,24)):Quaternion.identity;
            craneBeam.localPosition=new V(0,RailY,magnet.z);
            craneTrolley.localPosition=V.right*magnet.x;
            craneShoe.localPosition=magnet;
            craneWires.localScale=new V(1,RailY-.39f-magnet.y-.455f,1);
            if(!amber)return;
            int rider=ConsoleRider;
            bool powered=JoinedRoad||rider>=0&&CanDriveCrane(rider);
            float load=JoinedRoad?Threshold:rider<0?0:Kg(rider);
            craneDial.Set(load,powered,true);
            float tread=Mathf.Lerp(.096f,.054f,load/Threshold);
            sawPan.localPosition=V.up*Mathf.MoveTowards(sawPan.localPosition.y,tread,Time.fixedDeltaTime*.32f);
            Material power=powered?mint:rider>=0?warning:amber;
            LightCue(sawRing,power);
            LightCue(operatorLamp,power);
            Material signal=active?(aligned?mint:loaded?warning:amber):power;
            LightCue(shoeLens,signal);
            LightCue(consoleLens,signal);
            LightCue(craneBeacon,active&&Time.time% .64f<.32f?warning:signal);
        }
    }
}
