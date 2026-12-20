using TwoSantas.Core;
using UnityEngine;
using static TwoSantas.Game.Palette;

namespace TwoSantas.Game
{
    public sealed partial class SantaVisual : MonoBehaviour
    {
        private Santa santa;
        private Palette art;
        private Transform suit, head, hat, shadow;
        private readonly Transform[] arms = new Transform[2], boots = new Transform[2];
        private SkinnedMeshRenderer coatMesh, faceMesh;
        private Material fabric;
        private int leanShape, fullShape, rollShape, blinkShape;
        private float punchTime = -1, hitTime = -1, stride;
        private Quaternion spin = Quaternion.identity;
        private float tuck, collapse, brace, springTime = -1;
        private Transform[] streaks;

        // These are visual springs only. The player's rigidbody, input and hit tests never use them.
        private float gait, lean, leanRate, nod, nodRate, sway, swayRate, flutter, flutterRate;
        private float lastSpeed, vertical, landing, landingRate, fittedRadius, nextBlink, phase;
        private Vector3 previousFacing;
        private float turnLag, turnVelocity;
        private SkinnedMeshRenderer glove;
        private int indexShape, thumbShape;
        private int gesture;
        private float gestureStart;

        private float indexAmount, thumbAmount;

        public void Bind(Santa santa)
        {
            this.santa = santa;
            art = santa.GetComponentInParent<Palette>();
            if (!art) art = gameObject.AddComponent<Palette>();
            bool red = santa.Id == SantaId.Red;
            fabric = Resources.Load<Material>(red ? "Atelier/Ruby" : "Atelier/Fir");
            suit = Part("Parka", true);
            bun = new GameObject("Share origin").transform;
            bun.SetParent(transform, false);
            head = Part("Face", true);
            hat = Part(red ? "CrownSnow" : "CrownStar");
            coatMesh = suit.GetComponent<SkinnedMeshRenderer>();
            faceMesh = head.GetComponent<SkinnedMeshRenderer>();
            leanShape = coatMesh.sharedMesh.GetBlendShapeIndex("Lean");
            fullShape = coatMesh.sharedMesh.GetBlendShapeIndex("Full");
            rollShape = coatMesh.sharedMesh.GetBlendShapeIndex("Roll");
            blinkShape = faceMesh.sharedMesh.GetBlendShapeIndex("Blink");
            for (int i = 0; i < 2; i++)
            {
                string suffix = i == 0 ? "L" : "R";
                arms[i] = Part("Sleeve" + suffix, i == 1);
                boots[i] = Part("Boot" + suffix);
            }
            glove = arms[1].GetComponent<SkinnedMeshRenderer>();
            indexShape = glove.sharedMesh.GetBlendShapeIndex("Index");
            thumbShape = glove.sharedMesh.GetBlendShapeIndex("Thumb");
            shadow = BallPart(transform, "Shadow", Leather, Vector3.zero, Vector3.one);
            phase = red ? 0 : 2.4f;
            nextBlink = Time.time + 1.4f + phase;
            previousFacing = santa.Facing;
            fittedRadius = Fit();
            santa.Punch.Swung += Swing;
            santa.Punch.Hit += Squash;
            Pose();
        }

