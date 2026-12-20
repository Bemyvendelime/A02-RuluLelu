using NUnit.Framework;
using TwoSantas.Core;

namespace TwoSantas.Tests.Edit
{
    public sealed class PadSlotsTests
    {
        [Test]
        public void UnpluggingFirstPad_KeepsSecondOnGreen()
        {
            var s = new PadSlots();
            s.Added(10);
            s.Added(20);
            s.Removed(10);
            Assert.IsNull(s.DeviceFor(SantaId.Red));
            Assert.AreEqual(20, s.DeviceFor(SantaId.Green));
            s.Added(30);
            Assert.AreEqual(30, s.DeviceFor(SantaId.Red));
        }

        [Test]
        public void DuplicateNotifications_DoNotAssignOnePadTwice()
        {
            var s = new PadSlots();
            s.Added(10);
            s.Added(10);
            Assert.AreEqual(10, s.DeviceFor(SantaId.Red));
            Assert.IsNull(s.DeviceFor(SantaId.Green));
            s.Added(20);
            s.Removed(10);
            s.Removed(10);
            s.Added(20);
            Assert.IsNull(s.DeviceFor(SantaId.Red));
            s.Added(10);
            Assert.AreEqual(10, s.DeviceFor(SantaId.Red));
            Assert.AreEqual(20, s.DeviceFor(SantaId.Green));
        }

        [Test]
        public void ExtraPad_DoesNotDisplaceEitherPlayer()
        {
            var s = new PadSlots();
            s.Added(10);
            s.Added(20);
            s.Added(30);
            s.Removed(30);
            Assert.AreEqual(10, s.DeviceFor(SantaId.Red));
            Assert.AreEqual(20, s.DeviceFor(SantaId.Green));
            s.Removed(20);
            s.Added(30);
            Assert.AreEqual(30, s.DeviceFor(SantaId.Green));
        }
    }
}
