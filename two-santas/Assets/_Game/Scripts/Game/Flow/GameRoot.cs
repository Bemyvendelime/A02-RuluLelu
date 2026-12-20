using TwoSantas.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace TwoSantas.Game
{
    public sealed class GameRoot : MonoBehaviour
    {
        static bool returningToTitle;

        internal void ReturnToTitle()
        {
            // A direct practice launch should only skip the title on first load.
            returningToTitle = true;
            SceneManager.LoadScene(gameObject.scene.path);
        }

        private GameObject arena;
        private PadWatcher pads;

        public bool playCourse;
        public bool islandCity;
        public GameObject bridgeArm;
        public GameObject[] barriers;
        private void Start()
        {
            if (!playCourse) { ResetArena(); return; }
            enabled = false;
            bool direct = !returningToTitle && OpeningMenu.BypassForAutomation();
            returningToTitle = false;
            if (direct) BeginCourse();
            else gameObject.AddComponent<OpeningMenu>().Initialize(BeginCourse);
        }

        private void BeginCourse()
        {
            if (!GetComponent<SnowRun>()) gameObject.AddComponent<SnowRun>().IslandCity = islandCity;
        }

        private void Update()
        {
            if (Keyboard.current?.rKey.wasPressedThisFrame == true) ResetArena();
        }

        public void ResetArena()
        {
            var tuning = PhysicsTuning.Current;
            PhysicsTuning.Apply(tuning);
            if (!pads) pads = gameObject.AddComponent<PadWatcher>();
            if (arena)
            {
                arena.SetActive(false);
                Destroy(arena);
            }

            arena = new GameObject("Winter Workshop");
            arena.transform.SetParent(transform, false);
            var palette = arena.AddComponent<Palette>();
            HouseData.BuildPrototype(palette, tuning.ceiling);
            var camera = new GameObject("Main Camera") { tag = "MainCamera" };
            camera.transform.SetParent(arena.transform, false);
            var rig = camera.AddComponent<CameraRig>();
            camera.AddComponent<AudioListener>();
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor = Palette.Sky;
            rig.Frame(HouseData.Frame(tuning.ceiling));
            LightRoom("Key", Palette.Warm, 1.15f, 36, -32);
            LightRoom("Fill", Palette.Cool, .58f, 20, 56);
            var pool = new MassPool(tuning.red, MassPool.Total - tuning.red);
            Spawn(SantaId.Red);
            Spawn(SantaId.Green);

            void Spawn(SantaId id)
            {
                var input = new DeviceSantaInput(id, pads.Slots);
                var santa = Santa.Create(id, pool, input, HouseData.StartFeet(id), id == SantaId.Green);
                santa.transform.SetParent(arena.transform, false);
                santa.gameObject.AddComponent<SantaVisual>().Bind(santa);
                santa.Punch.Landed += rig.Impact;
            }
        }

        private void LightRoom(string label, Color color, float brightness, float pitch, float yaw)
        {
            var lightSource = new GameObject(label).AddComponent<Light>();
            lightSource.transform.SetParent(arena.transform, false);
            lightSource.type = LightType.Directional;
            lightSource.color = color;
            lightSource.intensity = brightness;
            lightSource.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
        }
    }
}
