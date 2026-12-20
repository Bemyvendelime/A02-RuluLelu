using TwoSantas.Core;
using UnityEngine;

namespace TwoSantas.Game
{
    public sealed class SantaMotor : MonoBehaviour
    {
        internal const float RollBrake = 52f;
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
            bool inPit = santa.Pool.IsCity && santa.Feet.y < -.04f && CityRoute.OverOpening(santa.Feet);
            Vector3 normal = Vector3.up;
            bool grounded = (roll || santa.FixedInput.Jump) && Grounded(santa, out normal);
            if (roll)
                velocity = Roll(current, input, santa.Mass, tuning.move, grounded, normal, santa.Pool.IsCity);
            // A full-size roller can otherwise stall against the raised steel deck from rest.
            if (santa.Pool.IsCity && !inPit && !santa.FixedInput.Jump && input.sqrMagnitude > .01f &&
                Mathf.Abs(current.y) < .45f && (!roll || CityRoute.Distance(santa.Feet, CityRoute.Switch) < 2.6f))
                StepKerb(santa, input.normalized, input.magnitude * stats.MoveSpeed * tuning.move * Time.fixedDeltaTime);
            if (!santa.Pool.IsSurvival && santa.Mass == 0)
                velocity.y = tuning.rise;
            else if (santa.FixedInput.Jump && grounded && (roll ? Vector3.Dot(current, normal) : current.y) <= .1f)
            {
                velocity.y = Mathf.Sqrt(2 * tuning.gravity * stats.JumpHeight * tuning.jump);
                // PhysX applies gravity before integrating position. Restore the half-tick
                // lost at takeoff so that 2.5 m actually clears the fountain's 2.4 m rim.
                if (santa.Pool.IsCity) velocity.y += tuning.gravity * Time.fixedDeltaTime * .5f;
            }

            if (inPit) velocity = CityRoute.InsidePit(santa.Feet, santa.Capsule.radius, velocity);
            santa.Body.linearVelocity = velocity;
        }

        // Road meshes have a 37 cm box lip, taller than the light Santa's
        // foot radius. Lift only the feet. The normal sweep still handles
        // all horizontal travel, including the narrow park entrance.
        private void StepKerb(Santa santa, Vector3 direction, float stride)
        {
            const float limit = .39f;
            float radius = santa.Capsule.radius;
            Vector3 feet = santa.Feet;
            Vector3 foot = feet + Vector3.up * (radius + .02f);
            if (!Physics.SphereCast(foot, radius - .025f, direction, out var edge, stride + .07f,
                    1 << 0, QueryTriggerInteraction.Ignore) || edge.normal.y > .72f ||
                Vector3.Dot(direction, edge.normal) > -.08f) return;

            Vector3 probe = edge.point - edge.normal * .055f;
            probe.y = feet.y + limit + .04f;
            if (!Physics.Raycast(probe, Vector3.down, out var ledge, limit + .04f,
                    1 << 0, QueryTriggerInteraction.Ignore) || ledge.collider != edge.collider || ledge.normal.y < .96f)
                return;
            float rise = ledge.point.y - feet.y;
            if (rise < .08f || rise > limit || !Grounded(santa, out var floor) || floor.y < .96f) return;

            Vector3 lifted = feet + Vector3.up * (rise + .008f);
            if (Physics.CheckCapsule(lifted + Vector3.up * radius, lifted + Vector3.up * (santa.Capsule.height - radius),
                    radius - .003f, 1 << 0, QueryTriggerInteraction.Ignore)) return;
            santa.Body.position += lifted - feet;
        }

        private static Vector3 Roll(Vector3 current, Vector3 input, int mass, float move, bool grounded, Vector3 normal, bool city)
        {
            // Work from actual velocity so walls, teleports and knockback leave no stored momentum.
            Vector3 horizontal = new Vector3(current.x, 0, current.z);
            bool braking = input.sqrMagnitude < .0001f;
            float acceleration = grounded ? (braking ? RollBrake : 19f) : 7f;
            Vector3 target = Vector3.zero;
            if (!braking && city)
            {
                // The bridge supplies the energy needed for a 7.5 m/s impact.
                // A flat approach never reaches it, but the runout retains speed.
                float cruise = mass == 6 ? 7f : 6.6f;
                float slope = grounded ? Vector3.Dot(input.normalized, normal) : 0;
                float downhill = Mathf.Clamp(slope * 16, -3.5f, 4.8f);
                float coasting = Mathf.Min(cruise + 4.8f, horizontal.magnitude - Time.fixedDeltaTime * 1.25f);
                float top = cruise + downhill;
                if (slope >= -.015f) top = Mathf.Max(top, coasting);
                target = input * top;
                if (mass == 6) acceleration *= .72f;
                if (grounded && downhill > 0 && horizontal.magnitude >= cruise)
                    acceleration = Mathf.Min(acceleration, 4.5f);
            }
            else if (!braking)
            {
                target = input * ((mass == 6 ? 8f : 7.2f) * move);
                if (grounded)
                    target += new Vector3(normal.x, 0, normal.z) * (5f * input.magnitude);
            }

            var velocity = Vector3.MoveTowards(horizontal, target, acceleration * Time.fixedDeltaTime);
            velocity.y = current.y;
            if (grounded && Vector3.Dot(current, normal) <= .1f)
                velocity.y = -(velocity.x * normal.x + velocity.z * normal.z) / normal.y;
            return velocity;
        }

        internal bool Grounded(Santa santa, out Vector3 normal)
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
