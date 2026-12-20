using UnityEngine;
using static TwoSantas.Game.Palette;
using V = UnityEngine.Vector3;

namespace TwoSantas.Game
{
    // Each room has two sockets. The combined mass stays at six even in the air.
    internal sealed class WinterCourse : MonoBehaviour
    {
        public readonly V[] goals = new V[2];
        public readonly int[] need = new int[2];
        public readonly bool[] lit = new bool[2];
        public V start;
        readonly Transform[] stars = new Transform[2], halos = new Transform[2];
        readonly Transform[] flakes = new Transform[155];
        Palette p;
        int level;
        static Color C(int n) => new Color32((byte)(n>>16),(byte)(n>>8),(byte)n,255);
        static readonly Color Frost=C(0xc7e7fb), Ocean=C(0x23618b), Dark=C(0x233354),
            Berry=C(0xb72848), Leaf=C(0x087969), Mint=C(0x53ffd2), Light=C(0xffde70);
        Transform Part(Mesh mesh,Color c,V pos,V size) => p.Part(transform,"Toy",mesh,c,pos,size);
        Transform Box(Color c,V pos,V size) => Part(p.Cube,c,pos,size);
        Transform Ball(Color c,V pos,float d) => Part(p.Ball,c,pos,V.one*d);
        Transform Glow(Transform t,Color c,float power=1.4f)
        {
            var mat=t.GetComponent<Renderer>().sharedMaterial;
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor",c.linear*power);
            return t;
        }
        void Slab(V center,V size)
        {
            var col=gameObject.AddComponent<BoxCollider>();
            col.center=center;
            col.size=size;
        }
        public Transform lift;
        public float LiftY => lift.position.y;
        public Palette Art => p;
        private readonly System.Collections.Generic.List<Mesh> combined=new System.Collections.Generic.List<Mesh>();
        void Floor(float x,float y,float z,float w,float d,Color color)
        {
            var pos=new V(x,y-.5f,z);
            Slab(pos,new V(w,1,d));
            Box(color,pos-V.up*.11f,new V(w,.78f,d));
            Box(Frost,pos+V.up*.39f,new V(w+.03f,.22f,d+.03f));
        }
        void Ramp(V a,V b,float w)
        {
            var v=b-a;
            var t=Box(Wood,(a+b)*.5f,new V(w,.23f,v.magnitude));
            t.rotation=Quaternion.LookRotation(v);
            t.position-=t.up*.115f;
            t.gameObject.AddComponent<BoxCollider>();
            for(int j=-1;j<=1;j+=2)
            {
                var trim=Box(Gold,t.position+t.right*(j*(w*.5f-.07f))+t.up*.115f,new V(.12f,.025f,v.magnitude));
                trim.rotation=t.rotation;
            }
            for(float d=.35f;d<v.magnitude;d+=.55f)
            {
                var strip=Box(Timber,a+v.normalized*d,new V(w-.32f,.018f,.024f));
                strip.rotation=t.rotation;
            }
        }
        void Lantern(V at)
        {
            Box(Timber,at+V.up*1.4f,new V(.13f,2.8f,.13f));
            Box(Gold,at+V.up*2.7f,new V(.46f,.11f,.46f));
            Glow(Box(Light,at+V.up*3,new V(.34f,.6f,.34f)),Light);
            Part(p.Cone,Dark,at+V.up*3.3f,new V(.8f,.43f,.8f));
            Ball(Gold,at+V.up*3.77f,.16f);
        }
        void Cable(V a,V b)
        {
            V prev=a;
            int n=Mathf.CeilToInt((a-b).magnitude/.68f);
            for(int i=1;i<=n;i++)
            {
                float f=(float)i/n;
                V pt=V.Lerp(a,b,f)-V.up*Mathf.Sin(f*Mathf.PI)*1.38f;
                var v=pt-prev;
                Box(Dark,(pt+prev)/2,new V(v.magnitude+.01f,.042f,.042f)).right=v;
                var color=i%3==0?Light:i%3==1?C(0xff6068):Mint;
                Box(Dark,pt+V.down*.1f,new V(.062f,.2f,.062f));
                Glow(Ball(color,pt+V.down*.24f,.18f),color);
                prev=pt;
            }
        }
        void PineAt(float x,float z,float h)
        {
            var at=new V(x,0,z);
            Tree(at,h);
            Slab(at+V.up*h*.45f,new V(h*.17f,h*.9f,h*.17f));
        }
        void House(float x,float z,float s,Color tint)
        {
            V o=new V(x,0,z);
            Cabin(o,s,tint);
            Slab(o+new V(0,1.34f,0)*s,new V(4,2.68f,3)*s);
            for(int j=-1;j<=1;j+=2)
            {
                for(int m=-1;m<=1;m++)
                {
                    var at=o+new V(2.02f*j,1.54f,m*.91f)*s;
                    Box(Timber,at,new V(.07f,1.32f,.86f)*s);
                    for(int pane=0;pane<4;pane++)
                       Glow(Box(Light,at+new V(j*.054f,.29f*(pane/2*2-1),.18f*(pane%2*2-1))*s,new V(.06f,.49f,.27f)*s),Light);
                    Box(Frost,at+new V(0,-.69f,0)*s,new V(.24f,.11f,.97f)*s);
                }
                var roof=Box(Frost,o+new V(1.21f*j,3.74f,.0f)*s,new V(3.68f,.365f,3.82f)*s);
                roof.Rotate(0,0,-j*45);
                roof.gameObject.AddComponent<BoxCollider>();
            }
            Slab(o+new V(1.34f,4.16f,.35f)*s,new V(.64f,2,.72f)*s);
        }
        public void Build()
        {
            p=gameObject.AddComponent<Palette>();
            var previous=Random.state;Random.InitState(1220);
            // The town has two banks, an open ravine and a walkable lower ice channel.
            Floor(0,0,-13,64,30,Ocean);
            Floor(0,0,21,64,22,Ocean);
            Floor(0,-5,6,64,8,Ocean);
            for(int side=-1;side<=1;side+=2)
            {
                var wall=new V(0,-2.89f,6+side*4.33f);
                Box(Ocean,wall,new V(28,4.25f,.68f));
                Slab(wall,new V(28,4.25f,.68f));
                for(int i=0;i<20;i++)
                    Part(p.Cone,Frost,new V(-13.3f+i*1.38f,-.62f,6+side*3.93f),new V(.36f,Random.Range(.6f,1.9f),.48f)).Rotate(180,0,0);
            }
            for(int j=-1;j<=1;j+=2)
            {
                Floor(23*j,0,6,18,8,Ocean);
                Slab(new V(j*32f,4,0),new V(.5f,22,70));
                Slab(new V(0,4,2+j*30),new V(66,22,.5f));
                Ramp(new V(4*j,-5,6),new V(14*j,.05f,6),3.4f);
                for(int k=0;k<6;k++)
                {
                    House(j*(15+k%2*7),-20+k/2*8,1.25f+k%3*.14f,k%2==0?Berry:Ocean);
                    if(k%2==0) House(j*(9+k*3.6f),25,1.6f,k==2?Leaf:Berry);
                }
                House(8.9f*j,-9,1.5f,j>0?Berry:Ocean);
                House(8.5f*j,-22,1.2f,Leaf);
                House(16.5f*j,16,1.45f,Berry);
                PineAt(6*j,-15,5.7f); PineAt(6.7f*j,-13.7f,3.4f);
                PineAt(10*j,-2,6.8f); PineAt(13*j,-3,5.7f);
                PineAt(11*j,15,7); PineAt(8*j,26,5);
                PineAt(22*j,6,7);
                for(int k=0;k<12;k++)
                {
                    PineAt(j*Random.Range(26f,30),-24+k*4.6f,Random.Range(4f,10));
                    PineAt(-25+k*4.45f,2+j*Random.Range(26f,28),Random.Range(5f,10));
                }
                for(int i=0;i<4;i++) Lantern(new V(j*5.05f,0,-19+i*4.9f));
                for(int i=0;i<3;i++)
                {
                    float z=-12.6f+6.4f*i;
                    V pt=new V(6*j,0,z);
                    Box(Timber,pt+V.up*3.25f,new V(.23f,6.5f,.23f));
                    Ball(Gold,pt+V.up*6.63f,.38f);
                    if(j==1)Cable(pt+V.up*6.36f,pt+V.up*6.36f+V.left*12);
                }
            }
            for(int k=0;k<44;k++)
            {
                float a=k*.1428f;
                V o=new V(Mathf.Sin(a)*46,-9,Mathf.Cos(a)*46);
                float h=Random.Range(14f,30f);
                Part(p.Cone,C(0x466099),o,new V(18,h,18));
                Part(p.Cone,C(0xc9eafa),o+V.up*h*.69f,new V(5.7f,.325f*h,5.7f));
            }
            for(int i=0;i<25;i++)
            {
                V pt=new V(Mathf.Sin(i*2.1f)*.3f,0,-21+i*.9f);
                for(int j=-1;j<=1;j++)
                    Part(p.Ball,i%2==0?C(0x9cbfdc):C(0xa8cfed),pt+V.right*(j*1.15f),new V(1.11f,.043f,.83f));
            }
            PineAt(0,.1f,8.2f);
            for(int j=0;j<5;j++)
            for(int k=0;k<15;k++)
            {
                float a=k*.419f+j;
                float radius=2.55f-j*.355f;
                var c=k%3==0?Gold:k%3==1?Red:Mint;
                V pos=new V(Mathf.Cos(a)*radius,1.74f+j*1.28f+Mathf.Sin(a*3)*.17f,Mathf.Sin(a)*radius+.1f);
                Glow(Ball(c,pos,.24f),c,.75f);
            }
            Parcels(-1.3f,0,-1.72f);Parcels(1.7f,0,-1.22f);
            // Ramps and cargo form a continuous alternate route across the rooftops.
            Ramp(new V(-12.7f,0,-19),new V(-12.7f,3.9f,-11.7f),2.5f);
            Floor(-12.4f,3.9f,-9,3.4f,5.5f,Berry);
            Ramp(new V(-12.6f,3.9f,-6.3f),new V(-12.6f,2,2.5f),2.6f);
            Island(-9,2,1.8f,5.5f,4,Ocean);
            Ramp(new V(-4.6f,0,-4.2f),new V(-8.5f,2.02f,.3f),2.75f);
            Ramp(new V(-9,2.01f,3.7f),new V(-9,2.01f,10.5f),2.6f);
            for(int j=0;j<3;j++)
            {
                float x=-5.5f+j*3.7f,z=4.1f+j*1.87f;
                Island(x,2.1f+j*.55f,z,2.5f,2.5f,j==1?Leaf:Berry);
            }
            Island(6,3.8f,8.7f,4,4,Ocean);
            // Recovery route for someone who missed a jump.
            Ramp(new V(8,0,17.5f),new V(6,3.82f,10.6f),2.3f);
            Floor(-9,2,12,5,3.4f,Leaf);
            Ramp(new V(-9,2,13.65f),new V(-9,0,18),2.7f);
            Island(5.4f,7,20,5,5,Berry);
            Floor(5.4f,5.5f,20,4.7f,4.7f,Timber);
            Slab(new V(5.4f,2.5f,20),new V(4.5f,5,4.5f));
            Box(Berry,new V(5.4f,2.5f,20),new V(4.5f,5,4.5f));
            for(int i=1;i<=5;i++)Box(Timber,new V(5.4f,i-.4f,20),new V(4.56f,.085f,4.56f));
            for(int i=0;i<4;i++)Lantern(new V(-3+i*2,0,21.5f));
            for(int k=0;k<8;k++)
            {
                var spot=new V(17.4f+k%2*3,0,2.4f+k*.9f);
                Parcels(spot.x,0,spot.z);
            }
            // Stop floating players without pushing the camera under this invisible ceiling.
            var ceiling=new GameObject("Flight limit");
            ceiling.transform.SetParent(transform,false);
            ceiling.transform.localPosition=V.up*8.91f;
            ceiling.layer=LayerMask.NameToLayer("Ignore Raycast");
            ceiling.AddComponent<BoxCollider>().size=new V(70,.5f,70);
            // Counterweight rails stay outside the lift footprint.
            for(int j=-1;j<=1;j+=2){
                var at=new V(3.6f+j*1.99f,0,-4.24f);
                Box(Timber,at+V.up*2.4f,new V(.22f,4.8f,.22f));
                Slab(at+V.up*2.4f,new V(.22f,4.8f,.22f));
                for(int n=0;n<5;n++)Box(Gold,at+V.up*(n+.35f),new V(.25f,.09f,.25f));
                Glow(Ball(Light,at+V.up*4.9f,.36f),Light);
            }
            Bake();
            lift=new GameObject("Counterweight").transform;lift.SetParent(transform);
            lift.position=new V(3.6f,0,-6);
            var baseBoard=Box(Berry,lift.position+V.down*.31f,new V(3.7f,.62f,3.7f));
            baseBoard.SetParent(lift,true);baseBoard.gameObject.AddComponent<BoxCollider>();
            Box(Gold,lift.position+V.down*.13f,new V(3.74f,.09f,3.74f)).SetParent(lift,true);
            for(int i=0;i<2;i++)Goal(i,V.zero,0);
            for(int i=0;i<flakes.Length;i++)
                flakes[i]=Ball(Frost,new V(Random.Range(-18f,18),Random.Range(-4f,13),Random.Range(-22f,22)),Random.Range(.018f,.065f));
            Random.state=previous;
            Configure(0);
        }
        void Bake()
        {
            // Merge static artwork by material without merging its collision hulls.
            var groups=new System.Collections.Generic.Dictionary<Material,System.Collections.Generic.List<CombineInstance>>();
            foreach(var filter in GetComponentsInChildren<MeshFilter>())
            {
                var r=filter.GetComponent<MeshRenderer>();
                if(!groups.TryGetValue(r.sharedMaterial,out var list))groups.Add(r.sharedMaterial,list=new System.Collections.Generic.List<CombineInstance>());
                list.Add(new CombineInstance{mesh=filter.sharedMesh,transform=filter.transform.localToWorldMatrix});
                if(filter.GetComponent<BoxCollider>()){Destroy(filter);Destroy(r);}
                else Destroy(filter.gameObject);
            }
            foreach(var g in groups)
            {
                var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                mesh.CombineMeshes(g.Value.ToArray());
                combined.Add(mesh);
                var part=new GameObject("Scenery");
                part.transform.SetParent(transform);
                part.AddComponent<MeshFilter>().sharedMesh=mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial=g.Key;
            }
        }
        void OnDestroy(){foreach(var m in combined)Destroy(m);}
        readonly Transform[] sockets=new Transform[2];
        public void Configure(int index)
        {
            level=index;
            need[0]=4+index; need[1]=2-index;
            start=index==0?new V(0,.03f,-17):index==1?new V(-3,.03f,-5.1f):new V(-1,.03f,14.5f);
            goals[0]=index==0?new V(-3.6f,0,-6):index==1?new V(-9,2,1.65f):new V(-1,0,18.5f);
            goals[1]=index==0?new V(3.6f,0,-6):index==1?new V(6,3.8f,8.7f):new V(5.4f,7,20);
            for(int i=0;i<2;i++){lit[i]=false;sockets[i].position=goals[i];}
        }
        public float MoveLift(float step,bool activated)
        {
            float h=LiftY;
            float next=Mathf.MoveTowards(h,activated?3.4f:0,step*2.25f);
            lift.position=new V(3.6f,next,-6);
            if(level==0){goals[1]=lift.position;sockets[1].position=lift.position;}
            return next-h;
        }
        void Island(float x,float y,float z,float w,float d,Color side)
        {
            var o=new V(x,y,z);
            Slab(o+V.down*.64f,new V(w,1.28f,d));
            Box(side,o+V.down*.77f,new V(w-.04f,1.16f,d-.04f));
            Box(Dark,o+V.down*1.35f,new V(w-.32f,.3f,d-.28f));
            Box(Gold,o+V.down*1.12f,new V(w+.02f,.085f,d+.02f));
            Box(Frost,o+V.down*.16f,new V(w,.32f,d));
            for(float i=-w/2+.32f;i<w/2-.1f;i+=.52f)
            {
                float h=Random.Range(.26f,.7f);
                Part(p.Ball,Frost,o+new V(i,-.28f,-d/2+.04f),new V(.64f,h,.29f));
                if(h>.56f) Part(p.Cone,Frost,o+new V(i,-.42f,-d/2),new V(.18f,h*.76f,.18f)).Rotate(180,0,0);
            }
            for(float i=-w/2+.39f;i<w/2-.12f;i+=.74f)
            {
                var pt=o+new V(i,-.73f,-d/2-.045f);
                Box(Dark,pt,new V(.18f,.22f,.14f));
                Glow(Ball(Light,pt+V.back*.1f,.16f),Light);
            }
            for(int i=0;i<2;i++)
                Box(side,o+new V((w/2-.35f)*(i*2-1),-.78f,0),new V(.21f,.83f,d+.03f));
        }
        void Goal(int id,V o,int mass)
        {
            var socket=sockets[id]=new GameObject("Star socket").transform;
            socket.SetParent(transform);
            int first=transform.childCount;
            Part(p.Ball,Dark,o,new V(2.32f,.19f,2.32f));
            Part(p.Ball,Gold,o+V.up*.035f,new V(2.14f,.19f,2.14f));
            Part(p.Ball,Dark,o+V.up*.077f,new V(1.82f,.15f,1.82f));
            halos[id]=Glow(Part(p.Ball,Mint,o+V.up*.09f,new V(2.17f,.2f,2.17f)),Mint);
            halos[id].gameObject.SetActive(false);
            stars[id]=Glow(Part(p.Star,Light,o+V.up*.56f,V.one*.78f),Light,.36f);
            for(int i=0;i<12;i++)
            {
                float a=i*Mathf.PI/6;
                Ball(Gold,o+new V(Mathf.Sin(a)*1.14f,.045f,Mathf.Cos(a)*1.14f),.092f);
            }
            while(transform.childCount>first)transform.GetChild(first).SetParent(socket,true);
        }
        void Tree(V o,float h)
        {
            Box(Timber,o+V.up*h*.23f,new V(.15f,.48f,.15f)*h);
            for(int i=0;i<3;i++)
            {
                var point=o+V.up*h*(.16f+i*.22f);
                float w=.65f-i*.115f;
                Part(p.Cone,i==1?Leaf:Fir,point,new V(w,.43f,w)*h);
                Part(p.Cone,Frost,point+V.up*.074f*h,new V(w*.88f,.37f,w*.88f)*h);
            }
            if(h>3.5f) Glow(Part(p.Star,Light,o+V.up*h*1.07f,V.one*.133f*h),Light);
        }
        void Parcels(float x,float y,float z)
        {
            for(int i=0;i<3;i++)
            {
                float d=.56f+i*.11f;
                var pos=new V(x+i*.52f,y+d/2,z-(i==1?.58f:0));
                Box(i==0?Red:i==1?Leaf:Berry,pos,V.one*d);
                Box(Gold,pos,new V(d*.19f,d+.02f,d+.02f));
                Box(Gold,pos,new V(d+.02f,d+.02f,d*.19f));
                Ball(Gold,pos+V.up*.52f*d,.2f);
            }
        }
        void Cabin(V o,float s,Color color)
        {
            void B(Color c,float x,float y,float z,float w,float h,float d,float a=0)
            { Box(c,o+new V(x,y,z)*s,new V(w,h,d)*s).Rotate(0,0,a); }
            B(color,0,1.35f,0,4,3,3);
            B(color,0,2.7f,0,2.8f,2.8f,2.99f,45);
            for(int j=-1;j<=1;j+=2)
            {
                B(Dark,1.21f*j,3.51f,0,3.7f,.25f,3.8f,-j*45);
                B(Frost,1.21f*j,3.74f,0,3.68f,.36f,3.81f,-j*45);
                B(Timber,j*1.88f,1.4f,-1.54f,.22f,2.85f,.2f);
                for(int k=0;k<4;k++)
                    Glow(Box(Light,o+new V((.85f+.44f*(k%2))*j,1.16f+.62f*(k/2),-1.54f)*s,new V(.38f,.55f,.13f)*s),Light);
                for(int i=0;i<6;i++) Glow(Ball(i%2==0?Mint:Light,o+new V(j*(.16f+i*.4f),4.32f-i*.4f,-1.96f)*s,.15f*s),i%2==0?Mint:Light);
            }
            B(Timber,0,.95f,-1.57f,1,2,.23f);
            B(Berry,1.34f,4.16f,.35f,.64f,1.95f,.72f);
            B(Frost,1.34f,5.16f,.35f,.79f,.24f,.85f);
            Glow(Part(p.Star,Light,o+new V(0,3.12f,-1.58f)*s,V.one*.86f*s),Light);
        }
        void Update()
        {
            for(int i=0;i<2;i++)
            {
                halos[i].gameObject.SetActive(lit[i]);
                var star=stars[i];
                star.position=goals[i]+V.up*((lit[i]?2.35f:1.02f)+.1f*Mathf.Sin(Time.time*3+i));
                star.rotation=Quaternion.Euler(0,Time.time*68,Time.time*14);
            }
            foreach(var t in flakes)
            {
                var pos=t.position;
                pos.y-=Time.deltaTime*(.4f+t.localScale.x*14);
                if(pos.y< -4)pos.y=12;
                pos.x+=Time.deltaTime*.18f*Mathf.Sin(Time.time+pos.z);
                t.position=pos;
            }
        }
    }
}
