using TwoSantas.Core;
using UnityEngine;
using static TwoSantas.Game.Palette;

namespace TwoSantas.Game
{
    public sealed class SantaVisual : MonoBehaviour
    {
        private Santa santa;
        private Palette art;
        private Transform suit, head, hat, shadow, navel;
        private readonly Transform[] boots = new Transform[4];
        private float punchTime = -1, hitTime = -1, stride;
        private SantaTailor tailor;
        private Transform eyes;
        private float visualRadius, blinkPhase;
        private float passTime = -1, passSign;
        internal void Pass(bool receiving, Vector3 direction,float advance=0)
        {
            passTime = Time.time-advance;
            passSign = receiving ? 1 : -1;
            if(receiving)
            {
                catchDirection=direction;
                Sprinkle(santa.Center+Vector3.up*.06f,.75f);
            }
            else throwYaw=TurnTo(direction);
        }
        private Quaternion spin = Quaternion.identity;
        private float tuck, collapse, brace, springTime = -1;
        private Transform[] streaks;

        public void Bind(Santa santa)
        {
            this.santa = santa;
            art = santa.GetComponentInParent<Palette>();
            if (!art) art = gameObject.AddComponent<Palette>();
            bool red = santa.Id == SantaId.Red;
            tailor = new SantaTailor(art, red);
            suit=tailor.Body(transform);
            head=new GameObject("Face").transform;
            head.SetParent(transform,false);
            eyes=tailor.Face(head);
            hat=new GameObject("Hat").transform;
            hat.SetParent(transform,false);
            tailor.Cap(hat);
            for(int i=0;i<4;i++)boots[i]=tailor.Piece(transform,"Toe",SantaTailor.Dough,Vector3.one);
            navel=tailor.Piece(transform,"Belly crease",new Color32(196,126,68,255),Vector3.one);
            visualRadius = santa.Capsule.radius;
            blinkPhase = red ? 0f : 1.65f;
            shadow = BallPart(transform, "Shadow", Leather, Vector3.zero, Vector3.one);
            santa.Punch.Swung += Swing;
            santa.Punch.Hit += Squash;
            Decorations();
            Pose();
        }

        private void OnDestroy()
        {
            if (santa && santa.Punch)
            {
                santa.Punch.Swung -= Swing;
                santa.Punch.Hit -= Squash;
            }
            tailor?.Release();
        }

        private Transform BallPart(Transform parent, string label, Color color, Vector3 point, Vector3 size) =>
            art.Part(parent, label, art.Ball, color, point, size);

        internal Transform Pellet(Transform parent)=>tailor.Pellet(parent);
        internal Transform Thread(Transform parent)=>tailor.Thread(parent);
        internal void Swing() => punchTime = Time.time;
        private void Squash()
        {
            hitTime=Time.time;
            Sprinkle(santa.Center+Vector3.up*.35f,.9f);
        }
        internal void Spring()
        {
            springTime=Time.time;
            Sprinkle(santa.Feet+Vector3.up*santa.BellyHeight,.92f);
        }

        private void LateUpdate()
        {
            if (santa) Pose();
        }

        // 굴러간 거리만큼 외형만 돌린다. 본체, 시점, 그림자는 회전을 따라가지 않는다.
        private void UpdateRoll(float radius)
        {
            bool rolling = santa.IsRolling;
            tuck = Mathf.MoveTowards(tuck, rolling ? 1 : 0, Time.deltaTime * 7);
            if (rolling)
            {
                Vector3 axle = Vector3.Cross(Vector3.up, santa.Body.linearVelocity);
                float degrees = santa.RollSpeed * Time.deltaTime / radius * Mathf.Rad2Deg;
                spin = (Quaternion.AngleAxis(degrees, axle.normalized) * spin).normalized;
            }
            else
            {
                spin = Quaternion.RotateTowards(spin, Quaternion.identity, Time.deltaTime * 1000);
            }
            if (santa.Pool.IsCity) RollWake(radius);
        }

