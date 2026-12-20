using System;
using NUnit.Framework;
using TwoSantas.Core;

namespace TwoSantas.Tests.Edit
{
    public sealed class MassStatsTests
    {
        [TestCase(0, 0.30f, 2.0f, 0f, 1.2f)]
        [TestCase(1, 0.35f, 5.0f, 2.5f, 0f)]
        [TestCase(2, 0.35f, 5.0f, 2.5f, 0f)]
        [TestCase(3, 0.45f, 4.5f, 1.5f, 0f)]
        [TestCase(4, 0.60f, 3.5f, 0.8f, 0f)]
        [TestCase(5, 0.60f, 3.5f, 0.8f, 0f)]
        [TestCase(6, 0.80f, 2.5f, 0.3f, 0f)]
        public void Stats_MatchDesign(int m, float r, float speed, float jump, float rise)
        {
            var s = MassStats.For(m);
            Assert.AreEqual(1.6f, MassStats.Height);
            Assert.AreEqual((r, speed, jump, rise), (s.Radius, s.MoveSpeed, s.JumpHeight, s.RiseSpeed));
        }

        [TestCase(-1)]
        [TestCase(7)]
        public void Stats_RejectOutOfRange(int mass) =>
            Assert.Throws<ArgumentOutOfRangeException>(() => MassStats.For(mass));
    }
}
