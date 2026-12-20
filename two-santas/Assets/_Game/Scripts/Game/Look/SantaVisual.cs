using TwoSantas.Core;
using UnityEngine;
using static TwoSantas.Game.Palette;

namespace TwoSantas.Game
{
    public sealed class SantaVisual : MonoBehaviour
    {
        private Santa santa;
        private Palette art;
        private Transform suit, head, hat, shadow;
        private readonly Transform[] arms = new Transform[2], boots = new Transform[2];
        private float punchTime = -1, hitTime = -1, stride;
        private Color coat;
        private Quaternion spin = Quaternion.identity;
        private float tuck, collapse;

        public void Bind(Santa santa)
        {
            this.santa = santa;
            art = santa.GetComponentInParent<Palette>();
            if (!art) art = gameObject.AddComponent<Palette>();
            bool red = santa.Id == SantaId.Red;
            coat = red ? Red : Green;
            suit = new GameObject("Suit").transform;
            suit.SetParent(transform, false);
            BallPart(suit, "Coat", coat, Vector3.zero, Vector3.one);
            BallPart(suit, "Belt", Leather, Vector3.down * .11f, new Vector3(1.015f, .25f, 1.015f));
            art.Part(suit, "Buckle", art.Cube, Gold,
                new Vector3(0, -.11f, .485f), new Vector3(.24f, .16f, .05f));
            BallPart(suit, "Button", Gold, new Vector3(0, .055f, .49f), Vector3.one * .083f);

            head = JointPart("Head", 10);
            BallPart(head, "Face", Skin, Vector3.zero, new Vector3(.64f, .52f, .59f));
            BallPart(head, "Beard", Snow, new Vector3(0, -.16f, .084f), new Vector3(.66f, .48f, .55f));
            for (int i = 0; i < 2; i++)
            {
                int side = 2 * i - 1;
                BallPart(head, "Eye", Coal, new Vector3(.118f * side, .045f, .275f), new Vector3(.066f, .095f, .06f));
                BallPart(head, "Moustache", Snow, new Vector3(.115f * side, -.093f, .33f),
                    new Vector3(.275f, .122f, .116f)).localRotation = Quaternion.Euler(0, 0, -side * 16);
                arms[i] = JointPart("Arm", 48);
                BallPart(arms[i], "Sleeve", coat, Vector3.down * .1f, new Vector3(.23f, .37f, .24f));
                BallPart(arms[i], "Cuff", Snow, Vector3.down * .22f, new Vector3(.255f, .145f, .265f));
                BallPart(arms[i], "Mitten", Leather, Vector3.down * .32f, new Vector3(.24f, .24f, .26f));
                boots[i] = JointPart("Leg", 40);
                BallPart(boots[i], "Leg", coat, Vector3.down * .09f, new Vector3(.205f, .26f, .22f));
                BallPart(boots[i], "Boot", Leather, new Vector3(0, -.2f, .05f), new Vector3(.24f, .21f, .34f));
            }
            BallPart(head, "Nose", Blush, new Vector3(0, -.028f, .346f), new Vector3(.174f, .139f, .153f));

            hat = JointPart("Cap", 24);
            BallPart(hat, "Fur", Snow, Vector3.zero, new Vector3(.76f, .175f, .72f));
            art.Part(hat, "Hat", art.Cone, coat, Vector3.zero, new Vector3(.664f, .407f, .63f))
                .localRotation = Quaternion.Euler(-18, 0, -14);
            art.Part(hat, red ? "Pom" : "Star", red ? art.Ball : art.Star, red ? Snow : Gold,
                new Vector3(.095f, .376f, -.117f), Vector3.one * (red ? .201f : .333f));

            shadow = BallPart(transform, "Shadow", Leather, Vector3.zero, Vector3.one);
            santa.Punch.Swung += Swing;
            santa.Punch.Hit += Squash;
            Pose();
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
        internal float Pull;
        internal void Squash() => hitTime = Time.time;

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
        }

        private void Pose()
        {
            float radius = santa.Capsule.radius;
            float rollRadius = Mathf.Max(.66f, radius);
            UpdateRoll(rollRadius);
            collapse = santa.State == SantaState.Starved ? Mathf.Min(1, collapse + Time.deltaTime / .38f) : 0;
            float fallen = Mathf.SmoothStep(0, 1, collapse);
            float compression = Mathf.Clamp01(1 - (Time.time - hitTime) / .1f);
            float stretch = 1 - .35f * compression;
            float width = Mathf.Lerp(radius * (1 + .18f * compression), rollRadius, tuck);
            float punch = Mathf.Sin(Mathf.Clamp01((Time.time - punchTime) / .22f) * Mathf.PI);
            float speed = santa.State == SantaState.Normal ? santa.FixedInput.Move.magnitude : 0;
            stride += Time.deltaTime * 15 * speed * (1 - tuck);
            float bob = Mathf.Sin(Time.time * 3.5f) * .014f + Mathf.Abs(Mathf.Sin(stride)) * speed * .045f;
            var pose = spin * Quaternion.LookRotation(santa.Facing) * Quaternion.Euler(-90 * fallen, 0, 0);
            var offset = Vector3.up * Mathf.Lerp(bob - .11f - .14f * compression,
                width - MassStats.Height * .5f, Mathf.Max(tuck, fallen));

            suit.localPosition = offset;
            suit.localRotation = pose;
            float height = Mathf.Lerp((.85f + radius * .5f) * stretch, width * 2, tuck);
            suit.localScale = new Vector3(width * 2, height, width * 2);
            var neck = Vector3.Lerp(new Vector3(0, .456f * stretch, radius * .24f),
                new Vector3(0, .6f, .56f) * width, tuck);
            Vector3 face = offset + pose * neck;
            Place(head, face, pose);
            float tilt = Mathf.Sin(Time.time * 5 + stride) * 8 * (1 - fallen) + punch * 19;
            hat.localScale = Vector3.one * (1 - tuck * .22f);
            Place(hat, face + pose * new Vector3(0, .19f - tuck * .05f, -.12f * tuck),
                pose * Quaternion.Euler(Mathf.Lerp(tilt, -42, tuck), 0, 0));
            for (int i = 0; i < 2; i++)
            {
                int side = 2 * i - 1;
                float walk = Mathf.Sin(stride) * speed * side;
                float jab = Mathf.Max(Pull, i == 1 ? punch : 0);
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
            shadow.localScale = new Vector3(radius * 2.12f, .012f, radius * 1.64f);
        }

        private void Place(Transform part, Vector3 position, Quaternion rotation)
        {
            part.position = transform.TransformPoint(position);
            var pivot = Quaternion.Slerp(part.parent.rotation, transform.rotation, Mathf.Max(tuck, collapse));
            part.rotation = pivot * rotation;
        }
    }
}
