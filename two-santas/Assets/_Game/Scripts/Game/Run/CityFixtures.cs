using UnityEngine;
using static TwoSantas.Game.CityRoute;
using static TwoSantas.Game.Palette;
using V = UnityEngine.Vector3;

namespace TwoSantas.Game
{
    // Fixtures attach to the park, crossing and bridge of the installed island.
    public sealed partial class SnowRun
    {
        static readonly Color Iron=new Color32(44,59,69,255), Brass=new Color32(245,164,42,255),
            Enamel=new Color32(255,246,209,255), Jade=new Color32(29,181,126,255);
        readonly Transform[] leaves=new Transform[2], barricades=new Transform[2];
        readonly BoxCollider[] blockers=new BoxCollider[2];
        readonly Dial[] meters=new Dial[3];
        GameObject bridgeArm;
        Transform fountainLamp,phoneLamp;
        float opening,scatter;

        Transform Fixture(string name,V position)
        {
            var root=new GameObject(name).transform;
            root.SetParent(map.transform,false);
            root.position=position;
            return root;
        }
        Transform Bar(Transform root,Color c,V at,V size)
            =>map.Art.Part(root,"Trim",map.Art.Cube,c,at,size);

        sealed class Dial
        {
            public Transform needle,plate;
            public BoxCollider deck;
            public readonly Transform[] segments=new Transform[21];
            public int number=-1;
            public float shown;
            static readonly int[] codes={63,6,91,79,102,109,125,7,127,111};
            public void Set(float mass,bool latch,bool pressure)
            {
                shown=Mathf.MoveTowards(shown,mass,Time.fixedDeltaTime*320);
                float shake=pressure&&!latch&&mass>100?2.5f*Mathf.Sin(49*Time.time):0;
                needle.localRotation=Quaternion.AngleAxis(80-shown+shake,V.forward);
                if(!pressure&&!deck)plate.localPosition=V.up*.065f;
                int kg=Mathf.FloorToInt(mass+.0001f);
                if(number==kg)return;
                number=kg;
                for(int d=0;d<3;d++)
                {
                    int value=kg/(d==0?100:d==1?10:1);
                    int mask=value==0&&d<2?0:codes[value%10];
                    for(int k=0;k<7;k++)segments[d*7+k].gameObject.SetActive((mask&(1<<k))!=0);
                }
            }
        }
        Dial MakeScale(V at,int side,Color tint,bool pressure=false,int target=0)
        {
            var dial=new Dial();
            var root=Fixture(pressure?"Park pressure switch":target>0?"Bridge weigh station":"Street scale",at);
            root.rotation=target>0?Quaternion.LookRotation(Forward):Quaternion.Euler(0,90,0);
            const float span=1.94f;
            if(pressure)BuildPress(root,dial);
            else
            {
                Bar(root,Iron,V.up*.018f,new V(span,.052f,span));
                dial.plate=Bar(root,tint,V.up*.065f,new V(span-.09f,.072f,span-.09f));
                var plate=dial.plate;
                Bar(plate,Enamel,V.up*.48f,new V(.91f,.18f,.91f));
                Bar(plate,Iron,V.up*.6f,new V(.85f,.16f,.85f));
                for(int s=-1;s<=1;s+=2)
                {
                    Bar(plate,tint,new V(.135f*s,.72f,-.04f),new V(.14f,.16f,.22f));
                    Bar(plate,tint,new V(.135f*s,.72f,.13f),new V(.14f,.16f,.08f));
                }
                // Smooth metal edges. The visible pan moves independently of the shallow approach.
                var lip=root.gameObject.AddComponent<BoxCollider>();
                lip.center=V.up*.026f;lip.size=new V(span,.052f,span);
                if(target>0)BuildWeighPad(root,dial,side,target);
            }
            var head=new GameObject("kg").transform;
            head.SetParent(root,false);
            head.localPosition=new V((pressure?1.62f:1.05f)*side,1.48f,.82f);
            Bar(head,Iron,V.down*.75f,new V(.09f,1.5f,.09f));
            Bar(head,Iron,V.zero,new V(1.06f,.88f,.16f));
            Bar(head,tint,V.up*.39f+V.back*.09f,new V(1.05f,.085f,.04f));
            Bar(head,Enamel,new V(0,.13f,-.09f),new V(.98f,.33f,.04f));
            for(int n=0;n<=16;n++)
            {
                var q=Quaternion.AngleAxis(80-n*10,V.forward);
                bool mark=pressure&&n==11||target>0&&n*10==target;
                var tick=Bar(head,mark?Red:Iron,new V(0,-.012f,-.12f)+q*V.up*.266f,
                    new V(mark?.043f:.014f,mark?.115f:n%4==0?.068f:.04f,.015f));
                tick.localRotation=q;
            }
            dial.needle=new GameObject("Pointer").transform;
            dial.needle.SetParent(head,false);dial.needle.localPosition=new V(0,-.01f,-.14f);
            Bar(dial.needle,Red,V.up*.12f,new V(.026f,.25f,.022f));
            for(int i=0;i<3;i++)
            for(int k=0;k<7;k++)
            {
                var xy=k switch
                {
                    0=>new V(0,2,0),1=>new V(1,1,0),2=>new V(1,-1,0),3=>new V(0,-2,0),
                    4=>new V(-1,-1,0),5=>new V(-1,1,0),_=>V.zero
                };
                var size=xy.x==0?new V(.121f,.028f,.02f):new V(.028f,.118f,.02f);
                dial.segments[i*7+k]=Bar(head,Enamel,new V((i-1)*.226f,-.226f,-.1f)+xy*.071f,size);
            }
            return dial;
        }

