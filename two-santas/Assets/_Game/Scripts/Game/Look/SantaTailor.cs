using System.Collections.Generic;
using UnityEngine;
using static TwoSantas.Game.Palette;
using V = UnityEngine.Vector3;

namespace TwoSantas.Game
{
    // Character-only geometry. Pieces sharing a tint and a joint share one mesh.
    internal sealed class SantaTailor
    {
        readonly Palette art;
        readonly Color wool, piping;
        readonly bool red;
        readonly List<Mesh> owned = new List<Mesh>();
        readonly Dictionary<Color, Surface> surfaces = new Dictionary<Color, Surface>();
        static readonly Color Fur = new Color32(255, 251, 242, 255);
        static readonly Color Berry = new Color32(185, 37, 51, 255);
        static readonly Color Boot = new Color32(56, 35, 46, 255);
        static readonly Color Sole = new Color32(32, 24, 39, 255);
        static readonly Color Copper = new Color32(171, 92, 58, 255);

        internal SantaTailor(Palette palette, bool isRed)
        {
            art = palette;
            red = isRed;
            wool = red ? Red : Green;
            piping = red ? Berry : (Color)new Color32(19, 107, 78, 255);
        }

        internal void Release()
        {
            foreach (var mesh in owned) Object.Destroy(mesh);
            owned.Clear();
        }

        readonly struct Ring
        {
            public readonly V center;
            public readonly float width, depth;
            public readonly Quaternion tilt;
            public Ring(float y, float xRadius, float zRadius, float x = 0, float z = 0, float lean = 0)
            {
                center = new V(x, y, z);
                width = xRadius;
                depth = zRadius;
                tilt = Quaternion.AngleAxis(lean, V.forward);
            }
        }

        sealed class Surface
        {
            public readonly List<V> points = new List<V>();
            public readonly List<int> triangles = new List<int>();

            // Shared vertices around the seam and a single vertex at each pole.
            public void Loft(Ring[] rings, int sides, V origin, Quaternion turn, int scallops = 0)
            {
                int previous = 0, count = 0;
                foreach (var ring in rings)
                {
                    int start = points.Count;
                    int n = ring.width == 0 ? 1 : sides;
                    for (int i = 0; i < n; ++i)
                    {
                        float a = i * (2 * Mathf.PI / n);
                        float puff = scallops == 0 || n == 1 ? 1 : 1 + .024f * Mathf.Cos(a * scallops);
                        var offset = new V(ring.width * Mathf.Cos(a), 0, ring.depth * Mathf.Sin(a));
                        points.Add(origin + turn * (ring.center + ring.tilt * (offset * puff)));
                    }
                    if (count > 0)
                    {
                        for (int i = 0; i < sides; i++)
                        {
                            int a = previous + i % count, b = previous + (i + 1) % count;
                            int c = start + i % n, d = start + (i + 1) % n;
                            if (count > 1) { triangles.Add(a); triangles.Add(c); triangles.Add(b); }
                            if (n > 1) { triangles.Add(b); triangles.Add(c); triangles.Add(d); }
                        }
                    }
                    previous = start;
                    count = n;
                }
            }
        }

        Surface Fabric(Color color)
        {
            if (!surfaces.TryGetValue(color, out var mesh)) surfaces[color] = mesh = new Surface();
            return mesh;
        }

        void Shape(Color color, params Ring[] rings) =>
            Fabric(color).Loft(rings, 32, V.zero, Quaternion.identity);

        void Oval(Color color, V center, V size, float roll = 0, float yaw = 0, float pitch = 0, int sides = 14)
        {
            int rows = sides / 2;
            var rings = new Ring[rows + 1];
            for (int j = 0; j <= rows; ++j)
            {
                float t = Mathf.PI * (j / (float)rows - .5f);
                float r = j == 0 || j == rows ? 0 : Mathf.Cos(t) * .5f;
                rings[j] = new Ring(Mathf.Sin(t) * size.y * .5f, r * size.x, r * size.z);
            }
            Fabric(color).Loft(rings, sides, center, Quaternion.Euler(pitch, yaw, roll));
        }

