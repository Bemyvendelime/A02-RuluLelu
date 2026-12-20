using System;
using TwoSantas.Core;
using UnityEngine;

namespace TwoSantas.Game
{
    [Serializable]
    public sealed class PhysicsTuning
    {
        public static PhysicsTuning Current { get; private set; } = new PhysicsTuning();

        [Range(.1f, 1)] public float cooldown = .4f;
        [Range(0, 3)] public float push = .5f;
        [Range(.05f, 1.2f)] public float stun = .4f;
        [Range(.5f, 3)] public float reach = 1.5f;
        [Range(10, 180)] public float angle = 60;
        [Range(4, 40)] public float gravity = 20;
        [Range(.3f, 2)] public float move = 1;
        [Range(.1f, 3)] public float jump = 1;
        [Range(.1f, 4)] public float rise = 1.2f;
        [Range(.1f, 1.5f)] public float speed = 1;
        [Range(.6f, 1.6f)] public float size = 1;
        [Range(.05f, 1)] public float resize = .2f;
        [Range(0, 6)] public int red = 3;
        [Range(2.2f, 8)] public float ceiling = 8;
        [Range(0, 2)] public float impact = 1;

        public PhysicsTuning Copy() => (PhysicsTuning)MemberwiseClone();

        public float Radius(int mass) => Mathf.Min(MassStats.Height / 2, MassStats.For(mass).Radius * size);

        public static void Apply(PhysicsTuning next)
        {
            if (next == null) throw new ArgumentNullException(nameof(next));
            foreach (var field in typeof(PhysicsTuning).GetFields())
            {
                var range = (RangeAttribute)Attribute.GetCustomAttribute(field, typeof(RangeAttribute));
                if (range == null) continue;
                float value = Convert.ToSingle(field.GetValue(next));
                if (float.IsNaN(value) || value < range.min || value > range.max)
                    throw new ArgumentOutOfRangeException(field.Name);
            }
            SetWorld(next);
            Current = next;
        }

        private static void SetWorld(PhysicsTuning next)
        {
            Physics.gravity = Vector3.down * next.gravity;
            Time.timeScale = next.speed;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Current = new PhysicsTuning();
    }
}
