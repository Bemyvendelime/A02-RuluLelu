using System;
using NUnit.Framework;
using TwoSantas.Core;

namespace TwoSantas.Tests.Edit
{
    public sealed class MassPoolTests
    {
        [TestCase(SantaId.Red,SantaId.Green)]
        [TestCase(SantaId.Green,SantaId.Red)]
        public void Share_FeedsTheHungryPartnerOnly(SantaId giver,SantaId friend)
        {
            var p=new MassPool(giver==SantaId.Red?6:0,giver==SantaId.Green?6:0);
            int changes=0;
            p.Changed+=()=>changes++;
            Assert.IsFalse(p.TryShare(friend));
            Assert.IsTrue(p.TryShare(giver));
            Assert.AreEqual((5,1),(p.Get(giver),p.Get(friend)));
            Assert.IsTrue(p.TryShare(giver));
            Assert.IsFalse(p.TryShare(giver));
            Assert.AreEqual((4,2),(p.Get(giver),p.Get(friend)));
            Assert.AreEqual(2,changes);
        }

        [Test]
        public void Punch_MovesOneToAttacker()
        {
            var p = new MassPool(3, 3);
            Assert.IsTrue(p.TryPunch(SantaId.Red));
            Assert.AreEqual((4, 2), (p.Get(SantaId.Red), p.Get(SantaId.Green)));
        }

        [Test]
        public void Punch_OnZero_ChangesNothingAndStaysSilent()
        {
            var p = new MassPool(6, 0);
            int calls = 0;
            p.Changed += () => calls++;
            Assert.IsFalse(p.TryPunch(SantaId.Red));
            Assert.AreEqual(6, p.Get(SantaId.Red));
            Assert.AreEqual(0, calls);
        }

        [Test]
        public void Constructor_RejectsWrongTotal() =>
            Assert.Throws<ArgumentException>(() => new MassPool(3, 4));

        [TestCase(-1, 7)]
        [TestCase(7, -1)]
        [TestCase(1, 4)]
        public void InvalidDistribution_IsRejectedWithoutMutation(int red, int green)
        {
            Assert.Throws<ArgumentException>(() => new MassPool(red, green));
            var p = new MassPool(3, 3);
            p.Changed += () => Assert.Fail();
            Assert.Throws<ArgumentException>(() => p.Set(red, green));
            Assert.AreEqual((3, 3), (p.Get(SantaId.Red), p.Get(SantaId.Green)));
        }

        [Test]
        public void Changed_ReportsEachNewDistributionOnce()
        {
            var p = new MassPool(1, 5);
            var states = new System.Collections.Generic.List<(int, int)>();
            p.Changed += () => states.Add((p.Get(SantaId.Red), p.Get(SantaId.Green)));
            Assert.IsTrue(p.TryPunch(SantaId.Green));
            Assert.IsFalse(p.TryPunch(SantaId.Green));
            p.Set(3, 3);
            p.Set(3, 3);
            CollectionAssert.AreEqual(new[] { (0, 6), (3, 3) }, states);
        }
    }
}
