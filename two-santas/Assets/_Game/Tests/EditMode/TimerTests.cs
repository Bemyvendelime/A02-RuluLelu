using NUnit.Framework;
using TwoSantas.Core;

namespace TwoSantas.Tests.Edit
{
    public sealed class TimerTests
    {
        [TestCase(1,45)]
        [TestCase(0,15)]
        public void Hunger_ExpiresAtDeadline(int mass,int seconds)
        {
            var t=new HungerTimer();
            Assert.AreEqual(seconds,t.SecondsLeft(mass));
            for(int n=1;n<seconds*50;n++)Assert.IsFalse(t.Tick(mass,.02f));
            Assert.IsTrue(t.Tick(mass,.02f));
            Assert.AreEqual(0,t.SecondsLeft(mass));
        }

        [Test]
        public void Hunger_ChangingBetweenLightWeightsKeepsTheSameReserve()
        {
            var t=new HungerTimer();
            Assert.IsFalse(t.Tick(1,15));
            Assert.AreEqual(10,t.SecondsLeft(0));
            Assert.IsFalse(t.Tick(0,8));
            Assert.AreEqual(6,t.SecondsLeft(1));
            Assert.IsTrue(t.Tick(1,6));
            t.Reset();
            Assert.AreEqual(45,t.SecondsLeft(1));
        }

        [Test]
        public void Hunger_RecoversWhenFedAndStaysFull()
        {
            var t=new HungerTimer();
            Assert.IsFalse(t.Tick(0,14));
            Assert.IsFalse(t.Tick(2,0));
            Assert.IsFalse(t.Tick(4,300));
            Assert.AreEqual(15,t.SecondsLeft(0));
        }

        [Test]
        public void HoldTimer_ResetsWhenBroken()
        {
            var t = new HoldTimer(1f);
            Assert.IsFalse(t.Tick(true, 0.75f));
            Assert.IsFalse(t.Tick(false, 0.25f));
            Assert.IsFalse(t.Tick(true, 0.75f));
            Assert.IsTrue(t.Tick(true, 0.25f));
            Assert.IsTrue(t.Tick(true, 0.1f));
            Assert.IsFalse(t.Tick(false, 0.1f));
        }

        [Test]
        public void HoldTimer_OneSecondAtFiftyStepsPerSecond()
        {
            var t = new HoldTimer(1f);
            for (int i = 0; i < 49; i++)
                Assert.IsFalse(t.Tick(true, 0.02f));
            Assert.IsTrue(t.Tick(true, 0.02f));
        }

        [Test]
        public void Hint_AppearsAfter40s_AndResetsOnProgress()
        {
            var t = new HintTimer();
            Assert.IsFalse(t.Tick(39f));
            t.NotifyProgress();
            Assert.IsFalse(t.Tick(39f));
            Assert.IsTrue(t.Tick(1f));
            Assert.IsTrue(t.Tick(0.25f));
            t.NotifyProgress();
            Assert.IsFalse(t.Tick(0f));
        }

        [Test]
        public void Hint_UsesConfiguredDelay()
        {
            var t = new HintTimer(3f);
            Assert.IsFalse(t.Tick(2f));
            Assert.IsTrue(t.Tick(1.5f));
        }
    }
}
