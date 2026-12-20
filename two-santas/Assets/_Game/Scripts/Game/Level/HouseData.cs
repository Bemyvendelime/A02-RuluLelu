using TwoSantas.Core;
using UnityEngine;

namespace TwoSantas.Game
{
    public static class HouseData
    {
        internal const float Depth = 3;
        private const float Width = 10, Mid = Width / 2;

        internal static Rect Frame(float height) => new Rect(-.35f, -.28f, Width + .7f, height + .65f);

        internal static Vector3 StartFeet(SantaId id) =>
            new Vector3(Mid + (id == SantaId.Red ? -.6f : .6f), 0, 0);

        internal static void BuildPrototype(Palette art, float height)
        {
            var root = art.transform;
            Transform Block(string label, Color color, Vector3 point, Vector3 size) =>
                art.Part(root, label, art.Cube, color, point, size);
            void Wall(string label, Vector3 point, Vector3 size)
            {
                var slab = new GameObject(label);
                slab.transform.SetParent(root, false);
                slab.transform.localPosition = point;
                slab.AddComponent<BoxCollider>().size = size;
            }

            Wall("Floor", new Vector3(Mid, -.25f, 0), new Vector3(Width, .5f, Depth));
            Wall("Ceiling", new Vector3(Mid, height + .25f, 0), new Vector3(Width, .5f, Depth));
            foreach (int side in new[] { -1, 1 })
            {
                Wall("Side", new Vector3(Mid + side * (Mid + .25f), height / 2, 0),
                    new Vector3(.5f, height, Depth));
                Wall("Boundary", new Vector3(Mid, height / 2, side * (Depth / 2 + .25f)),
                    new Vector3(Width, height, .5f));
                Block("Post", Palette.Timber, new Vector3(Mid + side * (Mid + .13f), height / 2, 0),
                    new Vector3(.26f, height, Depth));
            }

            Block("Night", Palette.Wall, new Vector3(Mid, height / 2, 1.6f), new Vector3(Width, height, .2f));
            Block("Beam", Palette.Timber, new Vector3(Mid, height + .1f, 1.4f), new Vector3(Width + .52f, .2f, .32f));
            Block("Foundation", Palette.Timber, new Vector3(Mid, -.25f, 0), new Vector3(Width + .52f, .44f, Depth));
            for (int i = 0; i < 10; i++)
                Block("Board", Palette.Wood, new Vector3(i + .5f, -.07f, 0), new Vector3(.982f, .14f, Depth));
            Block("Trim", Palette.Gold, new Vector3(Mid, -.19f, -1.51f), new Vector3(Width + .52f, .042f, .04f));

            // 배경은 뒷벽에 붙인 얕은 부조로 만들고 충돌체는 두지 않는다.
            for (int i = 0; i < 18; i++)
            {
                float x = (i + .5f) * Width / 18;
                float peak = Mathf.Min(3, height * .38f) * (.73f + .25f * Mathf.Sin(i * 5.1f));
                art.Part(root, "Pine", art.Cone, i % 2 == 0 ? Palette.Mist : Palette.Fir,
                    new Vector3(x, 0, i % 2 == 0 ? 1.38f : 1.31f), new Vector3(1.35f, peak, .14f));
            }
            for (int i = 0; i < 25; i++)
            {
                float x = (i + .5f) * Width / 25;
                float y = height - .15f - .4f * Mathf.Abs(Mathf.Sin(x * Mathf.PI / Mid));
                art.Part(root, "Bulb", art.Ball, i % 2 == 0 ? Palette.Gold : Palette.Snow,
                    new Vector3(x, y, 1.28f), Vector3.one * .105f);
                if (height > 3)
                    art.Part(root, "Snow", art.Ball, Palette.Cool, new Vector3(x,
                        height * (.57f + .21f * Mathf.Sin(i * 9.2f)), 1.42f), Vector3.one * (.04f + i % 3 * .02f));
            }
            if (height > 4)
                art.Part(root, "North Star", art.Star, Palette.Gold,
                    new Vector3(Mid, height * .71f, 1.26f), Vector3.one * .8f);
        }
    }
}
