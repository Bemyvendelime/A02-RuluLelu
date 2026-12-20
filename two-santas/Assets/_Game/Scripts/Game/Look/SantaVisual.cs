using TwoSantas.Core;
using UnityEngine;
using static TwoSantas.Game.Palette;

namespace TwoSantas.Game
{
    public sealed class SantaVisual : MonoBehaviour
    {
        private Santa santa;
        private Palette art;
        private Transform suit, collar, tail, head, beard, hat, shadow;
        private readonly Transform[] arms = new Transform[2], boots = new Transform[2];
        private float punchTime = -1, hitTime = -1, stride;
        private Transform eyes;
        private float visualRadius, blinkPhase;
        private Quaternion spin = Quaternion.identity;
        private float tuck, collapse, brace, springTime = -1;
        private Vector3 gait, lastCenter;
        private float air, fallSpeed, landedAt = -1, landingWeight, capLag;
        private Transform[] streaks;

        public void Bind(Santa santa)
        {
            this.santa = santa;
            art = santa.GetComponentInParent<Palette>();
            if (!art) art = gameObject.AddComponent<Palette>();
            bool red = santa.Id == SantaId.Red;
            var tailor = new SantaTailor(art, red);
            suit = new GameObject("Suit").transform;
            suit.SetParent(transform, false);
            tailor.Coat(suit);
            collar = tailor.Collar(suit);
            tail = tailor.ScarfTail(suit);
            head = JointPart("Head", 10);
            eyes = tailor.Face(head, out beard);
            hat = JointPart("Cap", 24);
            tailor.Cap(hat);
            for (int i = 0; i < 2; i++)
            {
                arms[i] = JointPart("Arm", 48);
                boots[i] = JointPart("Leg", 40);
                tailor.Limb(arms[i], boots[i], 2 * i - 1);
            }

            visualRadius = santa.Capsule.radius;
            lastCenter = santa.Center;
            blinkPhase = red ? 0f : 1.65f;
            shadow = BallPart(transform, "Shadow", Leather, Vector3.zero, Vector3.one);
            shadow.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            santa.Punch.Swung += Swing;
            santa.Punch.Hit += Squash;
            Pose();
        }

        private void OnDestroy()
        {
            if (santa && santa.Punch)
            {
                santa.Punch.Swung -= Swing;
                santa.Punch.Hit -= Squash;
            }
        }

        private Transform BallPart(Transform parent, string label, Color color, Vector3 point, Vector3 size) =>
            art.Part(parent, label, art.Ball, color, point, size);

        // 장식의 관절은 본체를 끌어당기지 않는다. 회전만 그림에 반영하고 이동은 본체를 따른다.
        private Transform JointPart(string label, float limit)
        {
            var pivot = new GameObject(label + " Pivot");
            pivot.transform.SetParent(transform, false);
            var body = pivot.AddComponent<Rigidbody>();
            body.mass = .02f;
            body.useGravity = false;
            body.inertiaTensor = Vector3.one * .002f;
            var hinge = pivot.AddComponent<HingeJoint>();
            hinge.connectedBody = santa.Body;
            hinge.connectedMassScale = 0;
            hinge.axis = Vector3.right;
            hinge.limits = new JointLimits { min = -limit, max = limit };
            hinge.useLimits = true;
            hinge.spring = new JointSpring { spring = .32f, damper = .033f };
            hinge.useSpring = true;
            var part = new GameObject(label).transform;
            part.SetParent(pivot.transform, false);
            return part;
        }

        internal void Swing() => punchTime = Time.time;
        private void Squash() => hitTime = Time.time;
        internal void Spring() => springTime = Time.time;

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

