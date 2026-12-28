using RetroFPS.Combat;
using UnityEngine;

namespace RetroFPS
{
    /// <summary>Null-safe Flying Eye presentation, independent of combat decisions.</summary>
    [DisallowMultipleComponent]
    public sealed class FlyingEyeView : MonoBehaviour
    {
        [Tooltip("Replaceable art subtree.")] [SerializeField] private Transform visualRoot;
        [Tooltip("Art renderers receiving body tints and flashes.")] [SerializeField] private Renderer[] tintRenderers;
        [Tooltip("Art renderers receiving charge glow.")] [SerializeField] private Renderer[] glowRenderers;
        [Tooltip("Projectile origin.")] [SerializeField] private Transform fireSocket;
        [Tooltip("Charge presentation origin.")] [SerializeField] private Transform telegraphSocket;
        [Tooltip("Death effect origin.")] [SerializeField] private Transform deathFxSocket;
        [Tooltip("Prebuilt pixel charge orb.")] [SerializeField] private Transform chargeOrb;
        [Tooltip("Charge orb tint renderer.")] [SerializeField] private Renderer chargeOrbRenderer;
        [Tooltip("Prebuilt rotating pixel occult ring for heavy charge.")] [SerializeField] private Transform chargeRing;
        [Tooltip("Charge ring renderer.")] [SerializeField] private Renderer chargeRingRenderer;
        [Tooltip("Prebuilt inward-converging pixel ember particles during charge.")] [SerializeField] private ParticleSystem chargeParticles;
        [Tooltip("Prebuilt world-space heavy aim line.")] [SerializeField] private LineRenderer aimLine;
        [Tooltip("Light charge colour (crimson blood-bolt matching bat eyes).")] [SerializeField] private Color lightColor = new Color(0.92f, 0.10f, 0.14f);
        [Tooltip("Heavy charge colour (brimstone hellfire ember).")] [SerializeField] private Color heavyColor = new Color(1f, 0.35f, 0.05f);
        [Tooltip("Locked heavy aim line colour.")] [SerializeField] private Color lockedColor = new Color(1f, 0.96f, 0.78f);
        [Tooltip("Grounded flicker colour.")] [SerializeField] private Color groundedColor = new Color(1f, 0.9f, 0.2f);
        [Tooltip("Charge orb scale at windup start.")] [SerializeField] private float chargeMinScale = 0.1f;
        [Tooltip("Charge orb scale at launch.")] [SerializeField] private float chargeMaxScale = 1f;
        [Tooltip("Light charge orb max scale as a fraction of the heavy max scale.")] [SerializeField, Range(0.05f, 1f)] private float lightChargeScaleFraction = 0.48f;
        [Tooltip("Charge pulse frequency in radians per second.")] [SerializeField] private float pulseFrequency = 18f;
        [Tooltip("Charge pulse brightness variation.")] [SerializeField] private float pulseAmplitude = 0.25f;
        [Tooltip("Charge glow brightness at full windup.")] [SerializeField] private float glowIntensity = 3f;
        [Tooltip("Grounded flicker frequency in radians per second.")] [SerializeField] private float groundedFlickerFrequency = 24f;
        [Tooltip("Grounded tint strength at flicker minimum.")] [SerializeField] private float groundedMinTint = 0.35f;
        [Tooltip("Forward fire offset without a socket.")] [SerializeField] private float fallbackFireOffset = 0.65f;

        [Header("Pixel Telegraph Tuning")]
        [SerializeField, Min(0.01f)] private float aimLineBaseWidth = 0.045f;
        [SerializeField, Min(0.01f)] private float aimLineLockedWidth = 0.075f;
        [SerializeField, Min(0.1f)] private float heavyRingStartScale = 1.85f;
        [SerializeField, Min(0.1f)] private float heavyRingEndScale = 1.08f;
        [SerializeField, Min(0f)] private float lightEmberSpawnRate = 24f;
        [SerializeField, Min(0f)] private float heavyEmberSpawnRate = 52f;

