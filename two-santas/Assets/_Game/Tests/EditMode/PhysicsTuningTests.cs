using System;
using NUnit.Framework;
using TwoSantas.Core;
using TwoSantas.Game;

namespace TwoSantas.Tests.Edit
{
    public sealed class PhysicsTuningTests
    {
        [Test]
        public void DefaultRadiusMatchesMassTable()
        {
            var settings = new PhysicsTuning();
            for (int mass = 0; mass <= MassPool.Total; ++mass)
                Assert.AreEqual(MassStats.For(mass).Radius, settings.Radius(mass));
        }

        [Test]
        public void SavedValuesAndScaledCapsuleAreIndependent()
        {
            var stored = new PhysicsTuning();
            var modified = stored.Copy();
            modified.size = 1.6f;
            modified.push = 2f;
            Assert.AreEqual(.5f, stored.push);
            Assert.AreEqual(.45f, stored.Radius(3));
            Assert.AreEqual(.72f, modified.Radius(3), .0001f);
            Assert.AreEqual(.8f, modified.Radius(5));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidStunDurationDoesNotReplaceCurrentValues(float duration)
        {
            var current = PhysicsTuning.Current;
            var invalid = current.Copy();
            invalid.stun = duration;
            Assert.Throws<ArgumentOutOfRangeException>(() => PhysicsTuning.Apply(invalid));
            Assert.AreSame(current, PhysicsTuning.Current);
        }
    }
}
