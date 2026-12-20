#if UNITY_EDITOR
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.SceneManagement;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;

namespace TwoSantas.Game
{
    // Only the transient build scene and the running editor scene get new meshes.
    [BuildCallbackVersion(1)]
    internal sealed class CityBurrowBake : IProcessSceneWithReport
    {
        public int callbackOrder=>-10001;
        public void OnProcessScene(Scene scene,UnityEditor.Build.Reporting.BuildReport report)
        {
            foreach(var root in scene.GetRootGameObjects())
                if(root.TryGetComponent<GameRoot>(out var host)&&host.islandCity)Cut(host);
        }

        internal static void Cut(GameRoot host)
        {
            int layers=0;
            foreach(var root in host.gameObject.scene.GetRootGameObjects())
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                if(filter.name!="SM_ParkRoad"&&filter.name!="SM_Ground"&&filter.name!="Sea")continue;
                // The collider retains the original local-space mesh even when
                // the renderer already points to a world-space static batch.
                if(!filter.TryGetComponent<MeshCollider>(out var collider)||!collider.sharedMesh)
                    throw new BuildFailedException("Missing burrow source mesh on "+filter.name);
                layers++;
                string label=filter.name+" with fountain opening";
                if(collider.sharedMesh.name==label)continue;
                var mesh=Clip(collider.sharedMesh,filter.transform.localToWorldMatrix,label);
                var renderer=filter.GetComponent<MeshRenderer>();
                if(renderer.isPartOfStaticBatch)
                {
                    var part=new GameObject(label){layer=filter.gameObject.layer};
                    part.transform.SetParent(filter.transform,false);
                    part.AddComponent<MeshFilter>().sharedMesh=mesh;
                    part.AddComponent<MeshRenderer>().sharedMaterials=renderer.sharedMaterials;
                    renderer.enabled=false;
                }
                else filter.sharedMesh=mesh;
                // Preserve the disabled sea collider and the original street physics.
                collider.sharedMesh=mesh;
            }
            if(layers!=3)throw new BuildFailedException("Expected park road, ground and sea at the fountain.");
        }

        static Mesh Clip(Mesh source,Matrix4x4 toWorld,string label)
        {
            using var data=MeshUtility.AcquireReadOnlyMeshData(source);
            var input=data[0];
            if(input.subMeshCount!=1||input.GetSubMesh(0).topology!=MeshTopology.Triangles)
                throw new BuildFailedException("Unexpected surface topology on "+source.name);
            using var positions=new NativeArray<V>(input.vertexCount,Allocator.Temp);
            using var normals=new NativeArray<V>(input.vertexCount,Allocator.Temp);
            using var uv=new NativeArray<Vector2>(input.vertexCount,Allocator.Temp);
            using var indices=new NativeArray<int>(input.GetSubMesh(0).indexCount,Allocator.Temp);
            input.GetVertices(positions);input.GetNormals(normals);input.GetUVs(0,uv);input.GetIndices(indices,0);
            var points=new List<V>(positions.ToArray());
            var shading=new List<V>(normals.ToArray());
            var texture=new List<Vector2>(uv.ToArray());
            var triangles=new List<int>(indices.Length);
            var relative=new List<V>(points.Count);
            foreach(var p in points)relative.Add(toWorld.MultiplyPoint3x4(p)-Burrow);

            // Keep all original vertices in object space, including the water
            // shader's UVs. Only the four clipping planes use world metres.
            int Outside(V p)=>(p.x<=-BurrowX?1:0)|(p.x>=BurrowX?2:0)|
                (p.z<=-BurrowZ?4:0)|(p.z>=BurrowZ?8:0)|(p.y> .12f?16:0)|(p.y< -1.1f?32:0);
            float Distance(int index,int side)
            {
                V p=relative[index];
                return side switch{0=>BurrowX+p.x,1=>BurrowX-p.x,2=>BurrowZ+p.z,_=>BurrowZ-p.z};
            }
            var crossings=new Dictionary<(int,int,int),int>();
            int Crossing(int a,int b,int side,float t)
            {
                var key=(Mathf.Min(a,b),Mathf.Max(a,b),side);
                if(crossings.TryGetValue(key,out int cached))return cached;
                int index=points.Count;
                points.Add(V.Lerp(points[a],points[b],t));
                shading.Add(V.Lerp(shading[a],shading[b],t).normalized);
                texture.Add(Vector2.Lerp(texture[a],texture[b],t));
                relative.Add(V.Lerp(relative[a],relative[b],t));
                crossings.Add(key,index);
                return index;
            }

            var polygon=new List<int>(7);
            var inside=new List<int>(7);
            var outside=new List<int>(7);
            int removed=0;
            for(int i=0;i<indices.Length;i+=3)
            {
                int x=indices[i],y=indices[i+1],z=indices[i+2];
                if((Outside(relative[x])&Outside(relative[y])&Outside(relative[z]))!=0)
                {
                    triangles.Add(x);triangles.Add(y);triangles.Add(z);
                    continue;
                }
                // Split even if all three vertices lie outside. One triangle
                // on the sea plane can contain the entire opening.
                polygon.Clear();polygon.Add(x);polygon.Add(y);polygon.Add(z);
                for(int side=0;side<4&&polygon.Count>=3;side++)
                {
                    inside.Clear();outside.Clear();
                    int a=polygon[polygon.Count-1];
                    float da=Distance(a,side);
                    foreach(int b in polygon)
                    {
                        float db=Distance(b,side);
                        if(da*db<0)
                        {
                            int hit=Crossing(a,b,side,da/(da-db));
                            inside.Add(hit);outside.Add(hit);
                        }
                        if(db<=0)outside.Add(b);
                        if(db>=0)inside.Add(b);
                        a=b;da=db;
                    }
                    for(int j=2;j<outside.Count;j++)
                    {
                        triangles.Add(outside[0]);triangles.Add(outside[j-1]);triangles.Add(outside[j]);
                    }
                    (polygon,inside)=(inside,polygon);
                }
                if(polygon.Count>=3)removed++;
            }
            if(removed==0)throw new BuildFailedException("No fountain opening in "+source.name);
            var mesh=new Mesh{name=label,indexFormat=source.indexFormat};
            mesh.SetVertices(points);mesh.SetNormals(shading);mesh.SetUVs(0,texture);
            mesh.SetTriangles(triangles,0);
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}
#endif