        [Header("Bat flight")]
        [SerializeField, Min(0f)] private float flutterHz = 7f;
        [SerializeField, Range(0f, 0.2f)] private float flutterAmplitude = 0.04f;
        [SerializeField, Min(0f)] private float bobHeight = 0.025f;
        [SerializeField, Min(0f)] private float bankDegrees = 18f;
        [SerializeField, Min(0f)] private float pitchDegrees = 10f;
        [SerializeField, Min(0.01f)] private float fullTiltSpeed = 5f;
        [SerializeField, Min(0f)] private float tiltResponse = 9f;
        [SerializeField] private float chargeLean = 12f;
        [SerializeField] private float shudderDegrees = 2f;
        [SerializeField] private float slumpDegrees = 32f;
        [SerializeField, Range(0f, 1f)] private float bodyGlowScale = 0.45f;

        private static Texture2D _sharedLightOrbTex;
        private static Texture2D _sharedHeavyOrbTex;
        private static Texture2D _sharedRuneRingTex;
        private static Texture2D _sharedAimLineTex;
        private static int _phaseCounter;

        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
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
        private static readonly int ScrollSpeedId = Shader.PropertyToID("_ScrollSpeed");
        private static readonly int TileDensityId = Shader.PropertyToID("_TileDensity");

        private Vector3 _lastPosition;
        private bool _hasLastPosition;
        private float _pitch;
        private float _roll;
        private bool[] _sharedGlow;
        private bool[] _sharedTint;

        private MaterialPropertyBlock _block;
        private Color[] _baseTints;
        private Color[] _baseGlows;
        private Color[] _baseTintEmission;
        private Color[] _baseGlowEmission;
        private ParticleSystem.EmitParams _emberEmitParams;
        private float _emberSpawnAccumulator;
        private float _framePhaseOffset;
        private float _elapsed;
        private float _flashRemaining;
        private Color _flashColor;
        private bool _visible = true;
        private bool _grounded;
        private bool _windup;
        private bool _locked;
        private FlyingEyeAttack _kind;
        private float _progress;
        private Vector3 _aimPoint;

        /// <summary>World projectile origin, with a fallback for incomplete art.</summary>
        public Vector3 FirePosition => fireSocket != null ? fireSocket.position : transform.position + transform.forward * fallbackFireOffset;
        /// <summary>World death effect origin.</summary>
        public Vector3 DeathFxPosition => deathFxSocket != null ? deathFxSocket.position : transform.position;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSharedTextures()
        {
            ReleaseTexture(ref _sharedLightOrbTex);
            ReleaseTexture(ref _sharedHeavyOrbTex);
            ReleaseTexture(ref _sharedRuneRingTex);
            ReleaseTexture(ref _sharedAimLineTex);
        }

        private static void ReleaseTexture(ref Texture2D tex)
        {
            if (tex == null) return;
            if (Application.isPlaying) Destroy(tex);
            else DestroyImmediate(tex);
            tex = null;
        }

        private static void EnsureSharedTextures()
        {
            if (_sharedLightOrbTex == null) _sharedLightOrbTex = PixelBatAttackTextures.CreateLightOrbSheet();
            if (_sharedHeavyOrbTex == null) _sharedHeavyOrbTex = PixelBatAttackTextures.CreateHeavyOrbSheet();
            if (_sharedRuneRingTex == null) _sharedRuneRingTex = PixelBatAttackTextures.CreateOccultRuneRingTexture();
            if (_sharedAimLineTex == null) _sharedAimLineTex = PixelBatAttackTextures.CreateAimLineTexture();
        }

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _framePhaseOffset = (_phaseCounter++ % 16) / 16f;
            CacheColors(tintRenderers, out _baseTints, out _baseTintEmission);
            CacheColors(glowRenderers, out _baseGlows, out _baseGlowEmission);
            _sharedTint = new bool[_baseTints.Length];
            for (int i = 0; i < _sharedTint.Length; i++)
                _sharedTint[i] = glowRenderers != null && System.Array.IndexOf(glowRenderers, tintRenderers[i]) >= 0;
            _sharedGlow = new bool[_baseGlows.Length];
            for (int i = 0; i < _sharedGlow.Length; i++)
                _sharedGlow[i] = tintRenderers != null && System.Array.IndexOf(tintRenderers, glowRenderers[i]) >= 0;
            HideWindup();
        }