        void Finish(Transform parent, string name)
        {
            int index = 0;
            foreach (var pair in surfaces)
            {
                var surface = pair.Value;
                var mesh = new Mesh { name = name + " " + (++index) };
                mesh.SetVertices(surface.points);
                mesh.SetTriangles(surface.triangles, 0);
                mesh.RecalculateNormals();
                owned.Add(mesh);
                art.Part(parent, mesh.name, mesh, pair.Key, V.zero, V.one);
            }
            surfaces.Clear();
        }

        public void Coat(Transform suit)
        {
            // Taper the chest toward the chin, preserving the back under the scarf.
            Shape(wool, new Ring(-.455f, 0, 0), new Ring(-.415f,.288f,.285f),
                new Ring(-.36f,.405f,.399f), new Ring(-.29f,.46f,.45f),
                new Ring(-.19f,.498f,.485f, z:.016f), new Ring(-.078f,.486f,.48f,z:.019f),
                new Ring(.04f,.495f,.484f,z:.019f), new Ring(.155f,.467f,.431f,z:-.005f),
                new Ring(.25f,.414f,.349f,z:-.039f), new Ring(.315f,.321f,.257f,z:-.049f),
                new Ring(.36f,.215f,.176f,z:-.034f), new Ring(.38f,0,0));
            // A fitted leather band and a rolled fleece hem follow the belly all the way around.
            Shape(Boot, new Ring(-.2f,.485f,.479f,z:.016f),new Ring(-.188f,.511f,.499f,z:.016f),
                new Ring(-.167f,.515f,.501f,z:.016f),new Ring(-.074f,.503f,.492f,z:.018f),
                new Ring(-.056f,.5f,.491f,z:.018f),new Ring(-.049f,.481f,.473f,z:.018f));
            Fabric(Snow).Loft(new [] {
                new Ring(-.409f,.326f,.31f),new Ring(-.389f,.424f,.412f),
                new Ring(-.346f,.467f,.455f),new Ring(-.304f,.479f,.469f),
                new Ring(-.277f,.471f,.465f),new Ring(-.269f,.445f,.44f)
            }, 80, V.zero, Quaternion.identity, 16);
            foreach (int side in new[]{-1,1})
            {
                art.Part(suit,"Buckle rim",art.Cube,Gold,new V(side*.098f,-.124f,.521f),new V(.03f,.128f,.038f));
                art.Part(suit,"Buckle rim",art.Cube,Gold,new V(0,-.124f+side*.062f,.521f),new V(.213f,.029f,.038f));
                Oval(piping,new V(side*.293f,-.12f,-.393f),new V(.054f,.186f,.044f),0, -side*36);
            }
            art.Part(suit,"Buckle pin",art.Cube,Gold,new V(-.035f,-.124f,.533f),new V(.112f,.022f,.026f));
            Oval(Gold,new V(0,.032f,.502f),new V(.08f,.072f,.048f));
            // The gold thread and the wool share the same profile at the seam.
            foreach (int side in new[]{-1,1})
            {
                float end = side == 1 ? .086f : .023f;
                Ring Tail(float y, float width, float depth)
                {
                    float bend = .32f - y;
                    float back = .456f - 1.7f * (y - .035f) * (y - .035f);
                    return new Ring(y,width,depth,side*(.057f + .32f*bend),-back);
                }
                var low = Tail(end+.038f,.069f,.034f);
                var high = Tail(end+.058f,.069f,.034f);
                Shape(piping,Tail(end,0,0),Tail(end+.01f,.059f,.029f),low);
                Shape(Gold,low,high);
                Shape(piping,high,Tail(.18f,.07f,.036f),Tail(.245f,.072f,.038f),Tail(.32f,.07f,.035f));
            }
            Finish(suit, "Tailored coat");
        }

