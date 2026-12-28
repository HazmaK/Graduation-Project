using RetroFPS.Pause;
using UnityEngine;
using UnityEngine.Rendering;

namespace RetroFPS.Combat
{
    /// <summary>
    /// Zero-GC pooled gothic pixel-art Parry (Counter-Verdict) and telegraph glint VFX manager.
    /// Replaces the legacy solid cyan cylinder and primitive spheres with:
    /// - Hollow forged bone-gold pixel shockwave ring (unobstructed crosshair)
    /// - Razor-sharp 4-point pixel steel clash star flash
    /// - World-space pixel ember/spark burst + brief warm clash light
    /// Animates smoothly across parry hitstop using unscaled time while respecting GamePause.
    /// </summary>
    public static class ParryVFX
    {
        private const string PixelOrbShaderName = "RetroFPS/PixelOrbBillboard";
        private const int SlotCount = 4;

        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int CoreColorId = Shader.PropertyToID("_CoreColor");
        private static readonly int MidColorId = Shader.PropertyToID("_MidColor");
        private static readonly int EdgeColorId = Shader.PropertyToID("_EdgeColor");
        private static readonly int UsePaletteId = Shader.PropertyToID("_UsePalette");
        private static readonly int GlowIntensityId = Shader.PropertyToID("_GlowIntensity");
        private static readonly int FrameCountId = Shader.PropertyToID("_FrameCount");
        private static readonly int FrameRateId = Shader.PropertyToID("_FrameRate");
        private static readonly int FrameOffsetId = Shader.PropertyToID("_FrameOffset");
        private static readonly int SpinSpeedId = Shader.PropertyToID("_SpinSpeed");
        private static readonly int SpinStepsId = Shader.PropertyToID("_SpinSteps");
        private static readonly int ChargeProgressId = Shader.PropertyToID("_ChargeProgress");
        private static readonly int PixelGridSizeId = Shader.PropertyToID("_PixelGridSize");
        private static readonly int ViewOffsetId = Shader.PropertyToID("_ViewOffset");

        private static GameObject _root;
        private static ParryVfxRunner _runner;
        private static Mesh _quadMesh;
        private static Texture2D _ringTexture;
        private static Texture2D _starTexture;
        private static Texture2D _emberTexture;
        private static Material _billboardMaterial;
        private static Material _sparkMaterial;
        private static ParticleSystem _sparkSystem;
        private static ParticleSystem.EmitParams _sparkEmitParams;
        private static Light _clashLight;
        private static MaterialPropertyBlock _block;

        private struct BillboardSlot
        {
            public Transform Transform;
            public Renderer Renderer;
            public Texture2D Texture;
            public float Timer;
            public float Duration;
            public float StartScale;
            public float EndScale;
            public float PeakGlow;
            public float SpinSpeed;
            public float GridSize;
            public float ViewOffset;
            public Color Core;
            public Color Mid;
            public Color Edge;
            public bool Active;
        }

        private static readonly BillboardSlot[] RingSlots = new BillboardSlot[SlotCount];
        private static readonly BillboardSlot[] StarSlots = new BillboardSlot[SlotCount];
        private static int _nextRing;
        private static int _nextStar;
        private static float _lightTimer;
        private static float _lightDuration;
        private static float _lightPeakIntensity;

        /// <summary>Releases pooled parry VFX objects and runtime textures/materials.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetPool()
        {
            if (_root != null) _root.SetActive(false);
            Release(_root);
            Release(_quadMesh);
            Release(_ringTexture);
            Release(_starTexture);
            Release(_emberTexture);
            Release(_billboardMaterial);
            Release(_sparkMaterial);
            _root = null;
            _runner = null;
            _quadMesh = null;
            _ringTexture = null;
            _starTexture = null;
            _emberTexture = null;
            _billboardMaterial = null;
            _sparkMaterial = null;
            _sparkSystem = null;
            _clashLight = null;
            _block = null;
            _nextRing = 0;
            _nextStar = 0;
            _lightTimer = 0f;
            _lightDuration = 0f;
            for (int i = 0; i < SlotCount; i++)
            {
                RingSlots[i] = default;
                StarSlots[i] = default;
            }
        }

