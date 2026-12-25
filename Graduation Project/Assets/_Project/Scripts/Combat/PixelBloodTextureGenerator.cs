using UnityEngine;

namespace RetroFPS.Combat
{
    /// <summary>Builds hard-edged masks without modifying the gameplay random stream.</summary>
    public static class PixelBloodTextureGenerator
    {
        private static readonly Color32 Edge = new Color32(255, 255, 255, 255);
        private static readonly Color32 Core = new Color32(173, 173, 173, 255);

        /// <summary>Creates a four-column, two-row sheet of eight pixel sprites.</summary>
        public static Texture2D CreateParticleAtlas() =>
            CreateTexture("Blood_Atlas", 32, 16, BuildParticleAtlasPixels());

        /// <summary>Creates a four-column, one-row sheet of crisp pixel-art ember and ash sprites.</summary>
        public static Texture2D CreateEmberAtlas() =>
            CreateTexture("Ember_Atlas", 32, 8, BuildEmberAtlasPixels());

        /// <summary>Creates a four-frame 16x16 pixel-art explosion animation sheet (64x16): flash, fireball, ring, ash.</summary>
        public static Texture2D CreateExplosionAtlas() =>
            CreateTexture("Explosion_Pixel_Atlas", 64, 16, BuildExplosionAtlasPixels());

        /// <summary>Creates a seeded cutout for a pooled surface mark.</summary>
        public static Texture2D CreateDecalTexture(BloodDecalType type, int variant, int seed) =>
            CreateTexture($"Blood_{type}_{variant}", 32, 32, BuildDecalPixels(type, variant, seed));

        /// <summary>Creates four shaded stone silhouettes in one row.</summary>
        public static Texture2D CreateStoneDebrisAtlas() =>
            CreateTexture("Slam_Stone", 32, 8, BuildStoneDebrisAtlasPixels());

        /// <summary>Builds a chunk, shard, notched cobble and gravel fleck.</summary>
        public static Color32[] BuildStoneDebrisAtlasPixels()
        {
            byte[] rows =
            {
                0x00, 0x3c, 0x7e, 0xfe, 0x7f, 0x3e, 0x38, 0x00,
                0x00, 0x18, 0x3c, 0x3c, 0x1e, 0x0e, 0x06, 0x02,
                0x00, 0x3c, 0x7e, 0x7e, 0x78, 0x7c, 0x30, 0x00,
                0x00, 0x00, 0x18, 0x3c, 0x1c, 0x08, 0x00, 0x00
            };
            var pixels = new Color32[32 * 8];
            for (int tile = 0; tile < 4; tile++)
            for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
            {
                int row = tile * 8 + y;
                int bit = 1 << x;
                if ((rows[row] & bit) == 0) continue;
                bool lit = y == 7 || (rows[row + 1] & bit) == 0 || (rows[row] & (bit >> 1)) == 0;
                pixels[y * 32 + tile * 8 + x] = lit ? Edge : Core;
            }
            return pixels;
        }

        /// <summary>Creates the expanding pixel shockwave mask.</summary>
        public static Texture2D CreateShockwaveRingTexture() =>
            CreateTexture("Slam_Ring", 64, 64, BuildShockwaveRingPixels());

