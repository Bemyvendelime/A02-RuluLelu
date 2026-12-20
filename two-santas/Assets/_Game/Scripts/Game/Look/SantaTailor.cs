using System.Collections.Generic;
using UnityEngine;

namespace TwoSantas.Game
{
    // Each FBX contains one mesh per moving joint in its own pivot space.
    // Only bind the renderers. Physics, weight and posing live on the existing rig.
    internal sealed class SantaTailor
    {
        readonly Dictionary<string, Mesh> pieces = new Dictionary<string, Mesh>();
        readonly Material wool;

        internal SantaTailor(Palette palette, bool red)
        {
            var pattern = Resources.Load<GameObject>(red ? "Tailor/Cranberry" : "Tailor/Spruce");
            foreach (var source in pattern.GetComponentsInChildren<MeshFilter>(true))
                pieces.Add(source.name, source.sharedMesh);
            wool = palette.Wool;
        }

        void Dress(Transform joint, string piece)
        {
            joint.gameObject.AddComponent<MeshFilter>().sharedMesh = pieces[piece];
            joint.gameObject.AddComponent<MeshRenderer>().sharedMaterial = wool;
        }

        Transform Attach(Transform parent, string piece, Vector3 offset)
        {
            var part = new GameObject(piece).transform;
            part.SetParent(parent, false);
            part.localPosition = offset;
            Dress(part, piece);
            return part;
        }

        internal void Coat(Transform suit) => Dress(suit, "Suit");
        internal Transform Collar(Transform suit) => Attach(suit, "Collar", Vector3.zero);
        internal Transform ScarfTail(Transform suit) => Attach(suit, "Tail", new Vector3(0, .30f, -.32f));
        internal void Cap(Transform hat) => Dress(hat, "Cap");

        internal Transform Face(Transform head, out Transform beard)
        {
            Dress(head, "Head");
            beard = Attach(head, "Beard", new Vector3(0, 0, .018f));
            return Attach(head, "Eyes", new Vector3(0, .029f, 0));
        }

        internal void Limb(Transform arm, Transform boot, int side)
        {
            Dress(arm, side < 0 ? "SleeveL" : "SleeveR");
            Dress(boot, side < 0 ? "BootL" : "BootR");
        }
    }
}
