using System.Collections.Generic;
using RetroFPS.Combat;
using RetroFPS.Pause;
using RetroFPS.Run.Cards;
using RetroFPS.Run.Meta;
using RetroFPS.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RetroFPS
{
    /// <summary>Enemy projectile with swept collision, parrying and optional pooled pixel Eye-orb settings.</summary>
    public class EnemyProjectile : MonoBehaviour
    {
        [Header("Flight")]
        [SerializeField, Tooltip("Travel speed in metres per second.")] private float speed = 14f;
        [SerializeField, Tooltip("Damage before reflection multipliers.")] private float damage = 18f;
        [SerializeField, Tooltip("Flight lifetime in seconds.")] private float lifetime = 5f;
        [SerializeField, Tooltip("Swept collision radius in metres.")] private float collisionRadius = 0.35f;
        [SerializeField, Tooltip("Uniform scale supplied by a pooled launch.")] private float visualScale = 0.40f;
        [SerializeField, Tooltip("Whether this launch is a heavy orb.")] private bool heavy;
        [SerializeField, Tooltip("Reflected homing turn rate in degrees per second.")] private float reflectHomingDegPerSec;
        [SerializeField, Tooltip("Maximum angle to the shooter permitting homing; 180 permits all directions.")]
        private float reflectHomingMaxAngle = 180f;
        [SerializeField, Tooltip("Unreflected homing turn rate in degrees per second (0 disables).")]
        private float homingTurnRate;
        [SerializeField, Tooltip("Distance in metres where unreflected homing permanently disengages.")]
        private float homingStopDistance = 4.5f;
        [SerializeField, Tooltip("Maximum seconds unreflected homing remains active.")]
        private float homingMaxDuration = 2.6f;
        [SerializeField, Tooltip("Maximum angle in degrees permitting unreflected homing before disengaging.")]
        private float homingMaxAngle = 65f;

        [Header("Appearance")]
        [SerializeField, Tooltip("Fallback scale for legacy projectiles with zero local scale.")] private float fallbackScale = 0.40f;
        [SerializeField, Tooltip("Scale of a reflected light orb or legacy sword.")] private float deflectedScale = 0.55f;
        [SerializeField, Tooltip("Scale multiplier for a reflected heavy orb.")] private float heavyDeflectScaleMultiplier = 1.15f;
        [SerializeField, Tooltip("Orb pulse angular frequency.")] private float pulseFrequency = 18f;
        [SerializeField, Tooltip("Orb pulse scale amplitude.")] private float pulseAmplitude = 0.12f;
        [SerializeField, Tooltip("Reflected orb tint.")] private Color deflectedColor = new Color(0.15f, 0.95f, 1f);
        [SerializeField, Tooltip("Unreflected light trail duration in seconds.")] private float trailTime = 0.22f;
        [SerializeField, Tooltip("Unreflected light trail starting width.")] private float trailStartWidth = 0.26f;
        [SerializeField, Tooltip("Heavy trail duration multiplier.")] private float heavyTrailTimeMultiplier = 1.45f;
        [SerializeField, Tooltip("Heavy trail width multiplier.")] private float heavyTrailWidthMultiplier = 1.85f;
        [SerializeField, Tooltip("Trail ending width.")] private float trailEndWidth = 0.03f;
        [SerializeField, Tooltip("Minimum distance between trail vertices.")] private float trailMinVertexDistance = 0.05f;
        [SerializeField, Tooltip("Reflected trail duration in seconds.")] private float deflectedTrailTime = 0.32f;
        [SerializeField, Tooltip("Reflected trail starting width.")] private float deflectedTrailStartWidth = 0.36f;

        [Header("Reflected hit feedback")]
        [SerializeField, Tooltip("Reflected impact hitstop duration in seconds.")] private float reflectedHitstopDuration = 0.08f;
        [SerializeField, Tooltip("Reflected impact hitstop time scale.")] private float reflectedHitstopTimeScale = 0.02f;
        [SerializeField, Tooltip("Guard break duration caused by a reflected heavy orb.")]
        private float reflectedGuardBreakDuration = 3f;

        private static readonly List<EnemyProjectile> _activeProjectiles = new List<EnemyProjectile>(128);
        private static PlayerParryController[] _playerParries;
        private static readonly Dictionary<Transform, ShooterBinding> ShooterBindings = new Dictionary<Transform, ShooterBinding>(128);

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

        private static readonly Gradient LightTrailGradient = CreateLightTrailGradient();
        private static readonly Gradient HeavyTrailGradient = CreateHeavyTrailGradient();
        private static readonly Gradient DeflectedTrailGradient = CreateDeflectedTrailGradient();

        private Transform _shooter;
        private Transform _originalShooter;
        private Transform _homingTarget;
        private float _homingTargetYOffset;
        private bool _homingReleased;
        private IEncounterEnemy _originalEnemy;
        private IReflectPunishable _reflectPunishable;
        private float _age;
        private bool _hasImpacted;
        private bool _isDeflected;
        private bool _isPooled;
        private Renderer _renderer;
        private TrailRenderer _trail;
        private Transform _haloTransform;
        private Renderer _haloRenderer;
        private ParticleSystem _emberTrail;
        private ParticleSystem.EmitParams _emberEmitParams;
        private float _emberEmitAccumulator;
        private float _framePhaseOffset;
        private Color _launchColor = PixelBatAttackTextures.LightMidColor;
        private MaterialPropertyBlock _properties;
        private Vector3 _baseScale;
        private readonly RaycastHit[] _collisionHits = new RaycastHit[32];
        private readonly Collider[] _initialOverlaps = new Collider[32];

        private readonly struct ShooterBinding
        {
            internal IEncounterEnemy Enemy { get; }
            internal IReflectPunishable Punishable { get; }

            internal ShooterBinding(IEncounterEnemy enemy, IReflectPunishable punishable)
            {
                Enemy = enemy;
                Punishable = punishable;
            }

            internal bool HasDestroyedReference =>
                (Enemy is Object enemy && enemy == null) || (Punishable is Object punishable && punishable == null);
        }

        /// <summary>Currently enabled projectiles, shared with the player's parry scan.</summary>
        public static List<EnemyProjectile> ActiveProjectiles => _activeProjectiles;
        /// <summary>Whether this projectile has been reflected.</summary>
        public bool IsDeflected => _isDeflected;
        /// <summary>Current damage including any reflection multiplier.</summary>
        public float Damage => damage;
        /// <summary>Whether this launch is a heavy attack.</summary>
        public bool IsHeavy => heavy;
        /// <summary>Original shooter, retained after reflection.</summary>
        public Transform OriginalShooter => _originalShooter;

        /// <summary>Raised before damage when a reflected projectile impacts a collider.</summary>
        public static event System.Action<EnemyProjectile, Collider> OnDeflectedImpact;
        /// <summary>Raised after a reflected hit kills a previously living encounter enemy.</summary>
        public static event System.Action<EnemyProjectile, IEncounterEnemy> OnDeflectedKill;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetDeflectedImpactSubscribers()
        {
            OnDeflectedImpact = null;
            OnDeflectedKill = null;
            _activeProjectiles.Clear();
            _playerParries = null;
            ShooterBindings.Clear();
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (mode == LoadSceneMode.Single) ShooterBindings.Clear();
            CacheSceneShooters();
        }

        // Initialization only: also covers disabled enemies before their first pooled launch.
        internal static void WarmLaunchCaches(int capacity)
        {
            if (_activeProjectiles.Capacity < capacity) _activeProjectiles.Capacity = capacity;
            RefreshParryCache();
            CacheSceneShooters();
        }

        private static void CacheSceneShooters()
        {
            MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include);
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour behaviour = behaviours[i];
                if (behaviour == null) continue;
                IEncounterEnemy enemy = behaviour as IEncounterEnemy;
                IReflectPunishable punishable = behaviour as IReflectPunishable;
                if (enemy == null && punishable == null) continue;
                Transform owner = behaviour.transform;
                ShooterBindings.TryGetValue(owner, out ShooterBinding previous);
                ShooterBindings[owner] = new ShooterBinding(enemy ?? previous.Enemy, punishable ?? previous.Punishable);
            }
        }

        private static void RefreshParryCache()
        {
            bool refresh = _playerParries == null || _playerParries.Length == 0;
            if (!refresh)
            {
                for (int i = 0; i < _playerParries.Length; i++)
                {
                    if (_playerParries[i] != null) continue;
                    refresh = true;
                    break;
                }
            }
            if (refresh) _playerParries = FindObjectsByType<PlayerParryController>(FindObjectsInactive.Exclude);
        }

        private void OnEnable()
        {
            if (!_activeProjectiles.Contains(this)) _activeProjectiles.Add(this);
        }

        private void OnDisable() => _activeProjectiles.Remove(this);

        /// <summary>Initializes a legacy projectile without reflected homing or pooling.</summary>
        public void Initialize(Transform shooter, float projectileSpeed, float projectileDamage)
        {
            speed = projectileSpeed;
            damage = projectileDamage;
            heavy = false;
            reflectHomingDegPerSec = 0f;
            homingTurnRate = 0f;
            _homingTarget = null;
            _homingTargetYOffset = 0f;
            _homingReleased = true;
            _baseScale = transform.localScale != Vector3.zero ? transform.localScale : Vector3.one * fallbackScale;
            CacheVisuals();
            BeginLaunch(shooter);
        }

        internal void PrepareForPool(Renderer orbRenderer, TrailRenderer trail,
            Transform haloTransform = null, Renderer haloRenderer = null, ParticleSystem emberTrail = null)
        {
            _isPooled = true;
            _renderer = orbRenderer;
            _trail = trail;
            _haloTransform = haloTransform;
            _haloRenderer = haloRenderer;
            _emberTrail = emberTrail;
            _properties = new MaterialPropertyBlock();
            SetupTrail();
        }

        internal void InitializePooled(Transform shooter, in EnemyProjectileSettings settings, float framePhaseOffset = 0f)
        {
            speed = settings.Speed;
            damage = settings.Damage;
            collisionRadius = settings.CollisionRadius;
            lifetime = settings.Lifetime;
            visualScale = settings.VisualScale;
            heavy = settings.Heavy;
            reflectHomingDegPerSec = settings.ReflectHomingDegPerSec;
            reflectHomingMaxAngle = settings.ReflectHomingMaxAngle;
            _homingTarget = settings.HomingTarget;
            _homingTargetYOffset = settings.HomingTargetYOffset;
            homingTurnRate = settings.HomingTurnRate;
            homingStopDistance = settings.HomingStopDistance;
            homingMaxDuration = settings.HomingMaxDuration;
            homingMaxAngle = settings.HomingMaxAngle;
            _homingReleased = _homingTarget == null || homingTurnRate <= 0f;
            _launchColor = settings.Color;
            _framePhaseOffset = framePhaseOffset;
            _baseScale = Vector3.one * visualScale;
            transform.localScale = _baseScale;
            BeginLaunch(shooter);
            ApplyPixelOrbVisuals(settings.Color, heavy, false);
        }

        private void BeginLaunch(Transform shooter)
        {
            _shooter = _originalShooter = shooter;
            _originalEnemy = null;
            _reflectPunishable = null;
            if (shooter != null)
            {
                Transform owner = shooter;
                while (owner != null)
                {
                    if (ShooterBindings.TryGetValue(owner, out ShooterBinding binding) && !binding.HasDestroyedReference)
                    {
                        _originalEnemy = _originalEnemy ?? binding.Enemy;
                        _reflectPunishable = _reflectPunishable ?? binding.Punishable;
                    }
                    owner = owner.parent;
                }
                // Legacy callers and newly instantiated shooters may precede scene/prewarm registration.
                // Resolve each new shooter once; subsequent launches use cached interfaces.
                if (!ShooterBindings.ContainsKey(shooter))
                {
                    _originalEnemy = _originalEnemy ?? shooter.GetComponentInParent<IEncounterEnemy>();
                    _reflectPunishable = _reflectPunishable ?? shooter.GetComponentInParent<IReflectPunishable>();
                    ShooterBindings[shooter] = new ShooterBinding(_originalEnemy, _reflectPunishable);
                }
            }
            _age = 0f;
            _emberEmitAccumulator = 0f;
            _hasImpacted = false;
            _isDeflected = false;
            RefreshParryCache();
            SetupTrail();
            if (_trail != null) _trail.Clear();
            if (_emberTrail != null) _emberTrail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void CacheVisuals()
        {
            if (_renderer == null) _renderer = GetComponent<Renderer>();
            if (_properties == null) _properties = new MaterialPropertyBlock();
            if (_trail == null) _trail = GetComponent<TrailRenderer>();
            if (_trail == null) _trail = gameObject.AddComponent<TrailRenderer>();
        }

        private void SetupTrail()
        {
            if (_trail == null) return;
            _trail.time = heavy ? trailTime * heavyTrailTimeMultiplier : trailTime;
            _trail.startWidth = heavy ? trailStartWidth * heavyTrailWidthMultiplier : trailStartWidth;
            _trail.endWidth = trailEndWidth;
            _trail.minVertexDistance = trailMinVertexDistance;
            if (_trail.sharedMaterial == null) _trail.sharedMaterial = EyeProjectilePool.SharedTrailMaterial;
            _trail.colorGradient = heavy ? HeavyTrailGradient : LightTrailGradient;
        }

        private static Gradient CreateLightTrailGradient()
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.98f, 0.22f, 0.20f), 0f),
                    new GradientColorKey(new Color(0.45f, 0.03f, 0.06f), 0.58f),
                    new GradientColorKey(new Color(0.14f, 0.05f, 0.06f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.92f, 0f),
                    new GradientAlphaKey(0.60f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });
            return gradient;
        }

        private static Gradient CreateHeavyTrailGradient()
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1.00f, 0.84f, 0.30f), 0f),
                    new GradientColorKey(new Color(0.98f, 0.32f, 0.05f), 0.45f),
                    new GradientColorKey(new Color(0.24f, 0.06f, 0.04f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.96f, 0f),
                    new GradientAlphaKey(0.76f, 0.55f),
                    new GradientAlphaKey(0f, 1f)
                });
            return gradient;
        }

        private static Gradient CreateDeflectedTrailGradient()
        {
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.25f, 0.98f, 1.00f), 0f),
                    new GradientColorKey(new Color(1.00f, 0.88f, 0.34f), 0.72f),
                    new GradientColorKey(new Color(0.12f, 0.48f, 0.68f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.96f, 0f),
                    new GradientAlphaKey(0.72f, 0.65f),
                    new GradientAlphaKey(0f, 1f)
                });
            return gradient;
        }

        private void ApplyPixelOrbVisuals(Color baseColor, bool isHeavy, bool isDeflected)
        {
            if (_renderer != null && _properties != null)
            {
                _properties.Clear();
                _properties.SetColor(BaseColorId, baseColor);
                _properties.SetColor(ColorId, baseColor);
                if (_isPooled)
                {
                    Texture2D sheet = isHeavy
                        ? EyeProjectilePool.SharedHeavyOrbTexture
                        : EyeProjectilePool.SharedLightOrbTexture;
                    Color core = isDeflected
                        ? PixelBatAttackTextures.DeflectedCoreColor
                        : (isHeavy ? PixelBatAttackTextures.HeavyCoreColor : PixelBatAttackTextures.LightCoreColor);
                    Color mid = isDeflected ? deflectedColor : baseColor;
                    Color edge = isDeflected
                        ? PixelBatAttackTextures.DeflectedEdgeColor
                        : (isHeavy ? PixelBatAttackTextures.HeavyEdgeColor : PixelBatAttackTextures.LightEdgeColor);

                    if (sheet != null) _properties.SetTexture(MainTexId, sheet);
                    _properties.SetColor(CoreColorId, core);
                    _properties.SetColor(MidColorId, mid);
                    _properties.SetColor(EdgeColorId, edge);
                    _properties.SetFloat(UsePaletteId, 1f);
                    _properties.SetFloat(GlowIntensityId, isDeflected ? 2.5f : (isHeavy ? 2.3f : 2.0f));
                    _properties.SetFloat(FrameCountId, isHeavy ? PixelBatAttackTextures.HeavyFrameCount : PixelBatAttackTextures.LightFrameCount);
                    _properties.SetFloat(FrameRateId, isDeflected ? 16f : (isHeavy ? 12f : 14f));
                    _properties.SetFloat(FrameOffsetId, _framePhaseOffset);
                    _properties.SetFloat(SpinSpeedId, 0f);
                    _properties.SetFloat(SpinStepsId, 0f);
                    _properties.SetFloat(ChargeProgressId, 1f);
                    _properties.SetFloat(PixelGridSizeId, isHeavy ? PixelBatAttackTextures.HeavyFrameSize : PixelBatAttackTextures.LightFrameSize);
                    _properties.SetFloat(ViewOffsetId, 0.02f);
                }
                _renderer.SetPropertyBlock(_properties);
            }

            if (_haloTransform != null && _haloRenderer != null && _properties != null)
            {
                bool showHalo = _isPooled && (isHeavy || isDeflected);
                _haloTransform.gameObject.SetActive(showHalo);
                if (showHalo)
                {
                    _haloTransform.localScale = Vector3.one * (isDeflected ? 1.55f : 1.46f);
                    Color haloCore = isDeflected ? PixelBatAttackTextures.DeflectedCoreColor : PixelBatAttackTextures.HeavyCoreColor;
                    Color haloMid = isDeflected ? deflectedColor : baseColor;
                    Color haloEdge = isDeflected ? PixelBatAttackTextures.DeflectedEdgeColor : PixelBatAttackTextures.HeavyEdgeColor;

                    _properties.Clear();
                    Texture2D ring = EyeProjectilePool.SharedRuneRingTexture;
                    if (ring != null) _properties.SetTexture(MainTexId, ring);
                    _properties.SetColor(BaseColorId, haloMid);
                    _properties.SetColor(ColorId, haloMid);
                    _properties.SetColor(CoreColorId, haloCore);
                    _properties.SetColor(MidColorId, haloMid);
                    _properties.SetColor(EdgeColorId, haloEdge);
                    _properties.SetFloat(UsePaletteId, 1f);
                    _properties.SetFloat(GlowIntensityId, isDeflected ? 2.4f : 1.85f);
                    _properties.SetFloat(FrameCountId, 1f);
                    _properties.SetFloat(FrameRateId, 0f);
                    _properties.SetFloat(FrameOffsetId, _framePhaseOffset);
                    _properties.SetFloat(SpinSpeedId, isDeflected ? -7.0f : 4.2f);
                    _properties.SetFloat(SpinStepsId, 16f);
                    _properties.SetFloat(ChargeProgressId, 1f);
                    _properties.SetFloat(PixelGridSizeId, PixelBatAttackTextures.RuneRingSize);
                    _properties.SetFloat(ViewOffsetId, -0.05f);
                    _haloRenderer.SetPropertyBlock(_properties);
                }
            }
        }

        /// <summary>Reflects the projectile with the player's direction, speed and damage multipliers.</summary>
        public void Deflect(Vector3 newDirection, float speedMultiplier = 1.7f, float damageMultiplier = 2.5f)
        {
            if (_hasImpacted) return;
            _isDeflected = true;
            _homingReleased = true;
            _homingTarget = null;
            _shooter = null;
            speed *= speedMultiplier;
            damage *= damageMultiplier;
            if (newDirection.sqrMagnitude > 0f) transform.rotation = Quaternion.LookRotation(newDirection);
            _age = 0f;
            ApplyPixelOrbVisuals(deflectedColor, heavy, true);
            _baseScale = heavy ? _baseScale * heavyDeflectScaleMultiplier : Vector3.one * deflectedScale;
            transform.localScale = _baseScale;
            if (_trail != null)
            {
                _trail.colorGradient = DeflectedTrailGradient;
                _trail.time = deflectedTrailTime;
                _trail.startWidth = heavy ? deflectedTrailStartWidth * 1.45f : deflectedTrailStartWidth;
            }
        }

        private void Update()
        {
            if (GamePause.IsSimulationBlocked) return;
            if (_hasImpacted) return;
            float dt = Time.deltaTime;
            _age += dt;
            if (_age >= lifetime)
            {
                Release();
                return;
            }

            UpdatePlayerHoming(dt);
            UpdateReflectHoming(dt);
            float steppedWave = Mathf.Round(Mathf.Sin(Time.time * pulseFrequency) * 2f) * 0.5f;
            float pulse = 1f + steppedWave * pulseAmplitude;
            transform.localScale = _baseScale * pulse;
            EmitFlightEmbers(dt);

            float stepDistance = speed * dt;
            Vector3 stepMove = transform.forward * stepDistance;
            Collider initial = FindInitialOverlap();
            if (initial != null) HandleCollision(initial, transform.position, -transform.forward);
            else if (TryFindCollision(stepDistance, out RaycastHit hit)) HandleCollision(hit.collider, hit.point, hit.normal);
            else transform.position += stepMove;
        }

        private void EmitFlightEmbers(float dt)
        {
            if (!_isPooled || _emberTrail == null || dt <= 0f) return;
            float rate = _isDeflected ? 46f : (heavy ? 40f : 22f);
            _emberEmitAccumulator += rate * dt;
            int count = Mathf.Min(3, (int)_emberEmitAccumulator);
            if (count <= 0) return;
            _emberEmitAccumulator -= count;

            float spread = Mathf.Max(0.08f, visualScale * 0.28f);
            Color core = _isDeflected
                ? PixelBatAttackTextures.DeflectedCoreColor
                : (heavy ? PixelBatAttackTextures.HeavyCoreColor : PixelBatAttackTextures.LightCoreColor);
            Color mid = _isDeflected ? deflectedColor : _launchColor;
            Color edge = _isDeflected
                ? PixelBatAttackTextures.DeflectedEdgeColor
                : (heavy ? PixelBatAttackTextures.HeavyEdgeColor : PixelBatAttackTextures.LightEdgeColor);

            Vector3 backDrift = -transform.forward * (speed * 0.14f);
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = Random.insideUnitSphere * spread;
                _emberEmitParams.position = transform.position + offset;
                _emberEmitParams.velocity = backDrift + offset.normalized * Random.Range(0.4f, 1.4f) + Vector3.up * Random.Range(0.2f, 0.8f);
                _emberEmitParams.startLifetime = heavy ? Random.Range(0.22f, 0.36f) : Random.Range(0.16f, 0.26f);
                _emberEmitParams.startSize = heavy ? Random.Range(0.11f, 0.19f) : Random.Range(0.07f, 0.13f);
                float roll = Random.value;
                _emberEmitParams.startColor = roll < 0.25f ? core : (roll < 0.78f ? mid : edge);
                _emberTrail.Emit(_emberEmitParams, 1);
            }
        }

        private void UpdatePlayerHoming(float deltaTime)
        {
            if (_isDeflected || _homingReleased || homingTurnRate <= 0f) return;
            if (_homingTarget == null || !_homingTarget.gameObject.activeInHierarchy)
            {
                _homingReleased = true;
                return;
            }
            if (homingMaxDuration > 0f && _age >= homingMaxDuration)
            {
                _homingReleased = true;
                return;
            }

            Vector3 targetPoint = _homingTarget.position + Vector3.up * _homingTargetYOffset;
            Vector3 toTarget = targetPoint - transform.position;
            float sqrDist = toTarget.sqrMagnitude;
            if (sqrDist <= 0.0001f || (homingStopDistance > 0f && sqrDist <= homingStopDistance * homingStopDistance))
            {
                // Permanently release tracking at close range so dashes/sidesteps dodge cleanly.
                _homingReleased = true;
                return;
            }

            if (homingMaxAngle > 0f && Vector3.Angle(transform.forward, toTarget) > homingMaxAngle)
            {
                _homingReleased = true;
                return;
            }

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                Quaternion.LookRotation(toTarget),
                homingTurnRate * deltaTime);
        }

        private void UpdateReflectHoming(float deltaTime)
        {
            if (!_isDeflected || reflectHomingDegPerSec <= 0f || _originalShooter == null
                || !_originalShooter.gameObject.activeInHierarchy || _originalEnemy == null
                || (_originalEnemy is Object enemy && enemy == null) || !_originalEnemy.IsAlive) return;
            Vector3 direction = _originalShooter.position - transform.position;
            if (direction.sqrMagnitude <= 0f) return;
            if (Vector3.Angle(transform.forward, direction) > reflectHomingMaxAngle) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction),
                reflectHomingDegPerSec * deltaTime);
        }

        private void HandleCollision(Collider collider, Vector3 point, Vector3 normal)
        {
            PlayerParryController parry = !_isDeflected ? ParryFor(collider) : null;
            if (parry != null && parry.IsParrying && parry.IsFacingTarget(transform.position))
            {
                Deflect(parry.GetAimDirection(), parry.ReflectedSpeedMultiplier, parry.ReflectedDamageMultiplier);
                parry.NotifyProjectileParried();
                return;
            }
            Impact(point, normal, collider);
        }

        private bool ShouldIgnore(Collider collider)
        {
            if (_isDeflected) return false;
            if (_shooter != null && (collider.transform == _shooter || collider.transform.IsChildOf(_shooter))) return true;
            return CombatTargetLookup.Get(collider).Enemy != null;
        }

        private Collider FindInitialOverlap()
        {
            // Preserve the Judge's player-only fallback: non-player initial overlaps are never impacts.
            if (_isDeflected) return null;
            int count = Physics.OverlapSphereNonAlloc(transform.position, collisionRadius, _initialOverlaps,
                1 << GameLayers.Player, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Collider candidate = _initialOverlaps[i];
                if (candidate == null || ShouldIgnore(candidate)) continue;
                return candidate;
            }
            return null;
        }

        private bool TryFindCollision(float distance, out RaycastHit hit)
        {
            int mask = GameLayers.EnemyProjectileMask;
            if (_isDeflected) mask &= ~(1 << GameLayers.Player);
            int count = Physics.SphereCastNonAlloc(transform.position, collisionRadius, transform.forward,
                _collisionHits, distance, mask, QueryTriggerInteraction.Collide);
            hit = default;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = _collisionHits[i];
                if (candidate.collider == null || candidate.distance >= nearest) continue;
                // Launch overlaps have zero distance. Only the player fallback handles those.
                if (candidate.distance <= 0f || ShouldIgnore(candidate.collider)) continue;
                nearest = candidate.distance;
                hit = candidate;
            }
            return nearest < float.PositiveInfinity;
        }

        private static PlayerParryController ParryFor(Collider collider)
        {
            if (_playerParries == null) return null;
            for (int i = 0; i < _playerParries.Length; i++)
            {
                PlayerParryController parry = _playerParries[i];
                if (parry != null && (collider.transform == parry.transform || collider.transform.IsChildOf(parry.transform)))
                    return parry;
            }
            return null;
        }

        private void Impact(Vector3 point, Vector3 normal, Collider hitCollider)
        {
            if (_hasImpacted) return;
            _hasImpacted = true;
            if (_isDeflected) OnDeflectedImpact?.Invoke(this, hitCollider);
            CombatVFXManager vfx = CombatVFXManager.Instance;
            if (vfx != null)
            {
                if (_isPooled) vfx.SpawnBatProjectileImpact(point, normal, heavy, _isDeflected);
                else vfx.SpawnOccultEnergyBurst(point, _isDeflected);
            }
            bool punish = _isDeflected && _originalShooter != null && _reflectPunishable != null
                && !(_reflectPunishable is Object punishable && punishable == null)
                && (hitCollider.transform == _originalShooter || hitCollider.transform.IsChildOf(_originalShooter));
            CombatTargetLookup.Binding binding = CombatTargetLookup.Get(hitCollider);
            IDamageable damageable = binding.Damageable;
            IEncounterEnemy enemy = binding.Enemy ?? MechanicalCardEffects.RootTarget(binding.Entity) as IEncounterEnemy;
            bool wasAlive = _isDeflected && enemy != null && enemy.IsAlive;
            if (_isDeflected && heavy)
            {
                IGuardBreakable guard = enemy as IGuardBreakable ?? binding.Entity as IGuardBreakable;
                if (guard != null) guard.BreakGuard(reflectedGuardBreakDuration);
            }
            if (punish) _reflectPunishable.OnOwnProjectileReflectedHit(heavy, damage, point, normal);
            else if (damageable is PlayerHealth playerHealth)
                playerHealth.TakeDamage(damage, point, normal, _originalShooter != null ? _originalShooter.gameObject : null, _isDeflected);
            else if (damageable != null) damageable.TakeDamage(damage, point, normal, _isDeflected);
            if (wasAlive && !enemy.IsAlive)
            {
                RunBountyTracker.RecordReflectKill();
                if (MechanicalCardEffects.HasDeathSentence)
                {
                    FindAnyObjectByType<PlayerMovement>()?.RestoreAllDashCharges();
                    FindAnyObjectByType<ExecutionerBladeWeapon>(FindObjectsInactive.Include)?.ResetLungeCooldownImmediate();
                }
                OnDeflectedKill?.Invoke(this, enemy);
            }
            if (_isDeflected && (punish || damageable != null) && HitstopManager.Instance != null)
                HitstopManager.Instance.TriggerHitstop(reflectedHitstopDuration, reflectedHitstopTimeScale);
            Release();
        }

        /// <summary>Cuts this projectile without damage or reflection, returning pooled launches to their pool.</summary>
        public void Cut()
        {
            if (_hasImpacted) return;
            _hasImpacted = true;
            // Legacy Destroy is deferred until frame end; stop exposing a cut projectile immediately.
            _activeProjectiles.Remove(this);
            Release();
        }

        private void Release()
        {
            if (_emberTrail != null) _emberTrail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (_haloTransform != null) _haloTransform.gameObject.SetActive(false);
            if (_isPooled) gameObject.SetActive(false);
            else Destroy(gameObject);
        }
    }
}