        // Blender objects are exported in metres at the neck, shoulder and ankle pivots.
        private Transform Part(string label, bool shapes = false)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var mesh = Resources.Load<Mesh>("Atelier/" + label);
            if (!mesh || !fabric) throw new MissingReferenceException("Missing Santa artwork: " + label);
            if (shapes)
            {
                var skin = go.AddComponent<SkinnedMeshRenderer>();
                skin.sharedMesh = mesh;
                skin.sharedMaterial = fabric;
                skin.localBounds = new Bounds(Vector3.zero, Vector3.one * (label == "Parka" ? 2.05f : 1.35f));
            }
            else
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = fabric;
            }
            return go.transform;
        }

        private Transform BallPart(Transform parent, string label, Color color, Vector3 point, Vector3 size) =>
            art.Part(parent, label, art.Ball, color, point, size);

        private float Fit()
        {
            if (!santa.Pool.IsSurvival) return santa.Capsule.radius;
            float kg = santa.Pool.Kg(santa.Id);
            float fit = kg <= MassPool.StartKg
                ? Mathf.Lerp(.3f, .45f, kg / MassPool.StartKg)
                : Mathf.Lerp(.45f, .80f, Mathf.InverseLerp(MassPool.StartKg, MassPool.MaximumKg, kg));
            // Preserve the continuous change between thresholds but keep the silhouette near the collider.
            return Mathf.Lerp(santa.Capsule.radius, fit, .62f);
        }

        private static void SpringTo(ref float value, ref float rate, float target, float frequency, float damping, float dt)
        {
            // A bounded integration step keeps the tail of the wobble stable on slow machines.
            while (dt > 0)
            {
                float h = Mathf.Min(dt, 1f / 120);
                rate += (frequency * frequency * (target - value) - 2 * damping * frequency * rate) * h;
                value += rate * h;
                dt -= h;
            }
        }

        private void Waddle(float dt, float weight, float upright)
        {
            var v = santa.Body.linearVelocity;
            float speed = new Vector2(v.x, v.z).magnitude;
            bool moving = santa.State == SantaState.Normal && !santa.BellyDown && santa.FixedInput.Move.sqrMagnitude > .01f;
            float step = moving ? Mathf.Clamp01(speed * .58f) : 0;
            gait = Mathf.MoveTowards(gait, step, dt * (step > gait ? 7.5f : 5f));
            stride = Mathf.Repeat(stride + dt * Mathf.Lerp(15.2f, 9.3f, weight) * Mathf.Sqrt(gait) * upright, Mathf.PI * 2);
            float slow = Mathf.Lerp(1.12f, .84f, weight);
            float impact = Mathf.Clamp((speed - lastSpeed) * upright, -5, 5);
            lastSpeed = speed;
            leanRate += 26f * impact;
            if (vertical < -2 && v.y > -1) landingRate += Mathf.Min(4.3f, -vertical * .55f) * upright;
            vertical = v.y;
            float turn = Vector3.SignedAngle(previousFacing, santa.Facing, Vector3.up);
            previousFacing = santa.Facing;
            turnLag = Mathf.Clamp(turnLag - turn * .48f * upright, -26, 26);
            SpringTo(ref turnLag, ref turnVelocity, 0, 15 * slow, .58f, dt);
            SpringTo(ref landing, ref landingRate, 0, 19, .53f, dt);
            SpringTo(ref lean, ref leanRate, gait * (5 + weight * 2.6f), 16 * slow, .46f, dt);
            SpringTo(ref sway, ref swayRate, Mathf.Sin(stride) * gait * (6 + 3.7f * weight), 21 * slow, .59f, dt);
            SpringTo(ref nod, ref nodRate, -lean * .67f + 2.6f * Mathf.Cos(2 * stride) * gait, 14 * slow, .5f, dt);
            SpringTo(ref flutter, ref flutterRate, -sway * 1.16f - turnLag * .28f, 13 * slow, .41f, dt);
            float until = nextBlink - Time.time;
            float shut = Mathf.Clamp01(1 - Mathf.Abs(until) / .088f);
            faceMesh.SetBlendShapeWeight(blinkShape, 100 * shut);
            if (until < -.1f) nextBlink = Time.time + 2.8f + .91f * Mathf.Sin(Time.time + phase);
        }

        internal void Swing() { gesture = 0; punchTime = Time.time; }
        private void Squash() { gesture = 0; hitTime = Time.time; }
        // Social actions do not punch, consume mass, or send input to the motor.
        public void Express(int command)
        {
            if (command < 1 || command > 4 || santa.IsRolling || santa.BellyDown ||
                santa.State != SantaState.Normal || Time.time - punchTime < .22f) return;
            gesture = command;
            gestureStart = Time.time;
        }

        private float Signal(float age, float dt)
        {
            if (santa.IsRolling || santa.BellyDown || santa.State != SantaState.Normal) gesture = 0;
            float duration = gesture == 3 ? 1.58f : 1.40f;
            if (age >= duration) gesture = 0;
            float blend = gesture == 0 ? 0 : Mathf.SmoothStep(0, 1, age / .20f) *
                Mathf.SmoothStep(0, 1, (duration - age) / .24f);
            indexAmount = Mathf.MoveTowards(indexAmount, gesture == 2 || gesture == 3 ? blend : 0, dt * 9);
            thumbAmount = Mathf.MoveTowards(thumbAmount, gesture == 4 ? blend : 0, dt * 9);
            glove.SetBlendShapeWeight(indexShape, 100 * indexAmount);
            glove.SetBlendShapeWeight(thumbShape, 100 * thumbAmount);
            return blend;
        }

        private Quaternion SignArm(int side, float age, float mix, Quaternion rest)
        {
            if (mix <= 0 || side < 0 && gesture != 1) return rest;
            float wave = Mathf.Sin(age * 13);
            // Raise outwards for a clear V. Point down the view direction, wag the index or pop a thumb up.
            Quaternion target = gesture switch
            {
                1 => Quaternion.Euler(-8, 0, side * (150 + wave * 8)),
                2 => Quaternion.Euler(-93 + 2 * wave, 8, 4),
                3 => Quaternion.Euler(-155, 0, 24 + 18 * Mathf.Sin(age * 15)),
                _ => Quaternion.Euler(-83 - 6 * wave, 33, 7)
            };
            if (gesture == 1) return Quaternion.Euler(-8 * mix, 0, side * (150 + wave * 8) * mix) *
                Quaternion.Slerp(rest, Quaternion.identity, mix);
            return Quaternion.Slerp(rest, target, mix);
        }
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
            float dt = Mathf.Min(Time.deltaTime, .08f);
            float radius = santa.Capsule.radius;
            float rollRadius = Mathf.Max(.66f, radius);
            UpdateRoll(rollRadius);
            collapse = santa.State == SantaState.Starved ? Mathf.Min(1, collapse + dt / .38f) : 0;
            if (santa.BellyDown && brace == 0) springTime = Time.time + .17f;
            brace = Mathf.MoveTowards(brace, santa.BellyDown ? 1 : 0, dt * 5.5f);
            float belly = Mathf.SmoothStep(0, 1, brace);
            float fallen = Mathf.SmoothStep(0, 1, Mathf.Max(collapse, brace));
            float elapsed = Time.time - springTime;
            float squash = elapsed >= 0 && elapsed < .6f ? .32f * Mathf.Cos(37 * elapsed) * Mathf.Exp(-10 * elapsed) : 0;
            float compression = Mathf.Clamp01(1 - (Time.time - hitTime) / .1f);
            float punch = Mathf.Sin(Mathf.Clamp01((Time.time - punchTime) / .22f) * Mathf.PI);
            if (Time.time >= tasteAt) fittedRadius = Mathf.MoveTowards(fittedRadius, Fit(), dt * 1.7f);
            float r = Mathf.Clamp(fittedRadius, .3f, .8f);
            float slim = Mathf.InverseLerp(.45f, .30f, r);
            float full = Mathf.InverseLerp(.45f, .80f, r);
            float upright = (1 - tuck) * (1 - fallen) * (santa.State == SantaState.Ragdoll ? 0 : 1);
            Waddle(dt, Mathf.InverseLerp(.3f, .8f, r), upright);
            float age = Time.time - gestureStart;
            float sign = Signal(age, dt) * upright;
            float cheer = gesture == 1 ? sign : 0;
            float sink = Mathf.Clamp(landing, -.048f, .105f) * upright;
            float stretch = 1 - .30f * compression - sink * .7f;
            float puff = CrumbBounce() * upright;
            float width = Mathf.Lerp(r * (1 + .14f * compression + sink * .55f + puff * .38f), rollRadius, tuck);
            width = Mathf.Lerp(width, (radius + .16f) * (1 + .48f * squash), belly);
            float depth = belly > 0 ? Mathf.Lerp(width, santa.BellyHeight * .5f * (1 - squash), belly) : width;
            float breath = Mathf.Sin(Time.time * 3.3f + phase);
            float bob = breath * .011f + Mathf.Abs(Mathf.Cos(stride)) * gait * .047f - sink +
                cheer * (.027f + .028f * Mathf.Sin(13 * age));
            var basis = spin * Quaternion.LookRotation(santa.Facing) * Quaternion.Euler(-90 * fallen, 0, 0);
            var pose = basis * Quaternion.Euler((lean - full * 4.3f) * upright, .17f * turnLag * upright, sway * upright);
            var offset = Vector3.up * Mathf.Lerp(bob - .11f - .12f * compression,
                depth - MassStats.Height * .5f, Mathf.Max(tuck, fallen));
            offset += basis * Vector3.left * (sway * .0042f * upright);

            // Shape weights sum to at most 100, so Roll cannot inflate a standing coat.
            coatMesh.SetBlendShapeWeight(leanShape, 100 * slim * (1 - tuck));
            coatMesh.SetBlendShapeWeight(fullShape, 100 * full * (1 - tuck));
            coatMesh.SetBlendShapeWeight(rollShape, 100 * tuck);
            float authored = Mathf.Lerp(r, .7f, tuck);
            // The heavy parka grows mostly forward. Follow its side seam, not the collider radius.
            float halfSpan = Mathf.Lerp(r - .265f * full, .70f, tuck) * width / authored;
            suit.localPosition = offset;
            suit.localRotation = pose;
            suit.localScale = new Vector3(width / authored, Mathf.Lerp(stretch - puff * .34f, rollRadius / .7f, tuck),
                depth / authored * (1 + puff));
            PlaceBun(slim, full, tuck);

            var neck = Vector3.Lerp(new Vector3(0, (.456f + .115f * (r - .45f)) * stretch,
                (r * .24f + full * .027f) * (1 + compression * .52f)), new Vector3(0, .71f, .69f) * width, tuck);
            neck = Vector3.Lerp(neck, new Vector3(0, .54f, .08f), belly);
            Vector3 face = offset + pose * neck;
            float curious = Mathf.Sin(Time.time * 2.15f + phase) * 2.1f;
            var glance = pose * Quaternion.Euler((nod + breath * 1.5f) * upright,
                turnLag * upright, (curious - sway * .48f) * upright);
            if (sign > 0)
            {
                float yes = gesture == 4 ? 13 * Mathf.Sin(11 * age) : 0;
                float no = gesture == 3 ? -14 * Mathf.Sin(15 * age) : 0;
                glance *= Quaternion.Euler(sign * yes - 10 * cheer, sign * no, 0);
            }
            Place(head, face, glance);
            float tilt = (breath * 3.1f + nod * .68f + gait * 3 * Mathf.Sin(stride)) * upright + punch * 13;
            hat.localScale = Vector3.one * (1 - tuck * .20f);
            Place(hat, face + glance * new Vector3(0, .216f - tuck * .051f, -.067f * tuck),
                glance * Quaternion.Euler(Mathf.Lerp(tilt, -28, tuck), 0, Mathf.Clamp(flutter, -17, 17) * upright));
            for (int i = 0; i < 2; i++)
            {
                int side = 2 * i - 1;
                float walk = Mathf.Cos(stride) * gait * side * upright;
                float jab = i == 1 ? punch : 0;
                var shoulder = new Vector3(side * (halfSpan * .97f + .016f) * (1 - .44f * jab),
                    .13f * stretch, Mathf.Lerp(full * .068f, .06f + width * .78f, jab));
                float fold = tuck * (1 - jab);
                shoulder = Vector3.Lerp(shoulder, new Vector3(side * .84f, .13f, .44f) * width, fold);
                float flop = (nod * .63f + 5 * Mathf.Sin(stride - .65f) * gait * side) * upright;
                var arm = Quaternion.Euler(-13 + walk * 32 + flop - jab * 86, -jab * 9,
                    side * (14 + 56 * fallen + gait * 6 * upright) - sway * .63f * upright);
                float action = (side > 0 || gesture == 1) ? sign : 0;
                shoulder.y += action * (gesture == 1 ? .112f : .074f);
                shoulder.z += action * (gesture == 1 ? .028f : .125f);
                shoulder.x += side * action * (gesture == 3 ? .036f : gesture == 1 ? -.033f : .012f);
                arms[i].localScale = new Vector3(1, 1 + cheer * .27f, 1);
                arm = SignArm(side, age, sign, arm);
                Place(arms[i], offset + pose * shoulder,
                    pose * Quaternion.Slerp(arm, Quaternion.Euler(-75, -side * 26, 0), fold));
                float lift = Mathf.Max(0, Mathf.Sin(stride) * side) * gait * upright;
                var hip = new Vector3(side * (.30f * halfSpan + .045f + lift * .044f), -.498f + lift * .094f,
                    full * .061f + walk * .072f);
                hip = Vector3.Lerp(hip, new Vector3(side * .39f, -.69f, .41f) * width, tuck);
                Place(boots[i], offset * Mathf.Max(tuck, fallen) + basis * hip,
                    basis * Quaternion.Euler(Mathf.Lerp(-walk * 25 + 9 * lift, -56, tuck),
                        side * (9 + 11 * lift) * upright, side * (15 * fallen + lift * 8)));
            }

            bool floor = Physics.Raycast(santa.Center, Vector3.down, out RaycastHit hit, 9, 1 << 0);
            shadow.gameObject.SetActive(floor);
            if (floor) shadow.position = hit.point + Vector3.up * .012f;
            shadow.rotation = Quaternion.identity;
            shadow.localScale = new Vector3((radius + .14f * belly) * 2.12f, .012f, radius * 1.64f + .56f * belly);
        }

        private static void Place(Transform part, Vector3 position, Quaternion rotation)
        {
            part.localPosition = position;
            part.localRotation = rotation;
        }
    }
}
