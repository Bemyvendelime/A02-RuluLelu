using UnityEditor;
using UnityEngine;

namespace TwoSantas.EditorTools
{
    public static class OpeningBuild
    {
        public static void Windows()
        {
            foreach (string name in new[] {"Parcel", "Title", "Story"})
            {
                string path = "Assets/_Game/Resources/Opening/" + name + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!importer && name == "Parcel") continue;
                if (!importer) throw new System.InvalidOperationException("Missing opening art: " + path);
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.mipmapEnabled = false;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
            SnowBuild.Windows();
        }
    }
}
