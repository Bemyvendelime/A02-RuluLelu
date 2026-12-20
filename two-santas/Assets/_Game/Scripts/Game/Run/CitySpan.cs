using UnityEngine;
using static TwoSantas.Game.CityRoute;
using V=UnityEngine.Vector3;
#if UNITY_EDITOR
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEngine.SceneManagement;
#endif

namespace TwoSantas.Game
{
    public sealed partial class SnowRun
    {
        internal const string SpanName="Breakaway bridge deck";
        internal const float SpanLength=9f;
        Transform fallingSpan,rescueDeck,fractureFaces;
        // Opposing teeth share the same X knots. The sum of their depths
        // never exceeds one metre, including on the sloped segments.
        internal static readonly float[] FractureX={
            -6.3f,-5.37f,-4.95f,-4.455f,-3.96f,-3.34f,-2.21f,-1.6f,-.75f,-.16f,
             .86f,1.44f,2.25f,3.41f,3.96f,4.455f,4.95f,5.57f,6.3f};
        static readonly float[] NearTooth={
            .28f,.69f,.09f,.78f,.14f,.72f,.18f,.89f,.16f,.56f,
            .04f,.81f,.14f,.69f,.18f,.88f,.17f,.74f,.08f};
        static readonly float[] FarTooth={
            .71f,.15f,.87f,.12f,.73f,.08f,.82f,.09f,.61f,.18f,
            .9f,.18f,.76f,.15f,.81f,.06f,.72f,.14f,.82f};
        internal static float FractureZ(float across,bool far)
        {
            int i=1;
            while(i<FractureX.Length-1&&across>FractureX[i])i++;
            float t=Mathf.InverseLerp(FractureX[i-1],FractureX[i],across);
            var depth=far?FarTooth:NearTooth;
            float d=Mathf.Lerp(depth[i-1],depth[i],t);
            return far?SpanLength-d:d;
        }

        void BuildFractures()
        {
            fractureFaces=Fixture("Torn bridge faces",Breach);
            fractureFaces.rotation=Quaternion.LookRotation(Forward);
            var asphalt=new Fragments();var core=new Fragments();var gravel=new Fragments();
            var baseLayer=new Fragments();var curb=new Fragments();var rail=new Fragments();
            for(int side=0;side<2;side++)
            for(int i=2;i<FractureX.Length-3;i++)
            {
                float a=FractureX[i],b=FractureX[i+1];
                V p=new V(a,0,FractureZ(a,side==1)),q=new V(b,0,FractureZ(b,side==1));
                var rot=Quaternion.LookRotation(V.Cross(q-p,V.up));
                var mid=(p+q)*.5f;
                void Bed(Fragments layer,float floor,float top)
                {
                    V level=V.up*((top+floor)*.5f);
                    V lap=(q-p).normalized*.0045f;
                    layer.Beam(p+level-lap,q+level+lap,.029f,top-floor);
                }
                float seam=-.11f-(i*7+side)%5*.015f;
                Bed(asphalt,seam,-.003f);
                Bed((i+side)%3==0?gravel:core,-.57f,seam);
                Bed(baseLayer,-.7f,-.57f);
                if(Mathf.Abs(mid.x)>3.96f)Bed(curb,0,.395f);
                if(Mathf.Abs(mid.x)>4.455f)Bed(rail,.395f,.79f);
                for(int j=0;j<3;j++)
                {
                    V at=V.Lerp(p,q,.18f+.32f*j)+V.down*(.245f+((i*5+j*3+side)%7)*.038f);
                    V axis=rot*Quaternion.Euler(i*17,j*26,i*46+j*22)*V.right*(.045f+j*.018f);
                    (j==1?curb:gravel).Beam(at-axis,at+axis,.085f,.105f);
                }
            }
            asphalt.Install(this,fractureFaces,"Asphalt",new Color32(63,56,55,255));
            core.Install(this,fractureFaces,"Concrete",new Color32(136,130,123,255));
            gravel.Install(this,fractureFaces,"Aggregate",new Color32(99,96,95,255));
            baseLayer.Install(this,fractureFaces,"Substrate",Gunmetal);
            curb.Install(this,fractureFaces,"Kerb stone",Steel);
            rail.Install(this,fractureFaces,"Railing",new Color32(154,56,41,255));
        }
        MeshCollider spanFloor;
        BoxCollider rescueFloor;