        Transform Signal(V position)
        {
            var at=Fixture("Emergency beacon",position);
            Bar(at,Iron,V.up*.048f,new V(.44f,.096f,.44f));
            Bar(at,Enamel,V.up*.115f,new V(.35f,.06f,.35f));
            return map.Art.Part(at,"Lens",map.Art.Ball,Brass,V.up*.24f,new V(.3f,.29f,.3f));
        }
        // A short canvas shelter on the crest marks the cooling point from the approach.
        void BridgeShade()
        {
            var roof=Fixture("Bridge shade",Crest-Forward*3.8f);
            roof.rotation=Quaternion.LookRotation(Forward);
            var canvas=new Color32(32,154,158,255);
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*5.35f;
                for(int k=-1;k<=1;k++)
                {
                    Bar(roof,Iron,new V(x,2.8f,k*5.85f),new V(.15f,5.6f,.16f));
                    Bar(roof,Enamel,new V(x,.92f,k*5.85f),new V(.18f,.18f,.19f));
                    Bar(roof,Iron,new V(x*.5f,5.99f,k*5.85f),new V(5.51f,.15f,.15f))
                        .Rotate(0,0,-side*10);
                }
                Bar(roof,Iron,new V(x,5.5f,0),new V(.18f,.19f,12.1f));
                for(int row=-3;row<=3;row++)
                {
                    var panel=Bar(roof,row%3==0?Enamel:canvas,new V(x*.5f,6.1f,row*1.75f),new V(5.44f,.09f,1.75f));
                    panel.Rotate(0,0,-side*10);
                }
                Bar(roof,canvas,new V(x*.5f,5.8f,-6.11f),new V(5.43f,.56f,.08f)).Rotate(0,0,-side*10);
            }
        }
        void BuildCity()
        {
            BridgeShade();
            meters[0]=MakeScale(Scale(0),-1,Red);
            meters[1]=MakeScale(Scale(1),1,Green);
            meters[2]=MakeScale(Switch,1,Brass,true);
            for(int lane=0;lane<2;lane++)
                weighScales[lane]=MakeScale(Pad(lane),lane==0?-1:1,lane==0?Jade:Brass,false,lane==0?LightLoad:CargoTarget);
            fountainLamp=Signal(Fountain+new V(-4.04f,0,.79f));
            phoneLamp=Signal(Phone+new V(.61f,0,.35f));
            var source=GetComponent<GameRoot>();
            // Copies made by the previous IslandScene tool pre-date the serialized references.
            if(!source.bridgeArm || source.barriers==null || source.barriers.Length!=2)
            {
                var found=new System.Collections.Generic.List<GameObject>();
                foreach(var root in gameObject.scene.GetRootGameObjects())
                foreach(var mesh in root.GetComponentsInChildren<MeshRenderer>())
                {
                    if(mesh.name.StartsWith("SM_BarrierGatePart"))source.bridgeArm=mesh.gameObject;
                    if(mesh.name.StartsWith("SM_TrafficBarrier")&&mesh.bounds.center.z>105&&mesh.bounds.center.x< -50)
                        found.Add(mesh.gameObject);
                }
                source.barriers=found.ToArray();
            }
            bridgeArm=source.bridgeArm;
            for(int i=0;i<2;i++)
            {
                int sign=2*i-1;
                var leaf=leaves[i]=Fixture("Sliding ironwork",Gate);
                var box=leaf.gameObject.AddComponent<BoxCollider>();
                box.size=new V(.25f,3.24f,1.92f);
                box.center=new V(0,1.62f,0);
                for(int n=0;n<7;n++)
                    Bar(leaf,Iron,new V(0,1.53f,-.86f+n*.287f),new V(.093f,2.86f,.078f));
                foreach(float y in new[]{.21f,.82f,2.64f,2.91f})
                    Bar(leaf,Iron,new V(0,y,0),new V(.14f,.125f,1.92f));
                Bar(leaf,Brass,new V(0,1.54f,-.85f*sign),new V(.19f,2.95f,.16f));
                for(int n=0;n<3;n++)
                    Bar(leaf,Enamel,new V(0,.92f+n*.32f,-.85f*sign),new V(.2f,.14f,.17f));
                // The two unbatched construction props came from the near end of this road.
                var obj=source.barriers[i];
                var block=obj.transform;
                var renderer=obj.GetComponent<MeshRenderer>();
                var frame=Fixture("Road closure",CityRoute.Wall+Across*(sign*1.68f));
                frame.rotation=Quaternion.LookRotation(Forward,V.up)*Quaternion.Euler(15,0,0);
                block.rotation=Quaternion.LookRotation(Forward,V.up);
                block.position+=frame.position+V.up*1.22f-renderer.bounds.center;
                block.SetParent(frame,true);
                block.localRotation=Quaternion.identity;
                foreach(var col in obj.GetComponents<Collider>())col.enabled=false;
                blockers[i]=frame.gameObject.AddComponent<BoxCollider>();
                blockers[i].center=new V(0,1.2f,0);
                blockers[i].size=new V(3.36f,2.4f,.5f);
                barricades[i]=frame;
            }
        }
        void SetFixtures(bool snap)
        {
            float gap=Stage<2?0:Stage==2?Gap:3.86f;
            opening=snap?gap:Mathf.MoveTowards(opening,gap,Time.fixedDeltaTime*4.6f);
            float target=Stage<Shore?0:1;
            scatter=snap?target:Mathf.MoveTowards(scatter,target,Time.fixedDeltaTime*2.4f);
            for(int i=0;i<2;i++)
            {
                int sign=i*2-1;
                leaves[i].position=Gate+V.forward*(sign*(.96f+opening*.5f));
                leaves[i].gameObject.SetActive(opening<3.85f);
                blockers[i].enabled=Stage<Shore;
                var part=barricades[i];
                part.position=CityRoute.Wall+Across*(sign*(1.68f+scatter*2.85f))+Forward*scatter*1.8f+
                    V.up*(Mathf.Sin(scatter*Mathf.PI)*1.25f-scatter*.4f);
                part.rotation=Quaternion.LookRotation(Forward,V.up)*Quaternion.Euler(15+scatter*74,sign*scatter*23,0);
            }
            if(bridgeArm)bridgeArm.SetActive(!CargoLoaded);
            fountainLamp.gameObject.SetActive(Stage<=3);
            phoneLamp.gameObject.SetActive(Stage<=4);
        }
    }
}