        private void Pose()
        {
            // Smooth visual changes only. Gameplay uses the original capsule and weight tiers.
            visualRadius = Mathf.MoveTowards(visualRadius, santa.Capsule.radius, Time.deltaTime * 1.4f);
            float radius = visualRadius;
            float blink = Mathf.Abs(Mathf.Repeat(Time.time + blinkPhase, 3.65f) - 3.5f);
            eyes.localScale = new Vector3(1, Mathf.SmoothStep(.09f, 1, blink / .082f), 1);
            float fullness = Mathf.InverseLerp(.35f, .8f, radius);
            head.localScale = new Vector3(.96f + .12f * fullness, 1, 1);
            float rollRadius = Mathf.Max(.66f, radius);
            UpdateRoll(rollRadius);
            collapse = santa.State == SantaState.Starved ? Mathf.Min(1, collapse + Time.deltaTime / .38f) : 0;
            if (santa.BellyDown && brace == 0) springTime = Time.time + .17f;
            brace = Mathf.MoveTowards(brace, santa.BellyDown ? 1 : 0, Time.deltaTime * 5.5f);
            float belly = Mathf.SmoothStep(0, 1, brace);
            float fallen = Mathf.SmoothStep(0, 1, Mathf.Max(collapse, brace));
            var facing = Quaternion.LookRotation(santa.Facing);
            float upright = santa.State == SantaState.Normal ? (1 - tuck) * (1 - fallen) : 0;
            float landing = TrackMotion(facing, upright, radius, belly);
            float jump = air * upright;
            float rise = Mathf.Clamp(santa.Body.linearVelocity.y / 8, -1, 1);
            float speed = gait.magnitude * upright;
            float breath = Mathf.Sin(Time.time * 2.85f + blinkPhase);
            float cycle = Mathf.Sin(stride);
            float elapsed = Time.time - springTime;
            float squash = elapsed >= 0 && elapsed < .6f ? .32f * Mathf.Cos(37 * elapsed) * Mathf.Exp(-10 * elapsed) : 0;
            float compression = Mathf.Max(Mathf.Clamp01(1 - (Time.time - hitTime) / .1f), .33f * landing);
            float stretch = 1 - .35f * compression;
            float width = Mathf.Lerp(radius * (1 + .18f * compression), rollRadius, tuck);
            width = Mathf.Lerp(width, (radius + .16f) * (1 + .48f * squash), belly);
            float depth = belly > 0 ? Mathf.Lerp(width, santa.BellyHeight * .5f * (1 - squash), belly) : width;
            float punch = Mathf.Sin(Mathf.Clamp01((Time.time - punchTime) / .22f) * Mathf.PI);
            float bob = breath * .012f + (1 - cycle * cycle) * speed * .045f;
            var basePose = spin * facing * Quaternion.Euler(-90 * fallen, 0, 0);
            var pose = basePose * Quaternion.Euler(4 * gait.z * upright - 5 * jump * rise + 5 * landing,
                3 * speed * cycle, -3 * gait.x * upright - 2 * speed * cycle);
            var offset = Vector3.up * Mathf.Lerp(bob - .11f - .14f * compression,
                depth - MassStats.Height * .5f, Mathf.Max(tuck, fallen));

            suit.localPosition = offset;
            suit.localRotation = pose;
            float height = Mathf.Lerp((.85f + radius * .5f) * stretch, width * 2, tuck);
            suit.localScale = new Vector3(width * 2, height, depth * 2);
            // Fit the scarf to the head while leaving the hanging ends on the coat.
            float fit = Mathf.Clamp(.47f / width, .74f, 1.16f);
            collar.localScale = new Vector3(fit, 1, 1);
            // Only the rolling pose tucks the head forward. Standing and walking
            // keep the head over the capsule axis at every weight.
            float fullnessAboveNormal = Mathf.InverseLerp(.45f, .8f, radius);
            var neck = Vector3.Lerp(Vector3.up * ((.535f + .112f * fullnessAboveNormal) * stretch),
                new Vector3(0, .6f, .56f) * width, tuck);
            // Shorten the beard from the chin up, keeping the upper edge under the mouth.
            float shorten = .18f * fullnessAboveNormal * (1 - tuck);
            beard.localScale = new Vector3(1, 1 - shorten, 1);
            beard.localPosition = new Vector3(0, -.12f * shorten, .018f);
            neck = Vector3.Lerp(neck, new Vector3(0, .54f, .045f), belly);
            Vector3 face = offset + pose * neck;
            Place(head, face, pose);
            // Fabric trails the step. Positive X sweeps the scarf away from the back.
            float sway = Mathf.Sin(stride - .65f) * speed;
            if (tail) tail.localRotation = Quaternion.Euler(
                upright * (1 + breath + 7 * speed + 2 * sway + 8 * punch + 12 * air), 0, 5 * sway);
            float nod = upright * (2.7f * breath - 4 * gait.z + 5 * cycle * speed + 8 * rise * air + 12 * landing);
            capLag = Mathf.Lerp(capLag, nod + punch * 16, 1 - Mathf.Exp(-14 * Time.deltaTime));
            hat.localScale = new Vector3(head.localScale.x, 1, 1) * (1 - tuck * .22f);
            Place(hat, face + pose * new Vector3(0, .216f - tuck * .05f, -.12f * tuck),
                pose * Quaternion.Euler(Mathf.Lerp(capLag, -42, tuck), 0, 4 * sway + 1.6f * breath * upright));
            for (int i = 0; i < 2; i++)
            {
                int side = 2 * i - 1;
                float walk = cycle * gait.z * upright * side;
                float lift = Mathf.Max(0, Mathf.Cos(stride) * side) * speed;
                float jab = i == 1 ? punch : 0;
                var shoulder = new Vector3(side * width * (.97f - .53f * jab), .13f, jab * (.52f + width * .45f));
                float fold = tuck * (1 - jab);
                shoulder = Vector3.Lerp(shoulder, new Vector3(side * .84f, .13f, .4f) * width, fold);
                float reach = jump * (1 - jab);
                var arm = Quaternion.Euler(-17 + walk * 26 - jab * 84 - reach * (10 + side * 13),
                    0, side * (10 + 62 * fallen + reach * (48 - 17 * rise) + 11 * landing));
                Place(arms[i], offset + pose * shoulder,
                    pose * Quaternion.Slerp(arm, Quaternion.Euler(-75, -side * 30, 0), fold));
                // The swing foot clears the sole. The supporting leg stays independent of torso bob.
                float kick = jump * (.5f + .5f * side * rise);
                var hip = new Vector3(side * width * .39f + cycle * gait.x * upright * side * .058f,
                    -.497f + .098f * lift + .048f * Mathf.Abs(walk) + .076f * kick,
                    .074f * walk + jump * (.04f + .055f * side));
                hip = Vector3.Lerp(hip, new Vector3(side * .39f, -.64f, .21f) * width, tuck);
                Place(boots[i], offset * Mathf.Max(tuck, fallen) + basePose * hip,
                    basePose * Quaternion.Euler(Mathf.Lerp(-walk * 17 + 21 * jump - 54 * kick, -56, tuck),
                        side * upright * 6, side * (15 * fallen + 9 * jump)));
            }
        }