        private void OnEnable() => ResetFlight();

        private void ResetFlight()
        {
            _elapsed = _pitch = _roll = 0f;
            _hasLastPosition = false;
            _lastPosition = Vector3.zero;
            if (visualRoot == null) return;
            visualRoot.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            visualRoot.localScale = Vector3.one;
        }

        private static void CacheColors(Renderer[] renderers, out Color[] colors, out Color[] emission)
        {
            int count = renderers != null ? renderers.Length : 0;
            colors = new Color[count];
            emission = new Color[count];
            for (int i = 0; i < count; i++)
            {
                Material material = renderers[i] != null ? renderers[i].sharedMaterial : null;
                colors[i] = material != null && material.HasProperty(BaseColorId) ? material.GetColor(BaseColorId) :
                    material != null && material.HasProperty(ColorId) ? material.GetColor(ColorId) : Color.white;
                emission[i] = material != null && material.HasProperty(EmissionColorId) ? material.GetColor(EmissionColorId) : Color.black;
            }
        }

        /// <summary>Displays charge progress and the heavy aim prediction or lock.</summary>
        public void ShowWindup(FlyingEyeAttack kind, float progress01, Vector3 aimPoint, bool aimLocked)
        {
            _windup = true;
            _kind = kind;
            _progress = Mathf.Clamp01(progress01);
            _aimPoint = aimPoint;
            _locked = aimLocked;
            Render();
        }

        /// <summary>Hides charge effects after launch, cancellation, disable or respawn.</summary>
        public void HideWindup()
        {
            _windup = false;
            _locked = false;
            _emberSpawnAccumulator = 0f;
            if (chargeOrb != null)
            {
                chargeOrb.localScale = Vector3.zero;
                chargeOrb.gameObject.SetActive(false);
            }
            if (chargeRing != null)
            {
                chargeRing.localScale = Vector3.zero;
                chargeRing.gameObject.SetActive(false);
            }
            if (chargeParticles != null)
            {
                chargeParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
            if (aimLine != null)
            {
                aimLine.startWidth = 0.04f;
                aimLine.endWidth = 0.04f;
                aimLine.enabled = false;
            }
            Render();
        }

        /// <summary>Displays a temporary hit or stun flash.</summary>
        public void Flash(Color color, float seconds)
        {
            _flashColor = color;
            _flashRemaining = Mathf.Max(0f, seconds);
            Render();
        }

        /// <summary>Enables or clears the grounded yellow flicker.</summary>
        public void SetGrounded(bool grounded)
        {
            _grounded = grounded;
            _flashRemaining = 0f;
            Render();
        }

        /// <summary>Shows or hides art and clears transient effects for pooled reuse.</summary>
        public void SetVisible(bool visible)
        {
            _visible = visible;
            _flashRemaining = 0f;
            _grounded = false;
            if (visible) ResetFlight();
            if (visualRoot != null) visualRoot.gameObject.SetActive(visible);
            SetRendererVisibility(tintRenderers, visible);
            SetRendererVisibility(glowRenderers, visible);
            HideWindup();
        }

        /// <summary>Advances presentation using the simulation delta supplied by the AI.</summary>
        public void Tick(float dt)
        {
            _elapsed += dt;
            if (_visible && visualRoot != null && dt > 0f) AnimateFlight(dt);
            if (_visible && _windup && dt > 0f) EmitConvergingChargeEmbers(dt);
            _flashRemaining = Mathf.Max(0f, _flashRemaining - dt);
            Render();
        }

        private void EmitConvergingChargeEmbers(float dt)
        {
            if (chargeParticles == null) return;
            bool heavy = _kind == FlyingEyeAttack.Heavy;
            float rate = (heavy ? heavyEmberSpawnRate : lightEmberSpawnRate) * Mathf.Lerp(0.55f, 1.45f, _progress);
            _emberSpawnAccumulator += rate * dt;
            int count = Mathf.Min(6, (int)_emberSpawnAccumulator);
            if (count <= 0) return;
            _emberSpawnAccumulator -= count;

            Vector3 center = telegraphSocket != null ? telegraphSocket.position : FirePosition;
            float minRadius = heavy ? 0.55f : 0.35f;
            float maxRadius = heavy ? 1.25f : 0.72f;
            Color primary = _locked ? PixelBatAttackTextures.LockedMidColor : (heavy ? heavyColor : lightColor);
            Color hotCore = _locked ? PixelBatAttackTextures.LockedCoreColor : (heavy ? PixelBatAttackTextures.HeavyCoreColor : PixelBatAttackTextures.LightCoreColor);
            Color darkRim = heavy ? PixelBatAttackTextures.HeavyEdgeColor : PixelBatAttackTextures.LightEdgeColor;

            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Random.onUnitSphere;
                float radius = Random.Range(minRadius, maxRadius);
                float lifetime = Random.Range(0.16f, 0.28f);
                Vector3 spawnPos = center + dir * radius;
                _emberEmitParams.position = spawnPos;
                _emberEmitParams.velocity = (center - spawnPos) / lifetime;
                _emberEmitParams.startLifetime = lifetime;
                _emberEmitParams.startSize = heavy ? Random.Range(0.08f, 0.16f) : Random.Range(0.06f, 0.12f);
                float roll = Random.value;
                _emberEmitParams.startColor = roll < 0.28f ? hotCore : (roll < 0.82f ? primary : darkRim);
                chargeParticles.Emit(_emberEmitParams, 1);
            }
        }

