using System.Collections;
using NUnit.Framework;
using TwoSantas.Core;
using TwoSantas.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TwoSantas.Tests.Play
{
    public sealed class SantaPunchTests
    {
        [TearDown]
        public void TearDown() => TestArena.Cleanup();

        // 입력을 한 번 읽은 뒤 다음 물리 틱까지 기다린다.
        private static IEnumerator Punch(bool together = false)
        {
            TestArena.RedInput.Next.Punch = true;
            if (together)
            {
                TestArena.GreenInput.Next.Move = Vector2.left;
                TestArena.GreenInput.Next.Punch = true;
            }
            yield return null;
            yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator Punch_TransfersAndRagdolls()
        {
            var (red, green, _) = TestArena.Make(3, 3);
            float start = green.Center.x;
            yield return Punch();
            Assert.AreEqual(4, red.Mass);
            Assert.AreEqual(2, green.Mass);
            Assert.AreEqual(SantaState.Ragdoll, green.State);
            Assert.IsFalse(green.Body.freezeRotation);
            yield return new WaitForSeconds(.5f);
            Assert.AreEqual(SantaState.Normal, green.State);
            Assert.IsTrue(green.Body.freezeRotation);
            Assert.That(Quaternion.Angle(green.Body.rotation, Quaternion.identity), Is.LessThan(.1f));
            Assert.That(green.Center.x - start, Is.EqualTo(.5f).Within(.08f));
        }

        [UnityTest]
        public IEnumerator ThreePunches_FloatFriend()
        {
            var (red, green, _) = TestArena.Make(3, 3);
            for (int i = 0; i < 3; i++)
            {
                green.Teleport(red.Feet + Vector3.right);
                yield return Punch();
                yield return new WaitForSeconds(.6f);
            }
            Assert.AreEqual(6, red.Mass);
            Assert.AreEqual(0, green.Mass);
            yield return new WaitForSeconds(2);
            Assert.GreaterOrEqual(green.Feet.y, 1f);
        }

        [UnityTest]
        public IEnumerator Cooldown_BlocksSpam()
        {
            var (red, green, _) = TestArena.Make(3, 3);
            green.SetState(SantaState.Hanging);
            float until = Time.time + .3f;
            do
            {
                TestArena.RedInput.Next.Punch = true;
                yield return null;
            } while (Time.time < until);
            yield return new WaitForFixedUpdate();
            Assert.AreEqual(4, red.Mass);
            Assert.AreEqual(2, green.Mass);
            Assert.AreEqual(SantaState.Hanging, green.State);
        }

        [UnityTest]
        public IEnumerator SimultaneousPunch_KeepsTotal()
        {
            var (red, green, pool) = TestArena.Make(3, 3);
            int changes = 0;
            pool.Changed += () => changes++;
            yield return Punch(true);
            Assert.AreEqual(3, red.Mass);
            Assert.AreEqual(3, green.Mass);
            Assert.AreEqual(0, changes);
            Assert.AreEqual(SantaState.Ragdoll, red.State);
            Assert.AreEqual(SantaState.Ragdoll, green.State);
        }

        [UnityTest]
        public IEnumerator SimultaneousPunch_UsesStartingMass()
        {
            var (red, green, _) = TestArena.Make(0, 6);
            bool? redLanded = null, greenLanded = null;
            red.GetComponent<SantaPunch>().Landed += moved => redLanded = moved;
            green.GetComponent<SantaPunch>().Landed += moved => greenLanded = moved;
            yield return Punch(true);
            Assert.AreEqual(1, red.Mass);
            Assert.AreEqual(5, green.Mass);
            Assert.AreEqual(true, redLanded);
            Assert.AreEqual(false, greenLanded);
        }

        [UnityTest]
        public IEnumerator PunchingZero_PushesOnly()
        {
            var (red, green, _) = TestArena.Make(6, 0, 2.2f);
            yield return new WaitForSeconds(1);
            yield return Punch();
            Assert.AreEqual(6, red.Mass);
            Assert.AreEqual(0, green.Mass);
            Assert.AreEqual(SantaState.Ragdoll, green.State);
        }

        [UnityTest]
        public IEnumerator Stuck_CannotPunchButCanReceiveFromBehind()
        {
            var (red, green, _) = TestArena.Make(1, 5);
            green.SetState(SantaState.Stuck);
            green.Teleport(red.Feet + Vector3.left * 2);
            yield return Punch(true);
            Assert.AreEqual(2, red.Mass);
            Assert.AreEqual(SantaState.Stuck, green.State);
            Assert.AreEqual(SantaState.Normal, red.State);
            Assert.IsTrue(green.Body.isKinematic);
        }
    }
}
