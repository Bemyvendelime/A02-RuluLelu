using System.Collections;
using UnityEngine;

namespace TwoSantas.Game
{
    public sealed partial class SantaVisual
    {
        private Transform bun;
        private float sentAt = -5, tasted = -5, tasteAt;
        private Vector3 Heart => bun ? bun.position : santa.Center;
        private float CrumbBounce()
        {
            float eat = Time.time - tasted;
            float give = Time.time - sentAt;
            float puff = eat < .62f ? .28f * Mathf.Sin(22 * eat) * Mathf.Exp(-5.7f * eat) : 0;
            return puff - (give < .38f ? .12f * Mathf.Sin(give * Mathf.PI / .38f) : 0);
        }
        private void PlaceBun(float slim, float full, float roll)
        {
            bun.position = suit.TransformPoint(0,-.065f-.043f*full,.472f-.14f*slim+.354f*full);
            bun.rotation = suit.rotation;
            // Anchor only. The fitted jacket and buckle are always visible.
        }

        internal Transform BreadPiece(Transform parent)
        {
            var piece = new GameObject("Jam heart").transform;
            piece.SetParent(parent,false);
            piece.gameObject.AddComponent<MeshFilter>().sharedMesh = Resources.Load<Mesh>("Atelier/Brioche");
            piece.gameObject.AddComponent<MeshRenderer>().sharedMaterial = fabric;
            return piece;
        }
        internal void ReleaseBread()
        {
            sentAt = Time.time;
            Swing();
            StartCoroutine(Crumbs(Heart));
        }
        internal void ReceiveBread()
        {
            tasted = Time.time;
            StartCoroutine(Crumbs(Heart));
        }
        internal void PassBread(SantaVisual friend)
        {
            if (!friend) return;
            ReleaseBread();
            // Ownership transfers in MassPool. These objects never carry gameplay state or collisions.
            friend.tasteAt = Time.time + .58f;
            StartCoroutine(Fly(friend));
        }
        private IEnumerator Fly(SantaVisual friend)
        {
            var piece = BreadPiece(transform);
            Vector3 start = Heart;
            var from = bun.rotation;
            float lift = Mathf.Min(2.5f, .82f + Vector3.Distance(start,friend.Heart) * .15f);
            for(float age=0;age<.58f && friend;age+=Time.deltaTime)
            {
                float t=age/.58f;
                float arc=4*t*(1-t);
                piece.position = Vector3.Lerp(start,friend.Heart,Mathf.SmoothStep(0,1,t))
                    + Vector3.up*(arc*lift) + santa.Facing*(.18f*arc);
                piece.rotation = Quaternion.Slerp(from,friend.bun.rotation,t) * Quaternion.Euler(11*arc,360*t,17*arc);
                piece.localScale = Vector3.one * (1+.55f*arc) * (1-Mathf.SmoothStep(0,1,(t-.87f)/.13f));
                yield return null;
            }
            Destroy(piece.gameObject);
            if (friend) friend.ReceiveBread();
        }
        private IEnumerator Crumbs(Vector3 center)
        {
            var bits = new Transform[8];
            for(int i=0;i<bits.Length;i++)
            {
                bits[i]=art.Part(transform,"Sugar crumb",i%3==0?art.Star:art.Cube,
                    i%3==0?Palette.Snow:Palette.Gold,Vector3.zero,Vector3.one*.001f);
                bits[i].GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            for(float age=0;age<.4f;age+=Time.deltaTime)
            {
                float t=age/.4f;
                for(int i=0;i<bits.Length;i++)
                {
                    var dir = new Vector3(Mathf.Sin(i*2.4f),.62f+.18f*(i%3),Mathf.Cos(i*2.4f));
                    bits[i].position = center + dir * (.08f + t*.49f) - Vector3.up*t*t*.46f;
                    bits[i].localScale = Vector3.one*(i%3==0?.09f:.048f)*(1-t);
                    bits[i].rotation = Quaternion.Euler(140*t, i*61, 300*t);
                }
                yield return null;
            }
            foreach(var b in bits) if(b)Destroy(b.gameObject);
        }
    }
}
