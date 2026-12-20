#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.SceneManagement;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    // Fill the three spare entrances with the same static fence prefabs as the
    // surrounding park. Leave the artist's scene and prefab instances untouched.
    [BuildCallbackVersion(1)]
    internal sealed class CityParkBake : IProcessSceneWithReport
    {
        const string Prefabs="Assets/LeartesStudios/Modern City/Art/Prefabs/General/";
        const string RootName="Park perimeter infill";
        public int callbackOrder=>-10002;
        public void OnProcessScene(Scene scene,UnityEditor.Build.Reporting.BuildReport report)
        {
            foreach(var root in scene.GetRootGameObjects())
                if(root.TryGetComponent<GameRoot>(out var game)&&game.islandCity)Fill(game);
        }

        internal static void Fill(GameRoot game)
        {
            if(game.transform.Find(RootName))return;
            var panel=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"SM_FenceStraight01.prefab");
            var post=AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs+"SM_FenceVertical.prefab");
            if(!panel||!post)throw new BuildFailedException("The island's two park fence prefabs are missing.");
            var root=new GameObject(RootName).transform;
            root.SetParent(game.transform,false);
            void Fit(GameObject prefab,float x,float z,float yaw)
            {
                var part=Object.Instantiate(prefab,root,false).transform;
                part.localScale=V.one*1.65f;
                part.SetPositionAndRotation(new V(x,-.166f,z),Quaternion.Euler(0,yaw,0));
            }

            Fit(panel,9.615f,21.643f,270);    // west, beside the plaza
            Fit(panel,26.025f,-14.908f,180);   // south
            Fit(panel,43.546f,6.793f,270);     // double opening on the east path
            Fit(post,43.372f,9.268f,180);
            Fit(panel,43.546f,11.743f,270);
        }
    }
}
#endif
