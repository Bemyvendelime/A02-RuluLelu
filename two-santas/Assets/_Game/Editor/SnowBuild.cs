using System;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TwoSantas.EditorTools
{
    public static class SnowBuild
    {
        [MenuItem("Two Santas/Build Mac")]
        public static void Mac() => Build(BuildTarget.StandaloneOSX, "Builds/Two Santas.app");

        [MenuItem("Two Santas/Build Windows x64")]
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Builds/Windows/Two Santas.exe");

        static void Build(BuildTarget target, string output)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException($"Missing Unity build support for {target}.");
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(output));
            // The project generates its materials at runtime. Keep Lit in the player.
            const string path = "Assets/_Game/Resources/Coat.mat";
            if (!AssetDatabase.LoadAssetAtPath<Material>(path))
                AssetDatabase.CreateAsset(new Material(Shader.Find("Universal Render Pipeline/Lit")), path);
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset))
                ProjectSetup.Run();
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline;
            var entry = IslandScene.Prepare();
            Debug.Log("Two Santas entry scene: " + entry);
            bool island = entry != IslandScene.Winter;
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = island ? 105 : 42;
            pipeline.shadowCascadeCount = island ? 4 : 1;
            using (var data = new SerializedObject(pipeline)) { data.FindProperty("m_SoftShadowsSupported").boolValue = true; data.ApplyModifiedPropertiesWithoutUndo(); }
            EditorUtility.SetDirty(pipeline);
            PlayerSettings.productName = "Two Santas";
            PlayerSettings.companyName = "RuluLelu";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            PlayerSettings.macRetinaSupport = false;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "games.rululelu.twosantas");
            AssetDatabase.SaveAssets();
            var report = BuildPipeline.BuildPlayer(new [] {entry}, output, target, BuildOptions.None);
            if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed: " + report.summary.result);
        }
    }
}
