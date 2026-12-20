using System.Collections;
using NUnit.Framework;
using TwoSantas.Core;
using TwoSantas.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace TwoSantas.Tests.Play
{
    public sealed class LocalInputTests
    {
        [UnityTest]
        public IEnumerator NumberKeysSelectAndTabCyclesTheSantaReceivingWasd()
        {
            var oldKeyboard = Keyboard.current;
            var tuning = PhysicsTuning.Current;
            var gravity = Physics.gravity;
            var speed = Time.timeScale;
            var background = Application.runInBackground;
            var frameRate = Application.targetFrameRate;
            var sync = QualitySettings.vSyncCount;
            var cursorLock = Cursor.lockState;
            var cursorVisible = Cursor.visible;
            var sky = RenderSettings.skybox;
            var sun = RenderSettings.sun;
            var ambient = RenderSettings.ambientMode;
            var top = RenderSettings.ambientSkyColor;
            var middle = RenderSettings.ambientEquatorColor;
            var bottom = RenderSettings.ambientGroundColor;
            var fog = RenderSettings.fog;
            var mode = RenderSettings.fogMode;
            var start = RenderSettings.fogStartDistance;
            var end = RenderSettings.fogEndDistance;
            var tint = RenderSettings.fogColor;

#if UNITY_EDITOR
            // In batch mode there is no focused Game view to receive keyboard events.
            var oldRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var oldBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var root = new GameObject("Local input test");
            try
            {
                // SnowRun defaults to the procedural winter course. Only disconnect
                // this instance's pad slots, leaving every physical device alone.
                InputSystem.EnableDevice(keyboard);
                keyboard.MakeCurrent();
                var run = root.AddComponent<SnowRun>();
                yield return null;
                root.GetComponent<PadWatcher>().enabled = false;
                var camera = root.transform.Find("Main Camera");
                camera.GetComponent<AudioListener>().enabled = false;
                Assert.IsTrue(keyboard.enabled, "Synthetic keyboard disabled");
                Assert.AreEqual(0, run.LocalPlayerIndex);
                var pair = root.GetComponentsInChildren<Santa>();
                Assert.AreEqual(2, pair.Length);
                var red = pair[0].Id == SantaId.Red ? pair[0] : pair[1];
                var green = red == pair[0] ? pair[1] : pair[0];

                // Keep the loop in this iterator so teardown also runs on an assertion failure.
                foreach (var (selector, expected, movement) in new[] {
                    (Key.Digit2, 1, Key.W), (Key.Digit2, 1, Key.A),
                    (Key.Digit1, 0, Key.S), (Key.Digit1, 0, Key.D),
                    (Key.Numpad2, 1, Key.W), (Key.Numpad1, 0, Key.W),
                    (Key.Tab, 1, Key.W), (Key.Tab, 0, Key.W)
                })
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(selector, movement));
                    yield return null;
                    yield return new WaitForFixedUpdate();
                    Assert.AreEqual(expected, run.LocalPlayerIndex, selector.ToString());
                    float heading = expected == 0 ? 6 : -145;
                    Assert.Less(Mathf.Abs(Mathf.DeltaAngle(heading, camera.eulerAngles.y)), 0.1f,
                        "Main camera should follow the selected Santa's stored heading.");
                    var driven = expected == 0 ? red : green;
                    var idle = expected == 0 ? green : red;
                    Assert.That(driven.FixedInput.Move.sqrMagnitude, Is.GreaterThan(.9f), movement.ToString());
                    Assert.That(idle.FixedInput.Move.sqrMagnitude, Is.LessThan(.001f), selector.ToString());

                    // Separate presses, including two presses of the same number.
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return null;
                    yield return new WaitForFixedUpdate();
                    Assert.AreEqual(expected, run.LocalPlayerIndex);
                    Assert.AreEqual(Vector2.zero, driven.FixedInput.Move);
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = oldBackground;
                if (oldKeyboard != null && oldKeyboard.added) oldKeyboard.MakeCurrent();
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = oldRouting;
#endif
                PhysicsTuning.Apply(tuning);
                Physics.gravity = gravity;
                Time.timeScale = speed;
                Application.runInBackground = background;
                Application.targetFrameRate = frameRate;
                QualitySettings.vSyncCount = sync;
                Cursor.lockState = cursorLock;
                Cursor.visible = cursorVisible;
                RenderSettings.skybox = sky;
                RenderSettings.sun = sun;
                RenderSettings.ambientMode = ambient;
                RenderSettings.ambientSkyColor = top;
                RenderSettings.ambientEquatorColor = middle;
                RenderSettings.ambientGroundColor = bottom;
                RenderSettings.fog = fog;
                RenderSettings.fogMode = mode;
                RenderSettings.fogStartDistance = start;
                RenderSettings.fogEndDistance = end;
                RenderSettings.fogColor = tint;
            }
        }
    }
}
