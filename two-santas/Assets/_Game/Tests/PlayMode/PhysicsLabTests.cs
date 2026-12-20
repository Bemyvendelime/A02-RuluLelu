using System.Collections;
using NUnit.Framework;
using TwoSantas.Core;
using TwoSantas.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TwoSantas.Tests.Play
{
    public sealed class PhysicsLabTests
    {
        private PhysicsTuning original;
        private GameRoot root;
        private Vector3 gravity;
        private float speed;

        [SetUp]
        public void SaveSettings()
        {
            original = PhysicsTuning.Current;
            gravity = Physics.gravity;
            speed = Time.timeScale;
        }

        [TearDown]
        public void RestoreSettings()
        {
            if (root) Object.DestroyImmediate(root.gameObject);
            TestArena.Cleanup();
            PhysicsTuning.Apply(original);
            Physics.gravity = gravity;
            Time.timeScale = speed;
        }

        [UnityTest]
        public IEnumerator ResetArena_AppliesPresetAndClearsOldPlayers()
        {
            root = new GameObject("Lab").AddComponent<GameRoot>();
            yield return null;
            var preset = new PhysicsTuning { red = 6, ceiling = 2.2f, speed = .8f, gravity = 14f };
            PhysicsTuning.Apply(preset);
            root.ResetArena();
            root.ResetArena();
            yield return null;
            var pair = root.GetComponentsInChildren<Santa>(true);
            Assert.AreEqual(2, pair.Length);
            foreach (var actor in pair)
            {
                Assert.AreEqual(actor.Id == SantaId.Red ? 6 : 0, actor.Mass);
                Assert.AreEqual(SantaState.Normal, actor.State);
            }
            Assert.AreEqual(-14f, Physics.gravity.y);
            Assert.AreEqual(.8f, Time.timeScale);
            yield return new WaitForSeconds(1);
            var floater = pair[0].Id == SantaId.Green ? pair[0] : pair[1];
            Assert.That(floater.Feet.y, Is.EqualTo(.6f).Within(.06f));
        }

        [UnityTest]
        public IEnumerator NewReach_ChangesNextPunchWithoutRespawn()
        {
            var (red, green, pool) = TestArena.Make(3, 3);
            var config = new PhysicsTuning { reach = .7f, cooldown = .1f };
            PhysicsTuning.Apply(config);
            TestArena.RedInput.Next.Punch = true;
            yield return new WaitForSeconds(.2f);
            Assert.AreEqual(3, red.Mass);
            var tuned = config.Copy();
            tuned.reach = 1.3f;
            tuned.push = 0;
            PhysicsTuning.Apply(tuned);
            float start = green.Center.x;
            TestArena.RedInput.Next.Punch = true;
            yield return new WaitForSeconds(.55f);
            Assert.AreSame(pool, red.Pool);
            Assert.AreEqual(4, red.Mass);
            Assert.AreEqual(2, green.Mass);
            Assert.That(green.Center.x, Is.EqualTo(start).Within(.1f));
        }
    }
}
