using UnityEngine;
using static TwoSantas.Game.Palette;
using V = UnityEngine.Vector3;

namespace TwoSantas.Game
{
    // The left socket needs a minimum weight, the right one carries a maximum.
    internal sealed class WinterCourse : MonoBehaviour
    {
        public readonly V[] goals = new V[2];
        public readonly int[] need = new int[2];
        public readonly bool[] lit = new bool[2];
        public V start;
        public readonly V summitStart=new V(-1.65f,0,10.75f);
        public readonly V[] summitSteps={
            new V(1.1f,1.4f,10.75f), new V(1.1f,2.8f,13.5f),
            new V(3.85f,4.2f,13.5f), new V(3.85f,5.6f,16.25f)
        };
        static readonly V summit=new V(5.4f,7,20);
        // Ground coordinates. The visible food bobs independently of the pickup radius.
        static readonly V[] foodSpots={
            new V(-3.65f,0,-13.5f), new V(3.65f,0,-13.5f), new V(0,0,-5.6f),
            new V(-12.4f,3.9f,-9), new V(-7,2,.85f), new V(7.3f,3.8f,7.4f),
            new V(-3,-5,6), new V(3,-5,6), new V(-10.55f,2,12),
            new V(-4.2f,0,14.5f), new V(-3.75f,0,19.6f), new V(9.75f,0,19.4f)
        };
        Transform[] meals;
        bool[] savedFood;
        public int FoodCount=>meals.Length;
        bool city;
        public V FoodAt(int index)=>city?CityRoute.Cookies[index]:foodSpots[index];
        public bool HasFood(int index)=>meals[index].parent.gameObject.activeSelf;
        public int FoodTaken
        {
            get
            {
                int count=0;
                for(int i=0;i<FoodCount;i++)if(!HasFood(i))count++;
                return count;
            }
        }
        public void TakeFood(int index)
        {
            meals[index].parent.gameObject.SetActive(false);
            RefreshCookies();
        }
        void RefreshCookies()
        {
            if(!city)return;
            // Hide unused locations once the bag is full without marking them as collected.
            bool available=FoodTaken<CityRoute.CookieSlots;
            foreach(var meal in meals)meal.gameObject.SetActive(available);
        }
        public void ResetFood()
        {
            for(int i=0;i<FoodCount;i++) savedFood[i]=true;
            RestoreFood();
        }
        public void SaveFood()
        {
            for(int i=0;i<FoodCount;i++) savedFood[i]=HasFood(i);
        }
        public void RestoreFood()
        {
            for(int i=0;i<FoodCount;i++) meals[i].parent.gameObject.SetActive(savedFood[i]);
            RefreshCookies();
        }
        readonly Transform[] stars = new Transform[2], halos = new Transform[2];
        Transform[] flakes;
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
        V LiftBase => new V(3.6f,0,-6);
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
        void WinterVillage()
        {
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
                // Leave a sightline behind the player on the two western ramps.
                if(j>0){PineAt(10,-2,6.8f); PineAt(13,-3,5.7f);}
                else {PineAt(-10.5f,-4.45f,4.6f); PineAt(-16,-1.35f,5.7f);}
                PineAt(11*j,15,7); PineAt(8*j,26,5);
                PineAt(22*j,6,7);
                for(int k=0;k<12;k++)
                {
                    PineAt(j*Random.Range(26f,30),-24+k*4.6f,Random.Range(4f,10));
                    PineAt(-25+k*4.45f,2+j*Random.Range(26f,28),Random.Range(5f,10));
                }
                for(int i=0;i<4;i++)
                    Lantern(j<0&&i==3?new V(-6.7f,0,-5.4f):new V(j*5.05f,0,-19+i*4.9f));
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
        }

