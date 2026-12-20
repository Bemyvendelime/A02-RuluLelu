using TwoSantas.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TwoSantas.Game
{
    public sealed class GameRoot : MonoBehaviour
    {
        private GameObject arena;
        private PadWatcher pads;

        public bool playCourse;
        public bool giftHouse;
        [Range(0, 2)] public float kgPerSecond = .5f;
        public bool stealOnPunch;
        private void Start()
        {
            if (!playCourse) { ResetArena(); return; }
            enabled = false;
            gameObject.AddComponent<SnowRun>();
        }

        private void Update()
        {
            var keys = Keyboard.current;
            if (giftHouse && keys?.pKey.wasPressedThisFrame == true) {
                stealOnPunch = !stealOnPunch;
                arena.GetComponent<GiftHouse>().Pool.PunchTransfers = stealOnPunch;
            }
            if (keys?.rKey.wasPressedThisFrame == true) ResetArena();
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
            float ceiling = giftHouse ? 5f : tuning.ceiling;
            HouseData.BuildPrototype(palette, ceiling);
            var camera = new GameObject("Main Camera") { tag = "MainCamera" };
            camera.transform.SetParent(arena.transform, false);
            var rig = camera.AddComponent<CameraRig>();
            camera.AddComponent<AudioListener>();
            camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor = Palette.Sky;
            rig.Frame(HouseData.Frame(ceiling));
            LightRoom("Key", Palette.Warm, 1.15f, 36, -32);
            LightRoom("Fill", Palette.Cool, .58f, 20, 56);
            var pool = giftHouse ? MassPool.ForHouse(stealOnPunch) : new MassPool(tuning.red, MassPool.Total - tuning.red);
            var red = Spawn(SantaId.Red);
            var green = Spawn(SantaId.Green);
            if (giftHouse) arena.AddComponent<GiftHouse>().Init(this, palette, pads.Slots, red, green);

            Santa Spawn(SantaId id)
            {
                var input = new DeviceSantaInput(id, pads.Slots);
                var santa = Santa.Create(id, pool, input, HouseData.StartFeet(id), id == SantaId.Green);
                santa.transform.SetParent(arena.transform, false);
                santa.gameObject.AddComponent<SantaVisual>().Bind(santa);
                santa.Punch.Landed += rig.Impact;
                return santa;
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
