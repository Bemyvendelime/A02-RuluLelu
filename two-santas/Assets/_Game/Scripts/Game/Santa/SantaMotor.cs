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
            Vector3 velocity = Vector3.ClampMagnitude(movement, 1) * (stats.MoveSpeed * tuning.move);
            velocity.y = santa.Body.linearVelocity.y;
            if (santa.Mass == 0)
                velocity.y = tuning.rise;
            else if (santa.FixedInput.Jump && velocity.y <= .1f && Grounded(santa))
                velocity.y = Mathf.Sqrt(2 * tuning.gravity * stats.JumpHeight * tuning.jump);

            santa.Body.linearVelocity = velocity;
        }

        private bool Grounded(Santa santa)
        {
            float radius = santa.Capsule.radius * .9f;
            Vector3 start = santa.Feet + Vector3.up * (radius + .06f);
            int count = Physics.SphereCastNonAlloc(start, radius, Vector3.down, groundHits,
                .11f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = groundHits[i];
                if (hit.normal.y > .5f && !hit.collider.GetComponentInParent<Santa>()) return true;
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
