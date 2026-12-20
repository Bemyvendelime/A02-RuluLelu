using System;

namespace TwoSantas.Core
{
    public readonly struct MassStats
    {
        public const float Height = 1.6f;
        public readonly float Radius, MoveSpeed, JumpHeight, RiseSpeed;

        private MassStats(float radius, float moveSpeed, float jumpHeight, float riseSpeed = 0f)
        {
            Radius = radius;
            MoveSpeed = moveSpeed;
            JumpHeight = jumpHeight;
            RiseSpeed = riseSpeed;
        }

        public static MassStats For(int mass) => mass switch
        {
            0 => new MassStats(0.30f, 2.0f, 0f, 1.2f),
            1 => new MassStats(0.35f, 5.0f, 2.5f),
            2 => new MassStats(0.35f, 5.0f, 2.5f),
            3 => new MassStats(0.45f, 4.5f, 1.5f),
            4 => new MassStats(0.60f, 3.5f, 0.8f),
            5 => new MassStats(0.60f, 3.5f, 0.8f),
            6 => new MassStats(0.80f, 2.5f, 0.3f),
            _ => throw new ArgumentOutOfRangeException(nameof(mass))
        };
    }
}