        private void AnimateFlight(float dt)
        {
            Vector3 position = transform.position;
            Vector3 motion = _hasLastPosition
                ? transform.InverseTransformDirection(position - _lastPosition) / (dt * fullTiltSpeed)
                : Vector3.zero;
            _lastPosition = position;
            _hasLastPosition = true;

            float blend = 1f - Mathf.Exp(-tiltResponse * dt);
            float pitch = pitchDegrees * Mathf.Clamp(motion.z - motion.y, -1f, 1f);
            float roll = -bankDegrees * Mathf.Clamp(motion.x, -1f, 1f);
            _pitch = Mathf.Lerp(_pitch, _grounded ? slumpDegrees : pitch, blend);
            _roll = Mathf.Lerp(_roll, _grounded ? -slumpDegrees * 0.6f : roll, blend);

            float phase = _elapsed * (2f * Mathf.PI * flutterHz);
            float beat = _grounded ? 0f : Mathf.Sin(phase);
            float stretch = beat * flutterAmplitude;
            float charge = _windup && !_grounded ? _progress * (_kind == FlyingEyeAttack.Heavy ? 1f : 0.55f) : 0f;
            float twitch = shudderDegrees * Mathf.Sin(phase * 2.3f) * (_grounded ? 0.5f : charge);
            float height = _grounded ? -bobHeight : beat * bobHeight;
            visualRoot.SetLocalPositionAndRotation(Vector3.up * height,
                Quaternion.Euler(_pitch + charge * chargeLean, 0f, _roll + twitch));
            visualRoot.localScale = Vector3.one + (Vector3.right - Vector3.up) * stretch;
        }

        private static void SetRendererVisibility(Renderer[] renderers, bool visible)
        {
            if (renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].enabled = visible;
        }

