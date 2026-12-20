using System.Collections.Generic;
using TwoSantas.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using static TwoSantas.Game.Palette;

namespace TwoSantas.Game
{
    [DefaultExecutionOrder(100)]
    public sealed class GiftHouse : MonoBehaviour
    {
        public MassPool Pool => players[0].Pool;
        BodyWeight Weight => Pool.Weight;
        Santa[] players;
        GameRoot root;
        Palette art;
        PadSlots pads;
        readonly Transform[,] dots = new Transform[2,14];
        readonly Transform[] blobs = new Transform[2];
        readonly float[] charge = new float[2];
        readonly bool[] held = new bool[2];
        readonly List<(Rigidbody body,int key,int owner,float born)> balls = new List<(Rigidbody,int,int,float)>();
        readonly List<Transform> snacks = new List<Transform>();
        readonly float[] ready = new float[4];
        readonly List<Transform> lights = new List<Transform>();
        PhysicsMaterial rubber;
        Rigidbody gift;
        Vector3 delivery = new Vector3(1.35f,2.18f,0);
        Vector3 giftStart = new Vector3(3,.36f,0);
        int carrier=-1;
        float settle, unlock, started, finished;
        bool delivered, won, startedPlaying, lost;
        string loser;
        AudioSource sound;
        AudioClip bell;
        Transform Part(string n,Mesh m,Color c,Vector3 p,Vector3 size,Transform parent=null)
            => art.Part(parent?parent:transform,n,m,c,p,size);

