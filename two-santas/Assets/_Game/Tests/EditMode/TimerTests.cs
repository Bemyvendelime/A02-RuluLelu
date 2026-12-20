using NUnit.Framework;
using TwoSantas.Core;

namespace TwoSantas.Tests.Edit
{
    public sealed class TimerTests
    {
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