        private void Render()
        {
            if (_block == null) return; // Safe even if the AI's Awake runs first.
            bool heavy = _windup && _kind == FlyingEyeAttack.Heavy;
            bool charging = _windup;
            // Stepped retro pulse cadence so charge feels crisp and arcade-faithful.
            float steppedWave = Mathf.Round(Mathf.Sin(_elapsed * pulseFrequency) * 2f) * 0.5f;
            float pulse = 1f + steppedWave * pulseAmplitude;
            Color chargeColor = _kind == FlyingEyeAttack.Heavy ? heavyColor : lightColor;
            float maxScale = heavy ? chargeMaxScale * 1.15f : chargeMaxScale * lightChargeScaleFraction;

            // Shared renderers are drawn once in the glow pass, with both effects composed.
            ApplyArt(tintRenderers, _baseTints, _baseTintEmission, charging ? _progress : 0f, chargeColor, false);
            ApplyArt(glowRenderers, _baseGlows, _baseGlowEmission, charging ? _progress : 0f, chargeColor, true);

            if (charging && (chargeOrbRenderer != null || chargeRingRenderer != null || aimLine != null))
            {
                EnsureSharedTextures();
            }

            Vector3 orbPos = telegraphSocket != null ? telegraphSocket.position : FirePosition;
            if (chargeOrb != null)
            {
                bool showOrb = _visible && charging;
                chargeOrb.gameObject.SetActive(showOrb);
                if (showOrb)
                {
                    float orbScale = Mathf.Lerp(chargeMinScale, maxScale, _progress) * Mathf.Lerp(0.92f, 1.08f, (steppedWave + 1f) * 0.5f);
                    chargeOrb.localScale = Vector3.one * orbScale;
                    chargeOrb.position = orbPos;
                }
                else
                {
                    chargeOrb.localScale = Vector3.zero;
                }
            }

            if (chargeOrbRenderer != null && charging)
            {
                Color core = _locked ? PixelBatAttackTextures.LockedCoreColor : (heavy ? PixelBatAttackTextures.HeavyCoreColor : PixelBatAttackTextures.LightCoreColor);
                Color mid = _locked ? PixelBatAttackTextures.LockedMidColor : chargeColor;
                Color edge = _locked ? PixelBatAttackTextures.LockedEdgeColor : (heavy ? PixelBatAttackTextures.HeavyEdgeColor : PixelBatAttackTextures.LightEdgeColor);
                float glow = (_locked ? glowIntensity * 1.15f : glowIntensity * 0.80f) * pulse;
                ApplyPixelOrbProperties(
                    chargeOrbRenderer,
                    heavy ? _sharedHeavyOrbTex : _sharedLightOrbTex,
                    mid, core, mid, edge,
                    glow,
                    heavy ? PixelBatAttackTextures.HeavyFrameCount : PixelBatAttackTextures.LightFrameCount,
                    heavy ? 12f : 14f,
                    0f, 0f,
                    Mathf.Lerp(0.28f, 1f, _progress),
                    heavy ? PixelBatAttackTextures.HeavyFrameSize : PixelBatAttackTextures.LightFrameSize,
                    0.02f);
            }

            if (chargeRing != null)
            {
                bool showRing = _visible && heavy;
                chargeRing.gameObject.SetActive(showRing);
                if (showRing)
                {
                    float ringScale = Mathf.Lerp(heavyRingStartScale, heavyRingEndScale, _progress) * chargeMaxScale;
                    if (_locked) ringScale *= 1.08f;
                    chargeRing.localScale = Vector3.one * ringScale;
                    chargeRing.position = orbPos;
                }
                else
                {
                    chargeRing.localScale = Vector3.zero;
                }
            }

            if (chargeRingRenderer != null && heavy)
            {
                Color ringCore = _locked ? PixelBatAttackTextures.LockedCoreColor : PixelBatAttackTextures.HeavyCoreColor;
                Color ringMid = _locked ? PixelBatAttackTextures.LockedMidColor : heavyColor;
                Color ringEdge = _locked ? PixelBatAttackTextures.LockedEdgeColor : PixelBatAttackTextures.HeavyEdgeColor;
                float spinSpeed = _locked ? 7.5f : Mathf.Lerp(2.2f, 5.6f, _progress);
                ApplyPixelOrbProperties(
                    chargeRingRenderer,
                    _sharedRuneRingTex,
                    ringMid, ringCore, ringMid, ringEdge,
                    (_locked ? 3.2f : 2.1f) * pulse,
                    1f, 0f,
                    spinSpeed, 16f,
                    Mathf.Lerp(0.35f, 1f, _progress),
                    PixelBatAttackTextures.RuneRingSize,
                    -0.04f);
            }

            if (aimLine != null)
            {
                aimLine.enabled = _visible && heavy;
                if (heavy)
                {
                    Vector3 start = FirePosition;
                    aimLine.SetPosition(0, start);
                    aimLine.SetPosition(1, _aimPoint);
                    float width = _locked ? aimLineLockedWidth : Mathf.Lerp(aimLineBaseWidth * 0.78f, aimLineBaseWidth * 1.15f, _progress);
                    aimLine.startWidth = width;
                    aimLine.endWidth = width * 0.72f;

                    Color lineOuter = _locked ? PixelBatAttackTextures.LockedMidColor : heavyColor;
                    Color lineCore = _locked ? lockedColor : PixelBatAttackTextures.HeavyCoreColor;
                    aimLine.startColor = Color.white;
                    aimLine.endColor = new Color(1f, 1f, 1f, _locked ? 0.95f : 0.55f);

                    float length = Vector3.Distance(start, _aimPoint);
                    float tileDensity = Mathf.Max(1f, length * 0.65f);
                    float scrollSpeed = _locked ? 13.5f : Mathf.Lerp(3.2f, 8.5f, _progress);

                    aimLine.GetPropertyBlock(_block);
                    _block.Clear();
                    if (_sharedAimLineTex != null) _block.SetTexture(MainTexId, _sharedAimLineTex);
                    _block.SetColor(BaseColorId, lineOuter);
                    _block.SetColor(ColorId, lineOuter);
                    _block.SetColor(CoreColorId, lineCore);
                    _block.SetColor(EmissionColorId, lineOuter * (_locked ? 2.8f : 2.0f));
                    _block.SetFloat(ScrollSpeedId, scrollSpeed);
                    _block.SetFloat(TileDensityId, tileDensity);
                    _block.SetFloat(GlowIntensityId, _locked ? 2.8f : 1.9f);
                    aimLine.SetPropertyBlock(_block);
                }
            }
        }

