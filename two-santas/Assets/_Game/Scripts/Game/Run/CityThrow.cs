using System.Collections.Generic;
using TwoSantas.Core;
using UnityEngine;
using V = UnityEngine.Vector3;

namespace TwoSantas.Game
{
    // Sweep only against city geometry. A parcel cannot push Santa, press a switch or change
    // the friction of other bodies. A separate check lets just the recipient pick it up.
    public sealed class MassFlight
    {
        public const float Radius = .21f;
        const float Skin = .004f;
        const int CityLayer = 1;
        public V Position { get; private set; }
        public V Velocity { get; private set; }
        public bool Grounded { get; private set; }
        bool caught;

        public MassFlight(V origin, V velocity)
        {
            Position = origin;
            Velocity = velocity;
        }

        public static MassFlight Launch(V senderCenter, V aim, V targetCenter, bool tutorial)
        {
            V origin = senderCenter + V.up * .2f;
            V delta = targetCenter - origin;
            float distance = delta.magnitude;
            if ((tutorial && (targetCenter - senderCenter).sqrMagnitude < 16f) ||
                (distance < 9f && V.Dot(aim, delta.normalized) > .8f))
            {
                // Aim once at release. A moving friend can still miss or intercept mid-flight.
                float duration = Mathf.Clamp(distance / 10, .32f, .83f);
                return new MassFlight(origin, delta / duration - Physics.gravity * (.5f * duration));
            }
            return new MassFlight(origin, aim * 9f + V.up * 3.25f);
        }

        // A sphere touching the side of a ledge has no floor beneath its centre.
        bool Supported(out RaycastHit floor) =>
            Physics.Raycast(Position, V.down, out floor, .36f, CityLayer, QueryTriggerInteraction.Ignore)
            && floor.normal.y > .65f && Mathf.Abs(floor.distance * floor.normal.y - Radius) < .05f;

        // Returns true only on a landing. Check the floor even when stopped so a moving
        // platform or a disappearing surface can release a resting ball.
        public bool Step(float dt)
        {
            if (Grounded)
            {
                var shift = Velocity * dt;
                if (shift.sqrMagnitude > 0)
                {
                    if (Physics.SphereCast(Position, Radius, shift.normalized, out var obstacle,
                        shift.magnitude, CityLayer, QueryTriggerInteraction.Ignore))
                    {
                        shift = shift.normalized * Mathf.Max(0, obstacle.distance - Skin);
                        Velocity = V.zero;
                    }
                    Position += shift;
                }
                if (Supported(out var floor))
                {
                    Position = floor.point + V.up * ((Radius + Skin) / floor.normal.y);
                    Velocity = V.MoveTowards(V.ProjectOnPlane(Velocity, floor.normal), V.zero, 14f * dt);
                    return false;
                }
                Grounded = false;
                return false; // This tick's horizontal travel was already consumed.
            }

            V travel = (Velocity + .5f * dt * Physics.gravity) * dt;
            Velocity += Physics.gravity * dt;
            if (!Physics.SphereCast(Position, Radius, travel.normalized, out var hit,
                travel.magnitude, CityLayer, QueryTriggerInteraction.Ignore))
            {
                Position += travel;
                return false;
            }

            Position += travel.normalized * hit.distance + hit.normal * Skin;
            if (hit.normal.y > .65f && Supported(out var surface))
            {
                // At 3 m/s and 14 m/s² braking the longest roll is ~0.35 m at 50 Hz.
                Velocity = V.ClampMagnitude(V.ProjectOnPlane(Velocity, surface.normal) * .32f, 3);
                Grounded = true;
                return true;
            }
            // Preserve tangential speed when glancing off a wall or ceiling.
            Velocity -= 1.28f * Mathf.Min(0f, V.Dot(Velocity, hit.normal)) * hit.normal;
            return false;
        }

        public bool TryCatch(CapsuleCollider receiver)
        {
            const float reach = Radius + .12f;
            if (caught || !receiver.enabled || !receiver.gameObject.activeInHierarchy ||
                (receiver.ClosestPoint(Position) - Position).sqrMagnitude > reach * reach)
                return false;
            if (Physics.Linecast(Position, receiver.bounds.center, CityLayer, QueryTriggerInteraction.Ignore))
                return false;
            caught = true;
            return true;
        }
    }

    public sealed partial class SnowRun
    {
        sealed class Parcel
        {
            public MassPool.ThrownMass mass;
            public float age, squash;
            public bool relay,crane;
            public MassFlight flight;
            public Transform root, ball, trail;
            public V aim;
            public bool autoAim,burrow;
            public Transform thread;
        }

