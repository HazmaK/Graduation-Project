using UnityEngine;

namespace RetroFPS.Combat
{
    /// <summary>
    /// Deterministic gothic pixel-art sprite, palette and quad builders for the Bat (Flying Eye)
    /// charge telegraphs, aim sightlines, attack orbs, and pixel flame trails.
    /// Encodes 3 crisp tonal bands in R (Core=255, Mid=168, Edge=84) with binary alpha (0/255)
    /// so a single URP pixel billboard shader can remap Light, Heavy and Deflected palettes via
    /// MaterialPropertyBlock with zero runtime allocations.
    /// </summary>
    public static class PixelBatAttackTextures
    {
        // Encoded pixel tonal levels (sampled by RetroFPS/PixelOrbBillboard & PixelTelegraphLine).
        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        private static readonly Color32 Edge = new Color32(84, 84, 84, 255);
        private static readonly Color32 Mid = new Color32(168, 168, 168, 255);
        private static readonly Color32 Core = new Color32(255, 255, 255, 255);

        // --- Approved "Kan & Cehennem Koru" (Blood & Hellfire Ember) Palette ---

        /// <summary>Light attack ("Kan Kıvılcımı") primary crimson tint matching the bat's glowing red eyes.</summary>
        public static readonly Color LightMidColor = new Color(0.92f, 0.10f, 0.14f, 1f);
        /// <summary>Light attack hot bone-rose core color.</summary>
        public static readonly Color LightCoreColor = new Color(1.00f, 0.90f, 0.78f, 1f);
        /// <summary>Light attack deep gothic oxblood outer rim color.</summary>
        public static readonly Color LightEdgeColor = new Color(0.36f, 0.02f, 0.06f, 1f);

        /// <summary>Heavy attack ("Hüküm Koru") searing hellfire orange mid color.</summary>
        public static readonly Color HeavyMidColor = new Color(1.00f, 0.35f, 0.05f, 1f);
        /// <summary>Heavy attack blazing bone-gold sun core color.</summary>
        public static readonly Color HeavyCoreColor = new Color(1.00f, 0.96f, 0.72f, 1f);
        /// <summary>Heavy attack scorched crimson-charcoal outer corona color.</summary>
        public static readonly Color HeavyEdgeColor = new Color(0.46f, 0.06f, 0.03f, 1f);

        /// <summary>Heavy aim-lock warning core flash (final 0.15 s parry/dodge signal).</summary>
        public static readonly Color LockedCoreColor = new Color(1.00f, 0.99f, 0.90f, 1f);
        /// <summary>Heavy aim-lock warning mid gold flash.</summary>
        public static readonly Color LockedMidColor = new Color(1.00f, 0.84f, 0.34f, 1f);
        /// <summary>Heavy aim-lock warning outer ember color.</summary>
        public static readonly Color LockedEdgeColor = new Color(0.95f, 0.28f, 0.05f, 1f);

        /// <summary>Reflected ("Karşı Hüküm") electric sanctified cyan mid color.</summary>
        public static readonly Color DeflectedMidColor = new Color(0.15f, 0.95f, 1.00f, 1f);
        /// <summary>Reflected blinding bone-cyan core color.</summary>
        public static readonly Color DeflectedCoreColor = new Color(0.95f, 1.00f, 1.00f, 1f);
        /// <summary>Reflected deep steel-cyan rim color.</summary>
        public static readonly Color DeflectedEdgeColor = new Color(0.06f, 0.36f, 0.56f, 1f);

        /// <summary>Parry clash blinding bone-white core color.</summary>
        public static readonly Color ParryCoreColor = new Color(1.00f, 0.98f, 0.88f, 1f);
        /// <summary>Parry clash forged judgment gold mid color.</summary>
        public static readonly Color ParryMidColor = new Color(1.00f, 0.78f, 0.22f, 1f);
        /// <summary>Parry clash burnished bronze-ember rim color.</summary>
        public static readonly Color ParryEdgeColor = new Color(0.72f, 0.20f, 0.06f, 1f);

        /// <summary>Horizontal frame count of the Light blood-bolt sprite sheet.</summary>
        public const int LightFrameCount = 4;
        /// <summary>Pixel dimension of each Light blood-bolt frame (24x24).</summary>
        public const int LightFrameSize = 24;

