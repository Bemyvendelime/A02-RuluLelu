using System.Collections;
using NUnit.Framework;
using TwoSantas.Game;
using UnityEngine;
using UnityEngine.TestTools;

namespace TwoSantas.Tests.Play
{
    public sealed class OpeningFlowTests
    {
        GameObject host;
        [TearDown] public void Cleanup() { if (host) Object.DestroyImmediate(host); }

        [UnityTest]
        public IEnumerator ReplayNeverStartsGameplay()
        {
            int starts = 0;
            host = new GameObject("Opening test");
            var menu = host.AddComponent<OpeningMenu>();
            menu.Initialize(() => starts++);
            yield return null;
            Assert.That(starts, Is.Zero, "The title must not start gameplay.");
            Assert.That(Resources.Load<Texture2D>("Opening/Parcel"), Is.Not.Null);
            Assert.That(Resources.Load<Texture2D>("Opening/Title"), Is.Not.Null);
            Assert.That(Resources.Load<Texture2D>("Opening/Story"), Is.Not.Null);
            menu.SendMessage("BeginStory", true);
            for (int i = 0; i < 6; i++) menu.SendMessage("Next");
            yield return new WaitForSecondsRealtime(.7f);
            Assert.That(starts, Is.Zero, "Replaying the story must return to the title.");
            Assert.That(menu, Is.Not.Null);
            Assert.That(Cursor.visible, Is.True);
        }

        [UnityTest]
        public IEnumerator CompletionAndSkippingStartExactlyOnce()
        {
            foreach (bool skip in new[] {false, true})
            {
                int starts = 0;
                host = new GameObject("Opening test");
                var menu = host.AddComponent<OpeningMenu>();
                menu.Initialize(() => starts++);
                menu.SendMessage("BeginStory", false);
                Assert.That(Cursor.visible, Is.False, "Story must not show a cursor or UI.");
                if (!skip) for (int i = 0; i < 6; i++) menu.SendMessage("Next");
                menu.SendMessage("Skip");
                menu.SendMessage("Skip");
                Assert.That(starts, Is.Zero, "Gameplay starts after the transition, not on the menu input frame.");
                yield return new WaitForSecondsRealtime(.85f);
                Assert.That(starts, Is.EqualTo(1));
                Assert.That(host.GetComponent<OpeningMenu>(), Is.Null);
                Object.DestroyImmediate(host);
            }
        }
    }
}