        private void ApplyPixelOrbProperties(Renderer target, Texture2D texture, Color baseColor,
            Color coreColor, Color midColor, Color edgeColor, float glow, float frameCount, float frameRate,
            float spinSpeed, float spinSteps, float chargeProgress, float pixelGridSize, float viewOffset)
        {
            target.GetPropertyBlock(_block);
            _block.Clear();
            if (texture != null) _block.SetTexture(MainTexId, texture);
            _block.SetColor(BaseColorId, baseColor);
            _block.SetColor(ColorId, baseColor);
            _block.SetColor(EmissionColorId, baseColor * glow);
            _block.SetColor(CoreColorId, coreColor);
            _block.SetColor(MidColorId, midColor);
            _block.SetColor(EdgeColorId, edgeColor);
            _block.SetFloat(UsePaletteId, 1f);
            _block.SetFloat(GlowIntensityId, glow);
            _block.SetFloat(FrameCountId, frameCount);
            _block.SetFloat(FrameRateId, frameRate);
            _block.SetFloat(FrameOffsetId, _framePhaseOffset);
            _block.SetFloat(SpinSpeedId, spinSpeed);
            _block.SetFloat(SpinStepsId, spinSteps);
            _block.SetFloat(ChargeProgressId, chargeProgress);
            _block.SetFloat(PixelGridSizeId, pixelGridSize);
            _block.SetFloat(ViewOffsetId, viewOffset);
            target.SetPropertyBlock(_block);
        }

        private void ApplyArt(Renderer[] renderers, Color[] baseColors, Color[] baseEmission,
            float charge, Color chargeColor, bool glow)
        {
            if (renderers == null || baseColors == null) return;
            float flicker = Mathf.Lerp(groundedMinTint, 1f,
                (Mathf.Sin(_elapsed * groundedFlickerFrequency) + 1f) * 0.5f);
            for (int i = 0; i < renderers.Length && i < baseColors.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (!glow && _sharedTint[i]) continue;
                bool body = glow && _sharedGlow[i];
                Color color = Color.Lerp(baseColors[i], chargeColor, body ? charge * 0.65f : charge);
                float brightness = glowIntensity * (body ? bodyGlowScale : 1f);
                Color emission = glow && !_grounded && _flashRemaining <= 0f
                    ? Color.Lerp(baseEmission[i], chargeColor * brightness, charge)
                    : baseEmission[i];
                if (_grounded) color = Color.Lerp(baseColors[i], groundedColor, flicker);
                if (_flashRemaining > 0f) color = _flashColor;
                Tint(renderers[i], color, emission);
            }
        }

        private void Tint(Renderer renderer, Color color, Color emission)
        {
            renderer.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            _block.SetColor(ColorId, color);
            _block.SetColor(EmissionColorId, emission);
            renderer.SetPropertyBlock(_block);
        }
    }
}
