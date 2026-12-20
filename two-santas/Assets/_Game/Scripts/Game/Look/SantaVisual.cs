using TwoSantas.Core;
using UnityEngine;
using static TwoSantas.Game.Palette;

namespace TwoSantas.Game
{
    public sealed class SantaVisual : MonoBehaviour
    {
        private Santa santa;
        private Palette art;
        private Transform suit, collar, head, beard, hat, shadow;
        private readonly Transform[] arms = new Transform[2], boots = new Transform[2];
        private float punchTime = -1, hitTime = -1, stride;
        private SantaTailor tailor;
        private Transform eyes;
        private float visualRadius, blinkPhase;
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
            suit = new GameObject("Suit").transform;
            suit.SetParent(transform, false);
            tailor.Coat(suit);
            collar = tailor.Collar(suit);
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
            blinkPhase = red ? 0f : 1.65f;
            shadow = BallPart(transform, "Shadow", Leather, Vector3.zero, Vector3.one);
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
            tailor?.Release();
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
            float elapsed = Time.time - springTime;
            float squash = elapsed >= 0 && elapsed < .6f ? .32f * Mathf.Cos(37 * elapsed) * Mathf.Exp(-10 * elapsed) : 0;
            float compression = Mathf.Clamp01(1 - (Time.time - hitTime) / .1f);
            float stretch = 1 - .35f * compression;
            float width = Mathf.Lerp(radius * (1 + .18f * compression), rollRadius, tuck);
            width = Mathf.Lerp(width, (radius + .16f) * (1 + .48f * squash), belly);
            float depth = belly > 0 ? Mathf.Lerp(width, santa.BellyHeight * .5f * (1 - squash), belly) : width;
            float punch = Mathf.Sin(Mathf.Clamp01((Time.time - punchTime) / .22f) * Mathf.PI);
            float speed = santa.State == SantaState.Normal && !santa.BellyDown ? santa.FixedInput.Move.magnitude : 0;
            stride += Time.deltaTime * 15 * speed * (1 - tuck);
            float bob = Mathf.Sin(Time.time * 3.5f) * .014f + Mathf.Abs(Mathf.Sin(stride)) * speed * .045f;
            var pose = spin * Quaternion.LookRotation(santa.Facing) * Quaternion.Euler(-90 * fallen, 0, 0);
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
            float tilt = Mathf.Sin(Time.time * 5 + stride) * 8 * (1 - fallen) + punch * 19;
            hat.localScale = new Vector3(head.localScale.x, 1, 1) * (1 - tuck * .22f);
            Place(hat, face + pose * new Vector3(0, .216f - tuck * .05f, -.12f * tuck),
                pose * Quaternion.Euler(Mathf.Lerp(tilt, -42, tuck), 0,
                    (1 - tuck) * (Mathf.Sin(stride - .6f) * speed * 4 + 1.6f * Mathf.Sin(Time.time * 2.5f + blinkPhase))));
            for (int i = 0; i < 2; i++)
            {
                int side = 2 * i - 1;
                float walk = Mathf.Sin(stride) * speed * side;
                float jab = i == 1 ? punch : 0;
                var shoulder = new Vector3(side * width * (.97f - .53f * jab), .13f, jab * (.52f + width * .45f));
                float fold = tuck * (1 - jab);
                shoulder = Vector3.Lerp(shoulder, new Vector3(side * .84f, .13f, .4f) * width, fold);
                var arm = Quaternion.Euler(-17 + walk * 21 - jab * 84, 0, side * (10 + 62 * fallen));
                Place(arms[i], offset + pose * shoulder,
                    pose * Quaternion.Slerp(arm, Quaternion.Euler(-75, -side * 30, 0), fold));
                var hip = new Vector3(side * width * .39f, -.497f, 0);
                hip = Vector3.Lerp(hip, new Vector3(side * .39f, -.64f, .21f) * width, tuck);
                Place(boots[i], offset * Mathf.Max(tuck, fallen) + pose * hip,
                    pose * Quaternion.Euler(Mathf.Lerp(-walk * 31, -56, tuck), 0, side * 15 * fallen));
            }

            bool floor = Physics.Raycast(santa.Center, Vector3.down, out RaycastHit hit, 9, 1 << 0);
            shadow.gameObject.SetActive(floor);
            if (floor) shadow.position = hit.point + Vector3.up * .012f;
            shadow.rotation = Quaternion.identity;
            shadow.localScale = new Vector3((radius + .14f * belly) * 2.12f, .012f, radius * 1.64f + .56f * belly);
        }

        private void Place(Transform part, Vector3 position, Quaternion rotation)
        {
            part.position = transform.TransformPoint(position);
            var pivot = Quaternion.Slerp(part.parent.rotation, transform.rotation, Mathf.Max(tuck, Mathf.Max(collapse, brace)));
            part.rotation = pivot * rotation;
        }
    }
}
