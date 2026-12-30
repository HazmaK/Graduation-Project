using UnityEngine;

namespace RetroFPS.Combat
{
    /// <summary>
    /// Deterministic gothic pixel-art textures, meshes and "Kan &amp; Cehennem Koru" palette
    /// constants for enemy spawn telegraphs (64x64 occult ground seal, 32x64 rising ember column,
    /// and 32x32 aerial rift ring).
    /// All textures use binary alpha (0/255) and 3 tonal levels in R (Core=255, Mid=168, Edge=84)
    /// with FilterMode.Point for razor-sharp retro pixel art.
    /// </summary>
    public static class PixelSpawnTelegraphTextures
    {
        private static readonly Color32 Clear = new Color32(0, 0, 0, 0);
        private static readonly Color32 Edge = new Color32(84, 84, 84, 255);
        private static readonly Color32 Mid = new Color32(168, 168, 168, 255);
        private static readonly Color32 Core = new Color32(255, 255, 255, 255);

        /// <summary>Resolution of the horizontal gothic pentagram ground seal texture.</summary>
        public const int GroundSealSize = 64;
        /// <summary>Width of the vertical rising pixel ember column texture.</summary>
        public const int EmberColumnWidth = 32;
        /// <summary>Height of the vertical rising pixel ember column texture.</summary>
        public const int EmberColumnHeight = 64;
        /// <summary>Resolution of the camera-facing aerial rift ring texture.</summary>
        public const int AirRiftSize = 32;

        // --- "Kan & Cehennem Koru" Summon Palette ---

        /// <summary>Normal summon hot bone-ember core color.</summary>
        public static readonly Color SummonCoreColor = new Color(1.00f, 0.90f, 0.72f, 1.0f);
        /// <summary>Normal summon arterial blood crimson mid color.</summary>
        public static readonly Color SummonMidColor = new Color(0.92f, 0.11f, 0.12f, 1.0f);
        /// <summary>Normal summon deep gothic oxblood outer rim color.</summary>
        public static readonly Color SummonEdgeColor = new Color(0.34f, 0.02f, 0.05f, 1.0f);

        /// <summary>Final-beat flash blazing bone-gold core color.</summary>
        public static readonly Color FlashCoreColor = new Color(1.00f, 0.98f, 0.86f, 1.0f);
        /// <summary>Final-beat flash hellfire amber-gold mid color.</summary>
        public static readonly Color FlashMidColor = new Color(1.00f, 0.56f, 0.14f, 1.0f);
        /// <summary>Final-beat flash scorched ember rim color.</summary>
        public static readonly Color FlashEdgeColor = new Color(0.76f, 0.14f, 0.04f, 1.0f);

        private static Texture2D _groundSealTex;
        private static Texture2D _emberColumnTex;
        private static Texture2D _airRiftTex;
        private static Mesh _groundQuadMesh;
        private static Mesh _crossedColumnMesh;
        private static Mesh _billboardQuadMesh;

        /// <summary>Shared cached 64x64 gothic pentagram ground seal texture.</summary>
        public static Texture2D GroundSealTexture
        {
            get
            {
                if (_groundSealTex == null)
                {
                    _groundSealTex = CreateTexture("Tex_Spawn_OccultSeal_Pixel",
                        GroundSealSize, GroundSealSize, BuildGroundSealPixels(), TextureWrapMode.Clamp);
                }
                return _groundSealTex;
            }
        }

        /// <summary>Shared cached 32x64 vertical rising pixel ember column texture.</summary>
        public static Texture2D EmberColumnTexture
        {
            get
            {
                if (_emberColumnTex == null)
                {
                    _emberColumnTex = CreateTexture("Tex_Spawn_EmberColumn_Pixel",
                        EmberColumnWidth, EmberColumnHeight, BuildEmberColumnPixels(), TextureWrapMode.Repeat);
                }
                return _emberColumnTex;
            }
        }

