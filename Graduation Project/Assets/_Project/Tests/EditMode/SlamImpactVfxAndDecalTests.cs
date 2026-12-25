using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace RetroFPS.Combat
{
    /// <summary>Checks slam masks, pooled surface marks and the landing effects.</summary>
    public sealed class SlamImpactVfxAndDecalTests
    {
        private GameObject _root;
        private Texture2D _texture;
        private Random.State _state;
        private static readonly Vector3 Point = Vector3.up * 10000f;

        /// <summary>Preserves the gameplay random stream.</summary>
        [SetUp]
        public void SetUp()
        {
            _state = Random.state;
            _root = new GameObject("Slam_Test");
        }

        /// <summary>Releases only resources owned by this test.</summary>
        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
            if (_texture != null) Object.DestroyImmediate(_texture);
            Random.state = _state;
        }

        private T CreatePool<T>() where T : MonoBehaviour
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(_root.transform);
            T component = go.AddComponent<T>();
            if (go.transform.childCount == 0) go.SendMessage("Awake");
            return component;
        }

        /// <summary>Checks binary coverage and distinct nonempty rubble masks.</summary>
        [Test]
        public void StoneDebrisAtlasHasFourBinarySprites()
        {
            Color32[] pixels = PixelBloodTextureGenerator.BuildStoneDebrisAtlasPixels();
            Assert.That(pixels.Length, Is.EqualTo(256));
            var masks = new System.Collections.Generic.HashSet<ulong>();
            for (int tile = 0; tile < 4; tile++)
            {
                ulong mask = 0;
                for (int i = 0; i < 64; i++)
                {
                    byte alpha = pixels[i / 8 * 32 + tile * 8 + i % 8].a;
                    Assert.That(alpha == 0 || alpha == 255);
                    if (alpha != 0) mask |= 1UL << i;
                }
                Assert.That(mask, Is.Not.Zero);
                Assert.That(masks.Add(mask));
            }
        }

        /// <summary>Checks clear center, exterior and shading across the band.</summary>
        [Test]
        public void ShockwaveRingIsCrispHollowPixelBand()
        {
            Color32[] pixels = PixelBloodTextureGenerator.BuildShockwaveRingPixels();
            Assert.That(pixels.Length, Is.EqualTo(4096));
            for (int i = 0; i < pixels.Length; i++)
            {
                float distance = new Vector2(i % 64 - 31.5f, i / 64 - 31.5f).magnitude;
                Assert.That(pixels[i].a, Is.EqualTo(distance >= 21f && distance <= 29f ? 255 : 0));
            }
            Assert.That(pixels[32 * 64 + 54].r, Is.GreaterThan(pixels[32 * 64 + 59].r));
        }

        /// <summary>Checks sampling and the center of the fallback fracture.</summary>
        [Test]
        public void SlamCrackFallbackUsesPointClamp()
        {
            _texture = PixelBloodTextureGenerator.CreateSlamCrackFallbackTexture();
            Assert.That(_texture.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(_texture.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            Assert.That(_texture.hideFlags, Is.EqualTo(HideFlags.HideAndDontSave));
            Color32[] pixels = PixelBloodTextureGenerator.BuildSlamCrackFallbackPixels();
            Assert.That(pixels[32 * 64 + 32].a, Is.EqualTo(255));
            Assert.That(pixels[0].a, Is.Zero);
        }

        /// <summary>Checks the surface bias, scale and bounded slot reuse.</summary>
        [Test]
        public void SlamDecalRingWrapsOffsetsAndScalesWithIntensity()
        {
            var pool = CreatePool<SlamDecalManager>();
            Transform slots = pool.transform.GetChild(0);
            pool.StampCrack(Vector3.right * 10000f, Vector3.up, 3f, 0f);
            pool.StampCrack(Vector3.right * 10000f, Vector3.up, 3f, 1f);
            Assert.That(slots.GetChild(0).position.y, Is.EqualTo(0.0025f).Within(0.00001f));
            Assert.That(slots.GetChild(1).position.y, Is.EqualTo(0.0028f).Within(0.00001f));
            Assert.That(slots.GetChild(1).localScale.x, Is.GreaterThan(slots.GetChild(0).localScale.x));
            for (int i = 2; i <= pool.MaxDecals; i++) pool.StampCrack(Point, Vector3.up, 3f, 1f);
            Assert.That(pool.CurrentIndex, Is.EqualTo(1));
            Assert.That(pool.ActiveDecalCount, Is.EqualTo(pool.MaxDecals));
        }

        /// <summary>Advances the internal clock through flash, fade and expiry.</summary>
        [Test]
        public void SlamDecalLifetimeFadesAndDeactivates()
        {
            var pool = CreatePool<SlamDecalManager>();
            pool.StampCrack(Point, Vector3.up, 3f, 1f);
            var renderer = pool.GetComponentInChildren<MeshRenderer>();
            var block = new MaterialPropertyBlock();
            MethodInfo tick = typeof(SlamDecalManager).GetMethod("TickDecals", BindingFlags.Instance | BindingFlags.NonPublic);
            renderer.GetPropertyBlock(block);
            Color initial = block.GetColor("_BaseColor");
            tick.Invoke(pool, new object[] { pool.DecalLifetime - 2f });
            renderer.GetPropertyBlock(block);
            Color faded = block.GetColor("_BaseColor");
            Assert.That(faded.g, Is.GreaterThan(initial.g));
            Assert.That(faded.a, Is.EqualTo(0.47f).Within(0.01f));
            tick.Invoke(pool, new object[] { 2f });
            Assert.That(pool.ActiveDecalCount, Is.Zero);
            Assert.That(renderer.gameObject.activeSelf, Is.False);
        }

        /// <summary>Invalid contact normals must leave the ring untouched.</summary>
        [Test]
        public void SlamDecalRejectsInvalidNormal()
        {
            var pool = CreatePool<SlamDecalManager>();
            Assert.That(pool.StampCrack(Point, Vector3.zero, 3f, 1f), Is.False);
            Assert.That(pool.ActiveDecalCount, Is.Zero);
            Assert.That(pool.CurrentIndex, Is.Zero);
        }

        /// <summary>Exercises the ground query, fallback normal and overlapping impacts.</summary>
        [Test]
        public void CombatVFXSpawnSlamImpactRunsCleanly()
        {
            var decals = CreatePool<SlamDecalManager>();
            CreatePool<BloodDecalManager>();
            var effects = CreatePool<CombatVFXManager>();
            var floor = new GameObject("Slam_Floor");
            floor.transform.SetParent(_root.transform);
            floor.transform.position = Point - Vector3.up * 0.5f;
            floor.AddComponent<BoxCollider>().size = new Vector3(20f, 1f, 20f);
            Physics.SyncTransforms();
            for (int i = 0; i < 5; i++)
                effects.SpawnSlamImpact(Point, Vector3.zero, 3f, 1f);
            Assert.That(decals.ActiveDecalCount, Is.EqualTo(5));
            for (int i = 0; i < 4; i++)
                Assert.That(effects.transform.Find($"Slam_Ring_{i}").gameObject.activeSelf, Is.True);
            Assert.That(effects.transform.Find("Slam_Ring_4"), Is.Null);

            MethodInfo tickRings = typeof(CombatVFXManager).GetMethod("TickShockwaves", BindingFlags.Instance | BindingFlags.NonPublic);
            tickRings.Invoke(effects, new object[] { 0.5f });
            for (int i = 0; i < 4; i++)
                Assert.That(effects.transform.Find($"Slam_Ring_{i}").gameObject.activeSelf, Is.False);
        }

        /// <summary>Destroying the managers must never destroy Inspector-assigned textures.</summary>
        [Test]
        public void OnDestroyPreservesInspectorAssignedTextures()
        {
            _texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var decalGo = new GameObject("Slam_CustomTex");
            decalGo.transform.SetParent(_root.transform);
            decalGo.SetActive(false);
            var decals = decalGo.AddComponent<SlamDecalManager>();
            typeof(SlamDecalManager).GetField("crackTextures", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(decals, new[] { _texture });
            decalGo.SetActive(true);
            if (decalGo.transform.childCount == 0) decalGo.SendMessage("Awake");

            Object.DestroyImmediate(decalGo);
            Assert.That(_texture != null, Is.True);
        }
    }
}
