using TwoSantas.Core;
using TwoSantas.Game;
using UnityEngine;

namespace TwoSantas.Tests.Play
{
    public static class TestArena
    {
        public static FakeInput RedInput { get; private set; }
        public static FakeInput GreenInput { get; private set; }

        private static GameObject arena;
        private static Vector3 savedGravity;

        public static (Santa red, Santa green, MassPool pool) Make(int red, int green, float ceiling = 20f) =>
            Make(new MassPool(red, green), ceiling);

        public static (Santa red, Santa green, MassPool pool) Make(MassPool pool, float ceiling = 20f)
        {
            Cleanup();
            savedGravity = Physics.gravity;
            Physics.gravity = Vector3.down * 20f;
            arena = new GameObject("TestArena");
            Slab(new Vector3(0, -.5f, 0), new Vector3(20, 1, 20));
            Slab(new Vector3(0, ceiling + .5f, 0), new Vector3(20, 1, 20));
            foreach (int side in new[] { -1, 1 })
                Slab(new Vector3(10.5f * side, ceiling / 2f, 0), new Vector3(1, ceiling, 20));

            RedInput = new FakeInput();
            GreenInput = new FakeInput();
            var r = Santa.Create(SantaId.Red, pool, RedInput, Vector3.left * .5f);
            var g = Santa.Create(SantaId.Green, pool, GreenInput, Vector3.right * .5f);
            r.transform.SetParent(arena.transform);
            g.transform.SetParent(arena.transform);
            Physics.SyncTransforms();
            return (r, g, pool);
        }

        private static void Slab(Vector3 center, Vector3 size)
        {
            var slab = new GameObject("Slab");
            slab.transform.SetParent(arena.transform);
            slab.transform.position = center;
            slab.AddComponent<BoxCollider>().size = size;
        }

        public static void Cleanup()
        {
            if (!arena) return;
            Object.DestroyImmediate(arena);
            Physics.gravity = savedGravity;
            RedInput = GreenInput = null;
        }
    }
}
