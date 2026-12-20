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
            public bool relay;
            public MassFlight flight;
            public Transform root, ball;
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
                CityNotice(i, Kg(i) <= 1 ? "위험! 친구에게 공을 받아요" :
                    maxThrowKg <= 0 ? "저울의 목표 체중을 확인하세요" :
                    parcels.Count >= 6 ? "먼저 공을 주워 주세요" : "친구가 더 받을 수 없어요");
                music.PlayOneShot(alarm, .5f);
                return;
            }
            if (!pool.TryThrow(me.Id, Time.time < confirmToss[i], out var mass, maxThrowKg))
            {
                confirmToss[i] = Time.time + 2;
                CityNotice(i, "0 kg 위험! B 한 번 더 누르면 1 kg 남겨요", 2);
                music.PlayOneShot(alarm, .8f);
                return;
            }
            confirmToss[i] = 0;
            nextToss[i] = Time.time + .35f;

            float kg = mass.Kg;
            V aim = Quaternion.Euler(Mathf.Clamp(pitch[i], -35, 45), yaw[i], 0) * V.forward;
            // Partners at the outside edges of paired decks can stand over four metres apart.
            if(AtWeighIn || AtBalance)aim = (actors[1-i].Center - me.Center).normalized;
            bool atScales = AtWeighIn || AtBalance || CityRoute.Distance(me.Feet, CityRoute.Crossing) < 3f;
            bool relay = BothRoofs&&!RelayCharged;
            var flight = relay ? ArcPass(i,RelaySeconds) : OnBothBenches ? ArcPass(i,BenchSeconds) : MassFlight.Launch(me.Center, aim, actors[1-i].Center, atScales);
            var parcel = new Parcel { mass = mass, flight = flight, relay = relay };
            var art = map.Art;
            parcel.root = new GameObject("Thrown mass").transform;
            parcel.root.SetParent(map.transform, false);
            parcel.root.position = flight.Position;
            parcel.ball = art.Part(parcel.root, "Bauble", art.Ball, i == 0 ? Palette.Red : Palette.Green,
                V.zero, V.one * (2 * MassFlight.Radius));
            art.Part(parcel.ball, "Ribbon", art.Ball, Palette.Gold, V.zero, new V(1.045f, .31f, 1.045f));
            art.Part(parcel.ball, "Trim", art.Ball, Palette.Snow, V.zero, new V(1.06f, .10f, 1.06f));
            parcels.Add(parcel);

            if (!Physics.Raycast(me.Feet + V.up * .1f, V.down, .22f, 1, QueryTriggerInteraction.Ignore))
            {
                var recoil = V.ProjectOnPlane(flight.Velocity, V.up).normalized * (1.4f * kg / MassPool.ThrowKg);
                me.Assist(me.Body.linearVelocity - recoil);
            }
            me.GetComponent<SantaVisual>().Swing();
            CityNotice(i, $"던짐  −{kg:0.#} kg");
            music.PlayOneShot(tap, .7f);
        }

        void StepThrows()
        {
            float dt = Time.fixedDeltaTime;
            for (int j = parcels.Count - 1; j >= 0; j--)
            {
                var parcel = parcels[j];
                var flight = parcel.flight;
                parcel.age += dt;
                if (flight.Step(dt))
                {
                    parcel.squash = .14f;
                    music.PlayOneShot(thump, .48f);
                }
                float squash = Mathf.Max(0, parcel.squash / .14f);
                parcel.squash -= dt;
                parcel.root.position = flight.Position - V.up * (.05f * squash);
                parcel.root.localScale = new V(1 + .14f * squash, 1 - .25f * squash, 1 + .14f * squash);
                V spin = V.Cross(V.up, flight.Velocity);
                if (spin.sqrMagnitude > 0)
                    parcel.ball.Rotate(spin.normalized, Mathf.Min(950, spin.magnitude * Mathf.Rad2Deg /
                        MassFlight.Radius) * dt, Space.World);

                int sender = (int)parcel.mass.Sender;
                int receiver = 1 - sender;
                bool caught = flight.TryCatch(actors[receiver].Capsule);
                if (!caught && flight.Position.y >= -7f && parcel.age < (parcel.relay ? 3.2f : 20f)) continue;

                parcels.RemoveAt(j);
                Destroy(parcel.root.gameObject);
                if (!pool.ResolveThrow(parcel.mass, caught)) continue;
                float gain = parcel.mass.Kg;
                if (caught)
                {
                    CityNotice(receiver, $"받음  +{gain:0.#} kg");
                    music.PlayOneShot(ring, .8f);
                    if(parcel.relay && BothRoofs)RelayCaught=true;
                    CityCaught(sender, receiver, gain);
                }
                else CityNotice(sender, $"공 회수  +{gain:0.#} kg");
            }
        }

        void ResetThrows()
        {
            foreach (var parcel in parcels)
            {
                pool.ResolveThrow(parcel.mass, false);
                Destroy(parcel.root.gameObject);
            }
            parcels.Clear();
            nextToss[0] = nextToss[1] = confirmToss[0] = confirmToss[1] = 0;
        }
    }
}