        /// <summary>
        /// Spawns a crisp gothic pixel-art Counter-Verdict clash (hollow forged-gold shockwave ring,
        /// 4-point steel spark cross, flying pixel embers, and brief warm clash light).
        /// </summary>
        public static void Spawn(Vector3 position, Vector3 forward, bool isProjectile = false)
        {
            EnsurePool();
            if (_root == null) return;

            // Keep the clash slightly offset along aim without blocking the crosshair center.
            Vector3 safeForward = forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;

            // 1. Hollow forged bone-gold pixel shockwave ring (zero solid fill in the middle).
            ActivateSlot(RingSlots, ref _nextRing, position,
                _ringTexture,
                duration: isProjectile ? 0.17f : 0.15f,
                startScale: 0.32f,
                endScale: isProjectile ? 1.55f : 1.25f,
                peakGlow: 2.6f,
                spinSpeed: isProjectile ? 4.8f : -4.2f,
                gridSize: 32f,
                viewOffset: 0.01f,
                PixelBatAttackTextures.ParryCoreColor,
                PixelBatAttackTextures.ParryMidColor,
                PixelBatAttackTextures.ParryEdgeColor);

            // 2. Crisp 4-point Sekiro/gothic steel clash flash star.
            ActivateSlot(StarSlots, ref _nextStar, position,
                _starTexture,
                duration: 0.11f,
                startScale: 0.22f,
                endScale: isProjectile ? 0.92f : 0.78f,
                peakGlow: 3.1f,
                spinSpeed: 0f,
                gridSize: 24f,
                viewOffset: 0.04f,
                PixelBatAttackTextures.ParryCoreColor,
                PixelBatAttackTextures.ParryMidColor,
                PixelBatAttackTextures.ParryEdgeColor);

            // 3. Flying pixel steel/gold/ember sparks.
            if (_sparkSystem != null)
            {
                int sparkCount = isProjectile ? 18 : 14;
                for (int i = 0; i < sparkCount; i++)
                {
                    Vector3 radial = Random.onUnitSphere;
                    // Bias sparks into a crisp clash fan around the deflection plane.
                    Vector3 fanDir = (radial - safeForward * (Vector3.Dot(radial, safeForward) * 0.45f) + safeForward * 0.35f).normalized;
                    _sparkEmitParams.position = position + radial * 0.10f;
                    _sparkEmitParams.velocity = fanDir * Random.Range(4.8f, 11.5f) + Vector3.up * Random.Range(0.4f, 2.2f);
                    _sparkEmitParams.startLifetime = Random.Range(0.16f, 0.30f);
                    _sparkEmitParams.startSize = Random.Range(0.08f, 0.16f);
                    float roll = Random.value;
                    _sparkEmitParams.startColor = roll < 0.35f
                        ? PixelBatAttackTextures.ParryCoreColor
                        : (roll < 0.80f ? PixelBatAttackTextures.ParryMidColor : PixelBatAttackTextures.ParryEdgeColor);
                    _sparkSystem.Emit(_sparkEmitParams, 1);
                }
            }

            // 4. Brief warm forged-gold clash light illuminating nearby stone & blade.
            if (_clashLight != null)
            {
                _clashLight.transform.position = position;
                _clashLight.color = PixelBatAttackTextures.ParryMidColor;
                _lightPeakIntensity = isProjectile ? 5.5f : 4.2f;
                _lightDuration = 0.06f;
                _lightTimer = _lightDuration;
                _clashLight.intensity = _lightPeakIntensity;
                _clashLight.enabled = true;
            }
        }

        /// <summary>
        /// Spawns a crisp 4-point pixel-art forged-gold "PARRY NOW!" glint at an enemy telegraph point.
        /// </summary>
        public static void SpawnGlint(Vector3 position)
        {
            EnsurePool();
            if (_root == null) return;

            ActivateSlot(StarSlots, ref _nextStar, position,
                _starTexture,
                duration: 0.20f,
                startScale: 0.16f,
                endScale: 0.78f,
                peakGlow: 2.9f,
                spinSpeed: 2.0f,
                gridSize: 24f,
                viewOffset: 0.04f,
                PixelBatAttackTextures.ParryCoreColor,
                PixelBatAttackTextures.ParryMidColor,
                PixelBatAttackTextures.ParryEdgeColor);
        }

        /// <summary>
        /// Spawns orbiting pixel-art forged-gold stun sparks above a stunned enemy's head.
        /// </summary>
        public static void SpawnStunEffect(Transform enemyTransform, float duration)
        {
            if (enemyTransform == null || duration <= 0f) return;
            EnsurePool();
            if (_billboardMaterial == null || _quadMesh == null) return;

            GameObject stunRoot = new GameObject("StunEffect_Crown");
            stunRoot.layer = 2;
            stunRoot.transform.SetParent(enemyTransform, false);
            stunRoot.transform.localPosition = new Vector3(0f, 2.05f, 0f);

            const int orbCount = 3;
            for (int i = 0; i < orbCount; i++)
            {
                GameObject spark = new GameObject($"Stun_PixelSpark_{i}") { layer = 2 };
                spark.transform.SetParent(stunRoot.transform, false);
                float angle = i * (360f / orbCount) * Mathf.Deg2Rad;
                spark.transform.localPosition = new Vector3(Mathf.Cos(angle) * 0.35f, 0f, Mathf.Sin(angle) * 0.35f);
                spark.transform.localScale = Vector3.one * 0.24f;
                spark.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
                MeshRenderer mr = spark.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _billboardMaterial;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                ApplyBillboardBlock(mr, _starTexture, PixelBatAttackTextures.ParryCoreColor,
                    PixelBatAttackTextures.ParryMidColor, PixelBatAttackTextures.ParryEdgeColor,
                    2.2f, 3.5f, 1f, 24f, 0.02f);
            }

            StunCrownAnim anim = stunRoot.AddComponent<StunCrownAnim>();
            anim.duration = duration;
        }

