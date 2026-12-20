using System;
using System.Linq;
using TwoSantas.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TwoSantas.EditorTools
{
    // The vendor scene and the player's copy both live with the locally installed package.
    public static class IslandScene
    {
        const string Folder = "Assets/LeartesStudios/Modern City/Scenes/";
        const string Source = Folder + "URP_ModernCity.unity";
        const string Playable = Folder + "TwoSantasEscape.unity";
        public const string Winter = "Assets/_Game/Main.unity";

        [MenuItem("Two Santas/Open Island City")]
        public static void Open()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            string path = Prepare();
            if (path == Winter)
            {
                Debug.LogWarning("Import URP_ModernIslandCity.unitypackage first.");
                return;
            }
            EditorSceneManager.OpenScene(path);
        }

        // Generate once. Building again must not overwrite level edits or the original demo.
        public static string Prepare()
        {
            if (!AssetDatabase.LoadAssetAtPath<SceneAsset>(Source)) return Winter;
            // The water graph samples scene depth and colour. Enable both for editor play and builds.
            if (!(GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset))
                ProjectSetup.ConfigurePipeline();
            var pipeline = (UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline;
            if (!pipeline.supportsCameraDepthTexture || !pipeline.supportsCameraOpaqueTexture)
            {
                pipeline.supportsCameraDepthTexture = true;
                pipeline.supportsCameraOpaqueTexture = true;
                EditorUtility.SetDirty(pipeline);
                AssetDatabase.SaveAssetIfDirty(pipeline);
            }
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Playable)) return Playable;
            if (!AssetDatabase.CopyAsset(Source, Playable))
                throw new InvalidOperationException("Cannot copy Modern Island City scene");
            var scene = EditorSceneManager.OpenScene(Playable, OpenSceneMode.Additive);
            bool saved = false;
            try
            {
                var roots = scene.GetRootGameObjects();
                var meshes = roots.Single(go => go.name == "Meshes").transform;
                roots.Single(go => go.name == "General Settings").SetActive(false);

                // Align the avenue between the park and the hotel before Unity batches the buildings.
                const float scale = 1.65f;
                var pivot = new Vector3(-35.8f, -12.21f, 10.02373f);
                var facing = Quaternion.Euler(0, -90, 0);
                meshes.position = facing * (meshes.position - pivot) * scale;
                meshes.rotation = facing * meshes.rotation;
                meshes.localScale *= scale;
                var host = new GameObject("Two Santas");
                SceneManager.MoveGameObjectToScene(host, scene);
                var game = host.AddComponent<GameRoot>();
                game.playCourse = game.islandCity = true;
                PrepareStreet(meshes, game);
                saved = EditorSceneManager.SaveScene(scene);
                if (!saved) throw new InvalidOperationException("Cannot save " + Playable);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
                if (!saved) AssetDatabase.DeleteAsset(Playable);
            }
            return Playable;
        }

        static void PrepareStreet(Transform meshes, GameRoot game)
        {
            var barriers = new System.Collections.Generic.List<GameObject>();
            foreach (var renderer in meshes.GetComponentsInChildren<MeshRenderer>())
            {
                var obj = renderer.gameObject;
                if (obj.name == "Sea")
                {
                    // The demo has a walkable plane spanning the entire sea.
                    obj.GetComponent<MeshCollider>().enabled = false;
                    continue;
                }
                // An arm-wide box on a traffic light blocks the empty pavement below it.
                if (obj.name == "SM_Ground" || obj.name == "SM_TrafficLight" || obj.name.StartsWith("SM_TrafficLight ("))
                {
                    var box = obj.GetComponent<BoxCollider>();
                    box.enabled = false;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(box);
                    obj.AddComponent<MeshCollider>().sharedMesh = obj.GetComponent<MeshFilter>().sharedMesh;
                    continue;
                }

                var at = renderer.bounds.center;
                // Drop only the raised kerb on the pedestrian crossing leading to the park gate.
                if (obj.name.StartsWith("SM_RoadRamp") && Mathf.Abs(at.x) < 1 && Mathf.Abs(at.z - 5.22f) < 1)
                {
                    var t = obj.transform;
                    var scale = t.localScale;
                    scale.y *= .18f;
                    t.localScale = scale;
                    PrefabUtility.RecordPrefabInstancePropertyModifications(t);
                }

                // Keep the manufacturer's gate and reuse the two barricades on the descent.
                if (obj.name.StartsWith("SM_BarrierGatePart")) game.bridgeArm = obj;
                if (obj.name.StartsWith("SM_TrafficBarrier") && at.z > 105 && at.x < -50)
                {
                    GameObjectUtility.SetStaticEditorFlags(obj, 0);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                    barriers.Add(obj);
                }
            }
            if (barriers.Count != 2 || !game.bridgeArm)
                throw new InvalidOperationException("The island bridge props could not be located.");
            game.barriers = barriers.ToArray();
        }
    }
}
