using System;
using UnityEngine;

namespace TwoSantas.Game
{
    public static class PunchTargeting
    {
        public const float Range = 1.5f, StuckRange = 2.5f, HalfAngle = 60f;

        public static bool CanHit(Vector3 from, Vector3 facing, Vector3 to, bool targetStuck) =>
            CanHit(from, facing, to, targetStuck, Range, HalfAngle);

        public static bool CanHit(Vector3 from, Vector3 facing, Vector3 to, bool targetStuck,
            float range, float halfAngle)
        {
            Vector3 delta = to - from;
            if (targetStuck) return delta.sqrMagnitude <= StuckRange * StuckRange;
            if (delta.sqrMagnitude > range * range) return false;

            // 거리에는 높이도 포함하되, 각도는 발밑 수평면에서 잰다.
            delta.y = facing.y = 0;
            if (delta.sqrMagnitude < .3f * .3f) return true;
            double limit = Math.Cos(halfAngle * Math.PI / 180);
            return Vector3.Dot(delta.normalized, facing.normalized) >= limit - .000001;
        }
    }

    public interface IPunchable
    {
        Vector3 ClosestPoint(Vector3 from);
        void OnPunched(Santa by);
    }
}
