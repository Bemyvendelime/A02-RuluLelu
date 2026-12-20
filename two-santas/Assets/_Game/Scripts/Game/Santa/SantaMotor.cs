using TwoSantas.Core;
using UnityEngine;

namespace TwoSantas.Game
{
    public sealed class SantaMotor : MonoBehaviour
    {
        private readonly RaycastHit[] groundHits = new RaycastHit[12];
        private readonly Collider[] overlaps = new Collider[16];
        private float targetRadius, startRadius, resizeProgress;

        internal void Move(Santa santa, Vector3 movement)
        {
            var tuning = PhysicsTuning.Current;
            var stats = MassStats.For(santa.Mass);
            Vector3 input = Vector3.ClampMagnitude(movement, 1);
            Vector3 velocity = input * (stats.MoveSpeed * tuning.move);
            Vector3 current = santa.Body.linearVelocity;
            velocity.y = current.y;
            bool roll = santa.CanRoll;
            Vector3 normal = Vector3.up;
            bool grounded = (roll || santa.FixedInput.Jump) && Grounded(santa, out normal);
            if (roll)
                velocity = Roll(current, input, santa.Mass, tuning.move, grounded, normal);
            if (santa.Mass == 0)
                velocity.y = tuning.rise;
            else if (santa.FixedInput.Jump && grounded && (roll ? Vector3.Dot(current, normal) : current.y) <= .1f)
                velocity.y = Mathf.Sqrt(2 * tuning.gravity * stats.JumpHeight * tuning.jump);

            santa.Body.linearVelocity = velocity;
        }

        private static Vector3 Roll(Vector3 current, Vector3 input, int mass, float move, bool grounded, Vector3 normal)
        {
            // Work from actual velocity so walls, teleports and knockback leave no stored momentum.
            Vector3 horizontal = new Vector3(current.x, 0, current.z);
            bool braking = input.sqrMagnitude < .0001f;
            Vector3 target = braking ? Vector3.zero : input * ((mass == 6 ? 8f : 7.2f) * move);
            if (grounded && !braking)
                target += new Vector3(normal.x, 0, normal.z) * (5f * input.magnitude);

            float acceleration = grounded ? (braking ? 52f : 19f) : 7f;
            var velocity = Vector3.MoveTowards(horizontal, target, acceleration * Time.fixedDeltaTime);
            velocity.y = current.y;
            if (grounded && Vector3.Dot(current, normal) <= .1f)
                velocity.y = -(velocity.x * normal.x + velocity.z * normal.z) / normal.y;
            return velocity;
        }

        private bool Grounded(Santa santa, out Vector3 normal)
        {
            normal = Vector3.up;
            float radius = santa.Capsule.radius * .9f;
            Vector3 start = santa.Feet + Vector3.up * (radius + .06f);
            int count = Physics.SphereCastNonAlloc(start, radius, Vector3.down, groundHits,
                .11f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = groundHits[i];
                if (hit.normal.y <= .5f || hit.collider.GetComponentInParent<Santa>()) continue;
                normal = hit.normal;
                return true;
            }
            return false;
        }

        internal void Resize(Santa santa)
        {
            var tuning = PhysicsTuning.Current;
            float target = tuning.Radius(santa.Mass);
            var capsule = santa.Capsule;
            if (target != targetRadius)
            {
                targetRadius = target;
                startRadius = capsule.radius;
                resizeProgress = 0;
            }
            if (capsule.radius == targetRadius) return;
            resizeProgress += Time.fixedDeltaTime / tuning.resize;
            float previous = capsule.radius;
            capsule.radius = Mathf.Lerp(startRadius, targetRadius, resizeProgress);
            if (capsule.radius > previous && !santa.Body.isKinematic)
                ResolveOverlaps(santa);
        }

        internal void ResolveOverlaps(Santa santa)
        {
            var capsule = santa.Capsule;
            Quaternion rotation = santa.Body.rotation;
            Vector3 center = santa.Center;
            Vector3 axis = rotation * Vector3.up * (capsule.height * .5f - capsule.radius);
            int count = Physics.OverlapCapsuleNonAlloc(center - axis, center + axis, capsule.radius,
                overlaps, Physics.AllLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider other = overlaps[i];
                if (other == capsule || Physics.GetIgnoreCollision(capsule, other)) continue;
                if (Physics.ComputePenetration(capsule, center, rotation,
                    other, other.transform.position, other.transform.rotation,
                    out Vector3 direction, out float distance))
                    center += direction * distance;
            }
            santa.Body.position = center;
        }
    }
}