        /// <summary>Shared cached 32x32 aerial occult rift ring texture.</summary>
        public static Texture2D AirRiftTexture
        {
            get
            {
                if (_airRiftTex == null)
                {
                    _airRiftTex = CreateTexture("Tex_Spawn_AirRift_Pixel",
                        AirRiftSize, AirRiftSize, BuildAirRiftPixels(), TextureWrapMode.Clamp);
                }
                return _airRiftTex;
            }
        }

        /// <summary>Shared cached unit horizontal quad mesh on the XZ plane (-0.5..0.5).</summary>
        public static Mesh GroundQuadMesh
        {
            get
            {
                if (_groundQuadMesh == null) _groundQuadMesh = CreateGroundQuadMesh();
                return _groundQuadMesh;
            }
        }

        /// <summary>Shared cached unit crossed-quad vertical column mesh (Y: 0..1, XZ: -0.5..0.5).</summary>
        public static Mesh CrossedColumnMesh
        {
            get
            {
                if (_crossedColumnMesh == null) _crossedColumnMesh = CreateCrossedColumnMesh();
                return _crossedColumnMesh;
            }
        }

        /// <summary>Shared cached unit camera-facing billboard quad mesh for aerial rifts.</summary>
        public static Mesh BillboardQuadMesh
        {
            get
            {
                if (_billboardQuadMesh == null)
                {
                    _billboardQuadMesh = PixelBatAttackTextures.CreateBillboardQuadMesh("SpawnAirRiftBillboardQuad");
                }
                return _billboardQuadMesh;
            }
        }

        /// <summary>
        /// Builds a 64x64 gothic pixel-art occult summon seal: double outer rune ring,
        /// 8 gothic spikes, inner 5-point occult pentagram, and glowing diamond center.
        /// </summary>
        public static Color32[] BuildGroundSealPixels()
        {
            const int size = GroundSealSize;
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

                // Outer gothic boundary ring (r: 25.0 .. 27.6)
                if (r >= 25.0f && r <= 27.6f)
                {
                    color = r >= 25.7f && r <= 26.8f ? Mid : Edge;
                }
                // Inner secondary glyph ring (r: 20.6 .. 22.0)
                else if (r >= 20.6f && r <= 22.0f)
                {
                    color = Edge;
                }

                // Segmented rune ticks nestled between inner and outer rings (every 22.5 deg)
                if (r >= 22.7f && r <= 24.3f)
                {
                    float angle = Mathf.Atan2(dy, dx);
                    float sector = Mathf.Repeat(angle * (16f / (2f * Mathf.PI)), 1f);
                    if (sector > 0.30f && sector < 0.70f)
                    {
                        color = Core;
                    }
                }

                // 4 sharp cardinal spikes reaching the texture rim
                bool cardinalSpike = (ax <= 1.35f && ay >= 25.5f && ay <= 30.8f)
                                  || (ay <= 1.35f && ax >= 25.5f && ax <= 30.8f);
                if (cardinalSpike)
                {
                    float ext = Mathf.Max(ax, ay);
                    color = ext >= 28.6f ? Core : Mid;
                }

                // 4 diagonal seal thorns
                bool diagThorn = Mathf.Abs(ax - ay) <= 1.25f && r >= 25.5f && r <= 29.8f;
                if (diagThorn)
                {
                    color = r >= 28.2f ? Core : Mid;
                }

                // Center occult diamond glyph (hollow interior keeps ground readable)
                float manhattan = ax + ay;
                if (manhattan >= 3.2f && manhattan <= 5.2f)
                {
                    color = manhattan <= 4.1f ? Core : Mid;
                }

                pixels[y * size + x] = color;
            }

            // Crisp 5-point gothic pentagram inscribed inside the inner ring (r = 21.0).
            const float starRadius = 21.0f;
            var vx = new int[5];
            var vy = new int[5];
            for (int i = 0; i < 5; i++)
            {
                float a = -Mathf.PI * 0.5f + i * (2f * Mathf.PI / 5f);
                vx[i] = Mathf.RoundToInt(half + Mathf.Cos(a) * starRadius);
                vy[i] = Mathf.RoundToInt(half + Mathf.Sin(a) * starRadius);
            }

