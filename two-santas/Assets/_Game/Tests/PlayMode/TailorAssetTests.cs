using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace TwoSantas.Tests.Play
{
    public sealed class TailorAssetTests
    {
        [TestCase("Cranberry")]
        [TestCase("Spruce")]
        public void CostumeMeshesFitTheAnimatedJoints(string costume)
        {
            var model = Resources.Load<GameObject>("Tailor/" + costume);
            Assert.That(model, Is.Not.Null);
            var parts = model.GetComponentsInChildren<MeshFilter>(true)
                .ToDictionary(filter => filter.name, filter => filter.sharedMesh);
            CollectionAssert.AreEquivalent(new[] {
                "Suit", "Collar", "Tail", "Head", "Beard", "Eyes", "Cap",
                "SleeveL", "SleeveR", "BootL", "BootR"
            }, parts.Keys);
            foreach (var part in parts)
            {
                Assert.That(part.Value, Is.Not.Null, part.Key);
                Assert.That(part.Value.HasVertexAttribute(VertexAttribute.TexCoord0), Is.True, part.Key);
            }

            // SantaVisual places each shared mesh at its joint in metres, facing +Z.
            Assert.That(parts["Suit"].bounds.size.x, Is.InRange(.85f, 1.2f));
            Assert.That(parts["Cap"].bounds.center.y, Is.Positive);
            Assert.That(parts["BootL"].bounds.min.y, Is.InRange(-.36f, -.25f));
            Assert.That(parts["Eyes"].bounds.min.z, Is.GreaterThan(.2f));
            Assert.That(parts["Tail"].bounds.center.z, Is.Negative);
        }

        [Test]
        public void WoolPaletteKeepsAdjacentColoursSeparate()
        {
            var palette = Resources.Load<Texture2D>("Tailor/Wool");
            Assert.That(palette, Is.Not.Null);
            Assert.That(palette.width, Is.EqualTo(256));
            Assert.That(palette.height, Is.EqualTo(64));
            Assert.That(palette.mipmapCount, Is.EqualTo(1));
        }
    }
}