        public Transform Collar(Transform suit)
        {
            // A sloping cowl joins the wide coat at the back and hugs the base of the head.
            var wrap = new GameObject("Scarf wrap").transform;
            wrap.SetParent(suit,false);
            Shape(piping, new Ring(.252f,.276f,.245f,z:-.05f),
                new Ring(.279f,.356f,.309f,z:-.069f),
                new Ring(.306f,.374f,.303f,z:-.09f,lean:2),
                new Ring(.34f,.369f,.286f,z:-.086f,lean:3),
                new Ring(.376f,.355f,.263f,z:-.079f,lean:3),
                new Ring(.404f,.332f,.225f,z:-.085f,lean:2),
                new Ring(.423f,.298f,.202f,z:-.085f),
                new Ring(.397f,.247f,.17f,z:-.077f),
                new Ring(.31f,0,0));
            Finish(wrap,"Scarf");
            return wrap;
        }

        public Transform Face(Transform head, out Transform beard)
        {
            Oval(Skin,new V(0,0,.016f),new V(.627f,.523f,.553f),sides:24);
            // A continuous hairline under the brim, with soft overlapping locks at the nape.
            Shape(Snow, new Ring(-.212f,0,0,z:-.094f),
                new Ring(-.14f,.274f,.165f,z:-.104f),
                new Ring(-.053f,.314f,.222f,z:-.102f),
                new Ring(.075f,.318f,.233f,z:-.086f),
                new Ring(.168f,.292f,.213f,z:-.063f),
                new Ring(.204f,0,0,z:-.045f));
            for(int i=-2;i<=2;i++)
            {
                float a = i*.505f;
                Oval(Fur,new V(.248f*Mathf.Sin(a),.012f+.014f*Mathf.Abs(i),-.076f-.184f*Mathf.Cos(a)),
                    new V(.203f,.316f,.178f),-i*7, -a*Mathf.Rad2Deg, -8,18);
            }
            Oval(Berry,new V(0,-.165f,.386f),new V(.097f,.076f,.034f));
            for(int s=-1;s<=1;s+=2)
            {
                Oval(Skin,new V(s*.303f,-.012f,-.001f),new V(.123f,.145f,.116f));
                Oval(Blush,new V(s*.198f,-.04f,.229f),new V(.12f,.067f,.042f),s*7,s*39);
                Oval(Fur,new V(s*.116f,.095f,.271f),new V(.121f,.04f,.048f),-s*13,s*19);
                // Overlapping locks taper toward the chin.
                Oval(Snow,new V(s*.266f,-.122f,.106f),new V(.17f,.298f,.269f),-s*20);
                Oval(Fur,new V(s*.111f,-.111f,.371f),new V(.269f,.128f,.128f),-s*17,s*16,sides:20);
                Oval(Fur,new V(s*.218f,-.119f,.317f),new V(.141f,.076f,.094f),s*24,s*26);
            }
            Oval(Blush,new V(0,-.035f,.329f),new V(.184f,.14f,.16f),sides:20);
            Oval(new Color32(255,186,155,255),new V(-.023f,-.007f,.401f),new V(.048f,.022f,.014f));
            Finish(head,"Face");
            beard = new GameObject("Beard").transform;
            beard.SetParent(head,false);
            Oval(Snow,new V(0,-.203f,.119f),new V(.646f,.364f,.469f),sides:24);
            Oval(Fur,new V(0,-.258f,.232f),new V(.354f,.29f,.302f),sides:20);
            for(int s=-1;s<=1;s+=2)
                Oval(Fur,new V(s*.191f,-.22f,.205f),new V(.218f,.295f,.226f),-s*31);
            Finish(beard,"Beard locks");
            var eyes = new GameObject("Blink").transform;
            eyes.SetParent(head,false);
            eyes.localPosition = new V(0,.029f,0);
            for(int s=-1;s<=1;s+=2)
            {
                Oval(Coal,new V(s*.112f,0,.275f),new V(.067f,.091f,.049f),0,s*18);
                Oval(Fur,new V(s*.112f-.009f,.017f,.298f),V.one*.019f);
            }
            Finish(eyes,"Eyes");
            return eyes;
        }