        void BuildSpan()
        {
#if UNITY_EDITOR
            // Play in Editor can start directly from an existing editable scene.
            if(!transform.Find(SpanName))CitySpanBake.Split(GetComponent<GameRoot>());
#endif
            fallingSpan=transform.Find(SpanName);
            spanFloor=fallingSpan.GetComponent<MeshCollider>();
            BuildFractures();

            // The spare deck slides out of a cassette under the far lip, then
            // lifts flush with the asphalt so the downhill roll has no step.
            rescueDeck=Fixture("Emergency bridge",Breach+Forward*SpanLength);
            rescueDeck.rotation=fractureFaces.rotation;
            rescueFloor=rescueDeck.gameObject.AddComponent<BoxCollider>();
            Bar(rescueDeck,Iron,new V(0,-.23f,0),new V(9.86f,.42f,SpanLength));
            Bar(rescueDeck,Gunmetal,new V(0,-.035f,0),new V(8.84f,.07f,SpanLength));
            for(int i=-4;i<=4;i++)
                Bar(rescueDeck,Steel,new V(0,.001f,i),new V(8.8f,.008f,.037f));
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*4.13f;
                Bar(rescueDeck,Brass,new V(x,-.018f,0),new V(.53f,.054f,SpanLength));
                Bar(rescueDeck,Steel,new V(side*4.66f,-.035f,0),new V(.53f,.07f,SpanLength));
                for(int i=-5;i<=5;i++)
                    Bar(rescueDeck,Iron,new V(x,.012f,i*.78f),new V(.54f,.012f,.31f))
                        .localRotation=Quaternion.Euler(0,side*24,0);
                Bar(rescueDeck,Enamel,new V(side*.17f,.007f,0),new V(.12f,.01f,SpanLength));
            }
            SetSpan(0,0);
        }

        void SetSpan(float fall,float extend)
        {
            fall=Mathf.Clamp01(fall);
            fractureFaces.gameObject.SetActive(fall>0);
            spanFloor.enabled=fall<=0;
            fallingSpan.gameObject.SetActive(fall<1);
            float drop=fall*fall;
            fallingSpan.SetPositionAndRotation(Breach+Forward*(SpanLength*.5f)+V.down*(14f*drop),
                Quaternion.LookRotation(Forward)*Quaternion.Euler(37*drop,0,-12*drop));
            rescueDeck.gameObject.SetActive(extend>0);
            if(extend<=0)return;
            float exposed=SpanLength*Mathf.SmoothStep(0,1,extend/.85f);
            float rise=Mathf.SmoothStep(0,1,(extend-.85f)/.15f);
            rescueDeck.position=Breach+Forward*(1.5f*SpanLength-exposed)+V.up*(.022f-.60f*(1-rise));
            rescueFloor.size=new V(9.86f,.45f,Mathf.Max(.001f,exposed));
            rescueFloor.center=new V(0,-.225f-.022f*rise,(exposed-SpanLength)*.5f);
        }
    }

