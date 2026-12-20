using System;
using NUnit.Framework;
using TwoSantas.Core;

namespace TwoSantas.Tests.Edit
{
    public sealed class MassPoolTests
    {
        private const SantaId Red = SantaId.Red, Green = SantaId.Green;

        [Test]
        public void City_OnlyHeatChangesWeightAndEachPlayerCoolsIndependently()
        {
            var p = MassPool.City();
            Assert.IsTrue(p.IsSurvival && p.IsCity);
            int changes = 0;
            p.Changed += () => changes++;
            p.Drain(Red, false, 600);
            p.Drain(Green, true, 600);
            p.Heat(Red, -10);
            p.Heat(Green, 0);
            p.Cool(Red);
            Assert.AreEqual(0, changes);
            Assert.AreEqual((100f, 100f), (p.Kg(Red), p.Kg(Green)));
            for (int i = 0; i < 500; i++) p.Heat(Red, .02f);
            p.Heat(Green, 8);
            Assert.AreEqual((95f, 96f), (p.Kg(Red), p.Kg(Green)));
            Assert.AreEqual((5f, 4f), (p.HeatLoss(Red), p.HeatLoss(Green)));
            p.Cool(Red);
            p.Cool(Red);
            Assert.AreEqual((100f, 96f), (p.Kg(Red), p.Kg(Green)));
            Assert.AreEqual((0f, 4f), (p.HeatLoss(Red), p.HeatLoss(Green)));
            Assert.AreEqual(502, changes);
        }

        [Test]
        public void City_LethalHeatRequiresAReset()
        {
            var p = MassPool.City();
            for (int i = 0; i < 10000; i++) p.Heat(Green, .02f);
            Assert.AreEqual(0f, p.Kg(Green));
            p.Heat(Green, 10);
            p.Cool(Green);
            Assert.AreEqual(100f, p.HeatLoss(Green));
            Assert.IsFalse(p.TryThrow(Red, true, out _));
            Assert.IsFalse(p.TryThrow(Green, true, out _));
            Assert.IsFalse(p.TryPunch(Green));
            Assert.AreEqual(0f, p.Eat(Green, 20));
            p.Restore(100, 100);
            Assert.AreEqual(100f, p.Kg(Green));
            Assert.AreEqual(0f, p.HeatLoss(Green));
        }

        [TestCase(0f, 0)]
        [TestCase(.01f, 2)]
        [TestCase(80f, 2)]
        [TestCase(80.01f, 3)]
        [TestCase(109.99f, 3)]
        [TestCase(110f, 4)]
        [TestCase(130f, 4)]
        [TestCase(130.01f, 5)]
        [TestCase(155f, 5)]
        [TestCase(155.01f, 6)]
        public void City_UsesExactGimmickThresholds(float kg, int band)
        {
            var p = MassPool.City();
            p.Restore(kg, 100);
            Assert.AreEqual(band, p.Get(Red));
        }

        [Test]
        public void City_OnlyCatchCreditsPartnerAndPunchStillWorks()
        {
            var p = MassPool.City();
            int changes = 0;
            p.Changed += () => changes++;
            Assert.IsFalse(p.TryShare(Red));
            Assert.IsTrue(p.TryThrow(Red, false, out var ball, 50));
            Assert.AreEqual(20f, ball.Kg);
            Assert.AreEqual((80f, 100f), (p.Kg(Red), p.Kg(Green)));
            Assert.AreEqual(20f, p.PendingKg(Red));
            Assert.IsTrue(p.ResolveThrow(ball, true));
            Assert.IsFalse(p.ResolveThrow(ball, false));
            Assert.AreEqual(0f, p.PendingKg(Red));
            Assert.AreEqual((80f, 120f), (p.Kg(Red), p.Kg(Green)));
            Assert.AreEqual((2, 4), (p.Get(Red), p.Get(Green)));
            Assert.IsTrue(p.TryPunch(Red));
            Assert.AreEqual((95f, 105f), (p.Kg(Red), p.Kg(Green)));
            Assert.AreEqual(3, changes);
        }

