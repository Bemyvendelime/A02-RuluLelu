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

        private void Swing() => punchTime = Time.time;
        private void Squash() => hitTime = Time.time;

        private void LateUpdate()
        {
            if (santa) Pose();
        }

        private void Pose()
        {
            float radius = santa.Capsule.radius;
            float compression = Mathf.Clamp01(1 - (Time.time - hitTime) / .1f);
            float stretch = 1 - .35f * compression;
            float width = radius * (1 + .18f * compression);
            float punch = Mathf.Sin(Mathf.Clamp01((Time.time - punchTime) / .22f) * Mathf.PI);
            float speed = santa.State == SantaState.Normal ? santa.FixedInput.Move.magnitude : 0;
            stride += Time.deltaTime * 15 * speed;
            float bob = Mathf.Sin(Time.time * 3.5f) * .014f + Mathf.Abs(Mathf.Sin(stride)) * speed * .045f;
            var yaw = Quaternion.LookRotation(santa.Facing + Vector3.back * .49f);
            var offset = Vector3.up * (bob - .11f - .14f * compression);

            suit.localPosition = offset;
            suit.localRotation = yaw;
            suit.localScale = new Vector3(width * 2, (.85f + radius * .5f) * stretch, width * 2);
            Vector3 face = offset + Vector3.up * (.456f * stretch) + yaw * Vector3.forward * (radius * .24f);
            Place(head, face, yaw);
            var tilt = Quaternion.Euler(Mathf.Sin(Time.time * 5 + stride) * 8 + punch * 19, 0, 0);
            Place(hat, face + Vector3.up * .19f, yaw * tilt);
            for (int i = 0; i < 2; i++)
            {
                int side = 2 * i - 1;
                float walk = Mathf.Sin(stride) * speed * side;
                float jab = i == 1 ? punch : 0;
                var shoulder = new Vector3(side * width * (.97f - .53f * jab), .13f, jab * (.52f + width * .45f));
                Place(arms[i], offset + yaw * shoulder, yaw * Quaternion.Euler(-17 + walk * 21 - jab * 84, 0, side * 10));
                var hip = new Vector3(side * width * .39f, -.497f, 0);
                Place(boots[i], yaw * hip, yaw * Quaternion.Euler(-walk * 31, 0, 0));
            }

            shadow.position = new Vector3(santa.Center.x, .006f, santa.Center.z);
            shadow.rotation = Quaternion.identity;
            shadow.localScale = new Vector3(radius * 2.12f, .012f, radius * 1.64f);
        }

        private void Place(Transform part, Vector3 position, Quaternion rotation)
        {
            part.position = transform.TransformPoint(position);
            part.localRotation = rotation;
        }
    }
}