        private float TrackMotion(Quaternion facing, float upright, float radius, float belly)
        {
            // Share one floor probe between the feet and the contact shadow. A capsule
            // rests slightly higher above the centre of a ramp than a flat road.
            var center = santa.Center;
            bool floor = Physics.Raycast(center, Vector3.down, out var hit, 2.45f, 1, QueryTriggerInteraction.Ignore)
                && hit.normal.y > .5f;
            float gap = floor ? hit.distance - MassStats.Height * .5f -
                santa.Capsule.radius * (1 / hit.normal.y - 1) : float.PositiveInfinity;
            float contact = 1 - Mathf.SmoothStep(0, 1, Mathf.Max(0, gap) / 1.4f);
            bool visible = floor && contact > .01f;
            if (shadow.gameObject.activeSelf != visible) shadow.gameObject.SetActive(visible);
            if (visible)
            {
                Vector3 shift = Vector3.ProjectOnPlane(transform.position - center, hit.normal);
                shadow.SetPositionAndRotation(hit.point + shift + hit.normal * .009f,
                    Quaternion.FromToRotation(Vector3.up, hit.normal));
                shadow.localScale = new Vector3((radius + .14f * belly) * 1.85f, .009f,
                    radius * 1.36f + .56f * belly) * contact;
            }

            if ((center - lastCenter).sqrMagnitude > 4)
            {
                // A checkpoint warp should not play a landing or carry a step across the map.
                gait = Vector3.zero;
                air = fallSpeed = landingWeight = capLag = 0;
            }
            lastCenter = center;
            float dt = Time.deltaTime;
            var velocity = santa.Body.linearVelocity;
            bool flying = gap > .085f && upright > .5f;
            air = Mathf.MoveTowards(air, flying ? 1 : 0, dt * (flying ? 9 : 13));
            if (flying) fallSpeed = Mathf.Max(fallSpeed, -velocity.y);
            else
            {
                if (fallSpeed > 3 && upright > .5f)
                {
                    landingWeight = Mathf.InverseLerp(3, 11, fallSpeed);
                    landedAt = Time.time;
                }
                fallSpeed = 0;
            }
            // Use distance travelled to pace the steps, including backward movement.
            velocity.y = 0;
            var travel = flying ? Vector3.zero : Quaternion.Inverse(facing) * velocity;
            gait = Vector3.Lerp(gait, Vector3.ClampMagnitude(travel / 4.5f, 1), 1 - Mathf.Exp(-18 * dt));
            stride += Mathf.Min(17, travel.magnitude * 2.8f) * dt * upright;
            float age = Time.time - landedAt;
            return upright * landingWeight * Mathf.SmoothStep(0, 1, age / .055f) *
                Mathf.SmoothStep(1, 0, (age - .055f) / .16f);
        }

        private void Place(Transform part, Vector3 position, Quaternion rotation)
        {
            part.position = transform.TransformPoint(position);
            var pivot = Quaternion.Slerp(part.parent.rotation, transform.rotation, Mathf.Max(tuck, Mathf.Max(collapse, brace)));
            part.rotation = pivot * rotation;
        }
    }
}