        [Test]
        public void City_LastThrowRequiresConfirmationAndKeepsOneKg()
        {
            var p = MassPool.City();
            p.Restore(100, 20);
            Assert.IsFalse(p.TryThrow(Green, false, out var ball));
            Assert.IsNull(ball);
            Assert.AreEqual(20, p.Kg(Green));
            p.Heat(Green, 1);
            Assert.IsTrue(p.TryThrow(Green, true, out ball));
            Assert.AreEqual(18.5f, ball.Kg);
            Assert.AreEqual(1f, p.Kg(Green));
            Assert.IsFalse(p.TryThrow(Green, true, out _));
        }

        [Test]
        public void City_PendingParcelsReserveReceiverCapacity()
        {
            var p = MassPool.City();
            p.Restore(65, 135);
            Assert.IsTrue(p.TryThrow(Red, false, out var first));
            Assert.IsTrue(p.TryThrow(Red, false, out var second));
            Assert.AreEqual((20f, 5f), (first.Kg, second.Kg));
            Assert.IsFalse(p.TryThrow(Red, false, out _));
            Assert.AreEqual((40f, 135f), (p.Kg(Red), p.Kg(Green)));
            Assert.AreEqual(25f, p.PendingKg(Red));
            Assert.IsFalse(p.TryPunch(Green));
            Assert.IsTrue(p.ResolveThrow(first, true));
            Assert.IsTrue(p.ResolveThrow(second, true));
            Assert.AreEqual((40f, 160f), (p.Kg(Red), p.Kg(Green)));
        }

        [TestCase(true, true, 60f)]
        [TestCase(true, false, 75f)]
        [TestCase(false, true, 40f)]
        [TestCase(false, false, 55f)]
        public void City_OppositeThrowsReserveBothRefundsAndCatches(bool greenCaughtByRed,
            bool redCaughtByGreen, float finalRed)
        {
            var p = MassPool.City();
            p.Restore(55, 145);
            Assert.IsTrue(p.TryThrow(Green, false, out var first));
            Assert.IsTrue(p.TryThrow(Red, false, out var second));
            Assert.AreEqual((20f, 15f), (first.Kg, second.Kg));
            Assert.AreEqual(200f, p.Kg(Red) + p.Kg(Green) + p.PendingKg(Red) + p.PendingKg(Green));
            Assert.AreEqual(0f, p.Capacity(Green));
            Assert.IsFalse(p.TryPunch(Green));
            Assert.AreEqual(0f, p.Eat(Green, 30));
            Assert.IsTrue(p.ResolveThrow(second, redCaughtByGreen));
            Assert.IsFalse(p.ResolveThrow(second, !redCaughtByGreen));
            Assert.IsTrue(p.ResolveThrow(first, greenCaughtByRed));
            Assert.AreEqual((finalRed, 200f - finalRed), (p.Kg(Red), p.Kg(Green)));
        }

        [Test]
        public void City_RefundStillFitsAfterPunchAtCap()
        {
            var p = MassPool.City();
            p.Restore(155, 45);
            Assert.IsTrue(p.TryPunch(Red));
            Assert.AreEqual((160f, 40f), (p.Kg(Red), p.Kg(Green)));
            Assert.IsFalse(p.TryPunch(Red));
            Assert.IsTrue(p.TryThrow(Red, false, out var ball));
            Assert.IsFalse(p.TryPunch(Red));
            Assert.IsTrue(p.ResolveThrow(ball, false));
            Assert.AreEqual((160f, 40f), (p.Kg(Red), p.Kg(Green)));
        }