        /// <summary>Builds a hollow stepped band with a bright inner rim.</summary>
        public static Color32[] BuildShockwaveRingPixels(int size = 64)
        {
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) * 64f / size - 32f;
                float dy = (y + 0.5f) * 64f / size - 32f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d >= 21f && d <= 29f) pixels[y * size + x] = d < 24f ? Edge : Core;
            }
            return pixels;
        }

        /// <summary>Creates a crack mask when the authored texture is unavailable.</summary>
        public static Texture2D CreateSlamCrackFallbackTexture() =>
            CreateTexture("Slam_Crack", 64, 64, BuildSlamCrackFallbackPixels());

        /// <summary>Draws deterministic jagged radial fractures with tapering branches.</summary>
        public static Color32[] BuildSlamCrackFallbackPixels(int size = 64)
        {
            var pixels = new Color32[size * size];
            var random = new System.Random(731);
            for (int ray = 0; ray < 11; ray++)
            {
                float angle = ray * 2f * Mathf.PI / 11f;
                Vector2 point = Vector2.one * (size * 0.5f);
                int length = random.Next(size / 3, size / 2 + 1);
                for (int i = 0; i < length; i++)
                {
                    if (i % 4 == 0) angle = ray * 2f * Mathf.PI / 11f + (float)random.NextDouble() - 0.5f;
                    Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Plot(point);
                    if (i < length / 3) Plot(point + Vector2.right);
                    if (i == length / 2)
                        for (int j = 1; j <= length / 4; j++)
                            Plot(point + Vector2.Perpendicular(dir) * j);
                    point += dir;
                }
            }
            return pixels;

            void Plot(Vector2 p)
            {
                int x = Mathf.RoundToInt(p.x);
                int y = Mathf.RoundToInt(p.y);
                if ((uint)x < size && (uint)y < size) pixels[y * size + x] = new Color32(47, 39, 35, 255);
            }
        }

        private static Texture2D CreateTexture(string name, int width, int height, Color32[] pixels)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>Returns the eight masks in Unity's bottom-up pixel order.</summary>
        public static Color32[] BuildParticleAtlasPixels()
        {
            // Each byte is one row, most significant bit on the left.
            byte[] masks =
            {
                0, 0x18, 0x18, 0x7e, 0x7e, 0x18, 0x18, 0,
                0, 0, 0x10, 0x38, 0x10, 0, 0, 0,
                0, 0, 0x1c, 0x3c, 0x3c, 0x38, 0, 0,
                0, 0, 0, 0x18, 0x18, 0, 0, 0,
                0, 0x40, 0x60, 0x30, 0x18, 0x1e, 0, 0,
                0, 0x38, 0x7c, 0x7e, 0x3e, 0x7e, 0x16, 0,
                0, 0x60, 0x60, 0, 0x0c, 0x0e, 0x06, 0,
                0, 0x10, 0x10, 0x18, 0x18, 0x18, 0x18, 0
            };
            var pixels = new Color32[32 * 16];
            for (int cell = 0; cell < 8; cell++)
            for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                if ((masks[cell * 8 + y] & (128 >> x)) != 0)
                    pixels[(15 - cell / 4 * 8 - y) * 32 + cell % 4 * 8 + x] = Edge;
            return pixels;
        }

        /// <summary>Returns four crisp pixel-art ember/ash masks in bottom-up pixel order (32x8).</summary>
        public static Color32[] BuildEmberAtlasPixels()
        {
            byte[] masks =
            {
                0, 0, 0, 0x18, 0x18, 0, 0, 0,           // 2x2 hot ember square
                0, 0, 0x10, 0x38, 0x10, 0, 0, 0,        // 3x3 pixel '+' spark
                0, 0, 0x18, 0x3c, 0x1c, 0, 0, 0,        // notched cinder chunk
                0, 0, 0x20, 0x30, 0x18, 0, 0, 0         // diagonal ash/ember fleck
            };
            var pixels = new Color32[32 * 8];
            for (int cell = 0; cell < 4; cell++)
            for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                if ((masks[cell * 8 + y] & (128 >> x)) != 0)
                    pixels[(7 - y) * 32 + cell * 8 + x] = Edge;
            return pixels;
        }

        /// <summary>Returns four 16x16 pixel-art explosion frames in bottom-up pixel order (64x16).</summary>
        public static Color32[] BuildExplosionAtlasPixels()
        {
            // 4 frames x 16 rows of 16-bit masks (MSB = left).
            // Frame 0: sharp pixel flash starburst
            // Frame 1: jagged pixelated fireball cloud
            // Frame 2: expanding hollow ember/smoke ring
            // Frame 3: breaking pixel ash/soot puffs
            ushort[] masks =
            {
                // Frame 0: Starburst Flash
                0x0000, 0x0180, 0x0180, 0x13C8,
                0x0FF0, 0x07E0, 0x3FFC, 0x7FFE,
                0x7FFE, 0x3FFC, 0x07E0, 0x0FF0,
                0x13C8, 0x0180, 0x0180, 0x0000,
                // Frame 1: Pixel Fireball
                0x0000, 0x07C0, 0x1FF0, 0x3FF8,
                0x7FFC, 0x7FFE, 0xFFFE, 0xFFFF,
                0xFFFF, 0x7FFF, 0x7FFE, 0x3FFC,
                0x3FF8, 0x1FF0, 0x07E0, 0x0000,
                // Frame 2: Expanding Ember/Smoke Ring
                0x0000, 0x07E0, 0x1FF8, 0x3C3C,
                0x781E, 0x700E, 0xE007, 0xE007,
                0xE007, 0xE007, 0x700E, 0x781E,
                0x3C3C, 0x1FF8, 0x07E0, 0x0000,
                // Frame 3: Breaking Ash Puffs
                0x0000, 0x0600, 0x0F00, 0x0618,
                0x303C, 0x7818, 0x3000, 0x0006,
                0x600F, 0xF006, 0x6000, 0x0030,
                0x0C78, 0x1E30, 0x0C00, 0x0000
            };

            var pixels = new Color32[64 * 16];
            for (int cell = 0; cell < 4; cell++)
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
            {
                if ((masks[cell * 16 + y] & (0x8000 >> x)) == 0) continue;
                // Slightly brighter center on early frames for chunky retro pixel shading.
                bool inner = cell <= 1 && x >= 5 && x <= 10 && y >= 5 && y <= 10;
                pixels[(15 - y) * 64 + cell * 16 + x] = inner ? Edge : Core;
            }
            return pixels;
        }

        /// <summary>Rasterizes a reproducible silhouette, darker clot and detached satellite drops.</summary>
        public static Color32[] BuildDecalPixels(BloodDecalType type, int variant, int seed, int size = 32)
        {
            if (size < 1) throw new System.ArgumentOutOfRangeException(nameof(size));
            var random = new System.Random(unchecked(seed ^ variant * 7919 ^ (int)type * 104729));
            var pixels = new Color32[size * size];
            float phase = (float)random.NextDouble() * 6.28f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + .5f) * 32f / size - 16f;
                float v = (y + .5f) * 32f / size - 16f;
                float angle = Mathf.Atan2(v, u);
                float ripple = 1f + .12f * Mathf.Sin(5f * angle + phase)
                    + .08f * Mathf.Cos(9f * angle - phase) + .09f * (float)random.NextDouble();
                float d;
                switch (type)
                {
                    case BloodDecalType.Pool:
                        d = Ellipse(u, v, 10.8f, 8.6f);
                        break;
                    case BloodDecalType.Burst:
                        float ray = Mathf.Abs(Mathf.Sin(angle * 6f + phase));
                        d = Mathf.Sqrt(u * u + v * v) / (5.8f + 6f * Mathf.Pow(ray, 8f));
                        break;
                    case BloodDecalType.Slash:
                        d = Ellipse(u, v + .035f * u * u - 2f, 13f, 2.4f);
                        break;
                    case BloodDecalType.Drip:
                        d = Mathf.Min(Ellipse(u, v - 3f, 5f, 4f), Ellipse(u - 1f, v + 3f, 1.6f, 8f));
                        d = Mathf.Min(d, Ellipse(u - 1f, v + 10f, 2.3f, 2.5f));
                        break;
                    default:
                        d = Ellipse(u, v, 4.6f, 4.1f);
                        break;
                }
                if (d <= ripple && Mathf.Max(Mathf.Abs(u), Mathf.Abs(v)) < 15f)
                    pixels[y * size + x] = d < ripple * .62f ? Core : Edge;
            }

            // Leave a clear one-pixel gap around every satellite.
            int remaining = type == BloodDecalType.Droplet ? 5 : 13;
            for (int i = 0; size >= 6 && i < 128 && remaining > 0; i++)
            {
                int width = random.Next(1, 3);
                int x = random.Next(1, size - width);
                int y = random.Next(1, size - width);
                bool clear = true;
                for (int j = -1; j <= width && clear; j++)
                for (int k = -1; k <= width; k++)
                    if (pixels[(y + j) * size + x + k].a != 0) clear = false;
                if (!clear) continue;
                for (int j = 0; j < width; j++)
                for (int k = 0; k < width; k++)
                    pixels[(y + j) * size + x + k] = Edge;
                remaining--;
            }
            return pixels;
        }

        private static float Ellipse(float x, float y, float rx, float ry) =>
            Mathf.Sqrt(x * x / (rx * rx) + y * y / (ry * ry));

        /// <summary>Configures an opaque URP cutout with selectable depth writes.</summary>
        public static void ApplyPixelCutoutMaterial(Material mat, Texture2D tex, bool writeDepth, int renderQueue)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 0f);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", .5f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", writeDepth ? 1f : 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", 1f);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", 0f);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = renderQueue;
        }

        /// <summary>
        /// Configures a lit/transparent URP alpha-blended material that preserves crisp point-filtered
        /// pixel edges while letting underlying surface grain, shadows and torchlight blend naturally.
        /// </summary>
        public static void ApplyPixelBlendedMaterial(Material mat, Texture2D tex, float smoothness, int renderQueue)
        {
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 0f);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_SrcBlendAlpha")) mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            if (mat.HasProperty("_DstBlendAlpha")) mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 0f);
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 0f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = renderQueue;
        }
    }
}