#if UNITY_EDITOR
    // Bake only the transient build scene. The original imported mesh is
    // non-readable in a player and the city is statically batched on export.
    [UnityEditor.Build.BuildCallbackVersion(3)]
    internal sealed class CitySpanBake : UnityEditor.Build.IProcessSceneWithReport
    {
        public int callbackOrder=>-10000;
        public void OnProcessScene(Scene scene,UnityEditor.Build.Reporting.BuildReport report)
        {
            foreach(var root in scene.GetRootGameObjects())
                if(root.TryGetComponent<GameRoot>(out var host)&&host.islandCity)Split(host);
        }

        internal static void Split(GameRoot host)
        {
            if(host.transform.Find(SnowRun.SpanName))return;
            foreach(var root in host.gameObject.scene.GetRootGameObjects())
            foreach(var source in root.GetComponentsInChildren<MeshFilter>())
            {
                if(source.name!="SM_Bridge"||!source.TryGetComponent<MeshCollider>(out var road))continue;
                var center=Breach+Forward*(SnowRun.SpanLength*.5f);
                var orientation=Quaternion.LookRotation(Forward);
                var toDeck=Matrix4x4.TRS(center,orientation,V.one).inverse*source.transform.localToWorldMatrix;
                // The renderer can already reference a world-space static batch.
                // Its collider keeps the original local-space FBX mesh.
                Cut(road.sharedMesh,toDeck,out var fixedMesh,out var breakaway);
                var renderer=source.GetComponent<MeshRenderer>();
                renderer.enabled=false;
                road.enabled=false;
                void Install(string name,Mesh mesh)
                {
                    var part=new GameObject(name);
                    part.transform.SetParent(host.transform,false);
                    part.transform.SetPositionAndRotation(center,orientation);
                    part.AddComponent<MeshFilter>().sharedMesh=mesh;
                    part.AddComponent<MeshRenderer>().sharedMaterial=renderer.sharedMaterial;
                    part.AddComponent<MeshCollider>().sharedMesh=mesh;
                }
                Install("Island bridge and arches",fixedMesh);
                Install(SnowRun.SpanName,breakaway);
                return;
            }
            throw new UnityEditor.Build.BuildFailedException("Missing island bridge mesh and collider.");
        }

        struct Point
        {
            public V p,n;
            public Vector2 uv;
            public static Point Intersect(Point a,Point b,float t)
            {
                return new Point{p=V.Lerp(a.p,b.p,t),n=V.Lerp(a.n,b.n,t).normalized,uv=Vector2.Lerp(a.uv,b.uv,t)};
            }
        }

        sealed class Piece
        {
            readonly List<V> vertices=new(),normals=new();
            readonly List<Vector2> uv=new();
            readonly List<int> indices=new();
            public void Add(List<Point> polygon)
            {
                if(polygon.Count<3)return;
                int first=vertices.Count;
                foreach(var v in polygon){vertices.Add(v.p);normals.Add(v.n);uv.Add(v.uv);}
                for(int i=2;i<polygon.Count;i++)
                {
                    indices.Add(first);indices.Add(first+i-1);indices.Add(first+i);
                }
            }
            public Mesh Finish(string name)
            {
                if(indices.Count==0)throw new UnityEditor.Build.BuildFailedException("Empty bridge section "+name);
                var mesh=new Mesh{name=name};
                mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);
                mesh.SetTriangles(indices,0);
                mesh.RecalculateTangents();
                return mesh;
            }
        }

        static void Divide(List<Point> input,float x,List<Point> before,List<Point> after,int edge=-1)
        {
            before.Clear();after.Clear();
            if(input.Count==0)return;
            float Height(Point point)=>edge<0?point.p.x-x:
                point.p.z+SnowRun.SpanLength*.5f-SnowRun.FractureZ(point.p.x,edge==1);
            var a=input[input.Count-1];
            float da=Height(a);
            foreach(var b in input)
            {
                float db=Height(b);
                if(da*db<0)
                {
                    var cut=Point.Intersect(a,b,da/(da-db));
                    before.Add(cut);after.Add(cut);
                }
                if(db<=0)before.Add(b);
                if(db>=0)after.Add(b);
                a=b;
                da=db;
            }
        }

        static void Cut(Mesh source,Matrix4x4 toDeck,out Mesh fixedMesh,out Mesh breakaway)
        {
            using var data=MeshUtility.AcquireReadOnlyMeshData(source);
            var mesh=data[0];
            using var vertices=new NativeArray<V>(mesh.vertexCount,Allocator.Temp);
            using var normals=new NativeArray<V>(mesh.vertexCount,Allocator.Temp);
            using var uv=new NativeArray<Vector2>(mesh.vertexCount,Allocator.Temp);
            using var indices=new NativeArray<int>(mesh.GetSubMesh(0).indexCount,Allocator.Temp);
            mesh.GetVertices(vertices);mesh.GetNormals(normals);mesh.GetUVs(0,uv);mesh.GetIndices(indices,0);
            var points=new Point[mesh.vertexCount];
            for(int i=0;i<points.Length;i++)
                points[i]=new Point{p=toDeck.MultiplyPoint3x4(vertices[i]),n=toDeck.MultiplyVector(normals[i]).normalized,uv=uv[i]};
            var stable=new Piece();var falling=new Piece();
            var triangle=new List<Point>(3);var left=new List<Point>(5);var right=new List<Point>(5);
            var middle=new List<Point>(5);var rest=new List<Point>(5);
            var strip=new List<Point>(6);var tail=new List<Point>(6);
            const float half=SnowRun.SpanLength*.5f;
            for(int i=0;i<indices.Length;i+=3)
            {
                triangle.Clear();
                for(int k=0;k<3;k++)triangle.Add(points[indices[i+k]]);
                // Leave the tall red arch and its overhead crosspieces intact.
                if(triangle[0].p.y>2&&triangle[1].p.y>2&&triangle[2].p.y>2)
                {
                    stable.Add(triangle);continue;
                }
                float lo=Mathf.Min(triangle[0].p.z,Mathf.Min(triangle[1].p.z,triangle[2].p.z));
                float hi=Mathf.Max(triangle[0].p.z,Mathf.Max(triangle[1].p.z,triangle[2].p.z));
                if(hi< -half||lo>half){stable.Add(triangle);continue;}
                if(lo> -half+1&&hi<half-1){falling.Add(triangle);continue;}
                // Clip into X strips first so each cut follows a single straight
                // segment even on the widest triangles of the original road.
                for(int j=1;j<SnowRun.FractureX.Length&&triangle.Count>0;j++)
                {
                    Divide(triangle,SnowRun.FractureX[j],strip,tail);
                    if(strip.Count>=3)
                    {
                        Divide(strip,0,left,rest,0);
                        Divide(rest,0,middle,right,1);
                        stable.Add(left);stable.Add(right);falling.Add(middle);
                    }
                    (triangle,tail)=(tail,triangle);
                }
            }
            fixedMesh=stable.Finish("Bridge approaches");
            breakaway=falling.Finish("Bridge span");
        }
    }
#endif
}