        public void Build(bool islandCity=false)
        {
            city=islandCity;
            p=gameObject.AddComponent<Palette>();
            meals=new Transform[city?CityRoute.Cookies.Length:foodSpots.Length];
            savedFood=new bool[meals.Length];
            if(city)
            {
                for(int i=0;i<FoodCount;i++)BuildCookie(i);
                ResetFood();
                return;
            }
            var previous=Random.state;Random.InitState(1220);
            WinterVillage();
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
            Island(summit.x,summit.y,summit.z,5,5,Berry);
            Floor(5.4f,5.5f,20,4.7f,4.7f,Timber);
            Slab(new V(5.4f,2.5f,20),new V(4.5f,5,4.5f));
            Box(Berry,new V(5.4f,2.5f,20),new V(4.5f,5,4.5f));
            for(int i=1;i<=5;i++)Box(Timber,new V(5.4f,i-.4f,20),new V(4.56f,.085f,4.56f));
            WinterParcels();
            SummitTrail();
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
            lift.position=LiftBase;
            var baseBoard=Box(Berry,lift.position+V.down*.31f,new V(3.7f,.62f,3.7f));
            baseBoard.SetParent(lift,true);baseBoard.gameObject.AddComponent<BoxCollider>();
            Box(Gold,lift.position+V.down*.13f,new V(3.74f,.09f,3.74f)).SetParent(lift,true);
            for(int i=0;i<2;i++)Goal(i,V.zero,0);
            for(int i=0;i<FoodCount;i++)BuildFood(i);
            ResetFood();
            flakes=new Transform[155];
            for(int i=0;i<flakes.Length;i++)
                flakes[i]=Ball(Frost,new V(Random.Range(-18f,18),Random.Range(-4f,13),Random.Range(-22f,22)),Random.Range(.018f,.065f));
            Random.state=previous;
            Configure(0);
        }
        void WinterParcels()
        {
            for(int i=0;i<4;i++)Lantern(new V(-3+i*2,0,21.5f));
            for(int k=0;k<8;k++)
            {
                var spot=new V(17.4f+k%2*3,0,2.4f+k*.9f);
                Parcels(spot.x,0,spot.z);
            }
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
            need[0]=index==0?105:index==1?85:70;
            need[1]=index==0?90:index==1?75:60;
            if(index==0)lift.position=LiftBase;
            start=index==0?new V(0,.03f,-17):index==1?new V(-3,.03f,-5.1f):new V(-1,.03f,14.5f);
            goals[0]=index==0?new V(-3.6f,0,-6):index==1?new V(-9,2,1.65f):new V(-1,0,18.5f);
            goals[1]=index==0?lift.position:index==1?new V(6,3.8f,8.7f):summit;
            for(int i=0;i<2;i++){lit[i]=false;sockets[i].position=goals[i];}
        }
        public float MoveLift(float step,bool activated)
        {
            float h=LiftY;
            float next=Mathf.MoveTowards(h,activated?3.4f:LiftBase.y,step*2.25f);
            lift.position=new V(3.6f,next,-6);
            if(level==0){goals[1]=lift.position;sockets[1].position=lift.position;}
            return next-h;
        }
        void SummitTrail()
        {
            // Flat chevrons lead from the far bank up a staircase of wrapped gifts.
            void Arrow(V origin,V target)
            {
                var direction=Quaternion.LookRotation(V.ProjectOnPlane(target-origin,V.up));
                for(int side=-1;side<=1;side+=2)
                {
                    var point=origin+direction*new V(.21f*side,.018f,0);
                    var rotation=direction*Quaternion.Euler(0,-side*38,0);
                    Box(Leaf,point,new V(.29f,.03f,.86f)).rotation=rotation;
                    Box(Mint,point+V.up*.018f,new V(.12f,.02f,.72f)).rotation=rotation;
                }
            }
            Arrow(new V(-4.65f,0,11.35f),summitStart);
            Arrow(summitStart,summitSteps[0]);
            for(int i=0;i<summitSteps.Length;i++)
            {
                V at=summitSteps[i];
                Island(at.x,at.y,at.z,2.5f,2.5f,i%2==0?Berry:Leaf);
                Box(Gold,at+V.down*.78f,new V(.32f,.94f,2.52f));
                Box(Gold,at+V.down*.78f,new V(2.52f,.94f,.32f));
                for(int side=-1;side<=1;side+=2)
                    Glow(Ball(Light,at+new V(side*1.07f,.04f,-1.07f),.16f),Light);
                Arrow(at,i+1<summitSteps.Length?summitSteps[i+1]:summit);
            }
        }
        void BuildCookie(int index)
        {
            var anchor=new GameObject("Cookie "+index).transform;
            anchor.SetParent(transform,false);
            anchor.localPosition=FoodAt(index);
            var snack=meals[index]=new GameObject("Chocolate chip").transform;
            snack.SetParent(anchor,false);
            p.Part(snack,"Crust",p.Ball,C(0xbe6225),V.zero,new V(.84f,.84f,.26f));
            p.Part(snack,"Dough",p.Ball,C(0xffbb54),V.zero,new V(.78f,.78f,.32f));
            for(int side=-1;side<=1;side+=2)
            for(int k=0;k<6;k++)
            {
                var at=Quaternion.Euler(0,0,72*k+index*41)*V.up*(k==5?0:.235f);
                at.z=side*(k==5?.147f:.113f);
                p.Part(snack,"Chip",p.Ball,C(0x522623),at,V.one*(k==5?.145f:.12f));
            }
        }
        void BuildFood(int index)
        {
            // Keep the marker on the ground, with only the snack and glints moving.
            bool apple=index%2==0;
            var marker=new GameObject("Snack "+index).transform;
            marker.SetParent(transform,false);
            marker.localPosition=FoodAt(index);
            p.Part(marker,"Base",p.Ball,Leaf,V.up*.035f,new V(1.12f,.06f,1.12f));
            var rim=p.Part(marker,"Rim",p.Ball,Mint,V.up*.066f,new V(1.03f,.06f,1.03f));
            Glow(rim,Mint);
            p.Part(marker,"Center",p.Ball,Leaf,V.up*.086f,new V(.81f,.056f,.81f));
            var food=meals[index]=new GameObject(apple?"Apple":"Bread").transform;
            food.SetParent(marker,false);
            Transform Oval(Color color,V at,V size)=>p.Part(food,"Detail",p.Ball,color,at,size);
            if(apple)
            {
                for(int side=-1;side<=1;side+=2)
                    Oval(C(0xff3039),V.right*(.124f*side),new V(.6f,.72f,.71f)).Rotate(0,0,-side*12);
                p.Part(food,"Stem",p.Cube,Timber,V.up*.39f,new V(.065f,.3f,.065f)).Rotate(0,0,13);
                Oval(C(0x7cec36),new V(.14f,.46f,0),new V(.46f,.18f,.22f)).Rotate(0,0,26);
                for(int side=-1;side<=1;side+=2)
                    Oval(Snow,new V(-.21f,.15f,.296f*side),new V(.093f,.153f,.062f)).Rotate(0,0,-22);
            }
            else
            {
                Oval(C(0xb75729),V.down*.095f,new V(1.02f,.44f,.61f));
                Oval(C(0xffac43),V.up*.035f,new V(1.09f,.55f,.64f));
                for(int i=-1;i<=1;i++)
                    Oval(C(0xffedaf),new V(i*.226f,.253f-.028f*i*i,0),new V(.095f,.115f,.48f)).Rotate(0,25,-12*i);
            }
            for(int side=-1;side<=1;side+=2)
            {
                var glint=p.Part(food,"Glint",p.Cube,Mint,new V(.59f*side,.12f*side,.08f),V.one*.076f);
                glint.Rotate(45,0,45);
            }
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
            for(int i=0;i<FoodCount;i++)
            {
                if(!HasFood(i))continue;
                float phase=Time.time*2.7f+i*1.73f;
                meals[i].localPosition=V.up*(.77f+.09f*Mathf.Sin(phase));
                meals[i].localRotation=Quaternion.Euler(0,Time.time*42+i*18,8*Mathf.Cos(phase));
            }
            if(city)return;
            for(int i=0;i<2;i++)
            {
                halos[i].gameObject.SetActive(lit[i]);
                // Legacy winter goals.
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