        private static void EnsurePool()
        {
            if (_root != null) return;

            _quadMesh = PixelBatAttackTextures.CreateBillboardQuadMesh("ParryPixelQuad");
            _ringTexture = PixelBatAttackTextures.CreateParryClashRingTexture();
            _starTexture = PixelBatAttackTextures.CreateParryClashStarTexture();
            _emberTexture = PixelBloodTextureGenerator.CreateEmberAtlas();
            _block = new MaterialPropertyBlock();

            Shader billboardShader = Shader.Find(PixelOrbShaderName)
                                  ?? Shader.Find("Universal Render Pipeline/Particles/Unlit")
                                  ?? Shader.Find("Sprites/Default")
                                  ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (billboardShader != null)
            {
                _billboardMaterial = new Material(billboardShader) { name = "Mat_ParryPixelClash (Shared)" };
                if (_billboardMaterial.HasProperty("_MainTex")) _billboardMaterial.SetTexture("_MainTex", _ringTexture);
                if (_billboardMaterial.HasProperty("_UsePalette")) _billboardMaterial.SetFloat("_UsePalette", 1f);
            }

            Shader sparkShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                              ?? Shader.Find("Sprites/Default")
                              ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (sparkShader != null)
            {
                _sparkMaterial = new Material(sparkShader) { name = "Mat_ParryPixelSparks (Shared)" };
                PixelBloodTextureGenerator.ApplyPixelBlendedMaterial(_sparkMaterial, _emberTexture, 0f,
                    (int)RenderQueue.Transparent + 24);
                if (_sparkMaterial.HasProperty("_ColorMode")) _sparkMaterial.SetFloat("_ColorMode", 0f);
            }

            _root = new GameObject("Parry VFX Pool");
            _root.hideFlags = HideFlags.HideInHierarchy;
            if (Application.isPlaying) Object.DontDestroyOnLoad(_root);
            _runner = _root.AddComponent<ParryVfxRunner>();

            for (int i = 0; i < SlotCount; i++)
            {
                RingSlots[i] = CreateBillboardSlot($"Parry_PixelRing_{i}");
                StarSlots[i] = CreateBillboardSlot($"Parry_PixelStar_{i}");
            }

            GameObject sparkObj = new GameObject("Parry_PixelSparks") { layer = 2 };
            sparkObj.transform.SetParent(_root.transform, false);
            _sparkSystem = ConfigureSparkSystem(sparkObj);

            GameObject lightObj = new GameObject("Parry_ClashLight");
            lightObj.transform.SetParent(_root.transform, false);
            _clashLight = lightObj.AddComponent<Light>();
            _clashLight.type = LightType.Point;
            _clashLight.range = 6.5f;
            _clashLight.intensity = 0f;
            _clashLight.enabled = false;
        }