            for (int i = 0; i < 5; i++)
            {
                int next = (i + 2) % 5;
                DrawPixelLine(pixels, size, size, vx[i], vy[i], vx[next], vy[next], Mid, Edge);
            }

            // Bright core nodes at the 5 pentagram vertices.
            for (int i = 0; i < 5; i++)
            {
                Plot(pixels, size, size, vx[i], vy[i], Core);
                Plot(pixels, size, size, vx[i] + 1, vy[i], Core);
                Plot(pixels, size, size, vx[i] - 1, vy[i], Core);
                Plot(pixels, size, size, vx[i], vy[i] + 1, Core);
                Plot(pixels, size, size, vx[i], vy[i] - 1, Core);
            }

            return pixels;
        }

        /// <summary>
        /// Builds a 32x64 tileable vertical pixel ember column with 3 slender flickering flame
        /// tongues and detached rising ember flecks so line-of-sight stays crisp in combat.
        /// </summary>
        public static Color32[] BuildEmberColumnPixels()
        {
            const int width = EmberColumnWidth;
            const int height = EmberColumnHeight;
            var pixels = new Color32[width * height];

            for (int y = 0; y < height; y++)
            {
                float v = (float)y / height;
                float phase = v * Mathf.PI * 2f;

                // Three slender weaving vertical ribbons: center main tongue + two flanking wisps.
                float centerX = 15.5f + Mathf.Sin(phase * 2f) * 2.1f;
                float leftX = 9.0f + Mathf.Sin(phase * 2f + 2.1f) * 1.8f;
                float rightX = 22.0f + Mathf.Sin(phase * 2f - 1.9f) * 1.8f;

                float centerHalfW = 2.4f + 0.7f * Mathf.Sin(phase * 3f);
                float sideHalfW = 1.45f + 0.45f * Mathf.Cos(phase * 4f);

                for (int x = 0; x < width; x++)
                {
                    Color32 color = Clear;

                    float dc = Mathf.Abs(x - centerX);
                    float dl = Mathf.Abs(x - leftX);
                    float dr = Mathf.Abs(x - rightX);

                    if (dc <= centerHalfW)
                    {
                        color = dc <= 0.85f ? Core : (dc <= centerHalfW * 0.65f ? Mid : Edge);
                    }
                    else if (dl <= sideHalfW || dr <= sideHalfW)
                    {
                        float d = Mathf.Min(dl, dr);
                        // Break side wisps periodically for a jagged pixel-fire silhouette.
                        if (((y + (dl < dr ? 0 : 5)) % 9) < 7)
                        {
                            color = d <= 0.55f ? Mid : Edge;
                        }
                    }

                    pixels[y * width + x] = color;
                }
            }

            // Stamp detached rising ember pixels along the outer margins.
            int[,] flecks =
            {
                { 4, 6 }, { 27, 12 }, { 6, 22 }, { 25, 29 },
                { 5, 39 }, { 26, 45 }, { 7, 54 }, { 24, 59 },
                { 12, 16 }, { 19, 34 }, { 13, 50 }, { 20, 8 }
            };
            for (int i = 0; i < flecks.GetLength(0); i++)
            {
                int fx = flecks[i, 0];
                int fy = flecks[i, 1];
                Plot(pixels, width, height, fx, fy, i % 3 == 0 ? Core : Mid);
                Plot(pixels, width, height, fx, (fy + 1) % height, Edge);
            }

            return pixels;
        }