        private void RollWake(float radius)
        {
            float strength = Mathf.InverseLerp(7.35f, 9.8f, santa.RollSpeed);
            if (streaks == null)
            {
                if (strength <= 0) return;
                streaks = new Transform[3];
                for (int i = 0; i < streaks.Length; i++)
                {
                    streaks[i] = BallPart(transform, "Slipstream", Snow, Vector3.zero, Vector3.one);
                    streaks[i].gameObject.layer = shadow.gameObject.layer;
                    streaks[i].GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            var direction = strength > 0 ? Quaternion.LookRotation(santa.Body.linearVelocity) : Quaternion.identity;
            for (int i = 0; i < streaks.Length; i++)
            {
                Transform strand = streaks[i];
                strand.gameObject.SetActive(strength > 0);
                if (strength <= 0) continue;
                float phase = Mathf.Repeat(Time.time * 3.2f + i * .38f, 1);
                float length = (.4f + strength * 1.27f) * Mathf.Sin(phase * Mathf.PI);
                strand.localRotation = direction;
                strand.localPosition = direction * new Vector3((i - 1) * (radius + .04f),
                    i == 1 ? radius : -.13f, -.36f - phase * 1.4f);
                strand.localScale = new Vector3(.022f, .022f, length);
            }
        }

        // Pose inputs are visual only. Do not queue gameplay inputs or move the capsule.
        private SantaMotor motor;
        private Transform mouth, snack, sweat;
        private readonly Transform[] crumbs = new Transform[9];
        private Vector3 crumbOrigin, lastCenter, travel;
        private float lastVy, air, airborneTime, landingAt=-4, impact, takeoffAt=-4;
        private float eatAt=-4, incomingAt=-4, resetAt=-4;
        private float burstAt=-4, burstPower, pace, heat, cheerAt=-8, catchReady, faceYaw;
        private bool inAir, overheated, celebrating, finale, initialized;
        private Vector3 catchDirection;
        private float catchWeight, throwYaw;
        private float clock => celebrating ? Time.unscaledTime : Time.time;

        internal void Snack() => eatAt=Time.time;
        internal void Warm(bool hot) => overheated=hot;
        internal void Cheer(bool final)
        {
            celebrating=true;
            finale=final;
            cheerAt=Time.unscaledTime;
        }
        internal void Incoming(Vector3 from,float weight)
        {
            incomingAt=Time.time;
            catchDirection=from;
            catchWeight=weight;
        }
        private float TurnTo(Vector3 direction)
        {
            var local=Quaternion.Inverse(Quaternion.LookRotation(santa.Facing))*direction;
            return Mathf.Abs(local.x)+Mathf.Abs(local.z)<.001f?0:Mathf.Atan2(local.x,local.z)*Mathf.Rad2Deg;
        }
        internal void ResetMotion()
        {
            punchTime=hitTime=passTime=springTime=landingAt=takeoffAt=eatAt=incomingAt=burstAt=-5;
            tuck=brace=collapse=heat=catchReady=faceYaw=air=airborneTime=pace=lastVy=stride=0;
            travel=Vector3.zero;
            spin=Quaternion.identity;
            celebrating=finale=overheated=inAir=false;
            passSign=0;
            resetAt=Time.time;
            lastCenter=santa.Center;
            initialized=true;
        }

        void Decorations()
        {
            motor=santa.GetComponent<SantaMotor>();
            mouth=tailor.Mouth;
            var biscuit=new GameObject("Cookie bite").transform;
            biscuit.SetParent(head,false);
            snack=biscuit;
            BallPart(snack,"Biscuit",new Color32(233,145,57,255),Vector3.zero,new Vector3(.235f,.225f,.084f));
            for(int k=0;k<5;k++)
                BallPart(snack,"Chocolate",Leather,Quaternion.Euler(0,0,k*72)*Vector3.up*.068f+Vector3.forward*.038f,Vector3.one*.036f);
            sweat=BallPart(head,"Sugar drop",new Color32(90,205,247,255),Vector3.zero,Vector3.one);
            for(int k=0;k<crumbs.Length;k++)
            {
                crumbs[k]=art.Part(transform,"Crumb",k%3==0?art.Star:art.Cube,
                    k%3==0?Gold:k%3==1?Palette.Warm:(Color)new Color32(214,112,39,255), Vector3.zero,Vector3.one);
                crumbs[k].GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        private static float Ease(float value) => Mathf.SmoothStep(0,1,value);
        private static float Arc(float t,float duration) => Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/duration));
        private static float Beat(float t,float onset,float peak,float hold,float end) =>
            Ease((t-onset)/(peak-onset))*(1-Ease((t-hold)/(end-hold)));
        private static void Show(Transform item,bool enabled)
        {
            if(item.gameObject.activeSelf!=enabled)item.gameObject.SetActive(enabled);
        }
        void Sprinkle(Vector3 origin,float power)
        {
            burstAt=Time.time;
            crumbOrigin=origin;
            burstPower=power;
        }
        void Flecks()
        {
            float time=Time.time-burstAt;
            for(int i=0;i<crumbs.Length;i++)
            {
                float a=i*2.4f, age=time/(.32f+.048f*(i%4));
                var bit=crumbs[i];
                Show(bit,age>=0&&age<1);
                if(age<0||age>=1)continue;
                var v=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                bit.position=crumbOrigin+v*((.21f+age*.73f)*burstPower)+Vector3.up*((1.42f+(i%4)*.29f)*age-1.46f*age*age)*burstPower;
                bit.rotation=Quaternion.Euler(age*315,age*216+41*i,age*520);
                bit.localScale=Vector3.one*((i%3==0?.155f:.065f)*burstPower*(1-age*age));
            }
        }
        // Track true flight, including the seesaw and partner spring. A step over a
        // pavement seam or a rising platform should not play a second landing.
        void Track(float dt)
        {
            Vector3 velocity=santa.Body.linearVelocity;
            if(!initialized||(lastCenter-santa.Center).sqrMagnitude>9)ResetMotion();
            lastCenter=santa.Center;
            bool normal=santa.State==SantaState.Normal&&!santa.BellyDown&&!celebrating;
            bool floor=motor.Grounded(santa,out _);
            bool jump=normal&&velocity.y>3.05f&&lastVy<2.6f;
            if(jump)takeoffAt=Time.time;
            bool flight=normal&&(jump||!floor||velocity.y>3.05f);
            if(flight)airborneTime+=dt;
            else
            {
                if(inAir&&normal&&airborneTime>.075f&&lastVy< -1.8f)
                {
                    landingAt=Time.time;
                    impact=Mathf.Clamp(-lastVy/9f,.32f,1.18f);
                    if(impact>.49f)Sprinkle(santa.Feet+Vector3.up*.035f,.58f+.39f*impact);
                }
                airborneTime=0;
            }
            inAir=flight;
            lastVy=velocity.y;
            air=Mathf.MoveTowards(air,flight&&(jump||airborneTime>.04f)?1:0,dt*10);
            var planar=Vector3.ProjectOnPlane(velocity,Vector3.up);
            float speed=normal&&!santa.IsRolling&&santa.FixedInput.Move.sqrMagnitude>.002f?planar.magnitude:0;
            Vector3 local=Quaternion.Inverse(Quaternion.LookRotation(santa.Facing))*planar.normalized;
            travel=Vector3.Lerp(travel,local,1-Mathf.Exp(-dt*17));
            pace=Mathf.MoveTowards(pace,Mathf.Clamp01(speed/4.7f)*(1-air),dt*7);
            stride+=dt*(7.4f+Mathf.Min(6.4f,speed)*1.95f)*Mathf.Min(1,pace*3);
            float target=Time.time-incomingAt<.07f?catchWeight:0;
            catchReady=Mathf.MoveTowards(catchReady,target,dt*12);
            heat=Mathf.MoveTowards(heat,overheated?1:0,dt*3);
        }

        private void Pose()
        {
            float dt=celebrating?Time.unscaledDeltaTime:Time.deltaTime;
            float now=Time.time;
            if(celebrating&&!finale&&Time.unscaledTime-cheerAt>1.48f)celebrating=false;
            Track(dt);
            float cheerT=Time.unscaledTime-cheerAt;
            float cheer=celebrating?Ease(cheerT/.14f)*(finale?1:1-Ease((cheerT-1.04f)/.44f)):0;
            float beat=cheer*Mathf.Abs(Mathf.Sin(cheerT*7.25f+blinkPhase*.33f));
            float jumpJoy=.245f*beat*beat;
            float idle=clock*3.55f+blinkPhase;
            float breath=Mathf.Sin(idle);
            visualRadius=Mathf.MoveTowards(visualRadius,santa.Capsule.radius,dt*1.65f);
            float radius=visualRadius;
            float full=Mathf.InverseLerp(.35f,.8f,radius);
            float sincePass=Mathf.Max(0,now-passTime);
            float pulse=passSign*Mathf.Sin(25*sincePass)*Mathf.Exp(-7.2f*sincePass);
            float push=passSign<0?1-Ease((sincePass-.14f)/.27f):0;
            float catchIn=passSign>0?1-Ease((sincePass-.11f)/.35f):0;
            float catchOpen=catchReady*(1-catchIn);
            float eatT=now-eatAt;
            float nibble=Beat(eatT,0,.135f,.51f,.74f);
            float chew=nibble*Mathf.Sin(31*eatT);
            float hit=now-hitTime, attack=now-punchTime;
            float jab=Beat(attack,0,.055f,.115f,.31f);
            float hurt=1-Ease((hit-.045f)/.32f);
            float land=now-landingAt;
            float landing=impact*(Beat(land,-.01f,.057f,.084f,.185f)-.32f*Beat(land,.14f,.224f,.244f,.38f));
            float launch=Arc(now-takeoffAt,.23f);
            float respawn=Arc(now-resetAt,.38f);
            float up=Mathf.Clamp(lastVy/6.8f,-1,1);
            float rising=air*Mathf.Max(0,up), falling=air*Mathf.Max(0,-up);
            float hot=heat*(1-air)*(1-cheer);
            float tired=santa.State==SantaState.Parked?1:0;
            float wind=passSign<0?Beat(sincePass,0,.078f,.096f,.195f):0;
            float cast=passSign<0?Beat(sincePass,.082f,.174f,.216f,.37f):0;
            float flinch=passSign>0?Beat(sincePass,-.02f,.06f,.08f,.195f):0;
            float rollRadius=Mathf.Max(.64f,radius);
            if(celebrating)
            {
                tuck=Mathf.MoveTowards(tuck,0,dt*8);
                spin=Quaternion.RotateTowards(spin,Quaternion.identity,dt*1050);
            }
            else UpdateRoll(rollRadius);
            collapse=Mathf.MoveTowards(collapse,santa.State==SantaState.Starved?1:0,dt*2.4f);
            bool lieBack=santa.BellyDown&&!celebrating;
            float lastBrace=brace;
            brace=Mathf.MoveTowards(brace,lieBack?1:0,dt*(lieBack?2.9f:3.45f));
            if(lastBrace<.92f&&brace>=.92f)springTime=now;
            float belly=Ease(brace);
            float elapsed=now-springTime;
            float squash=elapsed>=0&&elapsed<.59f?.31f*Mathf.Cos(34*elapsed)*Mathf.Exp(-8*elapsed):0;
            float wave=Mathf.Sin(stride),step=wave*pace;
            float catching=Mathf.Max(catchOpen,catchIn);
            float turning=Mathf.Max(push,cast);
            float aim=turning>0?throwYaw*turning:Mathf.Clamp(TurnTo(catchDirection),-112,112)*catching;
            faceYaw=Mathf.MoveTowardsAngle(faceYaw,aim,dt*1050);
            var facing=Quaternion.LookRotation(santa.Facing)*Quaternion.Euler(0,faceYaw,0);
            float active=(1-tuck)*(1-belly)*(1-collapse);
            float press=active*(.18f*landing+.165f*hurt+.16f*wind-.112f*cast+.126f*flinch
                -.108f*launch-.055f*air+.05f*hot-.04f*respawn-.023f*breath+.026f*chew+.05f*cheer-.108f*beat);
            float stretch=Mathf.Clamp(1-press,.70f,1.23f);
            float h=Mathf.Lerp(.525f,.733f,full)*stretch;
            float w=(.205f+.854f*radius)/Mathf.Sqrt(stretch);
            float d=w*.93f;
            h=Mathf.Lerp(h,rollRadius,tuck);
            w=Mathf.Lerp(w,rollRadius,tuck);d=Mathf.Lerp(d,rollRadius,tuck);
            // Roll onto the back. The local Z radius becomes the height above the floor.
            float backAngle=90*belly;
            float sine=Mathf.Sin(backAngle*Mathf.Deg2Rad);
            h=Mathf.Lerp(h,(radius+.38f)*(1+.40f*squash),belly);
            w=Mathf.Lerp(w,(radius+.25f)*(1+.43f*squash),belly);
            d=Mathf.Lerp(d,santa.BellyHeight*.5f*(1-squash+.014f*breath),belly);
            h*=1-.58f*collapse;w*=1+.23f*collapse;d*=1+.22f*collapse;
            float liftBody=.12f*active+jumpJoy+.044f*Mathf.Abs(step)+.07f*air;
            // Support radius of the rotated ellipsoid keeps its back on the ground.
            float verticalRadius=Mathf.Sqrt(Mathf.Lerp(h*h,d*d,sine*sine));
            float footprint=Mathf.Sqrt(Mathf.Lerp(d*d,h*h,sine*sine));
            var offset=Vector3.up*(verticalRadius+liftBody-MassStats.Height*.5f);
            offset+=facing*Vector3.forward*(.094f*cast-.052f*wind-.09f*flinch);
            float lean=active*(pace*travel.z*7+6*rising-8*falling+9*landing-18*hurt+12*jab
                -14*wind+14*cast-17*flinch+6*catchOpen+11*hot+13*tired);
            float sway=active*(step*6-travel.x*pace*9+cheer*Mathf.Sin(cheerT*7)*10+hurt*Mathf.Sin(hit*31)*10);
            var pose=spin*facing*Quaternion.Euler(lean-backAngle,active*(step*5-11*jab),sway);
            suit.localPosition=offset;
            suit.localRotation=pose;
            suit.localScale=new Vector3(w*2*(1+pulse*.105f),h*2,d*2*(1+pulse*.135f));
            // Keep the little crease on the curved surface as the belly springs back.
            Show(navel,belly>.36f);
            float crease=Ease((belly-.36f)/.52f);
            navel.localPosition=offset+pose*new Vector3(0,-h*.17f,d*.98545f*(1+pulse*.135f));
            navel.localRotation=pose*Quaternion.Euler(Mathf.Atan2(.17f*d,.98545f*h)*Mathf.Rad2Deg,0,0);
            navel.localScale=new Vector3(.127f*w,.040f*h,.013f)*crease;
            float reach=Mathf.Max(cast,catchOpen*.74f);
            float grasp=Mathf.Max(cheer,Mathf.Max(nibble*.6f,Mathf.Max(tired*.52f,wind*.5f)));
            tailor.ShapeBody(reach,grasp,jab,wind,flinch);
            // Eyes and smile are pinned to a tangent on the upper hemisphere.
            float faceAngle=(.605f-.071f*belly+(.039f-.026f*belly)*breath-.05f*heat);
            float z=Mathf.Sqrt(1-faceAngle*faceAngle);
            head.localPosition=offset+pose*new Vector3(0,h*faceAngle,d*z*(1+pulse*.135f)+.004f);
            float pitch=-Mathf.Atan2(faceAngle*d,z*h)*Mathf.Rad2Deg;
            head.localRotation=pose*Quaternion.Euler(pitch,0,0);
            head.localScale=Vector3.one*(Mathf.Min(h,w)*1.22f*(1-.17f*belly));
            float blink=Mathf.Abs(Mathf.Repeat(clock+blinkPhase,3.65f)-3.5f);
            float open=Ease(blink/.083f)*(1-Mathf.Clamp01(hurt+collapse+.82f*landing+.82f*Mathf.Max(0,chew)
                +.48f*hot+.84f*beat+wind*.89f+flinch*.93f));
            eyes.localScale=new Vector3(1,.11f+open*.89f,1);
            mouth.localScale=new Vector3(1+.39f*cheer-.46f*wind-.37f*catchOpen,
                Mathf.Clamp(1+.39f*air+.42f*hurt+.71f*chew+.22f*hot-.76f*collapse+.34f*cast,.22f,1.65f),1);
            Show(snack,nibble>.02f&&eatT<.52f&&active>.55f);
            snack.localPosition=new Vector3(.02f,-.29f+.157f*Ease(eatT/.22f),.108f);
            snack.localScale=Vector3.one*Mathf.Max(.025f,1-Ease((eatT-.22f)/.30f));
            if(eatT>.22f&&eatT-.22f<dt&&active>.55f)Sprinkle(snack.position,.48f);
            float drop=Mathf.Repeat(now*1.86f+blinkPhase,1);
            Show(sweat,hot>.25f&&active>.5f);
            sweat.localPosition=new Vector3(.25f,.08f-.16f*drop,-.025f);
            sweat.localScale=new Vector3(.054f,.112f,.058f)*Arc(drop,1);
            float brim=w*.94f;
            float bend=active*(Mathf.Sin(idle*1.3f+stride)*4+lean*.48f+15*landing-11*launch+9*jab+8*chew-12*wind+10*cast);
            hat.localScale=new Vector3(brim,Mathf.Lerp(h,w,belly)*1.12f,brim)*(1-.42f*tuck);
            hat.localPosition=offset+pose*new Vector3(0,h*(.945f-.27f*tuck),-.009f+.085f*belly);
            hat.localRotation=pose*Quaternion.Euler(bend-33*tuck+belly*(24+20*squash),0,active*(step*5+3*breath+cheer*11*Mathf.Sin(cheerT*9)));
            for(int i=0;i<4;i++)
            {
                float x=(i-1.5f)*.354f;
                float leg=Mathf.Sin(stride+i*2.65f)*pace;
                float toe=.149f+.032f*full;
                float footLift=toe+.111f*Mathf.Max(0,leg)+jumpJoy+air*(.14f+.067f*Mathf.Sin(i*2.5f));
                var foot=new Vector3(x*w+leg*travel.x*.112f,footLift-.8f,
                    (Mathf.Abs(x)<.3f?.028f:-.018f)+leg*travel.z*.157f);
                var folded=new Vector3(x*w,-h*.75f,0);
                // Lift the toes with the turn, then let them settle just past the belly.
                var tucked=Vector3.Lerp(facing*foot,offset+pose*folded,Mathf.Max(tuck,collapse));
                float kick=.19f*Mathf.Sin(belly*Mathf.PI)+belly*(.055f+.025f*Mathf.Sin(idle*1.7f+i*1.5f)+.16f*squash);
                var toes=new Vector3(x*w,-h*(.98f-.43f*x*x),kick);
                boots[i].localPosition=Vector3.Lerp(tucked,offset+pose*toes,Mathf.Clamp01(2.4f*belly));
                boots[i].localRotation=pose*Quaternion.Euler(leg*23,0,-leg*9);
                boots[i].localScale=new Vector3(w*.373f,toe*2.13f,toe*2.17f)*(1-.48f*tuck);
            }
            bool floor=Physics.Raycast(santa.Center,Vector3.down,out RaycastHit ground,9,1<<0);
            Show(shadow,floor);
            if(floor)shadow.position=ground.point+Vector3.up*.012f;
            shadow.rotation=facing;
            float contact=Mathf.Lerp(1,.5f,Mathf.InverseLerp(.8f,6,ground.distance));
            shadow.localScale=new Vector3(w*1.68f*contact,.012f,footprint*1.37f*contact);
            Flecks();
        }
    }
}
