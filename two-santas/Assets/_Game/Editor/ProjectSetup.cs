using System;
using TwoSantas.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TwoSantas.EditorTools
{
    public static class ProjectSetup
    {
        private const string MainScene = "Assets/_Game/Main.unity";
        private const string RendererPath = "Assets/_Game/Renderer.asset";
        private const string PipelinePath = "Assets/_Game/UniversalPipeline.asset";

        [MenuItem("Two Santas/Set Up Project")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            using (var player = LoadSettings("ProjectSettings"))
            {
                player.FindProperty("activeInputHandler").intValue = 1;
                player.ApplyModifiedPropertiesWithoutUndo();
            }
            using (var physics = LoadSettings("DynamicsManager"))
            {
                physics.FindProperty("m_Gravity").vector3Value = new Vector3(0f, -20f, 0f);
                physics.ApplyModifiedPropertiesWithoutUndo();
            }

            ConfigurePipeline();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject(nameof(GameRoot)).AddComponent<GameRoot>().playCourse = true;
            if (!EditorSceneManager.SaveScene(scene, MainScene))
                throw new InvalidOperationException($"Could not save {MainScene}");

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Two Santas/Play Main")]
        public static void PlayMain()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(MainScene);
            EditorApplication.EnterPlaymode();
        }

        private static SerializedObject LoadSettings(string name)
        {
            var path = $"ProjectSettings/{name}.asset";
            var assets = AssetDatabase.LoadAllAssetsAtPath(path);
            if (assets.Length == 0)
                throw new InvalidOperationException($"Could not load {path}");
            return new SerializedObject(assets[0]);
        }

        private static void ConfigurePipeline()
        {
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (!pipeline)
            {
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
                if (!renderer)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, RendererPath);
                }
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            GraphicsSettings.defaultRenderPipeline = pipeline;
            QualitySettings.renderPipeline = pipeline;
        }
    }
}
