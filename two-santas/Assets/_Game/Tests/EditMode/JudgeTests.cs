using NUnit.Framework;
using TwoSantas.Core;

namespace TwoSantas.Tests.Edit
{
    public sealed class JudgeTests
    {
        [TestCase(3, false)]
        [TestCase(4, true)]
        [TestCase(5, true)]
        [TestCase(6, false)]
        public void Scale_OnlyGreenZone(int sum, bool ok) => Assert.AreEqual(ok, Judge.ScaleOk(sum));

        [TestCase(5, false)]
        [TestCase(6, true)]
        public void Pad_NeedsSix(int m, bool ok) => Assert.AreEqual(ok, Judge.PadPressed(m));

        [TestCase(0, true)]
        [TestCase(3, true)]
        [TestCase(4, false)]
        public void Neck_FitsThreeOrLess(int m, bool ok) => Assert.AreEqual(ok, Judge.FitsNeck(m));

        [Test]
        public void Areas_StartValuesSumToSix()
        {
            foreach (AreaId area in System.Enum.GetValues(typeof(AreaId)))
            {
                var (red, green) = AreaInfo.StartMasses(area);
                Assert.AreEqual(6, red + green);
            }
            Assert.AreEqual((3, 3), AreaInfo.StartMasses(AreaId.Basement));
            Assert.AreEqual((4, 2), AreaInfo.StartMasses(AreaId.KitchenFront));
            Assert.AreEqual((6, 0), AreaInfo.StartMasses(AreaId.KitchenBack));
            Assert.AreEqual((0, 6), AreaInfo.StartMasses(AreaId.Chimney));
        }

        [Test]
        public void Areas_ProgressThroughBothKitchenSections()
        {
            Assert.AreEqual(AreaId.KitchenFront, AreaInfo.Next(AreaId.Basement));
            Assert.AreEqual(AreaId.KitchenBack, AreaInfo.Next(AreaId.KitchenFront));
            Assert.AreEqual(AreaId.Chimney, AreaInfo.Next(AreaId.KitchenBack));
            Assert.IsNull(AreaInfo.Next(AreaId.Chimney));
        }
    }
}
