using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.Combat;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Verifies pixel-art sprites, pooled projectile presentation and impact VFX for Bat attacks.</summary>
    public sealed class BatAttackPixelVfxTests
    {
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;
        private readonly List<Object> _owned = new List<Object>();
        private GameObject _shooter;

        [SetUp]
        public void SetUp()
        {
            ResetPool();
            _shooter = new GameObject("BatPixelVfxShooter");
            _owned.Add(_shooter);
            EyeProjectilePool.Prewarm(2);
        }

        [TearDown]
        public void TearDown()
        {
            ResetPool();
            for (int i = _owned.Count - 1; i >= 0; i--)
                if (_owned[i] != null) Object.DestroyImmediate(_owned[i]);
            _owned.Clear();
        }

        [Test]
        public void LightOrbSheet_HasFourDistinctThreeToneBinaryFrames()
        {
            Color32[] pixels = PixelBatAttackTextures.BuildLightOrbSheetPixels();
            int size = PixelBatAttackTextures.LightFrameSize;
            int frames = PixelBatAttackTextures.LightFrameCount;
            Assert.That(pixels.Length, Is.EqualTo(size * frames * size));
            AssertDistinctThreeToneFrames(pixels, size, frames);
        }

        [Test]
        public void HeavyOrbSheet_HasFourDistinctThreeToneBinaryFrames()
        {
            Color32[] pixels = PixelBatAttackTextures.BuildHeavyOrbSheetPixels();
            int size = PixelBatAttackTextures.HeavyFrameSize;
            int frames = PixelBatAttackTextures.HeavyFrameCount;
            Assert.That(pixels.Length, Is.EqualTo(size * frames * size));
            AssertDistinctThreeToneFrames(pixels, size, frames);
        }

        [Test]
        public void OccultRuneRing_HasHollowCenterAndCardinalSpikes()
        {
            Color32[] pixels = PixelBatAttackTextures.BuildOccultRuneRingPixels();
            int size = PixelBatAttackTextures.RuneRingSize;
            Assert.That(pixels.Length, Is.EqualTo(size * size));

            // Center must remain hollow so the fireball core shines through unobstructed.
            Assert.That(pixels[16 * size + 16].a, Is.Zero);
            Assert.That(pixels[15 * size + 15].a, Is.Zero);

            // All four cardinal spikes near the outer rim must be opaque.
            Assert.That(pixels[16 * size + 30].a, Is.EqualTo(255));
            Assert.That(pixels[16 * size + 1].a, Is.EqualTo(255));
            Assert.That(pixels[30 * size + 16].a, Is.EqualTo(255));
            Assert.That(pixels[1 * size + 16].a, Is.EqualTo(255));

            for (int i = 0; i < pixels.Length; i++)
                Assert.That(pixels[i].a == 0 || pixels[i].a == 255);
        }

        [Test]
        public void AimLineAndTrailTextures_UsePointFilteringAndExpectedWrapModes()
        {
            Texture2D aim = PixelBatAttackTextures.CreateAimLineTexture();
            Texture2D trail = PixelBatAttackTextures.CreatePixelTrailTexture();
            Texture2D light = PixelBatAttackTextures.CreateLightOrbSheet();
            Texture2D heavy = PixelBatAttackTextures.CreateHeavyOrbSheet();
            Texture2D ring = PixelBatAttackTextures.CreateOccultRuneRingTexture();
            _owned.Add(aim);
            _owned.Add(trail);
            _owned.Add(light);
            _owned.Add(heavy);
            _owned.Add(ring);

            Assert.That(aim.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(aim.wrapMode, Is.EqualTo(TextureWrapMode.Repeat));
            Assert.That(trail.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(trail.wrapMode, Is.EqualTo(TextureWrapMode.Clamp));
            Assert.That(light.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(heavy.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(ring.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(aim.hideFlags, Is.EqualTo(HideFlags.HideAndDontSave));
        }

        [Test]
        public void PooledOrbs_ToggleHaloAndDistinctTrailGradientsAcrossLightHeavyDeflected()
        {
            var lightSettings = new EnemyProjectileSettings
            {
                Speed = 16f, Damage = 18f, CollisionRadius = 0.35f, VisualScale = 0.4f,
                Lifetime = 5f, Heavy = false, Color = PixelBatAttackTextures.LightMidColor
            };
            var heavySettings = new EnemyProjectileSettings
            {
                Speed = 9f, Damage = 35f, CollisionRadius = 0.6f, VisualScale = 0.9f,
                Lifetime = 7f, Heavy = true, Color = PixelBatAttackTextures.HeavyMidColor
            };

            EnemyProjectile lightOrb = EyeProjectilePool.Launch(_shooter.transform, Vector3.zero, Vector3.forward, in lightSettings);
            EnemyProjectile heavyOrb = EyeProjectilePool.Launch(_shooter.transform, Vector3.right * 3f, Vector3.forward, in heavySettings);

            Transform lightHalo = lightOrb.transform.Find("PixelHalo");
            Transform heavyHalo = heavyOrb.transform.Find("PixelHalo");
            Assert.That(lightHalo, Is.Not.Null);
            Assert.That(heavyHalo, Is.Not.Null);
            Assert.That(lightHalo.gameObject.activeSelf, Is.False);
            Assert.That(heavyHalo.gameObject.activeSelf, Is.True);

            Color lightTrailStart = lightOrb.GetComponent<TrailRenderer>().colorGradient.colorKeys[0].color;
            Color heavyTrailStart = heavyOrb.GetComponent<TrailRenderer>().colorGradient.colorKeys[0].color;
            Assert.That(lightTrailStart, Is.Not.EqualTo(heavyTrailStart));

            // Deflecting a Light orb activates its sanctified cyan halo and updates its trail gradient.
            lightOrb.Deflect(Vector3.back);
            Assert.That(lightHalo.gameObject.activeSelf, Is.True);
            Color deflectedTrailStart = lightOrb.GetComponent<TrailRenderer>().colorGradient.colorKeys[0].color;
            Assert.That(deflectedTrailStart, Is.Not.EqualTo(lightTrailStart));
            Assert.That(deflectedTrailStart, Is.Not.EqualTo(heavyTrailStart));
        }

        [Test]
        public void CombatVFX_SpawnBatProjectileImpact_RunsCleanlyForAllVariants()
        {
            var root = new GameObject("BatImpactVfxTestRoot");
            _owned.Add(root);
            var vfx = root.AddComponent<CombatVFXManager>();
            vfx.SendMessage("Awake");

            Assert.DoesNotThrow(() =>
            {
                vfx.SpawnBatProjectileImpact(Vector3.up * 10000f, Vector3.up, false, false);
                vfx.SpawnBatProjectileImpact(Vector3.up * 10000f, Vector3.forward, true, false);
                vfx.SpawnBatProjectileImpact(Vector3.up * 10000f, Vector3.back, false, true);
                vfx.SpawnBatProjectileImpact(Vector3.up * 10000f, Vector3.zero, true, true);
            });
        }

        [Test]
        public void ParryClashSprites_AreHollowCrispBinaryAndPooledWithoutLegacyPrimitives()
        {
            Color32[] ring = PixelBatAttackTextures.BuildParryClashRingPixels();
            Assert.That(ring.Length, Is.EqualTo(32 * 32));
            Assert.That(ring[16 * 32 + 16].a, Is.Zero, "Parry clash ring center must remain hollow.");
            for (int i = 0; i < ring.Length; i++)
                Assert.That(ring[i].a == 0 || ring[i].a == 255);

            Color32[] star = PixelBatAttackTextures.BuildParryClashStarPixels();
            Assert.That(star.Length, Is.EqualTo(24 * 24));
            Assert.That(star[12 * 24 + 12].a, Is.EqualTo(255));
            for (int i = 0; i < star.Length; i++)
                Assert.That(star[i].a == 0 || star[i].a == 255);

            try
            {
                ParryVFX.Spawn(Vector3.up * 10000f, Vector3.forward, true);
                ParryVFX.Spawn(Vector3.up * 10000f, Vector3.forward, false);
                ParryVFX.SpawnGlint(Vector3.up * 10000f);
                Assert.That(GameObject.Find("Parry_ShockwaveRing"), Is.Null);
                Assert.That(GameObject.Find("Parry_Spark"), Is.Null);
            }
            finally
            {
                ParryVFX.ResetPool();
            }
        }

        private static void AssertDistinctThreeToneFrames(Color32[] pixels, int size, int frames)
        {
            int width = size * frames;
            var hashes = new HashSet<int>();
            for (int f = 0; f < frames; f++)
            {
                bool hasCore = false, hasMid = false, hasEdge = false;
                int hash = 17;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    Color32 c = pixels[y * width + f * size + x];
                    Assert.That(c.a == 0 || c.a == 255);
                    if (c.a == 255)
                    {
                        if (c.r >= 240) hasCore = true;
                        else if (c.r >= 130) hasMid = true;
                        else hasEdge = true;
                    }
                    unchecked { hash = hash * 31 + c.r + (c.a << 8); }
                }
                Assert.That(hasCore, Is.True, $"Frame {f} missing Core band.");
                Assert.That(hasMid, Is.True, $"Frame {f} missing Mid band.");
                Assert.That(hasEdge, Is.True, $"Frame {f} missing Edge band.");
                Assert.That(hashes.Add(hash), Is.True, $"Frame {f} duplicates another animation frame.");
            }
        }

        private static void ResetPool() =>
            typeof(EyeProjectilePool).GetMethod("ResetStatics", PrivateStatic).Invoke(null, null);
    }
}
