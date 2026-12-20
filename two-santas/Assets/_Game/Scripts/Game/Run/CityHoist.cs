using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        // Local +Z points at the roof. The floor and all gates are one kinematic
        // carriage; the Santas keep their own controllers and world-space bodies.
        enum HoistStop { Street, Rising, Roof, Returning }
        sealed class Hoist
        {
            public Transform tower;
            public Rigidbody car;
            public BoxCollider entry,exit;
            public Collider[] movingParts;
            public readonly Transform[] ropes=new Transform[2],wheels=new Transform[2],arms=new Transform[4];
            public readonly Transform[] gauges=new Transform[2];
            public readonly Renderer[] lamps=new Renderer[2],stripes=new Renderer[8];
            public Material go,wait,off;
            public HoistStop state,lastState;
            public float rise,travel,timeAtStop,height,lastHeight=-1;
            public int lit=-1;
        }
        readonly List<Hoist> hoists=new List<Hoist>();

        // 3.8 x 3.2 m car, 4.25 m shaft width. The first building's overhang starts
        // 1.645 m from centre. Only the stationary landing reaches across its awning.
        void MakeHoist(V bottom,V roofDirection,float topY,float landingDepth=4.02f)
        {
            var lift=new Hoist {rise=topY-bottom.y};
            hoists.Add(lift);
            var tower=lift.tower=Fixture("Roof service lift",bottom);
            tower.rotation=Quaternion.LookRotation(V.ProjectOnPlane(roofDirection,V.up));
            Transform Mount(Transform parent,string name,V offset)
            {
                var item=new GameObject(name).transform;
                item.SetParent(parent,false);
                item.localPosition=offset;
                return item;
            }
            BoxCollider Box(Transform parent,V centre,V size)
            {
                var box=parent.gameObject.AddComponent<BoxCollider>();
                box.center=centre;
                box.size=size;
                return box;
            }
            var car=Mount(tower,"Carriage",V.zero);
            lift.car=car.gameObject.AddComponent<Rigidbody>();
            lift.car.isKinematic=true;
            lift.car.useGravity=false;
            Box(car,V.down*.11f,new V(3.8f,.22f,3.2f));
            Bar(car,Iron,V.down*.127f,new V(3.8f,.22f,3.2f));
            Bar(car,Brass,V.down*.021f,new V(3.76f,.048f,3.16f));
            Bar(car,Gunmetal,V.up*.005f,new V(3.51f,.023f,2.96f));
            // Overlap the moving deck by 2 cm and leave the exit flush with the
            // roof. The raised paint stays clear of the vendor mesh at the join.
            float span=landingDepth+.02f;
            var sill=new V(0,lift.rise-.07f,1.58f+span*.5f);
            var size=new V(3.75f,.14f,span);
            Box(tower,sill,size);
            Bar(tower,Steel,sill,size);
            Bar(tower,Gunmetal,sill+V.up*.075f,new V(3.72f,.014f,span));
            for(int side=-1;side<=1;side+=2)
            {
                Bar(tower,Brass,sill+new V(side*1.72f,.087f,0),new V(.13f,.016f,span));
                for(int k=0;k<3;k++)
                    Bar(tower,Enamel,sill+new V(side*.22f,.094f,(k-1)*span*.25f),new V(.56f,.016f,.144f))
                        .Rotate(0,side*32,0);
            }

            // Keep the safety rails out of the over-the-shoulder camera's layer.
            var rails=Mount(car,"Safety rails",V.zero);
            rails.gameObject.layer=2;
            lift.entry=Box(rails,new V(0,.56f,-1.55f),new V(3.7f,1.12f,.095f));
            lift.exit=Box(rails,new V(0,.56f,1.55f),new V(3.7f,1.12f,.095f));
            float height=lift.rise+2.26f;
            for(int i=0;i<2;i++)
            {
                int side=2*i-1;
                float x=1.82f*side;
                Box(rails,new V(x,.56f,0),new V(.12f,1.12f,3.12f));
                Bar(tower,Iron,new V(1.99f*side,height*.5f,0),new V(.23f,height,.32f));
                Bar(tower,Steel,new V(1.99f*side,height*.5f,-.17f),new V(.11f,height,.03f));
                Bar(tower,Brass,new V(1.99f*side,.19f,0),new V(.27f,.39f,.5f));
                Bar(tower,Iron,new V(1.83f*side,height-.21f,0),new V(.53f,.35f,.5f));
                V shaft=new V(x,height-.21f,-.33f);
                Disk(tower,Brass,shaft,.5f,.09f);
                var wheel=lift.wheels[i]=Mount(tower,"Winding drum",shaft+V.back*.02f);
                Disk(wheel,Gunmetal,V.zero,.39f,.03f);
                for(int k=0;k<3;k++)
                    Bar(wheel,Silver,V.back*.02f,new V(.052f,.356f,.038f)).Rotate(0,0,k*60);
                Disk(wheel,Brass,V.back*.05f,.126f,.09f);
                lift.ropes[i]=Bar(tower,Iron,new V(x,0,-.32f),V.one);
                Bar(car,Brass,new V(x,.55f,-.32f),new V(.18f,1.16f,.22f));
                Bar(car,Iron,new V(x,.93f,0),new V(.105f,.108f,3.17f));
                Bar(car,Steel,new V(x,.46f,0),new V(.064f,.076f,3.12f));
                for(int end=0;end<2;end++)
                {
                    float z=(2*end-1)*1.55f;
                    Bar(car,Iron,new V(x,.58f,z),new V(.138f,1.16f,.145f));
                    var pivot=lift.arms[2*end+i]=Mount(car,"Gate hinge",new V(x,.81f,z));
                    Bar(pivot,Brass,V.left*(side*.902f),new V(1.793f,.167f,.108f));
                    for(int k=0;k<4;k++)
                        Bar(pivot,Iron,V.left*(side*(.24f+.44f*k)),new V(.199f,.158f,.114f)).Rotate(0,0,-25);
                    Disk(car,Silver,new V(x,.81f,z-.091f),.197f,.184f);
                }
                var lamp=map.Art.Part(car,"Boarding signal",map.Art.Ball,
                    new Color32(41,244,168,255),new V(x,1.237f,-1.55f),V.one*.237f);
                Backlight(lamp,.8f);
                lift.lamps[i]=lamp.GetComponent<Renderer>();
                lift.go=lift.lamps[i].sharedMaterial;
                Bar(car,Iron,new V(x,.61f,-1.635f),new V(.13f,.86f,.04f));
                lift.gauges[i]=Bar(car,new Color32(41,244,168,255),
                    new V(x,.28f,-1.665f),new V(.12f,.079f,.03f));
                var flash=Bar(car,new Color32(255,159,36,255),new V(x,.18f,-1.634f),new V(.13f,.172f,.038f));
                Backlight(flash,.74f);
                lift.wait=flash.GetComponent<Renderer>().sharedMaterial;
                var boots=Mount(car,"Board here",V.right*(side*.86f)+V.up*.012f);
                BootPrints(boots,Enamel,true);
                for(int k=0;k<4;k++)
                {
                    var arrow=Bar(car,Steel,new V(side*.17f,.03f,.46f*k-.78f),new V(.421f,.017f,.107f));
                    arrow.Rotate(0,side*32,0);
                    lift.stripes[2*k+i]=arrow.GetComponent<Renderer>();
                    lift.off=lift.stripes[2*k+i].sharedMaterial;
                }
            }
            lift.movingParts=car.GetComponentsInChildren<Collider>();
            PlaceHoist(lift);
        }

        void ResetHoists()
        {
            foreach(var lift in hoists)
            {
                lift.state=HoistStop.Street;
                lift.travel=lift.timeAtStop=lift.height=0;
                PlaceHoist(lift);
                foreach(var santa in actors)if(santa)AllowHoistPassage(lift,santa,false);
            }
        }
        static void AllowHoistPassage(Hoist lift,Santa santa,bool pass)
        {
            foreach(var part in lift.movingParts)
                if(part.enabled&&Physics.GetIgnoreCollision(part,santa.Capsule)!=pass)
                    Physics.IgnoreCollision(part,santa.Capsule,pass);
        }

        void StepHoists()
        {
            if(!started||!Playing)return;
            float dt=Time.fixedDeltaTime;
            foreach(var lift in hoists)
            {
                int riders=0;
                bool boarded=false;
                for(int i=0;i<2;i++)
                {
                    var santa=actors[i];
                    var p=lift.tower.InverseTransformPoint(santa.Feet);
                    float dy=p.y-lift.height;
                    if(Mathf.Abs(p.x)>1.9f||Mathf.Abs(p.z)>1.6f||Mathf.Abs(dy)>.085f||
                        Mathf.Abs(santa.Body.linearVelocity.y)>1.15f)continue;
                    riders|=1<<i;
                    // A toe on the approach seam must not start the motor.
                    if(p.z>=-1.46f+santa.Capsule.radius)boarded=true;
                }
                switch(lift.state)
                {
                    case HoistStop.Street:
                        lift.timeAtStop=boarded?lift.timeAtStop+dt:0;
                        if(lift.timeAtStop>=.32f)
                        {
                            lift.state=HoistStop.Rising;
                            PlayPress(springSound,.55f);
                        }
                        break;
                    case HoistStop.Rising:
                        lift.travel=Mathf.MoveTowards(lift.travel,1,dt/Mathf.Clamp(lift.rise/5,3.7f,4.4f));
                        if(lift.travel>=1)
                        {
                            lift.state=HoistStop.Roof;
                            lift.timeAtStop=0;
                            PlayPress(boltSound,.65f);
                        }
                        break;
                    case HoistStop.Roof:
                        lift.timeAtStop=riders==0?lift.timeAtStop+dt:0;
                        if(lift.timeAtStop>=3)lift.state=HoistStop.Returning;
                        break;
                    case HoistStop.Returning:
                        lift.travel=Mathf.MoveTowards(lift.travel,0,dt/3.5f);
                        if(lift.travel<=0)
                        {
                            lift.state=HoistStop.Street;
                            lift.timeAtStop=0;
                        }
                        break;
                }
                // Ease the first and last 12% of each trip, cruise between stops.
                float t=lift.travel;
                const float ramp=.12f;
                float u=t<ramp?t*t/(2*ramp):t>1-ramp?1-ramp-(1-t)*(1-t)/(2*ramp):t-ramp*.5f;
                float old=lift.height;
                lift.height=lift.rise*u/(1-ramp);
                PlaceHoist(lift);
                for(int i=0;i<2;i++)
                {
                    var santa=actors[i];
                    bool aboard=(riders&(1<<i))!=0;
                    // An empty returning deck can descend over a partner waiting
                    // on the street. Restore solidity as soon as their feet clear it.
                    bool below=lift.state==HoistStop.Returning&&!aboard&&santa.Feet.y<lift.car.position.y-.08f;
                    AllowHoistPassage(lift,santa,below);
                    if(!aboard||old==lift.height)continue;
                    var body=santa.Body;
                    body.position+=V.up*(lift.height-old);
                    // Kinematic teleport plus matching displacement, never add
                    // the lift speed a second time or store it as a launch impulse.
                    var v=body.linearVelocity;
                    body.linearVelocity=new V(v.x,0,v.z);
                }
            }
        }
        static void PlaceHoist(Hoist lift)
        {
            bool street=lift.state==HoistStop.Street,roof=lift.state==HoistStop.Roof;
            if(lift.lastHeight!=lift.height||lift.lastState!=lift.state)
            {
                MoveHoistCar(lift,street,roof);
                lift.lastHeight=lift.height;
                lift.lastState=lift.state;
            }
            int lit=(int)(Time.time*6)%5;
            if(lift.state==HoistStop.Returning)lit=4-lit;
            bool docked=street||roof;
            int signal=lit+(docked?0:5);
            if(lift.lit==signal)return;
            lift.lit=signal;
            foreach(var lamp in lift.lamps)lamp.sharedMaterial=docked?lift.go:lift.wait;
            for(int i=0;i<lift.stripes.Length;i++)
                lift.stripes[i].sharedMaterial=i/2==lit?(docked?lift.go:lift.wait):lift.off;
        }
        static void MoveHoistCar(Hoist lift,bool street,bool roof)
        {
            lift.car.position=lift.tower.position+V.up*lift.height;
            lift.entry.enabled=!street;
            lift.exit.enabled=!roof;
            for(int i=0;i<2;i++)
            {
                lift.gauges[i].localPosition=new V((2*i-1)*1.82f,.28f+.69f*lift.height/lift.rise,-1.665f);
                var rope=lift.ropes[i];
                float span=lift.rise+.92f-lift.height;
                rope.localPosition=new V((2*i-1)*1.82f,lift.height+1.13f+span*.5f,-.32f);
                rope.localScale=new V(.056f,span,.056f);
                lift.wheels[i].localRotation=Quaternion.AngleAxis((2*i-1)*lift.height*249,V.forward);
                for(int end=0;end<2;end++)
                {
                    var pivot=lift.arms[2*end+i];
                    bool open=end==0?street:roof;
                    pivot.localRotation=Quaternion.AngleAxis(open?(1-2*i)*90:0,V.forward);
                }
            }
        }
    }
}