        public void Init(GameRoot game,Palette palette,PadSlots slots,Santa red,Santa green)
        {
            root=game;art=palette;pads=slots;players=new[]{red,green};
            rubber=new PhysicsMaterial("Dough"){bounciness=.61f,bounceCombine=PhysicsMaterialCombine.Maximum,dynamicFriction=.26f};
            sound=gameObject.AddComponent<AudioSource>();
            bell=AudioClip.Create("Chime",12000,1,44100,false);
            var wave=new float[12000];
            for(int i=0;i<wave.Length;i++)wave[i]=.35f*Mathf.Sin(i*.094f)*Mathf.Exp(-i*.00043f);
            bell.SetData(wave,0);
            for(int i=0;i<2;i++){
                var tint=i==0?Red:Green;
                blobs[i]=Part("Pull",art.Ball,tint,Vector3.zero,Vector3.zero);
                for(int j=0;j<14;j++)dots[i,j]=Part("Arc",art.Ball,Gold,Vector3.zero,Vector3.zero);
            }
            // 선반 위의 별과 같은 표시가 있는 상자를 배달한다.
            var shelf=Part("Mantel",art.Cube,Timber,new Vector3(1.1f,1.7f,0),new Vector3(2.2f,.2f,3));
            shelf.gameObject.AddComponent<BoxCollider>();
            Part("Landing",art.Cube,Gold,new Vector3(1.35f,1.82f,0),new Vector3(1.32f,.04f,1.6f));
            Part("Target",art.Star,Gold,new Vector3(1.35f,2.53f,1.06f),Vector3.one*.82f);
            gift=new GameObject("Present").AddComponent<Rigidbody>();
            gift.transform.SetParent(transform,false);gift.position=giftStart;
            gift.gameObject.AddComponent<BoxCollider>().size=Vector3.one*.68f;
            gift.freezeRotation=true;gift.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
            gift.linearDamping=.6f;
            Part("Paper",art.Cube,new Color(.25f,.16f,.57f),Vector3.zero,Vector3.one*.66f,gift.transform);
            Part("Ribbon",art.Cube,Gold,Vector3.zero,new Vector3(.12f,.69f,.69f),gift.transform);
            Part("Band",art.Cube,Gold,Vector3.zero,new Vector3(.69f,.12f,.69f),gift.transform);
            Part("Seal",art.Star,Gold,new Vector3(0,0,-.36f),Vector3.one*.32f,gift.transform);
            for(int i=-1;i<=1;i+=2){
                Part("Bow",art.Ball,Gold,new Vector3(i*.122f,.39f,0),new Vector3(.3f,.15f,.16f),gift.transform).localRotation=Quaternion.Euler(0,0,i*25);
                Part("Brick",art.Cube,Timber,new Vector3(8.68f+i*.93f,1.85f,1.13f),new Vector3(.36f,3.7f,.28f));
            }
            Part("Chimney",art.Cube,Coal,new Vector3(8.68f,1.85f,1.32f),new Vector3(1.72f,3.7f,.15f));
            Part("Snow",art.Cube,Snow,new Vector3(8.68f,3.7f,1.12f),new Vector3(2.38f,.22f,.42f));
            for(int j=0;j<16;j++){
                var lamp=Part("Garland",art.Ball,Gold,new Vector3(2.1f+j*.44f,3.2f-.36f*Mathf.Sin(j*.43f),.94f),Vector3.one*.16f);
                lamp.gameObject.SetActive(false);lights.Add(lamp);
            }
            foreach(var p in new[]{new Vector3(.7f,.58f,0),new Vector3(7,.58f,0),new Vector3(2.3f,.55f,-1.02f),new Vector3(9.52f,.54f,1.05f)}){
                var cookie=Part("Cookie",art.Ball,new Color(1,.52f,.12f),p,new Vector3(.5f,.5f,.2f));
                for(int k=0;k<5;k++)Part("Chip",art.Ball,Leather,new Vector3(.28f*Mathf.Sin(k*2.5f),.28f*Mathf.Cos(k*2.5f),-.39f),Vector3.one*.16f,cookie);
                snacks.Add(cookie);
            }
        }
        void OnDestroy(){if(rubber)Destroy(rubber);if(bell)Destroy(bell);}
        void Tone(float pitch){sound.pitch=pitch;sound.PlayOneShot(bell);}
        void Update()
        {
            if(won || lost || CheckLoss())return;
            for(int i=0;i<2;i++){
                var s=players[i];
                var k=Keyboard.current;
                bool down=k!=null&&(i==0?k.eKey:k.commaKey).isPressed;
                if(pads.DeviceFor(s.Id) is int id && InputSystem.GetDeviceById(id) is Gamepad pad)down|=pad.rightTrigger.isPressed;
                if(!startedPlaying && down){
                    started=Time.time;startedPlaying=true;
                }
                bool can=s.State==SantaState.Normal||s.State==SantaState.Stuck;
                bool aiming=down&&can&&s.Mass>0&&carrier!=i;
                if(aiming)charge[i]=Mathf.Min(1,charge[i]+Time.deltaTime);
                var origin=s.Center+s.Facing*.17f;
                var v=Velocity(i,charge[i]);
                var visual=s.GetComponent<SantaVisual>();
                visual.Pull=carrier==i?.85f:aiming?.5f+.5f*charge[i]:0;
                blobs[i].position=origin+s.Facing*(s.Capsule.radius+.12f);
                blobs[i].rotation=Quaternion.LookRotation(s.Facing);
                blobs[i].localScale=aiming?new Vector3(.32f,.32f,.42f+charge[i]*.55f):Vector3.zero;
                for(int j=0;j<14;j++){
                    float t=(j+1)*.055f;
                    var p=origin+v*t+Physics.gravity*(.5f*t*t);
                    dots[i,j].position=p;
                    dots[i,j].localScale=aiming&&p.y>0&&p.y<5&&p.x>0&&p.x<10&&Mathf.Abs(p.z)<1.5f?Vector3.one*.074f:Vector3.zero;
                }
                if(!down&&held[i]&&can&&carrier!=i)Launch(i,origin,v);
                if(lost)return;
                if(!aiming)charge[i]=0;
                held[i]=aiming;
            }
            if(delivered)for(int j=0;j<lights.Count;j++)lights[j].gameObject.SetActive(Time.time-unlock>=j*.05f);
        }
        Vector3 Velocity(int i,float power)
        {
            var s=players[i];
            var delta=players[1-i].Center-s.Center;
            float speed=8+power*9;
            var flat=Vector3.ProjectOnPlane(delta,Vector3.up);
            if(delta.y>.75f && (flat.magnitude<1 || Vector3.Dot(flat.normalized,s.Facing)>.4f)){
                float t=Mathf.Clamp(.32f+delta.y*.095f,.36f,.75f);
                return Vector3.ClampMagnitude((delta-s.Facing*.17f-Physics.gravity*(.5f*t*t))/t,speed);
            }
            return (s.Facing*.87f+Vector3.up*.49f)*speed;
        }
        void Launch(int i,Vector3 p,Vector3 v)
        {
            int key=Weight.Release(players[i].Id);
            if(key==0 || CheckLoss())return;
            var obj=Part("Dough",art.Ball,i==0?Red:Green,p,Vector3.one*.4f).gameObject;
            var sphere=obj.AddComponent<SphereCollider>();sphere.radius=.5f;sphere.sharedMaterial=rubber;
            foreach(var player in players)Physics.IgnoreCollision(sphere,player.Capsule);
            var body=obj.AddComponent<Rigidbody>();
            body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity=v;body.angularDamping=1.2f;
            balls.Add((body,key,i,Time.time));Tone(.68f);
        }
        void FixedUpdate()
        {
            if(won || lost || CheckLoss())return;
            if(!startedPlaying){
                foreach(var player in players){
                    var f=player.FixedInput;
                    if(f.Move.sqrMagnitude>0 || f.Jump || f.Punch || f.Grab){
                        started=Time.time;startedPlaying=true;break;
                    }
                }
            }
            if(startedPlaying)Weight.Burn(root.kgPerSecond*Time.fixedDeltaTime);
            if(CheckLoss())return;
            for(int j=balls.Count-1;j>=0;j--){
                var ball=balls[j];
                Vector3 p=ball.body.position;
                float age=Time.time-ball.born;
                Santa receiver=null;
                foreach(var s in players){
                    if(s.State==SantaState.Parked||((int)s.Id==ball.owner&&age<.24f))continue;
                    if(Vector3.Distance(p,s.Capsule.ClosestPoint(p))<.24f){receiver=s;break;}
                }
                if(!receiver&&age<12&&p.y>-.5f&&p.y<5.5f&&p.x>-.5f&&p.x<10.5f)continue;
                Weight.Collect(ball.key,receiver?receiver.Id:(SantaId?)null);
                if(receiver)receiver.GetComponent<SantaVisual>().Squash();
                Destroy(ball.body.gameObject);balls.RemoveAt(j);Tone(1.3f);
            }
            for(int j=0;j<snacks.Count;j++){
                if(Time.time<ready[j])continue;
                var cookie=snacks[j];cookie.gameObject.SetActive(true);
                foreach(var s in players){
                    if(s.State!=SantaState.Normal||Vector3.Distance(cookie.position,s.Capsule.ClosestPoint(cookie.position))>.29f)continue;
                    Weight.Eat(s.Id);Tone(1.6f);
                    ready[j]=Time.time+16;cookie.gameObject.SetActive(false);break;
                }
            }
            if(!delivered)HandleGift();
            else Escape();
        }
        // 음식과 공을 회수하기 전에 판정한다. R로 방을 다시 만들 때만 해제된다.
        bool CheckLoss()
        {
            if (Weight[SantaId.Red] > 0 && Weight[SantaId.Green] > 0) return false;
            lost = true;
            loser = Weight[SantaId.Red] <= 0 ? (Weight[SantaId.Green] <= 0 ? "P1 + P2" : "P1") : "P2";
            foreach (var player in players)
            {
                player.SetState(SantaState.Parked);
                player.Punch.enabled = false;
                player.enabled = false;
            }
            foreach (var b in balls) b.body.isKinematic = true;
            gift.isKinematic = true;
            foreach (var dot in dots) dot.gameObject.SetActive(false);
            foreach (var blob in blobs) blob.gameObject.SetActive(false);
            Tone(.45f);
            return true;
        }
        void HandleGift()
        {
            for(int i=0;i<2;i++){
                var s=players[i];
                if(!s.FixedInput.Grab||s.State!=SantaState.Normal)continue;
                if(carrier==i){
                    carrier=-1;
                    gift.isKinematic=false;
                    gift.detectCollisions=true;
                    gift.linearVelocity=s.FixedInput.Move.sqrMagnitude>.01f?s.Facing*5+Vector3.up*8:Vector3.zero;
                    break;
                }
                if(carrier<0&&Vector3.Distance(gift.position,s.Center)<1.45f){
                    carrier=i;gift.isKinematic=true;gift.detectCollisions=false;Tone(.9f);break;
                }
            }
            if(carrier>=0){
                var s=players[carrier];
                var p=s.Center+s.Facing*(s.Capsule.radius+.4f);
                p.x=Mathf.Clamp(p.x,.36f,9.64f);p.z=Mathf.Clamp(p.z,-1.14f,1.14f);
                if(p.x<2.54f&&Mathf.Abs(p.y-1.7f)<.46f)p.y=s.Feet.y>1.1f?2.18f:1.21f;
                gift.position=p;settle=0;return;
            }
            var d=gift.position-delivery;
            if(gift.position.y<-.4f||gift.position.y>5.4f||Mathf.Abs(gift.position.z)>1.65f||gift.position.x<0||gift.position.x>10){
                gift.position=giftStart;gift.linearVelocity=Vector3.zero;
            }
            bool onPad=Mathf.Abs(d.x)<.73f&&Mathf.Abs(d.y)<.15f&&Mathf.Abs(d.z)<.9f&&gift.linearVelocity.magnitude<.7f;
            settle=onPad?settle+Time.fixedDeltaTime:0;
            if(settle<.4f)return;
            delivered=true;unlock=Time.time;gift.isKinematic=true;gift.position=delivery;Tone(2);
        }
        void Escape()
        {
            foreach(var s in players){
                if(s.State==SantaState.Parked)continue;
                if(s.State==SantaState.Normal&&s.Center.x>7.78f&&s.Center.x<9.68f&&s.FixedInput.Grab){
                    s.SetState(SantaState.Stuck);
                    s.Teleport(new Vector3(8.68f,1.64f,0));s.Face(Vector3.left);
                }
                if(s.State==SantaState.Stuck){
                    if(s.FixedInput.Jump){s.SetState(SantaState.Normal);continue;}
                    if(s.Mass>3)continue;
                    s.SetState(SantaState.Launched);Tone(1.8f);
                }
                if(s.State==SantaState.Launched){
                    var dest=new Vector3(s.Id==SantaId.Red?8.1f:9.25f,4.24f,0);
                    s.Body.position=Vector3.MoveTowards(s.Center,dest,Time.fixedDeltaTime*5);
                    if(Vector3.Distance(s.Center,dest)<.03f)s.SetState(SantaState.Parked);
                }
            }
            if(players[0].State!=SantaState.Parked||players[1].State!=SantaState.Parked)return;
            foreach(var b in balls){Weight.Collect(b.key);Destroy(b.body.gameObject);}
            balls.Clear();won=true;finished=Time.time;Tone(2.4f);
        }
        void OnGUI()
        {
            float scale=Mathf.Min(Screen.width/1100f,Screen.height/610f);
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale;
            void Label(float x,float y,float width,string msg,Color tint,int size){
                GUI.color=new Color(.044f,.064f,.12f,.94f);
                GUI.DrawTexture(new Rect(x,y,width,42),Texture2D.whiteTexture);
                GUI.color=Color.white;
                var style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=size,fontStyle=FontStyle.Bold};
                style.normal.textColor=tint;
                GUI.Label(new Rect(x,y,width,42),msg,style);
            }
            for(int i=0;i<2;i++){
                var s=players[i];
                float bodyKg=Weight[s.Id];
                string kg=(bodyKg>0 && bodyKg<.1f)?"<0.1":bodyKg.ToString("0.0");
                Label(i==0?14:w-215,12,201,(i==0?"P1    ":"P2    ")+kg+" kg",i==0?Blush:new Color(.4f,1,.67f),23);
                float x=i==0?14:w-215;
                GUI.color=bodyKg<=20?Blush:Gold;
                GUI.DrawTexture(new Rect(x,54,201*Mathf.Clamp01(bodyKg/100),4),Texture2D.whiteTexture);
                GUI.color=Color.white;
                if(bodyKg<=20 && !won && s.State!=SantaState.Parked)
                    Label(x,62,201,"LOW  ·  FIND COOKIE",Gold,14);
            }
            if(lost){
                GUI.color = new Color(.025f,.015f,.065f,.72f);
                GUI.DrawTexture(new Rect(0,65,w,h-65),Texture2D.whiteTexture);
                Label(w/2-225,h/2-64,450,"GAME OVER",Blush,32);
                Label(w/2-225,h/2-22,450,loser+"    ·    0 kg",Snow,22);
                Label(w/2-225,h/2+20,450,"R    /    RESTART",Gold,18);
                GUI.matrix=old;
                return;
            }
            string task=won?"BOTH OUT!   "+(finished-started).ToString("0.0")+" s":
                delivered?"CHIMNEY   /   G or /   ·   ≤ 100 kg":carrier>=0?"GIFT   →   ★    /    G or /":"PICK UP GIFT    /    G or /";
            Label(w/2-184,12,368,task,Gold,20);
            Label(14,h-52,255,"E  /  ,    HOLD + RELEASE",Snow,16);
            Label(w/2-234,h-52,468,$"−{root.kgPerSecond:0.0} kg/s    ·    COOKIE +20 kg    ·    R RESET",Snow,16);
            Label(w-269,h-52,255,Pool.PunchTransfers?"P    B  ·  STEAL":"P    A  ·  PUSH",Gold,16);
            GUI.matrix=old;
        }
    }
}