        /// <summary>Horizontal frame count of the Heavy brimstone sun sprite sheet.</summary>
        public const int HeavyFrameCount = 4;
        /// <summary>Pixel dimension of each Heavy brimstone sun frame (32x32).</summary>
        public const int HeavyFrameSize = 32;

        /// <summary>Pixel dimension of the Heavy occult rune halo/ring (32x32).</summary>
        public const int RuneRingSize = 32;

        /// <summary>Creates a unit camera-facing quad mesh (-0.5..0.5 on X/Y, full 0..1 UVs).</summary>
        public static Mesh CreateBillboardQuadMesh(string meshName = "BatPixelBillboardQuad")
        {
            var mesh = new Mesh { name = meshName, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(new[]
            {
                new Vector3(-0.5f, -0.5f, 0f),
                new Vector3( 0.5f, -0.5f, 0f),
                new Vector3( 0.5f,  0.5f, 0f),
                new Vector3(-0.5f,  0.5f, 0f)
            });
            mesh.SetUVs(0, new[]
            {
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 1f),
                new Vector2(0f, 1f)
            });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1.6f);
            return mesh;
        }

        /// <summary>Creates the 4-frame 96x24 Light blood-bolt pixel sprite sheet.</summary>
        public static Texture2D CreateLightOrbSheet() =>
            CreateTexture("Tex_Bat_LightOrb_Pixel", LightFrameSize * LightFrameCount, LightFrameSize,
                BuildLightOrbSheetPixels(), TextureWrapMode.Clamp);

        /// <summary>Creates the 4-frame 128x32 Heavy brimstone hellfire sun pixel sprite sheet.</summary>
        public static Texture2D CreateHeavyOrbSheet() =>
            CreateTexture("Tex_Bat_HeavyOrb_Pixel", HeavyFrameSize * HeavyFrameCount, HeavyFrameSize,
                BuildHeavyOrbSheetPixels(), TextureWrapMode.Clamp);

        /// <summary>Creates the 32x32 gothic pixel occult seal ring used on Heavy windup and Heavy/Deflected halos.</summary>
        public static Texture2D CreateOccultRuneRingTexture() =>
            CreateTexture("Tex_Bat_RuneRing_Pixel", RuneRingSize, RuneRingSize,
                BuildOccultRuneRingPixels(), TextureWrapMode.Clamp);

        /// <summary>Creates the 32x8 repeating pixel-chevron sightline texture for the Heavy aim telegraph.</summary>
        public static Texture2D CreateAimLineTexture() =>
            CreateTexture("Tex_Bat_AimLine_Pixel", 32, 8,
                BuildAimLinePixels(), TextureWrapMode.Repeat);

        /// <summary>Creates the 32x8 jagged pixel flame/smoke trail strip for projectile TrailRenderers.</summary>
        public static Texture2D CreatePixelTrailTexture() =>
            CreateTexture("Tex_Bat_Trail_Pixel", 32, 8,
                BuildPixelTrailPixels(), TextureWrapMode.Clamp);

        /// <summary>Creates the 32x32 hollow pixel-art parry shockwave ring texture (unobstructed center).</summary>
        public static Texture2D CreateParryClashRingTexture() =>
            CreateTexture("Tex_Parry_ClashRing_Pixel", 32, 32,
                BuildParryClashRingPixels(), TextureWrapMode.Clamp);

        /// <summary>Creates the 24x24 razor-sharp 4-point pixel-art parry steel clash star texture.</summary>
        public static Texture2D CreateParryClashStarTexture() =>
            CreateTexture("Tex_Parry_ClashStar_Pixel", 24, 24,
                BuildParryClashStarPixels(), TextureWrapMode.Clamp);

