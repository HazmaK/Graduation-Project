using NUnit.Framework;
using UnityEngine;

namespace RetroFPS.Combat
{
    /// <summary>Checks CPU masks, texture settings and pooled surface stamps.</summary>
    public sealed class BloodVfxAndDecalTests
    {
        private GameObject _root;
        private Texture2D _atlas;
        private Texture2D _decal;
        private Random.State _randomState;

        /// <summary>Preserves the gameplay random stream across stamp tests.</summary>
        [SetUp]
        public void SetUp() => _randomState = Random.state;

        /// <summary>Releases native resources even when an assertion fails.</summary>
        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            if (_atlas != null) Object.DestroyImmediate(_atlas);
            if (_decal != null) Object.DestroyImmediate(_decal);
            Random.state = _randomState;
        }

        /// <summary>Every tile must contain a distinct, hard-edged silhouette.</summary>
        [Test]
        public void AtlasHasEightBinarySprites()
        {
            Color32[] pixels = PixelBloodTextureGenerator.BuildParticleAtlasPixels();
            Assert.That(pixels.Length, Is.EqualTo(32 * 16));
            var masks = new System.Collections.Generic.HashSet<ulong>();
            for (int tile = 0; tile < 8; tile++)
            {
                ulong mask = 0;
                for (int i = 0; i < 64; i++)
                {
                    int x = tile % 4 * 8 + i % 8;
                    int y = tile / 4 * 8 + i / 8;
                    byte a = pixels[y * 32 + x].a;
                    Assert.That(a == 0 || a == 255);
                    if (a == 255) mask |= 1UL << i;
                }
                Assert.That(mask, Is.Not.Zero);
                Assert.That(masks.Add(mask));
            }
        }

        /// <summary>Verifies the 4x1 pixel ember/ash atlas has distinct hard-edged silhouettes.</summary>
        [Test]
        public void EmberAtlasHasFourBinarySprites()
        {
            Color32[] pixels = PixelBloodTextureGenerator.BuildEmberAtlasPixels();
            Assert.That(pixels.Length, Is.EqualTo(32 * 8));
            var masks = new System.Collections.Generic.HashSet<ulong>();
            for (int tile = 0; tile < 4; tile++)
            {
                ulong mask = 0;
                for (int i = 0; i < 64; i++)
                {
                    int x = tile * 8 + i % 8;
                    int y = i / 8;
                    byte a = pixels[y * 32 + x].a;
                    Assert.That(a == 0 || a == 255);
                    if (a == 255) mask |= 1UL << i;
                }
                Assert.That(mask, Is.Not.Zero);
                Assert.That(masks.Add(mask));
            }
        }

        /// <summary>Each seeded variant must reproduce its shape and vary with the variant index.</summary>
        [Test]
        public void DecalsHaveBinaryCoverageAndDistinctVariants([Values] BloodDecalType type)
        {
            Color32[] first = PixelBloodTextureGenerator.BuildDecalPixels(type, 0, 123);
            Color32[] second = PixelBloodTextureGenerator.BuildDecalPixels(type, 1, 123);
            CollectionAssert.AreEqual(first, PixelBloodTextureGenerator.BuildDecalPixels(type, 0, 123));
            CollectionAssert.AreNotEqual(first, second);
            foreach (Color32[] pixels in new[] { first, second })
            {
                Assert.That(pixels.Length, Is.EqualTo(1024));
                int opaque = 0, core = 0;
                foreach (Color32 pixel in pixels)
                {
                    Assert.That(pixel.a == 0 || pixel.a == 255);
                    if (pixel.a == 0) continue;
                    opaque++;
                    if (pixel.r == 173) core++;
                }
                Assert.That(opaque, Is.InRange(20, 650));
                Assert.That(core, Is.InRange(1, opaque - 1));
            }
        }

        /// <summary>Sampling cannot interpolate adjacent pixels or mip levels.</summary>
        [Test]
        public void TexturesUsePointClamp()
        {
            _atlas = PixelBloodTextureGenerator.CreateParticleAtlas();
            _decal = PixelBloodTextureGenerator.CreateDecalTexture(BloodDecalType.Pool, 0, 123);
            foreach (Texture2D texture in new[] { _atlas, _decal })
            {
                Assert.That(texture.filterMode, Is.EqualTo(FilterMode.Point));
                Assert.That(texture.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
                Assert.That(texture.mipmapCount, Is.EqualTo(1));
                Assert.That(texture.hideFlags, Is.EqualTo(HideFlags.HideAndDontSave));
            }
        }

        private BloodDecalManager CreateManager()
        {
            _root = new GameObject("Blood test");
            var manager = _root.AddComponent<BloodDecalManager>();
            if (_root.transform.childCount == 0) _root.SendMessage("Awake");
            return manager;
        }

        /// <summary>Checks every offset, the sixteen-slot reset and overwrite after wrap.</summary>
        [Test]
        public void RingWrapsAndOffsetsAlongSurfaceNormal()
        {
            BloodDecalManager manager = CreateManager();
            Assert.That(manager.MaxDecals, Is.EqualTo(256));
            Transform pool = _root.transform.GetChild(0);
            Assert.That(pool.childCount, Is.EqualTo(256));
            for (int i = 0; i <= 256; i++)
            {
                Vector3 normal = i == 256 ? Vector3.right : Vector3.up;
                manager.StampDecal(Vector3.zero, normal, BloodDecalType.Pool);
                Assert.That(manager.CurrentIndex, Is.EqualTo((i + 1) % 256));
                Vector3 expected = normal * (0.003f + (i % 16) * 0.0004f);
                Assert.That(Vector3.Distance(pool.GetChild(i % 256).position, expected), Is.LessThan(1e-6f));
            }
        }

        /// <summary>Invalid normals consume no slots and both surfaces share one frame budget.</summary>
        [Test]
        public void DropletsShareFrameLimitAndRejectCeilings()
        {
            BloodDecalManager manager = CreateManager();
            Assert.That(manager.MaxParticleDecalsPerFrame, Is.EqualTo(8));
            Assert.IsFalse(manager.TryStampParticleDroplet(Vector3.zero, Vector3.down));
            Assert.IsFalse(manager.TryStampParticleDroplet(Vector3.zero, new Vector3(.8f, .4f, 0f).normalized));
            for (int i = 0; i < 8; i++)
                Assert.IsTrue(manager.TryStampParticleDroplet(Vector3.zero, i % 2 == 0 ? Vector3.up : Vector3.forward));
            Assert.IsFalse(manager.TryStampParticleDroplet(Vector3.zero, Vector3.up));
            Assert.That(manager.CurrentIndex, Is.EqualTo(8));
        }
    }
}
