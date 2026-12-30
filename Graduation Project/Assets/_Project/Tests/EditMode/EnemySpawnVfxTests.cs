using NUnit.Framework;
using RetroFPS.Combat;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    public class EnemySpawnVfxTests
    {
        [Test]
        public void GroundSealPixels_AreBinaryAlpha_WithAllThreeTonalBands()
        {
            Color32[] pixels = PixelSpawnTelegraphTextures.BuildGroundSealPixels();
            Assert.AreEqual(PixelSpawnTelegraphTextures.GroundSealSize * PixelSpawnTelegraphTextures.GroundSealSize, pixels.Length);

            AssertBinaryAlphaAndThreeBands(pixels, "GroundSeal");
        }

        [Test]
        public void EmberColumnPixels_AreBinaryAlpha_WithAllThreeTonalBands()
        {
            Color32[] pixels = PixelSpawnTelegraphTextures.BuildEmberColumnPixels();
            Assert.AreEqual(PixelSpawnTelegraphTextures.EmberColumnWidth * PixelSpawnTelegraphTextures.EmberColumnHeight, pixels.Length);

            AssertBinaryAlphaAndThreeBands(pixels, "EmberColumn");
        }

        [Test]
        public void AirRiftPixels_AreBinaryAlpha_WithAllThreeTonalBands()
        {
            Color32[] pixels = PixelSpawnTelegraphTextures.BuildAirRiftPixels();
            Assert.AreEqual(PixelSpawnTelegraphTextures.AirRiftSize * PixelSpawnTelegraphTextures.AirRiftSize, pixels.Length);

            AssertBinaryAlphaAndThreeBands(pixels, "AirRift");
        }

        [Test]
        public void ProceduralMeshes_HaveValidGeometry()
        {
            Mesh ground = PixelSpawnTelegraphTextures.CreateGroundQuadMesh();
            Mesh column = PixelSpawnTelegraphTextures.CreateCrossedColumnMesh();
            try
            {
                Assert.AreEqual(4, ground.vertexCount);
                Assert.AreEqual(6, ground.triangles.Length);
                Assert.AreEqual(8, column.vertexCount);
                Assert.AreEqual(12, column.triangles.Length);
            }
            finally
            {
                Object.DestroyImmediate(ground);
                Object.DestroyImmediate(column);
            }
        }

        [Test]
        public void OccultSpawnTelegraph_SwitchesBetweenGroundAndAirVisuals_AndCancelsCleanly()
        {
            GameObject go = new GameObject("Test_OccultSpawnTelegraph");
            try
            {
                OccultSpawnTelegraph telegraph = go.AddComponent<OccultSpawnTelegraph>();

                Transform seal = go.transform.Find("OccultRuneSeal");
                Transform column = go.transform.Find("OccultEmberColumn");
                Transform airRift = go.transform.Find("OccultAirRift");
                Transform embers = go.transform.Find("OccultSpawnEmbers");
                Transform lightObj = go.transform.Find("OccultSpawnLight");

                Assert.IsNotNull(seal, "Ground seal child should be created in Awake.");
                Assert.IsNotNull(column, "Ember column child should be created in Awake.");
                Assert.IsNotNull(airRift, "Air rift child should be created in Awake.");
                Assert.IsNotNull(embers, "Ember particle system child should be created in Awake.");
                Assert.IsNotNull(lightObj, "Point light child should be created in Awake.");

                Renderer sealR = seal.GetComponent<Renderer>();
                Renderer colR = column.GetComponent<Renderer>();
                Renderer airR = airRift.GetComponent<Renderer>();

                // Ground activation
                telegraph.SetPayload(null, 0, 1, 1f, isAir: false);
                telegraph.Activate(Vector3.zero, Quaternion.identity, 0.7f, (System.Action)null);
                Assert.IsTrue(go.activeSelf);
                Assert.IsTrue(sealR.enabled, "Ground seal must be enabled for ground spawns.");
                Assert.IsTrue(colR.enabled, "Ember column must be enabled for ground spawns.");
                Assert.IsFalse(airR.enabled, "Air rift must be disabled for ground spawns.");

                // Air activation
                telegraph.SetPayload(null, 0, 2, 2f, isAir: true);
                telegraph.Activate(Vector3.up * 3f, Quaternion.identity, 0.7f, (System.Action)null);
                Assert.IsFalse(sealR.enabled, "Ground seal must be disabled for air spawns.");
                Assert.IsFalse(colR.enabled, "Ember column must be disabled for air spawns.");
                Assert.IsTrue(airR.enabled, "Air rift must be enabled for air spawns.");

                // Cancel cleans up
                telegraph.Cancel();
                Assert.IsFalse(go.activeSelf);
                Assert.IsFalse(sealR.enabled);
                Assert.IsFalse(colR.enabled);
                Assert.IsFalse(airR.enabled);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void OccultSpawnTelegraph_ActivateVisualOnly_SetsAirModeAndCancels()
        {
            GameObject go = new GameObject("Test_OccultTelegraph_VisualOnly");
            try
            {
                OccultSpawnTelegraph telegraph = go.AddComponent<OccultSpawnTelegraph>();
                telegraph.ActivateVisualOnly(new Vector3(2f, 1f, 3f), Quaternion.identity, 0.6f, isAir: true);

                Assert.IsTrue(go.activeSelf);
                Assert.IsTrue(telegraph.PayloadIsAir);
                Assert.AreEqual(new Vector3(2f, 1f, 3f), go.transform.position);

                telegraph.Cancel();
                Assert.IsFalse(go.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CombatAudio_ProvidesSynthesizedSummonTelegraphClip()
        {
            GameObject go = new GameObject("Test_CombatAudio_Summon");
            try
            {
                CombatAudio audio = go.AddComponent<CombatAudio>();
                AudioClip clip = audio.SummonTelegraphClip;
                Assert.IsNotNull(clip, "Synthesized summon telegraph clip should never be null.");
                Assert.Greater(clip.samples, 0);
                Assert.AreEqual(44100, clip.frequency);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static void AssertBinaryAlphaAndThreeBands(Color32[] pixels, string label)
        {
            int clearCount = 0;
            int edgeCount = 0;
            int midCount = 0;
            int coreCount = 0;

            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 c = pixels[i];
                Assert.IsTrue(c.a == 0 || c.a == 255, $"{label}: pixel {i} must use binary alpha (got {c.a}).");
                if (c.a == 0)
                {
                    clearCount++;
                }
                else if (c.r >= 200)
                {
                    coreCount++;
                }
                else if (c.r >= 120)
                {
                    midCount++;
                }
                else
                {
                    edgeCount++;
                }
            }

            Assert.Greater(clearCount, 0, $"{label}: must contain transparent pixels.");
            Assert.Greater(edgeCount, 0, $"{label}: must contain Edge tonal pixels.");
            Assert.Greater(midCount, 0, $"{label}: must contain Mid tonal pixels.");
            Assert.Greater(coreCount, 0, $"{label}: must contain Core tonal pixels.");
        }
    }
}