        /// <summary>
        /// Builds 4 distinct 24x24 frames (96x24) of a jagged gothic blood-flame bolt with
        /// flickering pixel flame teeth, blazing core, and orbiting 1-2px ember flecks.
        /// </summary>
        public static Color32[] BuildLightOrbSheetPixels()
        {
            const int size = LightFrameSize;
            const int width = size * LightFrameCount;
            var pixels = new Color32[width * size];
            float half = (size - 1) * 0.5f;

            // Orbiting satellite pixel flecks (2 per frame, advancing around the bolt).
            int[,] sparks =
            {
                {  3, 18, 20,  5 },
                { 18, 20,  5,  3 },
                { 20,  6,  3, 18 },
                {  6,  3, 19, 19 }
            };

            for (int frame = 0; frame < LightFrameCount; frame++)
            {
                float phase = frame * (Mathf.PI * 0.5f);
                int xOffset = frame * size;

                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);

                    // Jagged 5-tooth blood-flame silhouette that flickers per frame.
                    float teeth = 1.65f * Mathf.Sin(angle * 5f + phase)
                                + 0.95f * Mathf.Cos(angle * 3f - phase * 1.5f);
                    float outerR = 8.4f + teeth;
                    float midR = 6.2f + teeth * 0.55f;
                    float coreR = 3.2f + 0.45f * Mathf.Sin(angle * 4f - phase);

                    Color32 color = Clear;
                    if (r <= coreR)
                        color = Core;
                    else if (r <= midR)
                        color = Mid;
                    else if (r <= outerR && x > 0 && x < size - 1 && y > 0 && y < size - 1)
                        color = Edge;

                    pixels[y * width + xOffset + x] = color;
                }

                // Stamp bright 4-point cross sparkle at the very center (shifts slightly by frame).
                int cx = 11 + (frame & 1);
                int cy = 11 + ((frame >> 1) & 1);
                Plot(pixels, width, size, xOffset + cx, cy, Core);
                Plot(pixels, width, size, xOffset + cx + 1, cy, Core);
                Plot(pixels, width, size, xOffset + cx, cy + 1, Core);
                Plot(pixels, width, size, xOffset + cx + 1, cy + 1, Core);