        readonly List<Parcel> parcels = new List<Parcel>(6);
        readonly float[] nextToss = new float[2], confirmToss = new float[2];
        bool ThrowPending => parcels.Count != 0;

        float PendingKg(int sender) => pool.PendingKg((SantaId)sender);

        void Toss(int i)
        {
            var me = actors[i];
            if (me.State != SantaState.Normal || Time.time < nextToss[i]) return;
            float maxThrowKg = CityTransferLimit(i);
            if (Kg(i) <= 1f || pool.Capacity((SantaId)(1-i)) <= 0 || parcels.Count >= 6 || maxThrowKg <= 0)
            {
                CityNotice(i, Kg(i) <= 1 ? "위험! 친구에게 점토를 받아요" :
                    maxThrowKg <= 0 ? "저울의 목표 체중을 확인하세요" :
                    parcels.Count >= 6 ? "먼저 점토를 주워 주세요" : "친구가 더 받을 수 없어요");
                PlayCitySound(deniedSound,.44f);
                return;
            }
            if (!pool.TryThrow(me.Id, Time.time < confirmToss[i], out var mass, maxThrowKg))
            {
                confirmToss[i] = Time.time + 2;
                CityNotice(i, "0 kg 위험! B 한 번 더 누르면 1 kg 남겨요", 2);
                PlayCitySound(deniedSound,.55f);
                return;
            }
            confirmToss[i] = 0;
            nextToss[i] = Time.time + .35f;

            float kg = mass.Kg;
            V aim = Quaternion.Euler(Mathf.Clamp(pitch[i], -35, 45), yaw[i], 0) * V.forward;
            // Partners at the outside edges of paired decks can stand over four metres apart.
            // At the narrow gate, the plate is behind the player facing the gap.
            bool toPlate=Stage==CityRoute.GateStage&&!GatePassed&&operatorId==1-i&&
                CityRoute.Distance(me.Feet,CityRoute.Switch)<4.6f;
            if(AtWeighIn || AtBalance || toPlate)aim = (actors[1-i].Center - me.Center).normalized;
            bool atScales = AtWeighIn || AtBalance || toPlate || CityRoute.Distance(me.Feet, CityRoute.Crossing) < 3f;
            bool relay = BothRoofs&&!RelayCharged;
            bool burrow=BurrowPair,crane=CanPassToConsole(i);
            var flight = relay ? ArcPass(i,RelaySeconds) : crane ? ArcPass(i,1.2f) : burrow ? BurrowPass(i) :
                MassFlight.Launch(me.Center, aim, actors[1-i].Center, atScales);
            var visual=me.GetComponent<SantaVisual>();
            bool grounded=Physics.Raycast(me.Feet+V.up*.1f,V.down,.22f,1,QueryTriggerInteraction.Ignore);
            var parcel=new Parcel { mass=mass, flight=flight, relay=relay, crane=crane,
                age=grounded?-.16f:0, aim=aim, autoAim=atScales, burrow=burrow };
            parcel.root=new GameObject("Thrown clay").transform;
            parcel.root.SetParent(map.transform,false);
            parcel.ball=visual.Pellet(parcel.root);
            parcel.thread=visual.Thread(map.transform);
            parcel.trail=new GameObject("Clay drops").transform;
            parcel.trail.SetParent(parcel.root,false);
            for(int j=0;j<2;j++)
            {
                var drop=visual.Pellet(parcel.trail);
                drop.localPosition=new V(0,j==0?.025f:-.019f,-.264f-j*.117f);
                drop.localScale=new V(.083f,.083f,.146f)*(1-.32f*j);
            }
            parcel.trail.gameObject.SetActive(false);
            parcels.Add(parcel);
            visual.Pass(false,flight.Velocity,grounded?0:.16f);
            ShapeThrow(parcel,me);
            if(!grounded)
            {
                var recoil=V.ProjectOnPlane(flight.Velocity,V.up).normalized*(1.4f*kg/MassPool.ThrowKg);
                me.Assist(me.Body.linearVelocity-recoil);
            }
            CityNotice(i,$"점토 던짐  −{kg:0.#} kg");
            if(!grounded)PlayCitySound(tossSound,.6f);
        }
        void ShapeThrow(Parcel parcel,Santa sender)
        {
            var flight=parcel.flight;
            float t=parcel.age;
            var forward=V.ProjectOnPlane(flight.Velocity,V.up).normalized;
            if(forward.sqrMagnitude<.01f)forward=sender.Facing;
            var anchor=sender.Center+forward*(sender.Capsule.radius*.83f)-V.up*.164f;
            float form=Mathf.SmoothStep(0,1,(t+.16f)/.16f);
            var hand=anchor+forward*(.48f*form)+V.up*(form*.388f-.062f);
            float squash=Mathf.Max(0,parcel.squash/.14f);
            if(t<=0 || (!flight.Grounded&&t<.09f))
            {
                // Let the pulled-off tip lead the swept sphere for the first few frames.
                var target=hand+forward*(Mathf.Max(0,t)*2.15f);
                parcel.root.position=V.Lerp(target,flight.Position,Mathf.SmoothStep(0,1,t/.09f));
            }
            else parcel.root.position=flight.Position-V.up*(.05f*squash);
            parcel.root.localScale=new V(1+.14f*squash,1-.25f*squash,1+.14f*squash)*Mathf.Lerp(.02f,1,form);
            bool stretch=t<.053f && !flight.Grounded;
            if(parcel.thread.gameObject.activeSelf!=stretch)parcel.thread.gameObject.SetActive(stretch);
            if(stretch)
            {
                var line=parcel.root.position-anchor;
                float thickness=(.48f+.52f*form)*(1-Mathf.SmoothStep(0,1,(t+.017f)/.075f));
                parcel.thread.position=anchor+line*.5f;
                parcel.thread.rotation=Quaternion.FromToRotation(V.up,line.normalized);
                parcel.thread.localScale=new V(thickness,line.magnitude,thickness);
            }
            bool trailing=t>=.046f && !flight.Grounded && flight.Velocity.sqrMagnitude>4 && t<.43f;
            if(parcel.trail.gameObject.activeSelf!=trailing)parcel.trail.gameObject.SetActive(trailing);
            if(trailing)
            {
                parcel.trail.rotation=Quaternion.LookRotation(flight.Velocity);
                parcel.trail.localScale=V.one*(1-Mathf.SmoothStep(0,1,(t-.20f)/.23f));
            }
        }