        [Test]
        public void City_WeighInCorrectsPunchAndHeatDoesNotFreeCapacity()
        {
            var p = MassPool.City();
            Assert.IsTrue(p.TryPunch(Green));
            Assert.AreEqual((85f, 115f), (p.Kg(Red), p.Kg(Green)));
            Assert.IsFalse(p.TryThrow(Red, false, out _, 0));
            Assert.IsTrue(p.TryThrow(Red, false, out var correction, 5));
            Assert.IsTrue(p.ResolveThrow(correction, true));
            Assert.AreEqual((80f, 120f), (p.Kg(Red), p.Kg(Green)));
            Assert.AreEqual(30f, p.Eat(Green, 30));
            p.Heat(Red, 10);
            p.Heat(Green, 40);
            Assert.AreEqual((75f, 130f), (p.Kg(Red), p.Kg(Green)));
            Assert.AreEqual(10f, p.Capacity(Green));
            Assert.IsTrue(p.TryThrow(Red, false, out var ball));
            Assert.AreEqual(10f, ball.Kg);
            Assert.IsFalse(p.TryPunch(Green));
            Assert.AreEqual(0f, p.Eat(Green, 10));
            p.Cool(Green);
            Assert.IsTrue(p.ResolveThrow(ball, true));
            p.Cool(Red);
            Assert.AreEqual((70f, 160f), (p.Kg(Red), p.Kg(Green)));
        }

        [Test]
        public void City_AnyTwoHundredKgSplitCanReachTheBridgeTargetsInFourThrows()
        {
            var p = MassPool.City();
            for (int lightLane = 40; lightLane <= 160; lightLane++)
            {
                p.Restore(lightLane, 200 - lightLane);
                for (int attempt = 0; attempt < 4 && p.Kg(Red) != 80; attempt++)
                {
                    float excess = p.Kg(Red) - 80;
                    var sender = excess > 0 ? Red : Green;
                    Assert.IsTrue(p.TryThrow(sender, false, out var ball, Math.Abs(excess)));
                    Assert.IsTrue(p.ResolveThrow(ball, true));
                }
                Assert.AreEqual((80f, 120f), (p.Kg(Red), p.Kg(Green)), $"Light lane started at {lightLane} kg.");
            }
        }

        [Test]
        public void City_PunchOnlyTakesAvailableMassDuringHeatAndCanBeLethal()
        {
            var p = MassPool.City();
            p.Heat(Red, 190);
            Assert.IsTrue(p.TryPunch(Green));
            p.Cool(Red);
            Assert.AreEqual((0f, 105f), (p.Kg(Red), p.Kg(Green)));
            Assert.AreEqual(95f, p.HeatLoss(Red));
        }

        [Test]
        public void City_RestoreInvalidatesPendingCatchesAndHeatEvenWithSameBaseWeights()
        {
            var p = MassPool.City();
            p.Heat(Red, 20);
            Assert.IsTrue(p.TryThrow(Red, false, out var ball));
            Assert.AreEqual(70f, p.Kg(Red));
            p.Restore(80, 100);
            Assert.AreEqual((0f, 0f), (p.PendingKg(Red), p.HeatLoss(Red)));
            Assert.IsFalse(p.ResolveThrow(ball, true));
            Assert.AreEqual((80f, 100f), (p.Kg(Red), p.Kg(Green)));
        }

        [Test]
        public void City_ThrowsAndHeatAreDisabledInTheOtherModes()
        {
            foreach (var p in new[] { MassPool.Survival(), new MassPool(3, 3) })
            {
                Assert.IsFalse(p.IsCity);
                p.Changed += () => Assert.Fail();
                p.Heat(Red, 100);
                p.Cool(Red);
                Assert.IsFalse(p.TryThrow(Red, true, out _));
            }
        }

        [Test]
        public void Survival_DrainsEachPlayerAtTheirOwnRate()
        {
            var p = MassPool.Survival();
            Assert.IsTrue(p.IsSurvival);
            Assert.AreEqual((100f, 100f), (p.Kg(Red), p.Kg(Green)));
            for (int i = 0; i < 500; i++)
            {
                p.Drain(Red, false, .02f);
                p.Drain(Green, true, .02f);
            }
            Assert.That(p.Kg(Red), Is.EqualTo(97.5f).Within(.0001f));
            Assert.That(p.Kg(Green), Is.EqualTo(86f).Within(.0001f));
            p.Drain(Red, true, -1f);
            p.Drain(Green, false, 0f);
            Assert.AreEqual((97.5f, 86f), (p.Kg(Red), p.Kg(Green)));
        }

