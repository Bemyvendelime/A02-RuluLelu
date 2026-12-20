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
        readonly Color wool;
        readonly bool red;
        readonly List<Mesh> owned = new List<Mesh>();
        readonly Dictionary<Color, Surface> surfaces = new Dictionary<Color, Surface>();
        static readonly Color Fur = new Color32(255, 251, 242, 255);

        internal SantaTailor(Palette palette, bool isRed)
        {
            art = palette;
            red = isRed;
            wool = red ? new Color32(235,51,66,255) : new Color32(30,157,99,255);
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

        internal static readonly Color Dough=new Color32(255,222,157,255);
        internal Transform Mouth { get; private set; }
        Mesh round, dough, strand;
        V[] rest, points;
        bool displaced;
        Mesh Build(Surface surface,string label)
        {
            var m=new Mesh {name=label};
            m.SetVertices(surface.points);
            m.SetTriangles(surface.triangles,0);
            m.RecalculateNormals();
            owned.Add(m);
            return m;
        }
        Mesh Sphere(int sides,string label)
        {
            var data=new Surface();
            int rows=sides/2;
            var rings=new Ring[rows+1];
            for(int j=0;j<=rows;j++)
            {
                float a=(j/(float)rows-.5f)*Mathf.PI;
                float r=j==0||j==rows?0:Mathf.Cos(a)*.5f;
                rings[j]=new Ring(Mathf.Sin(a)*.5f,r,r);
            }
            data.Loft(rings,sides,V.zero,Quaternion.identity);
            return Build(data,label);
        }
        internal Transform Piece(Transform parent,string label,Color color,V size)
        {
            if(!round)round=Sphere(28,"Soft clay");
            return art.Part(parent,label,round,color,V.zero,size);
        }
        internal Transform Body(Transform parent)
        {
            dough=Sphere(64,"One-piece dough");
            rest=dough.vertices;
            points=new V[rest.Length];
            return art.Part(parent,"Dough",dough,Dough,V.zero,V.one);
        }

        // Smooth lobes grow out of the actual body mesh. At rest the surface is whole.
        internal void ShapeBody(float reach,float grasp,float strike,float scoop,float catchDent)
        {
            bool active=reach+grasp+strike+scoop+catchDent>.002f;
            if(!active&&!displaced)return;
            displaced=active;
            for(int i=0;i<rest.Length;i++)
            {
                V p=rest[i];
                float x=Mathf.Abs(p.x), y=p.y, z=p.z, side=p.x<0?-1:1;
                float palms=Mathf.Clamp01((x*1.36f+z*1.458f-y*.17f-.84f)*6.25f);
                float flanks=Mathf.Clamp01((x*1.98f+z*.26f-.82f)*5.56f);
                float middle=Mathf.Clamp01((z*1.99f-y*.18f-.77f)*4.35f);
                palms=palms*palms;
                middle=middle*middle;
                flanks*=flanks;
                points[i]=p+new V(side*.04f,.06f,.255f)*palms*reach+
                    new V(side*.174f,.18f,.048f)*flanks*grasp+
                    new V(-.06f,.025f,.485f)*(p.x>0?palms*strike:0)+
                    new V(0,-.035f,.205f*scoop-.124f*catchDent)*middle;
            }
            dough.vertices=points;
            dough.RecalculateNormals();
            dough.RecalculateBounds();
        }
        internal Transform Face(Transform anchor)
        {
            Color cocoa=new Color32(70,36,26,255);
            var eyes=new GameObject("Eyes").transform;
            eyes.SetParent(anchor,false);
            for(int i=-1;i<=1;i+=2)
            {
                var eye=Piece(eyes,"Dot",cocoa,new V(.057f,.052f,.03f));
                eye.localPosition=new V(.142f*i,0,-.006f);
            }
            Mouth=new GameObject("Smile").transform;
            Mouth.SetParent(anchor,false);
            Mouth.localPosition=new V(0,-.115f,.002f);
            Shape(cocoa,new Ring(-.052f,0,0),new Ring(-.043f,.043f,.018f),
                new Ring(-.017f,.068f,.02f),new Ring(.02f,.079f,.018f),
                new Ring(.038f,.071f,.014f),new Ring(.037f,0,0));
            Finish(Mouth,"Mouth");
            Shape(new Color32(255,116,116,255),new Ring(-.034f,0,0,z:.015f),
                new Ring(-.021f,.039f,.009f,z:.016f),new Ring(.011f,.058f,.009f,z:.017f),
                new Ring(.017f,.052f,.009f,z:.017f),new Ring(.017f,0,0,z:.017f));
            Finish(Mouth,"Tongue");
            return eyes;
        }
        internal void Cap(Transform anchor)
        {
            int s=red?-1:1;
            Shape(wool,new Ring(-.04f,0,0),new Ring(.012f,.314f,.296f),
                new Ring(.11f,.289f,.27f,s*.013f,-.008f,-s*11),
                new Ring(.207f,.236f,.218f,s*.073f,-.024f,-s*24),
                new Ring(.28f,.169f,.162f,s*.162f,-.04f,-s*54),
                new Ring(.293f,.117f,.115f,s*.263f,-.043f,-s*84),
                new Ring(.254f,.082f,.086f,s*.348f,-.043f,-s*124),
                new Ring(.177f,.058f,.06f,s*.416f,-.05f,-s*148),
                new Ring(.104f,0,0,s*.465f,-.05f,-s*164));
            Shape(Fur,new Ring(-.064f,0,0),new Ring(-.067f,.29f,.285f),
                new Ring(-.054f,.338f,.324f),new Ring(-.016f,.355f,.344f),
                new Ring(.036f,.348f,.335f),new Ring(.075f,.318f,.314f),
                new Ring(.084f,.28f,.28f),new Ring(.076f,0,0));
            Oval(Fur,new V(s*.455f,.115f,-.047f),V.one*.195f,sides:28);
            // Two soft feelers poking through the brim make the couriers
            // recognizable in silhouette from either player's camera.
            for(int side=-1;side<=1;side+=2)
            {
                Shape(Dough,new Ring(-.34f,.059f,.061f,.54f*side,.06f),
                    new Ring(-.13f,.043f,.044f,.63f*side,.072f),
                    new Ring(.072f,.033f,.035f,.73f*side,.090f),
                    new Ring(.194f,.038f,.04f,.82f*side,.14f));
                Oval(new Color32(250,165,58,255),new V(.82f*side,.194f,.14f),V.one*.177f);
                Oval(Fur,new V(.82f*side-.024f,.232f,.207f),V.one*.042f,sides:8);
            }
            Finish(anchor,"Santa hat");
        }
        internal Transform Pellet(Transform parent)
        {
            return Piece(parent,"Clay ball",Dough,V.one*(2*MassFlight.Radius));
        }
        internal Transform Thread(Transform parent)
        {
            if(!strand)
            {
            var data=new Surface();
            data.Loft(new []{ new Ring(-.5f,0,0),new Ring(-.44f,.28f,.28f),
                new Ring(-.34f,.184f,.184f),new Ring(-.22f,.095f,.095f),
                new Ring(0,.052f,.052f),new Ring(.22f,.067f,.067f),
                new Ring(.34f,.113f,.113f),new Ring(.46f,.166f,.166f),
                new Ring(.5f,0,0)},24,V.zero,Quaternion.identity);
            strand=Build(data,"Clay strand");
            }
            return art.Part(parent,"Elastic strand",strand,Dough,V.zero,V.one);
        }
    }
}
