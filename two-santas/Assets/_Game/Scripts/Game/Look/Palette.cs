using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TwoSantas.Game
{
    // 방을 다시 시작할 때 함께 해제되는 공용 그림 자원.
    public sealed class Palette : MonoBehaviour
    {
        public static readonly Color Red = Hex(0xD8382E), Green = Hex(0x2F9E56), Snow = Hex(0xFFF6E9),
            Gold = Hex(0xFFC446), Skin = Hex(0xF8B491), Blush = Hex(0xFA7867), Coal = Hex(0x231930),
            Leather = Hex(0x482637), Sky = Hex(0x162846), Wall = Hex(0x254565), Ice = Hex(0x729DAC),
            Timber = Hex(0x693944), Wood = Hex(0xC17A58), Fir = Hex(0x246360), Mist = Hex(0x406486),
            Warm = Hex(0xFFE6BD), Cool = Hex(0xB6D9FF);

        internal Mesh Ball { get; private set; }
        internal Mesh Cube { get; private set; }
        internal Mesh Cone { get; private set; }
        internal Mesh Star { get; private set; }

        private Shader shader;
        private readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();

        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        private void Awake()
        {
            shader = GraphicsSettings.currentRenderPipeline
                ? Shader.Find("Universal Render Pipeline/Lit")
                : Shader.Find("Standard");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            Ball = LowPolyMesh.Sphere();
            Cube = LowPolyMesh.Box(Vector3.one);
            Cone = LowPolyMesh.Cone();
            Star = LowPolyMesh.Star();
        }

        internal Transform Part(Transform parent, string label, Mesh mesh, Color tint, Vector3 position, Vector3 size)
        {
            if (!materials.TryGetValue(tint, out var material))
            {
                material = new Material(shader) { color = tint };
                if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .18f);
                if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", .18f);
                materials.Add(tint, material);
            }

            var part = new GameObject(label);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        private Material wool;

        internal Material Wool
        {
            get
            {
                if (wool) return wool;
                wool = new Material(shader)
                {
                    name = "Winter wool",
                    mainTexture = Resources.Load<Texture2D>("Tailor/Wool"),
                    enableInstancing = true
                };
                if (wool.HasProperty("_Smoothness")) wool.SetFloat("_Smoothness", .2f);
                if (wool.HasProperty("_Glossiness")) wool.SetFloat("_Glossiness", .2f);
                return wool;
            }
        }

        private void OnDestroy()
        {
            foreach (var material in materials.Values) Destroy(material);
            if (wool) Destroy(wool);
            Destroy(Ball);
            Destroy(Cube);
            Destroy(Cone);
            Destroy(Star);
        }
    }
}