        public void Cap(Transform hat)
        {
            // Sweep the hat around a bend; tilt the rings along its centreline.
            int s = red ? 1 : -1;
            Fabric(wool).Loft(new[] {
                new Ring(-.04f,0,0), new Ring(0,.337f,.314f),
                new Ring(.105f,.31f,.286f,s*.012f,-.012f,-s*8),
                new Ring(.195f,.261f,.239f,s*.053f,-.037f,-s*23),
                new Ring(.277f,.191f,.17f,s*.14f,-.087f,-s*47),
                new Ring(.308f,.133f,.126f,s*.243f,-.138f,-s*79),
                new Ring(.28f,.096f,.089f,s*.326f,-.196f,-s*115),
                new Ring(.214f,.068f,.065f,s*.372f,-.247f,-s*151),
                new Ring(.116f,0,0,s*.384f,-.295f,-s*169)
            }, 32, V.zero, Quaternion.identity);
            Fabric(Fur).Loft(new[] {
                new Ring(-.086f,0,0),new Ring(-.086f,.298f,.277f),
                new Ring(-.067f,.354f,.32f),new Ring(-.03f,.371f,.344f),
                new Ring(.032f,.372f,.347f),new Ring(.072f,.349f,.326f),
                new Ring(.086f,.309f,.282f),new Ring(.085f,0,0)
            },80,V.zero,Quaternion.identity,16);
            var tip = new V(s*.382f,.124f,-.295f);
            if(red)
            {
                Oval(Fur,tip,V.one*.227f,sides:20);
                for(int i=0;i<7;i++)
                {
                    float a = i*2*Mathf.PI/7;
                    Oval(Fur,tip+new V(Mathf.Cos(a),Mathf.Sin(a),0)*.071f,V.one*.116f);
                }
            }
            else
            {
                art.Part(hat,"Golden star",art.Star,Gold,tip,V.one*.305f).localRotation = Quaternion.Euler(0,12,12);
            }
            Oval(Green,new V(-s*.251f,.062f,.271f),new V(.078f,.154f,.047f),s*32,-s*35);
            Oval(Green,new V(-s*.167f,.046f,.325f),new V(.063f,.124f,.04f),-s*42,-s*23);
            Oval(Berry,new V(-s*.208f,.006f,.309f),V.one*.079f);
            Oval(Red,new V(-s*.26f,-.01f,.275f),V.one*.071f);
            Finish(hat,"Stocking cap");
        }

        public void Limb(Transform arm, Transform leg, int s)
        {
            Shape(wool,new Ring(-.256f,0,0),new Ring(-.224f,.115f,.114f),
                new Ring(-.129f,.126f,.13f),new Ring(-.041f,.128f,.131f),
                new Ring(.033f,.105f,.103f),new Ring(.078f,0,0));
            Oval(Snow,new V(0,-.211f,0),new V(.285f,.133f,.274f),sides:18);
            Oval(Boot,new V(0,-.323f,.019f),new V(.224f,.226f,.246f),sides:18);
            Oval(Leather,new V(-s*.071f,-.306f,.111f),new V(.108f,.132f,.115f),s*13);
            Finish(arm,"Sleeve and mitten");

            Oval(wool,new V(0,-.055f,0),new V(.227f,.28f,.228f));
            Oval(Boot,new V(0,-.158f,0),new V(.241f,.251f,.261f));
            Oval(Copper,new V(0,-.104f,0),new V(.25f,.074f,.273f));
            Oval(Boot,new V(0,-.217f,.072f),new V(.259f,.177f,.37f),sides:20);
            Oval(Sole,new V(0,-.274f,.06f),new V(.268f,.076f,.397f),sides:20);
            Oval(Gold,new V(s*.118f,-.115f,.033f),new V(.035f,.051f,.061f));
            Finish(leg,"Boot and sole");
        }
    }
}
