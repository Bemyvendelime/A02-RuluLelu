using NUnit.Framework;
using TwoSantas.Game;
using UnityEngine;

namespace TwoSantas.Tests.Edit
{
    public sealed class PunchTargetingTests
    {
        private static readonly Vector3 O = Vector3.zero, R = Vector3.right;

        [Test] public void Hits_InFront() => Assert.IsTrue(PunchTargeting.CanHit(O, R, new Vector3(1.4f, 0, 0), false));
        [Test] public void Misses_TooFar() => Assert.IsFalse(PunchTargeting.CanHit(O, R, new Vector3(1.6f, 0, 0), false));
        [Test] public void Misses_Behind() => Assert.IsFalse(PunchTargeting.CanHit(O, R, new Vector3(-1f, 0, 0), false));
        [Test] public void Hits_DirectlyAbove() => Assert.IsTrue(PunchTargeting.CanHit(O, R, new Vector3(.1f, 1, 0), false));
        [Test] public void Hits_StuckBehindWithinLongRange() => Assert.IsTrue(PunchTargeting.CanHit(O, R, new Vector3(-2, -1, 0), true));
        [Test] public void Stuck_StillChecksDistance() => Assert.IsFalse(PunchTargeting.CanHit(O, R, R * -2.51f, true));
        [Test] public void Range_IncludesHeight() => Assert.IsFalse(PunchTargeting.CanHit(O, R, new Vector3(1, 1.2f, 0), false));
        [Test] public void NearVertical_IgnoresFacingOnlyBelowThreshold()
        {
            Assert.IsTrue(PunchTargeting.CanHit(O, R, new Vector3(-.29f, 1, 0), false));
            Assert.IsFalse(PunchTargeting.CanHit(O, R, new Vector3(-.3f, 1, 0), false));
        }

        [Test] public void Angle_UsesHorizontalPlane()
        {
            Assert.IsTrue(PunchTargeting.CanHit(O, R, new Vector3(.5f, 1, .8660254f), false));
            Assert.IsFalse(PunchTargeting.CanHit(O, R, new Vector3(.49f, 0, -.87f), false));
        }

        [Test] public void TunedReachAndAngle_OverrideDefaults()
        {
            Assert.IsTrue(PunchTargeting.CanHit(O, R, Vector3.forward * 2, false, 2, 90));
            Assert.IsFalse(PunchTargeting.CanHit(O, R, new Vector3(1, 0, 1), false, 2, 30));
        }
    }
}