        [TestCase(0f, 0)]
        [TestCase(.01f, 1)]
        [TestCase(45f, 1)]
        [TestCase(45.1f, 2)]
        [TestCase(75f, 2)]
        [TestCase(75.1f, 3)]
        [TestCase(109.9f, 3)]
        [TestCase(110f, 4)]
        [TestCase(124.9f, 4)]
        [TestCase(125f, 5)]
        [TestCase(144.9f, 5)]
        [TestCase(145f, 6)]
        [TestCase(160f, 6)]
        public void Survival_SelectsPhysicsWithoutRoundingHealth(float kg, int band)
        {
            var p = MassPool.Survival();
            p.Restore(kg, 100);
            Assert.AreEqual(band, p.Get(Red));
            Assert.AreEqual(kg, p.Kg(Red));
        }

        [Test]
        public void Survival_PunchTakesUpToFifteenAndCanKillAtCapacity()
        {
            var p = MassPool.Survival();
            Assert.IsTrue(p.TryPunch(Green));
            Assert.AreEqual((85f, 115f), (p.Kg(Red), p.Kg(Green)));
            p.Restore(70, 8.5f);
            Assert.IsTrue(p.TryPunch(Red));
            Assert.AreEqual((78.5f, 0f), (p.Kg(Red), p.Kg(Green)));
            p.Restore(15, 160);
            Assert.IsTrue(p.TryPunch(Green));
            Assert.AreEqual((0f, 160f), (p.Kg(Red), p.Kg(Green)));
        }

        [Test]
        public void Survival_ShareRespectsCapacityAndLeavesOneKg()
        {
            var p = MassPool.Survival();
            Assert.IsTrue(p.TryShare(Green));
            Assert.AreEqual((110f, 90f), (p.Kg(Red), p.Kg(Green)));
            p.Restore(6, 158);
            Assert.IsTrue(p.TryShare(Red));
            Assert.AreEqual((4f, 160f), (p.Kg(Red), p.Kg(Green)));
            Assert.IsFalse(p.TryShare(Red));
            p.Restore(6, 18);
            Assert.IsTrue(p.TryShare(Red));
            Assert.AreEqual((1f, 23f), (p.Kg(Red), p.Kg(Green)));
            Assert.IsFalse(p.TryShare(Red));
        }

        [Test]
        public void Survival_FoodReturnsEffectiveGain()
        {
            var p = MassPool.Survival();
            p.Restore(99, 152.5f);
            Assert.AreEqual(20f, p.Eat(Red, 20));
            Assert.AreEqual(7.5f, p.Eat(Green, 20));
            Assert.AreEqual(0f, p.Eat(Green, 10));
            Assert.AreEqual(0f, p.Eat(Red, -10));
            Assert.AreEqual((119f, 160f), (p.Kg(Red), p.Kg(Green)));
        }

        [Test]
        public void Survival_ZeroStaysDeadUntilCheckpoint()
        {
            var p = MassPool.Survival();
            p.Restore(14, 95);
            for (int i = 0; i < 500; i++) p.Drain(Red, true, .02f);
            Assert.AreEqual(0f, p.Kg(Red));
            Assert.IsFalse(p.TryShare(Green));
            Assert.IsFalse(p.TryPunch(Red));
            Assert.IsFalse(p.TryPunch(Green));
            Assert.AreEqual(0f, p.Eat(Red, 20));
            Assert.AreEqual((0f, 95f), (p.Kg(Red), p.Kg(Green)));
            p.Restore(80.25f, 61);
            Assert.AreEqual((80.25f, 61f), (p.Kg(Red), p.Kg(Green)));
        }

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
