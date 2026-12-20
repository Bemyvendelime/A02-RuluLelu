using System.Collections;
using NUnit.Framework;
using TwoSantas.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TwoSantas.Tests.Play
{
    public sealed class SantaMotorTests
    {
        [TearDown]
        public void TearDown() => TestArena.Cleanup();

        private static IEnumerator Simulate(float seconds)
        {
            var step = new WaitForFixedUpdate();
            int count = Mathf.RoundToInt(seconds / Time.fixedDeltaTime);
            for (int i = 0; i < count; i++) yield return step;
        }

        [UnityTest]
        public IEnumerator MassZero_Rises()
        {
            var arena = TestArena.Make(6, 0);
            yield return Simulate(1);
            Assert.That(arena.green.Feet.y, Is.EqualTo(1.2f).Within(.15f));
            Assert.IsFalse(arena.green.Body.useGravity);
        }

        [UnityTest]
        public IEnumerator MassZero_RestsUnderCeiling()
        {
            var arena = TestArena.Make(6, 0, 2.2f);
            yield return Simulate(3);
            Assert.That(arena.green.Feet.y, Is.EqualTo(.6f).Within(.05f));
        }

        [UnityTest]
        public IEnumerator MassThree_JumpHeight()
        {
            var arena = TestArena.Make(3, 3);
            TestArena.RedInput.Next.Jump = true;
            float peak = 0;
            var step = new WaitForFixedUpdate();
            for (int i = 0; i < Mathf.RoundToInt(1f / Time.fixedDeltaTime); i++)
            {
                yield return step;
                peak = Mathf.Max(peak, arena.red.Feet.y);
            }
            Assert.That(peak, Is.EqualTo(1.5f).Within(.15f));
        }

        [UnityTest]
        public IEnumerator Six_WalksSlower()
        {
            var arena = TestArena.Make(6, 0);
            TestArena.RedInput.Next.Move = Vector2.right;
            float start = arena.red.Feet.x;
            yield return Simulate(1);
            Assert.That(arena.red.Feet.x - start, Is.EqualTo(2.5f).Within(.3f));
        }

        [Test]
        public void Crossing_AfterReactivation_StillIgnoresPartner()
        {
            var arena = TestArena.Make(6, 0);
            arena.red.gameObject.SetActive(false);
            arena.red.gameObject.SetActive(true);
            Assert.IsTrue(Physics.GetIgnoreCollision(arena.red.Capsule, arena.green.Capsule));
        }

        [UnityTest]
        public IEnumerator Regain_FallsDown()
        {
            var arena = TestArena.Make(6, 0);
            yield return Simulate(1);
            arena.pool.Set(5, 1);
            yield return Simulate(2);
            Assert.That(arena.green.Feet.y, Is.EqualTo(0).Within(.05f));
            Assert.IsTrue(arena.green.Body.useGravity);
        }

        [UnityTest]
        public IEnumerator Growing_AgainstWallAndCeiling_StaysInside()
        {
            var arena = TestArena.Make(3, 3, 2.2f);
            var red = arena.red;
            red.Teleport(new Vector3(-10 + red.Capsule.radius, 0, 0));
            arena.pool.Set(6, 0);
            yield return Simulate(1);
            Bounds bounds = red.Capsule.bounds;
            Assert.That(red.Capsule.radius, Is.EqualTo(.8f).Within(.001f));
            Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(-10.05f));
            Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(-.05f));
            Assert.That(bounds.max.y, Is.LessThanOrEqualTo(2.25f));
        }

        [UnityTest]
        public IEnumerator Growing_LongerResizeTime_NeverShrinks()
        {
            var arena = TestArena.Make(3, 3);
            var tuning = PhysicsTuning.Current;
            float saved = tuning.resize;
            try
            {
                tuning.resize = .2f;
                arena.pool.Set(6, 0);
                yield return Simulate(.1f);
                float previous = arena.red.Capsule.radius;
                Assert.That(previous, Is.InRange(.46f, .79f));
                tuning.resize = 1f;
                var step = new WaitForFixedUpdate();
                for (int i = 0; i < Mathf.CeilToInt(1 / Time.fixedDeltaTime); i++)
                {
                    yield return step;
                    float current = arena.red.Capsule.radius;
                    Assert.That(current, Is.GreaterThanOrEqualTo(previous));
                    previous = current;
                }
                Assert.That(previous, Is.EqualTo(.8f).Within(.001f));
            }
            finally
            {
                tuning.resize = saved;
            }
        }

        [UnityTest]
        public IEnumerator Hanging_FreezesAndDisablesMotorUntilRelease()
        {
            var red = TestArena.Make(3, 3).red;
            red.SetState(SantaState.Hanging);
            red.Teleport(Vector3.up);
            TestArena.RedInput.Next.Move = Vector2.up;
            yield return Simulate(.2f);
            Assert.IsTrue(red.Body.isKinematic);
            Assert.That(Vector3.Distance(red.Feet, Vector3.up), Is.LessThan(.01f));
            red.SetState(SantaState.Normal);
            yield return Simulate(.5f);
            Assert.That(red.Facing, Is.EqualTo(Vector3.forward));
            Assert.That(red.Feet.z, Is.GreaterThan(1f));
        }
    }
}
