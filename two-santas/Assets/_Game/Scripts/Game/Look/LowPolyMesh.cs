using System.Collections.Generic;
using UnityEngine;

namespace TwoSantas.Game
{
    public static class LowPolyMesh
    {
        // 단위 지름과 높이. 서로 다른 면이 정점을 공유하지 않아 법선이 섞이지 않는다.
        public static Mesh Sphere()
        {
            const int slices = 12, rings = 8;
            var faces = new Faces();
            Vector3 Point(int i, int j)
            {
                float a = i * 2 * Mathf.PI / slices;
                float b = Mathf.PI * (j / (float)rings - .5f);
                return new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(b), Mathf.Sin(a) * Mathf.Cos(b)) * .5f;
            }

            for (int i = 0; i < slices; i++)
            for (int j = 0; j < rings; j++)
            {
                var a = Point(i, j);
                var b = Point(i, j + 1);
                var c = Point(i + 1, j + 1);
                var d = Point(i + 1, j);
                if (j < rings - 1) faces.Add(a, b, c);
                if (j > 0) faces.Add(a, c, d);
            }
            return faces.Build("Snowball");
        }

        public static Mesh Box(Vector3 size)
        {
            var faces = new Faces();
            size *= .5f;
            void Side(Vector3 n, Vector3 u, Vector3 v)
            {
                var a = Vector3.Scale(size, n - u - v);
                var b = Vector3.Scale(size, n + u - v);
                var c = Vector3.Scale(size, n + u + v);
                var d = Vector3.Scale(size, n - u + v);
                faces.Add(a, b, c);
                faces.Add(a, c, d);
            }
            var x = Vector3.right;
            var y = Vector3.up;
            var z = Vector3.forward;
            Side(x, y, z);
            Side(-x, z, y);
            Side(y, z, x);
            Side(-y, x, z);
            Side(z, x, y);
            Side(-z, y, x);
            return faces.Build("Block");
        }

        public static Mesh Cone()
        {
            var faces = new Faces();
            Vector3 Rim(int i) => Quaternion.AngleAxis(i * 30, Vector3.up) * Vector3.right * .5f;
            for (int i = 0; i < 12; i++)
            {
                faces.Add(Rim(i), Rim(i + 1), Vector3.up);
                faces.Add(Rim(i + 1), Rim(i), Vector3.zero);
            }
            return faces.Build("Cone");
        }

        internal static Mesh Star()
        {
            var faces = new Faces();
            Vector3 Tip(int i) => Quaternion.AngleAxis(i * 36, Vector3.forward) *
                Vector3.up * (i % 2 == 0 ? .5f : .235f);
            for (int i = 0; i < 10; i++)
            {
                faces.Add(Tip(i), Tip(i + 1), Vector3.forward * .15f);
                faces.Add(Tip(i + 1), Tip(i), Vector3.back * .15f);
            }
            return faces.Build("Star");
        }

        private sealed class Faces
        {
            private readonly List<Vector3> vertices = new List<Vector3>();

            internal void Add(Vector3 a, Vector3 b, Vector3 c)
            {
                vertices.Add(a);
                vertices.Add(b);
                vertices.Add(c);
            }

            internal Mesh Build(string name)
            {
                var mesh = new Mesh { name = name };
                var indices = new int[vertices.Count];
                for (int i = 0; i < indices.Length; i++) indices[i] = i;
                mesh.SetVertices(vertices);
                mesh.triangles = indices;
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}