        private static BillboardSlot CreateBillboardSlot(string slotName)
        {
            GameObject go = new GameObject(slotName) { layer = 2 };
            go.transform.SetParent(_root.transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = _quadMesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _billboardMaterial;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.SetActive(false);

            return new BillboardSlot { Transform = go.transform, Renderer = mr };
        }

        private static ParticleSystem ConfigureSparkSystem(GameObject host)
        {
            ParticleSystem ps = host.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = 0.24f;
            main.startSpeed = 0f;
            main.startSize = 0.12f;
            main.gravityModifier = 1.6f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.useUnscaledTime = true;
            main.maxParticles = 96;

            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = 4;
            sheet.numTilesY = 1;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = 0f;
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 0.999f);

            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 4.5f;
            limit.dampen = 0.14f;

            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 1f), new Keyframe(0.65f, 0.78f), new Keyframe(1f, 0f)));

            var renderer = host.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = _sparkMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return ps;
        }

        private static void ActivateSlot(BillboardSlot[] slots, ref int cursor, Vector3 position,
            Texture2D texture, float duration, float startScale, float endScale, float peakGlow,
            float spinSpeed, float gridSize, float viewOffset, Color core, Color mid, Color edge)
        {
            int idx = cursor;
            cursor = (cursor + 1) % SlotCount;
            ref BillboardSlot slot = ref slots[idx];
            if (slot.Transform == null || slot.Renderer == null) return;

            slot.Texture = texture;
            slot.Timer = 0f;
            slot.Duration = Mathf.Max(0.02f, duration);
            slot.StartScale = startScale;
            slot.EndScale = endScale;
            slot.PeakGlow = peakGlow;
            slot.SpinSpeed = spinSpeed;
            slot.GridSize = gridSize;
            slot.ViewOffset = viewOffset;
            slot.Core = core;
            slot.Mid = mid;
            slot.Edge = edge;
            slot.Active = true;

            slot.Transform.SetPositionAndRotation(position, Quaternion.identity);
            slot.Transform.localScale = Vector3.one * startScale;
            ApplyBillboardBlock(slot.Renderer, texture, core, mid, edge, peakGlow, spinSpeed, 1f, gridSize, viewOffset);
            slot.Transform.gameObject.SetActive(true);
        }

        private static void TickSlots(BillboardSlot[] slots, float dt)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                ref BillboardSlot slot = ref slots[i];
                if (!slot.Active || slot.Transform == null || slot.Renderer == null) continue;

                slot.Timer += dt;
                float u = slot.Timer / slot.Duration;
                if (u >= 1f)
                {
                    slot.Active = false;
                    slot.Transform.gameObject.SetActive(false);
                    continue;
                }

                float inv = 1f - u;
                float easeOut = 1f - inv * inv * inv;
                float scale = Mathf.Lerp(slot.StartScale, slot.EndScale, easeOut);
                slot.Transform.localScale = Vector3.one * scale;

                // Crisp pixel-dithered dissolve over the second half of the flash.
                float dissolve = u < 0.35f ? 1f : Mathf.Clamp01((1f - u) / 0.65f);
                float glow = Mathf.Lerp(0.8f, slot.PeakGlow, inv * inv);
                ApplyBillboardBlock(slot.Renderer, slot.Texture, slot.Core, slot.Mid, slot.Edge,
                    glow, slot.SpinSpeed, dissolve, slot.GridSize, slot.ViewOffset);
            }
        }

        private static void TickAll(float dt)
        {
            TickSlots(RingSlots, dt);
            TickSlots(StarSlots, dt);

            if (_lightTimer > 0f && _clashLight != null)
            {
                _lightTimer -= dt;
                if (_lightTimer <= 0f)
                {
                    _clashLight.intensity = 0f;
                    _clashLight.enabled = false;
                }
                else
                {
                    _clashLight.intensity = _lightPeakIntensity * (_lightTimer / Mathf.Max(0.001f, _lightDuration));
                }
            }
        }

        private static void ApplyBillboardBlock(Renderer renderer, Texture2D texture,
            Color core, Color mid, Color edge, float glow, float spinSpeed,
            float reveal, float gridSize, float viewOffset)
        {
            if (renderer == null || _block == null) return;
            _block.Clear();
            if (texture != null) _block.SetTexture(MainTexId, texture);
            _block.SetColor(BaseColorId, mid);
            _block.SetColor(ColorId, mid);
            _block.SetColor(CoreColorId, core);
            _block.SetColor(MidColorId, mid);
            _block.SetColor(EdgeColorId, edge);
            _block.SetFloat(UsePaletteId, 1f);
            _block.SetFloat(GlowIntensityId, glow);
            _block.SetFloat(FrameCountId, 1f);
            _block.SetFloat(FrameRateId, 0f);
            _block.SetFloat(FrameOffsetId, 0f);
            _block.SetFloat(SpinSpeedId, spinSpeed);
            _block.SetFloat(SpinStepsId, 16f);
            _block.SetFloat(ChargeProgressId, reveal);
            _block.SetFloat(PixelGridSizeId, gridSize);
            _block.SetFloat(ViewOffsetId, viewOffset);
            renderer.SetPropertyBlock(_block);
        }

        private static void Release(Object resource)
        {
            if (resource == null) return;
            if (Application.isPlaying) Object.Destroy(resource);
            else Object.DestroyImmediate(resource);
        }

        private sealed class ParryVfxRunner : MonoBehaviour
        {
            private void Update()
            {
                if (GamePause.IsPaused) return;
                // Unscaled delta keeps the crisp parry clash animating cleanly during the 0.10 s hitstop.
                float dt = Time.unscaledDeltaTime;
                if (dt > 0f) TickAll(Mathf.Min(dt, 0.05f));
            }
        }

        private sealed class StunCrownAnim : MonoBehaviour
        {
            public float duration = 2.0f;
            private float _timer;

            private void Update()
            {
                if (GamePause.IsSimulationBlocked) return;
                _timer += Time.deltaTime;
                transform.Rotate(Vector3.up, 240f * Time.deltaTime, Space.Self);
                if (_timer >= duration) Release(gameObject);
            }
        }
    }
}