        /// <summary>
        /// Builds a 32x32 camera-facing gothic pixel-art aerial rift ring for Flying Eye spawns:
        /// hollow center, serrated occult rim, 6 rune spikes, and orbiting spark flecks.
        /// </summary>
        public static Color32[] BuildAirRiftPixels()
        {
            const int size = AirRiftSize;
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - half;
                float dy = y - half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float angle = Mathf.Atan2(dy, dx);

                // Serrated 6-lobe gothic rift perimeter.
                float serration = 1.25f * Mathf.Sin(angle * 6f);
                float innerR = 8.4f + serration * 0.5f;
                float outerR = 11.8f + serration;

                Color32 color = Clear;
                if (r >= innerR && r <= outerR)
                {
                    float bandT = (r - innerR) / Mathf.Max(0.01f, outerR - innerR);
                    color = bandT < 0.28f ? Core : (bandT < 0.72f ? Mid : Edge);
                }

                // 6 outward rune teeth along the rift lobes.
                float lobe = Mathf.Cos(angle * 6f);
                if (lobe > 0.90f && r >= 11.4f && r <= 14.8f)
                {
                    color = r >= 13.4f ? Core : Mid;
                }

                // Small 4-point center spark showing the exact spawn focal point.
                float ax = Mathf.Abs(dx);
                float ay = Mathf.Abs(dy);
                if ((ax <= 0.7f && ay <= 3.2f) || (ay <= 0.7f && ax <= 3.2f))
                {
                    color = (ax + ay) <= 1.6f ? Core : Mid;
                }

                pixels[y * size + x] = color;
            }

            return pixels;
        }

        /// <summary>Creates a unit horizontal quad on the XZ plane (-0.5..0.5, facing +Y).</summary>
        public static Mesh CreateGroundQuadMesh()
        {
            var mesh = new Mesh { name = "SpawnOccultGroundQuad", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3( 0.5f, 0f, -0.5f),
                new Vector3( 0.5f, 0f,  0.5f),
                new Vector3(-0.5f, 0f,  0.5f)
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
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(1.2f, 0.2f, 1.2f));
            return mesh;
        }

        /// <summary>Creates two intersecting vertical quads (X and Z planes, Y from 0 to 1).</summary>
        public static Mesh CreateCrossedColumnMesh()
        {
            var mesh = new Mesh { name = "SpawnEmberCrossedColumn", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(new[]
            {
                // Quad A (XY plane)
                new Vector3(-0.5f, 0f, 0f),
                new Vector3( 0.5f, 0f, 0f),
                new Vector3( 0.5f, 1f, 0f),
                new Vector3(-0.5f, 1f, 0f),
                // Quad B (ZY plane)
                new Vector3(0f, 0f, -0.5f),
                new Vector3(0f, 0f,  0.5f),
                new Vector3(0f, 1f,  0.5f),
                new Vector3(0f, 1f, -0.5f)
            });
            mesh.SetUVs(0, new[]
            {
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f)
            });
            mesh.SetTriangles(new[]
            {
                0, 2, 1, 0, 3, 2,
                4, 6, 5, 4, 7, 6
            }, 0);
            mesh.RecalculateNormals();
            mesh.bounds = new Bounds(new Vector3(0f, 0.5f, 0f), new Vector3(1.2f, 1.2f, 1.2f));
            return mesh;
        }

        private static void DrawPixelLine(
            Color32[] pixels, int width, int height,
            int x0, int y0, int x1, int y1,
            Color32 centerColor, Color32 borderColor)
        {
            int dx = Mathf.Abs(x1 - x0);
            int dy = Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                // 1px dark gothic outline around the crisp center stroke
                PlotIfEmpty(pixels, width, height, x0 + 1, y0, borderColor);
                PlotIfEmpty(pixels, width, height, x0 - 1, y0, borderColor);
                PlotIfEmpty(pixels, width, height, x0, y0 + 1, borderColor);
                PlotIfEmpty(pixels, width, height, x0, y0 - 1, borderColor);
                Plot(pixels, width, height, x0, y0, centerColor);

                if (x0 == x1 && y0 == y1) break;
                int e2 = err * 2;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        private static void PlotIfEmpty(Color32[] pixels, int width, int height, int x, int y, Color32 color)
        {
            if ((uint)x < (uint)width && (uint)y < (uint)height && pixels[y * width + x].a == 0)
                pixels[y * width + x] = color;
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