                // Stamp detached pixel ember flecks for lively retro silhouettes.
                int sx0 = sparks[frame, 0];
                int sy0 = sparks[frame, 1];
                int sx1 = sparks[frame, 2];
                int sy1 = sparks[frame, 3];
                Plot(pixels, width, size, xOffset + sx0, sy0, Mid);
                Plot(pixels, width, size, xOffset + sx0 + 1, sy0, Edge);
                Plot(pixels, width, size, xOffset + sx1, sy1, Mid);
            }

            return pixels;
        }

        /// <summary>
        /// Builds 4 distinct 32x32 frames (128x32) of the Heavy "Hüküm Koru" brimstone hellfire sun:
        /// blazing diamond-star core, boiling jagged solar flares, scorched outer teeth, and pixel cinders.
        /// </summary>
        public static Color32[] BuildHeavyOrbSheetPixels()
        {
            const int size = HeavyFrameSize;
            const int width = size * HeavyFrameCount;
            var pixels = new Color32[width * size];
            float half = (size - 1) * 0.5f;

            for (int frame = 0; frame < HeavyFrameCount; frame++)
            {
                float phase = frame * (Mathf.PI * 0.5f);
                int xOffset = frame * size;

                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float manhattan = Mathf.Abs(dx) + Mathf.Abs(dy);
                    float angle = Mathf.Atan2(dy, dx);

                    // Swirling 7-tongue hellfire corona.
                    float flare = 2.15f * Mathf.Sin(angle * 7f + phase)
                                + 1.15f * Mathf.Cos(angle * 4f - phase * 1.25f);
                    float outerR = 12.1f + flare;
                    float midR = 9.3f + flare * 0.65f;
                    float coreR = 5.1f + 0.55f * Mathf.Cos(angle * 4f + phase);

                    // Crisp 4-point occult diamond-star core inside the fireball.
                    bool starCore = manhattan <= 6.2f + (frame % 2) * 0.5f
                        || (Mathf.Abs(dx) <= 1.2f && Mathf.Abs(dy) <= 8.2f)
                        || (Mathf.Abs(dy) <= 1.2f && Mathf.Abs(dx) <= 8.2f);

                    Color32 color = Clear;
                    if (r <= coreR || (starCore && r <= midR))
                        color = Core;
                    else if (r <= midR)
                        color = Mid;
                    else if (r <= outerR && x > 0 && x < size - 1 && y > 0 && y < size - 1)
                        color = Edge;

                    pixels[y * width + xOffset + x] = color;
                }

                // Four orbiting detached cinder pixels around the boiling perimeter.
                for (int c = 0; c < 4; c++)
                {
                    float a = phase + c * (Mathf.PI * 0.5f) + 0.42f;
                    int px = Mathf.RoundToInt(half + Mathf.Cos(a) * 14.0f);
                    int py = Mathf.RoundToInt(half + Mathf.Sin(a) * 14.0f);
                    Plot(pixels, width, size, xOffset + px, py, (c + frame) % 2 == 0 ? Core : Mid);
                }
            }

            return pixels;
        }

        /// <summary>
        /// Builds a 32x32 gothic pixel-art occult sigil ring with 4 cardinal rune spikes and
        /// 4 diagonal seal ticks. Drawn behind Heavy orbs and contracted during Heavy windup.
        /// </summary>
        public static Color32[] BuildOccultRuneRingPixels()
        {
            const int size = RuneRingSize;
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - half;
                float dy = y - half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ax = Mathf.Abs(dx);
                float ay = Mathf.Abs(dy);

                Color32 color = Clear;

                // Main stepped gothic ring band (hollow center leaves core unobscured).
                if (r >= 10.6f && r <= 12.6f)
                    color = r <= 11.45f ? Mid : Edge;

                // Broken inner glyph dashes every 45 degrees.
                if (r >= 8.7f && r <= 9.6f && (ax < 2.2f || ay < 2.2f || Mathf.Abs(ax - ay) < 1.6f))
                    color = Edge;

                // 4 sharp cardinal gothic spikes (N/S/E/W) reaching to the outer rim.
                bool cardinalSpike = (ax <= 1.1f && ay >= 10.2f && ay <= 15.1f)
                                  || (ay <= 1.1f && ax >= 10.2f && ax <= 15.1f);
                if (cardinalSpike)
                {
                    float extent = Mathf.Max(ax, ay);
                    color = extent >= 13.6f ? Core : Mid;
                }

                // 4 diagonal rune notches.
                bool diagTick = Mathf.Abs(ax - ay) <= 1.0f && r >= 11.2f && r <= 14.2f;
                if (diagTick)
                    color = r >= 13.0f ? Core : Mid;

                pixels[y * size + x] = color;
            }

            return pixels;
        }

        /// <summary>
        /// Builds a 32x8 repeating pixel-chevron/dash sightline pattern for the Heavy aim telegraph.
        /// Bright 2px center spine (Core) bordered by 1px jagged ember glow (Mid) with crisp gaps.
        /// </summary>
        public static Color32[] BuildAimLinePixels()
        {
            const int width = 32;
            const int height = 8;
            var pixels = new Color32[width * height];

            // 8 rows (top-to-bottom visually) encoded across 32 columns:
            //   cols 2..16 : tapered pixel spear/dash pointing right (+U scroll direction)
            //   cols 21..25: floating tracking ember bead
            //   remaining  : crisp transparent gap
            for (int x = 0; x < width; x++)
            {
                // Primary spear-dash segment
                if (x >= 2 && x <= 16)
                {
                    // Center bright spine (rows 3 & 4)
                    if (x >= 3 && x <= 15)
                    {
                        pixels[3 * width + x] = Core;
                        pixels[4 * width + x] = Core;
                    }
                    else
                    {
                        pixels[3 * width + x] = Mid;
                        pixels[4 * width + x] = Mid;
                    }

                    // Tapered upper/lower outer glow pixels (rows 2 & 5)
                    if (x >= 5 && x <= 13)
                    {
                        pixels[2 * width + x] = Mid;
                        pixels[5 * width + x] = Mid;
                    }

                    // Small chevron barbs near the leading edge (rows 1 & 6)
                    if (x == 11 || x == 12)
                    {
                        pixels[1 * width + x] = Mid;
                        pixels[6 * width + x] = Mid;
                    }
                }
                // Secondary tracking pixel bead
                else if (x >= 22 && x <= 26)
                {
                    pixels[3 * width + x] = x >= 23 && x <= 25 ? Core : Mid;
                    pixels[4 * width + x] = x >= 23 && x <= 25 ? Core : Mid;
                    if (x == 24)
                    {
                        pixels[2 * width + x] = Mid;
                        pixels[5 * width + x] = Mid;
                    }
                }
            }

            return pixels;
        }

        /// <summary>
        /// Builds a 32x8 pixel-stepped jagged flame/smoke trail strip for projectile TrailRenderers.
        /// Dense at U=0 (orb head), breaking into jagged pixel flame wisps and ember flecks toward U=1.
        /// </summary>
        public static Color32[] BuildPixelTrailPixels()
        {
            const int width = 32;
            const int height = 8;
            var pixels = new Color32[width * height];

            // Row masks (y = 0..7, 32 columns left=head -> right=tail)
            // 0 = clear, 1 = soft edge, 2 = bright white center
            string[] rows =
            {
                "01110010000000000000000000000000",
                "11211111011001000000000000000000",
                "12222211111111010100010000000000",
                "22222222221111111110110100100000",
                "22222222221111111110110100100000",
                "12222211111111010100010000000000",
                "11211111011001000000000000000000",
                "01110010000000000000000000000000"
            };

            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                char ch = rows[y][x];
                if (ch == '2')
                    pixels[y * width + x] = Core;
                else if (ch == '1')
                    pixels[y * width + x] = Mid;
                else
                    pixels[y * width + x] = Clear;
            }

            return pixels;
        }

        /// <summary>
        /// Builds a 32x32 hollow pixel-art gothic parry shockwave ring with 8 crisp spark spikes
        /// around the rim and a completely empty center so the crosshair stays unobstructed.
        /// </summary>
        public static Color32[] BuildParryClashRingPixels()
        {
            const int size = 32;
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - half;
                float dy = y - half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float ax = Mathf.Abs(dx);
                float ay = Mathf.Abs(dy);

                Color32 color = Clear;

                // Thin crisp hollow ring band (leaves inner r < 11 completely transparent).
                if (r >= 11.2f && r <= 13.0f)
                    color = r <= 12.0f ? Core : Mid;
                else if (r > 13.0f && r <= 13.8f)
                    color = Edge;

                // 4 sharp cardinal parry spikes.
                bool cardinal = (ax <= 0.85f && ay >= 10.6f && ay <= 15.3f)
                             || (ay <= 0.85f && ax >= 10.6f && ax <= 15.3f);
                if (cardinal)
                {
                    float ext = Mathf.Max(ax, ay);
                    color = ext >= 13.8f ? Core : Mid;
                }

                // 4 diagonal spark notches.
                bool diagonal = Mathf.Abs(ax - ay) <= 0.85f && r >= 11.4f && r <= 14.8f;
                if (diagonal)
                    color = r >= 13.4f ? Core : Edge;

                pixels[y * size + x] = color;
            }

            return pixels;
        }

        /// <summary>
        /// Builds a 24x24 razor-sharp 4-point pixel-art parry clash flash star (Sekiro / gothic steel glint).
        /// </summary>
        public static Color32[] BuildParryClashStarPixels()
        {
            const int size = 24;
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - half;
                float dy = y - half;
                float ax = Mathf.Abs(dx);
                float ay = Mathf.Abs(dy);
                float manhattan = ax + ay;

                Color32 color = Clear;

                // Tapered horizontal and vertical steel-flash rays.
                bool horizArm = ax <= 10.6f && ay <= Mathf.Lerp(2.1f, 0.55f, ax / 10.6f);
                bool vertArm = ay <= 10.6f && ax <= Mathf.Lerp(2.1f, 0.55f, ay / 10.6f);
                bool diagSpark = Mathf.Abs(ax - ay) <= 0.65f && manhattan >= 3.2f && manhattan <= 8.2f;

                if (manhattan <= 2.7f)
                    color = Core;
                else if (horizArm || vertArm)
                {
                    float dist = Mathf.Max(ax, ay);
                    float width = Mathf.Min(ax, ay);
                    if (width <= 0.65f && dist <= 7.8f) color = Core;
                    else if (dist <= 8.8f) color = Mid;
                    else color = Edge;
                }
                else if (diagSpark)
                {
                    color = manhattan <= 5.5f ? Mid : Edge;
                }

                pixels[y * size + x] = color;
            }

            return pixels;
        }

        private static void Plot(Color32[] pixels, int width, int height, int x, int y, Color32 color)
        {
            if ((uint)x < (uint)width && (uint)y < (uint)height)
                pixels[y * width + x] = color;
        }

        private static Texture2D CreateTexture(string name, int width, int height, Color32[] pixels, TextureWrapMode wrap)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = wrap,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