        static void RemoveClay(Parcel parcel)
        {
            Destroy(parcel.thread.gameObject);
            Destroy(parcel.root.gameObject);
        }
        void StepThrows()
        {
            float dt=Time.fixedDeltaTime;
            for(int j=parcels.Count-1;j>=0;j--)
            {
                var parcel=parcels[j];
                int sender=(int)parcel.mass.Sender;
                int receiver=1-sender;
                var from=actors[sender];
                bool forming=parcel.age<0;
                parcel.age+=dt;
                if(forming)
                {
                    if(parcel.age>=-.0001f)
                    {
                        parcel.age=0;
                        PlayCitySound(tossSound,.6f);
                        parcel.flight=parcel.relay?ArcPass(sender,RelaySeconds):
                            parcel.crane?ArcPass(sender,1.2f):
                            parcel.burrow?BurrowPass(sender):
                            MassFlight.Launch(from.Center,parcel.aim,actors[receiver].Center,parcel.autoAim);
                    }
                    ShapeThrow(parcel,from);
                    continue;
                }
                var flight=parcel.flight;
                if(flight.Step(dt))
                {
                    parcel.squash=.14f;
                    music.PlayOneShot(thump,.48f);
                }
                ShapeThrow(parcel,from);
                parcel.squash-=dt;
                var incoming = flight.Position-actors[receiver].Center;
                if(incoming.sqrMagnitude < 5.76f && V.Dot(incoming,flight.Velocity)<0)
                    actors[receiver].GetComponent<SantaVisual>().Incoming(incoming,Mathf.InverseLerp(2.4f,.96f,incoming.magnitude));
                bool caught = flight.TryCatch(actors[receiver].Capsule);
                if (!caught && flight.Position.y >= -7f && parcel.age < (parcel.relay||parcel.burrow||parcel.crane ? 3.2f : 20f)) continue;

                parcels.RemoveAt(j);
                RemoveClay(parcel);
                if (!pool.ResolveThrow(parcel.mass, caught)) continue;
                float gain = parcel.mass.Kg;
                actors[caught ? receiver : sender].GetComponent<SantaVisual>().Pass(true,caught?incoming:V.zero);
                if (caught)
                {
                    CityNotice(receiver, $"점토 받음  +{gain:0.#} kg");
                    PlayCitySound(catchSound,.71f);
                    if(parcel.relay && BothRoofs)RelayCaught=true;
                    CityCaught(sender, receiver, gain);
                }
                else
                {
                    CityNotice(sender, $"점토 회수  +{gain:0.#} kg");
                }
            }
        }

        void ResetThrows()
        {
            foreach (var parcel in parcels)
            {
                pool.ResolveThrow(parcel.mass, false);
                RemoveClay(parcel);
            }
            parcels.Clear();
            nextToss[0] = nextToss[1] = confirmToss[0] = confirmToss[1] = 0;
        }
    }
}
