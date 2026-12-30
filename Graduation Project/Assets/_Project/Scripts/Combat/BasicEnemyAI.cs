using RetroFPS.Pause;
using System.Collections.Generic;
using UnityEngine;
using RetroFPS.Combat;
using RetroFPS.Combat.Navigation;

namespace RetroFPS
{
    public enum EnemyState
    {
        Idle,
        Patrol,
        Chase,
        Windup,
        Attack,
        Stagger,
        Dead
    }

    /// <summary>
    /// Karanlık Fantastik Retro Boomer Shooter Düşman Yapay Zekası (Gargoyle / Ghoul Stalker).
    /// - Görüş Açısı (FOV) ve Doğrudan Görüş Hattı (LoS): Sadece oyuncuyu gördüğünde saldırır.
    /// - Devriye ve Gezinme: Oyuncuyu görmediğinde etrafta sakin devriye gezer.
    /// - Sürü Bilinci (Pack Mentality): Bir düşman saldırdığında yakındaki müttefikler de alarma geçer, uzaktakiler etkilenmez.
    /// - CharacterController tabanlı hareket; rotalar NavMesh üzerinden hesaplanır (NavMesh yoksa düz yönelime düşer).
    /// - İki pençeli kombo ve yönlendirilen sıçrama; her hazırlıkta parry parıltısı.
    /// - Hasar biriktiren poise, kararlı vuruş zırhı ve ortak saldırı kotasıyla kuşatma.
    /// - Ölümden 4 saniye sonra otomatik yeniden doğma (Kesintisiz arena testi)
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class BasicEnemyAI : MonoBehaviour, IDamageable, IAlertableEnemy, IStunnable, IEncounterEnemy, IThreatCost, IEliteScalable, IStunState, IHuntableEnemy
    {
        [Header("Sağlık ve Ödül")]
        [SerializeField] private float maxHealth = 150f;
        [SerializeField] private float respawnTime = 4.0f;
        [SerializeField] private bool autoRespawn = true;

        [Tooltip("Dalga tehdit bütçesindeki ağırlık (Ghoul = 1 referans)")]
        [SerializeField] private float threatCost = 1f;

        public bool AutoRespawn { get => autoRespawn; set => autoRespawn = value; }
        public float ThreatCost => threatCost;

        [Header("Hareket ve Takip")]
        [SerializeField] private float chaseSpeed = 4.8f;
        [SerializeField] private float rotationSpeed = 10f;
        [SerializeField] private float gravity = 22f;

        [Header("Görüş ve Algılama")]
        [SerializeField] private float detectionRange = 18f;
        [SerializeField] private float fieldOfView = 110f; // Görüş açısı konisi (derece)
        [SerializeField] private float proximityRange = 2.8f; // Arkadan yaklaşmada duyma/hissetme mesafesi
        [SerializeField, Range(0.1f, 1f)] private float crouchDetectionMultiplier = EnemySightUtility.DefaultCrouchDetectionMultiplier;
        [SerializeField] private float loseSightDistance = 24f; // Kovalamayı bırakma mesafesi
        [SerializeField] private float loseSightDuration = 3.5f; // Görüşü kaybettikten sonra arama süresi

        [Header("Devriye ve Gezinme")]
        [SerializeField] private float patrolSpeed = 2.2f;
        [SerializeField] private float patrolRadius = 6.0f;
        [SerializeField] private float idleDurationMin = 1.5f;
        [SerializeField] private float idleDurationMax = 3.0f;

        [Header("Sürü / Grup İletişimi")]
        [SerializeField] private float alertRadius = 10.0f; // Yakındaki müttefikleri uyarma mesafesi

        [Header("Saldırı Telgrafı & Parry Uyarısı")]
        [SerializeField] private Color glintColor = new Color(1.0f, 0.95f, 0.25f);
        [SerializeField] private AudioClip customGlintSound;

        [Header("Saldırı Parametreleri")]
        [SerializeField] private float attackDamage = 20f;

        [Header("Sersemleme (Stun)")]
        [Tooltip("Stun knockback hızı (m/s). knockbackDir yön olarak kabul edilir.")]
        [SerializeField] private float stunKnockbackSpeed = 5.5f;

        [Header("Görsel Tepkiler")]
        [SerializeField] private Color normalColor = new Color(0.18f, 0.20f, 0.24f);
        [SerializeField] private Color windupGlowColor = new Color(1.0f, 0.35f, 0.05f);
        [SerializeField] private Color hitFlashColor = new Color(2.2f, 2.2f, 2.2f, 1f);
        [SerializeField] private Color criticalHitFlashColor = new Color(3.2f, 2.8f, 0.35f, 1f);

        [Header("Stalker Saldırı Döngüsü")]
        [SerializeField] private GhoulAttackSettings attackSettings = new GhoulAttackSettings();
        [SerializeField] private float sprintSpeedMultiplier = 1.35f;
        [SerializeField] private float sprintDistance = 9f;
        [SerializeField, Tooltip("Legacy; unused for surround orbit (see surroundRadiusMin/Max).")]
        private float flankRadius = 4.5f;
        [SerializeField] private float flankSpeed = 4.2f;
        [SerializeField, Tooltip("Minimum surround ring radius in metres when waiting for an attack token.")]
        private float surroundRadiusMin = 3.0f;
        [SerializeField, Tooltip("Maximum surround ring radius in metres when waiting for an attack token.")]
        private float surroundRadiusMax = 3.5f;
        [SerializeField, Tooltip("Distance in metres within which hunting Ghouls engage surround slots while attacks are on cooldown.")]
        private float surroundEngageDistance = 7.0f;
        [SerializeField, Tooltip("Minimum seconds a Ghoul remains latched in the surround/token-wait state.")]
        private float tokenWaitMinTime = 0.6f;
        [SerializeField, Tooltip("Horizontal arrival distance in metres from a surround slot to start slow tangent strafing.")]
        private float slotArriveDistance = 0.6f;
        [SerializeField, Tooltip("Horizontal distance in metres at which a ghoul without sight has reached the last known player position and refreshes it.")]
        private float lastKnownArriveDistance = 1.0f;
        [SerializeField, Tooltip("Forward probe distance in metres for ledge detection.")]
        private float ledgeLookAhead = 0.7f;
        [SerializeField, Tooltip("Maximum downward ground drop in metres allowed ahead before stopping.")]
        private float ledgeMaxDrop = 1.2f;
        [SerializeField, Tooltip("Default hunt start grace delay in seconds when no aggression profile is supplied.")]
        private float defaultHuntStartDelay = 0.35f;
        [SerializeField, Tooltip("Minimum seconds between feints in hunt mode.")]
        private float feintMinInterval = 1.0f;
        [SerializeField, Tooltip("Minimum horizontal distance in metres to stop closing during a feint.")]
        private float feintStopDistance = 1.2f;

        [Header("Yol Bulma")]
        [SerializeField, Tooltip("NavMesh yol bulma ve erişilemeyen hedef ayarları.")]
        private EnemyNavSettings navSettings = new EnemyNavSettings();

        private EnemyNavigator _nav;
        private GhoulAttackLoop _attack;
        private bool _hasAttackToken;
        private int _slotOwnerKey;
        private float _surroundRadiusT;
        private bool _waitingForToken;
        private float _waitTokenTimer;
        private bool _isHunting;
        private EnemyAggressionProfile _huntProfile;
        private float _huntGraceTimer;
        private bool _isFeinting;
        private float _feintTimer;
        private float _feintCooldownTimer;
        private float _orbitSign;
        private float _visualTilt = 0f;
        private float _targetVisualTilt = 0f;
        private static AudioClip _cachedGlintClip;

        private readonly RaycastHit[] _sightHits = new RaycastHit[32];
        private EnemyHealthDropper _healthDropper;
        private EnemyAmmoDropper _ammoDropper;
        private CharacterController _controller;
        private Transform _playerTransform;
        private PlayerMovement _playerMovement;
        private PlayerHealth _playerHealth;
        private Collider[] _playerColliders;
        private Transform _cachedPlayerColliderRoot;
        private float _playerSearchTimer;
        private const float PlayerSearchInterval = 0.5f;

        private EnemyState _currentState = EnemyState.Idle;
        private float _currentHealth;
        private bool _baseStatsCached;
        private bool _isElite;
        private float _baseMaxHealth;
        private float _baseAttackDamage;
        private float _baseChaseSpeed;
        private float _basePatrolSpeed;
        private float _baseRotationSpeed;
        private float _baseFlankSpeed;
        private float _eliteDamageMult = 1f;
        private float _eliteSpeedMult = 1f;
        private float _eliteHealthMult = 1f;
        private float _huntMoveMult = 1f;
        private float _huntTurnMult = 1f;
        private float _huntCooldownMult = 1f;
        private float _difficultyHealthMult = 1f;
        private float _difficultySpeedMult = 1f;
        private float _difficultyCooldownMult = 1f;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private Vector3 _initialScale;
        private Vector3 _velocity;

        private Vector3 _patrolTarget;
        private Vector3 _lastKnownPlayerPos;
        private float _loseSightTimer = 0f;

        private float _stateTimer = 0f;
        private float _flashTimer = 0f;
        private Color _telegraphColor;
        private float _squashTimer = 0f;

        private Renderer[] _renderers;
        private Collider[] _colliders;
        private MaterialPropertyBlock _propBlock;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private bool[] _supportsEmission;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        // Ölüm ve Yeniden Doğuş Durum Değişkenleri
        private bool _isGibbed = false;
        private Transform _headTransform;
        private float _deathAnimTimer = 0f;
        private Quaternion _deathStartRot;
        private Quaternion _deathTargetRot;
        private Vector3 _deathStartPos;
        private Vector3 _deathTargetPos;
        private float _respawnPopTimer = 0f;

        public EnemyState CurrentState => _currentState;
        /// <inheritdoc />
        public bool IsStunned => _currentState == EnemyState.Stagger;
        /// <inheritdoc />
        public uint StunSequence => _stunSequence;
        private uint _stunSequence;
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => maxHealth;
        public Vector3 Position => transform.position;
        public bool IsDead => _currentState == EnemyState.Dead;

        /// <summary>Bu doğuşta elit güçlendirmesi uygulanıp uygulanmadığı.</summary>
        public bool IsElite => _isElite;

        /// <summary>Whether this Ghoul is currently in director-driven hunt mode.</summary>
        public bool IsHunting => _isHunting;

        /// <summary>Legacy flank radius value retained for serialized compatibility.</summary>
        public float FlankRadius => flankRadius;

        private void EnsureBaseStatsCached()
        {
            if (_baseStatsCached) return;
            _baseMaxHealth = maxHealth;
            _baseAttackDamage = attackDamage;
            _baseChaseSpeed = chaseSpeed;
            _basePatrolSpeed = patrolSpeed;
            _baseRotationSpeed = rotationSpeed;
            _baseFlankSpeed = flankSpeed;
            _baseStatsCached = true;
        }

        private void RecomputeEffectiveStats()
        {
            if (!_baseStatsCached) return;
            attackDamage = _baseAttackDamage * _eliteDamageMult;
            maxHealth = _baseMaxHealth * _eliteHealthMult * _difficultyHealthMult;
            chaseSpeed = _baseChaseSpeed * _eliteSpeedMult * _huntMoveMult * _difficultySpeedMult;
            patrolSpeed = _basePatrolSpeed * _eliteSpeedMult * _difficultySpeedMult;
            // Elit çarpanı kulede de flankSpeed'e dokunmaz (eski davranış); yalnızca av ve zorluk çarpanı uygulanır.
            flankSpeed = _baseFlankSpeed * _huntMoveMult * _difficultySpeedMult;
            rotationSpeed = _baseRotationSpeed * _huntTurnMult;
            _attack?.SetCooldownScale(_huntCooldownMult * _difficultyCooldownMult);
        }

        /// <summary>Doğuşta zorluk çarpanlarını okur; elit ve av çarpanlarıyla çarpılarak birleşir.</summary>
        private void RefreshDifficulty()
        {
            EnsureBaseStatsCached();
            DifficultyModifiers difficulty = GameDifficulty.Current;
            _difficultyHealthMult = difficulty.EnemyHealth;
            _difficultySpeedMult = difficulty.EnemySpeed;
            _difficultyCooldownMult = difficulty.EnemyAttackCooldown;
            RecomputeEffectiveStats();
        }

        /// <summary>Temel değerleri saklayarak elit çarpanlarını doğuş başına bir kez uygular.</summary>
        public void ApplyEliteScaling(float damageMultiplier, float speedMultiplier, float healthMultiplier)
        {
            if (_isElite) return;
            EnsureBaseStatsCached();

            _eliteDamageMult = damageMultiplier;
            _eliteSpeedMult = speedMultiplier;
            _eliteHealthMult = healthMultiplier;
            _isElite = true;
            RecomputeEffectiveStats();
            _currentHealth = maxHealth;
        }

        private void ResetEliteScaling()
        {
            if (!_baseStatsCached) return;
            _eliteDamageMult = 1f;
            _eliteSpeedMult = 1f;
            _eliteHealthMult = 1f;
            _isElite = false;
            RecomputeEffectiveStats();
        }

        /// <summary>Enters hunt mode against the given target using optional aggression overrides.</summary>
        public void BeginHunt(Transform target, EnemyAggressionProfile profile)
        {
            if (_currentState == EnemyState.Dead) return;

            // Av başlangıcındaki bekleme süresi bir saldırının ortasında atlanmasın.
            if (_attack != null && _attack.IsActive)
            {
                _attack.Cancel(0f);
                ReleaseToken();
                if (_currentState != EnemyState.Stagger) _currentState = EnemyState.Chase;
            }

            EnsureBaseStatsCached();
            _isHunting = true;
            _huntProfile = profile;
            _huntGraceTimer = profile != null ? profile.HuntStartDelay : defaultHuntStartDelay;
            _huntMoveMult = profile != null ? profile.MoveSpeedMultiplier : 1f;
            _huntTurnMult = profile != null ? profile.TurnSpeedMultiplier : 1f;
            _huntCooldownMult = profile != null ? profile.AttackCooldownMultiplier : 1f;
            RecomputeEffectiveStats();

            if (target != null)
            {
                CachePlayerTarget(target, null);
            }
            else if (_playerTransform == null)
            {
                FindPlayer();
            }

            _loseSightTimer = loseSightDuration;
            if (_playerTransform != null)
            {
                _lastKnownPlayerPos = _playerTransform.position;
            }

            if (_currentState == EnemyState.Idle || _currentState == EnemyState.Patrol)
            {
                StartChase(false);
            }
            else if (_currentState == EnemyState.Chase && _playerTransform != null)
            {
                LookAtPosition(_playerTransform.position);
            }
        }

        private void ClearHunt()
        {
            CancelFeint();
            _feintCooldownTimer = 0f;
            _waitingForToken = false;
            _waitTokenTimer = 0f;
            _huntGraceTimer = 0f;
            if (!_isHunting && _huntProfile == null) return;

            _isHunting = false;
            _huntProfile = null;
            _huntMoveMult = 1f;
            _huntTurnMult = 1f;
            _huntCooldownMult = 1f;
            RecomputeEffectiveStats();
        }

        // IEncounterEnemy Uygulaması
        public event System.Action<IEncounterEnemy> OnEnemyDeath;
        public bool IsAlive => _currentState != EnemyState.Dead;
        public Transform EnemyTransform => transform;
        public GameObject EnemyGameObject => gameObject;

        private void OnEnable()
        {
            EnemyAlertHub.Register(this);
        }

        private void OnDisable()
        {
            _attack?.Cancel(0f);
            ReleaseToken();
            ReleaseSurroundSlot();
            _waitingForToken = false;
            _waitTokenTimer = 0f;
            CancelFeint();
            EnemyAlertHub.Unregister(this);
        }

        private void Start()
        {
            CombatTargetLookup.RegisterHierarchy(this);
            _supportsEmission = new bool[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                Material material = _renderers[i] != null ? _renderers[i].sharedMaterial : null;
                _supportsEmission[i] = material != null && material.HasProperty(EmissionColorId);
            }
            FindPlayer();
            _healthDropper = GetComponent<EnemyHealthDropper>();
            _ammoDropper = GetComponent<EnemyAmmoDropper>();
            GetOrCreateGlintClip();
        }

        internal GhoulAttackLoop AttackLoop => _attack;
        private GhoulAnimation _animation;

        private void Awake()
        {
            EnsureBaseStatsCached();
            if (navSettings == null) navSettings = new EnemyNavSettings();
            var q = new UnityNavMeshQuery();
            _nav = new EnemyNavigator(q, navSettings, new MeleeUnreachableResponse(q, navSettings));
            _animation = GetComponent<GhoulAnimation>();
            _attack = new GhoulAttackLoop(attackSettings);
            _attack.Glint += OnAttackGlint;
            _attack.StrikeStarted += OnAttackStrikeStarted;
            _attack.PhaseChanged += OnAttackPhaseChanged;
            _slotOwnerKey = MeleeSurroundSlots.NextOwnerKey();
            _surroundRadiusT = Random.value;
            _orbitSign = Random.value < 0.5f ? -1f : 1f;
            _controller = GetComponent<CharacterController>();
            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;
            _initialScale = transform.localScale;
            RefreshDifficulty();
            _currentHealth = maxHealth;
            _patrolTarget = _spawnPosition;
            _lastKnownPlayerPos = _spawnPosition;

            _renderers = GetComponentsInChildren<Renderer>();
            _colliders = GetComponentsInChildren<Collider>();
            _propBlock = new MaterialPropertyBlock();

            ValidateAndRepairMaterials();

            FindPlayer();
            SetupHitboxes();
            CombatTargetLookup.RegisterHierarchy(this);
            _headTransform = ResolveHeadTransform();

            // Başlangıçta Idle modunda hafif bekleme ile başla
            _currentState = EnemyState.Idle;
            _stateTimer = Random.Range(idleDurationMin, idleDurationMax);
        }

        private void SetCollidersActive(bool active)
        {
            if (_controller != null) _controller.enabled = active;
            if (_colliders != null)
            {
                for (int i = 0; i < _colliders.Length; i++)
                {
                    if (_colliders[i] != null && _colliders[i] != _controller)
                    {
                        _colliders[i].enabled = active;
                    }
                }
            }
        }

        private void SetRenderersActive(bool active)
        {
            if (_renderers != null)
            {
                for (int i = 0; i < _renderers.Length; i++)
                {
                    if (_renderers[i] != null)
                    {
                        _renderers[i].enabled = active;
                    }
                }
            }
        }

        private void FindPlayer()
        {
            PlayerMovement pm = Object.FindAnyObjectByType<PlayerMovement>();
            if (pm != null)
            {
                CachePlayerTarget(pm.transform, pm.GetComponent<PlayerHealth>());
            }
        }

        private void CachePlayerTarget(Transform target, PlayerHealth health)
        {
            _playerTransform = target;
            if (health != null) _playerHealth = health;
            // Bileşen araması yalnızca hedef değiştiğinde (sık gelen alarmlar ayırma yapmasın).
            if (target != _cachedPlayerColliderRoot)
            {
                _cachedPlayerColliderRoot = target;
                _playerMovement = target != null ? target.GetComponent<PlayerMovement>() : null;
                if (health == null) _playerHealth = target != null ? target.GetComponent<PlayerHealth>() : null;
                _playerColliders = target != null ? target.GetComponentsInChildren<Collider>(true) : null;
            }
        }

        private void SetupHitboxes()
        {
            Collider[] cols = GetComponentsInChildren<Collider>();
            foreach (var col in cols)
            {
                if (col.gameObject == gameObject) continue;

                bool isHead = col.gameObject.name.IndexOf("head", System.StringComparison.OrdinalIgnoreCase) >= 0;
                Hitbox hb = col.GetComponent<Hitbox>();
                if (hb == null)
                {
                    hb = col.gameObject.AddComponent<Hitbox>();
                }
                hb.Initialize(this, isHead ? 2.0f : 1.0f, isHead);
            }
        }

        private void Update()
        {
            if (GamePause.IsSimulationBlocked) return;
            if (_currentState == EnemyState.Dead)
            {
                _stateTimer -= Time.deltaTime;

                if (!_isGibbed)
                {
                    _deathAnimTimer += Time.deltaTime;

                    // 1. Aşama (0 - 0.45s): Fiziksel geriye yıkılma ve zemin teması
                    if (_animation != null)
                    {
                        float sink = Mathf.Clamp01((_deathAnimTimer - GhoulAnimation.FallSeconds) / 0.75f);
                        transform.position = _deathStartPos - Vector3.up * (1.6f * sink);
                        if (sink >= 1f && _deathAnimTimer - Time.deltaTime < GhoulAnimation.FallSeconds + 0.75f)
                            SetRenderersActive(false);
                    }
                    else if (_deathAnimTimer <= 0.45f)
                    {
                        float t = Mathf.SmoothStep(0f, 1f, _deathAnimTimer / 0.45f);
                        transform.rotation = Quaternion.Slerp(_deathStartRot, _deathTargetRot, t);
                        transform.position = Vector3.Lerp(_deathStartPos, _deathTargetPos, t);
                    }
                    // 2. Aşama (0.45s - 1.20s): Zemin altına batarak okült çözünme
                    else if (_deathAnimTimer <= 1.20f)
                    {
                        float sinkT = (_deathAnimTimer - 0.45f) / 0.75f;
                        transform.position = Vector3.Lerp(_deathTargetPos, _deathTargetPos - Vector3.up * 1.6f, sinkT);

                        if (_deathAnimTimer >= 1.18f)
                        {
                            SetRenderersActive(false);
                            transform.localScale = _initialScale;
                        }
                    }
                }

                if (_stateTimer <= 0f)
                {
                    if (autoRespawn)
                    {
                        Respawn();
                    }
                    else
                    {
                        gameObject.SetActive(false);
                    }
                }
                return;
            }

            _attack.TickCooldowns(Time.deltaTime);
            UpdateTimers();
            _visualTilt = _animation != null ? 0f : Mathf.Lerp(_visualTilt, _targetVisualTilt, Time.deltaTime * 12f);

            // Yeniden doğuş organik pop / yaylanma efekti
            if (_respawnPopTimer > 0f)
            {
                _respawnPopTimer -= Time.deltaTime;
                float popT = 1f - (_respawnPopTimer / 0.22f);
                float scaleMod = popT < 0.7f ? Mathf.Lerp(0.1f, 1.14f, popT / 0.7f) : Mathf.Lerp(1.14f, 1.0f, (popT - 0.7f) / 0.3f);
                transform.localScale = _initialScale * scaleMod;
            }
            // Squash & Stretch darbe reaksiyonu (Organik ezilme-yaylanma)
            else if (_squashTimer > 0f)
            {
                _squashTimer -= Time.deltaTime;
                float sqT = _squashTimer / 0.18f;
                transform.localScale = new Vector3(
                    _initialScale.x * (1f + 0.15f * sqT),
                    _initialScale.y * (1f - 0.22f * sqT),
                    _initialScale.z * (1f + 0.15f * sqT)
                );
            }
            else
            {
                transform.localScale = _initialScale;
            }

            ApplyGravity();
            if (_playerTransform == null)
            {
                // Oyuncudan önce doğan düşmanlar: seyrek (0.5 sn) yeniden arama.
                _playerSearchTimer -= Time.deltaTime;
                if (_playerSearchTimer <= 0f)
                {
                    _playerSearchTimer = PlayerSearchInterval;
                    FindPlayer();
                }
            }
            if (_playerTransform != null) ExecuteStateMachine();
            else
            {
                // Oyuncu saldırı ortasında yok olduysa döngüyü bırak; jeton sızmasın.
                if (_attack.IsActive) _attack.Cancel(0f);
                ReleaseSurroundSlot();
                _waitingForToken = false;
                _waitTokenTimer = 0f;
                CancelFeint();
                if (_currentState == EnemyState.Stagger) ExecuteStagger();
            }
        }

        private void UpdateTimers()
        {
            if (_feintCooldownTimer > 0f)
            {
                _feintCooldownTimer = Mathf.Max(0f, _feintCooldownTimer - Time.deltaTime);
            }
            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f)
                {
                    // Windup sırasında hit flash bitince telgraf rengini geri getir (parry uyarısı beyazda kalmasın).
                    if (_currentState == EnemyState.Windup) SetColor(_telegraphColor);
                    else ClearFlash();
                }
            }
        }

        private void ExecuteStateMachine()
        {
            float distToPlayer = Vector3.Distance(transform.position, _playerTransform.position);

            switch (_currentState)
            {
                case EnemyState.Idle:
                    ExecuteIdle();
                    break;

                case EnemyState.Patrol:
                    ExecutePatrol();
                    break;

                case EnemyState.Chase:
                    ExecuteChase(distToPlayer);
                    break;

                case EnemyState.Windup:
                    ExecuteAttackLoop();
                    break;

                case EnemyState.Attack:
                    ExecuteAttackLoop();
                    break;

                case EnemyState.Stagger:
                    ExecuteStagger();
                    break;
            }
        }

        private void ExecuteIdle()
        {
            _velocity.x = 0f;
            _velocity.z = 0f;

            // Görüş kontrolü: Oyuncuyu görürse hemen saldır ve yakındaki müttefikleri uyar
            if (CanSeePlayer())
            {
                StartChase(true);
                return;
            }

            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                PickNewPatrolDestination();
            }
        }

        private void ExecutePatrol()
        {
            // Görüş kontrolü: Devriye gezerken oyuncuyu görürse hemen saldır
            if (CanSeePlayer())
            {
                StartChase(true);
                return;
            }

            _stateTimer -= Time.deltaTime;

            Vector3 dirToDest = _patrolTarget - transform.position;
            dirToDest.y = 0f;
            float dist = dirToDest.magnitude;

            if (dist <= 0.8f || _stateTimer <= 0f)
            {
                _currentState = EnemyState.Idle;
                _stateTimer = Random.Range(idleDurationMin, idleDurationMax);
                _velocity.x = 0f;
                _velocity.z = 0f;
                return;
            }

            Vector3 steer = MoveAlongPath(_patrolTarget, patrolSpeed, false);
            Vector3 flatSteer = steer - transform.position;
            flatSteer.y = 0f;
            if (flatSteer.sqrMagnitude > 0.05f * 0.05f)
            {
                LookAtPosition(steer);
            }
        }

        private void PickNewPatrolDestination()
        {
            Vector2 circle = Random.insideUnitCircle * patrolRadius;
            _patrolTarget = _spawnPosition + new Vector3(circle.x, 0f, circle.y);
            _currentState = EnemyState.Patrol;
            _stateTimer = Random.Range(4.0f, 7.0f);
            _nav?.Invalidate();
        }

        private void StartChase(bool alertAllies)
        {
            _currentState = EnemyState.Chase;
            _loseSightTimer = loseSightDuration;
            _nav?.Invalidate();
            if (_playerTransform != null)
            {
                _lastKnownPlayerPos = _playerTransform.position;
                LookAtPosition(_playerTransform.position);
            }

            if (alertAllies)
            {
                AlertNearbyAllies();
            }
        }

        private void ExecuteChase(float distToPlayer)
        {
            if (_isHunting && _huntGraceTimer > 0f)
            {
                _huntGraceTimer -= Time.deltaTime;
                _velocity.x = 0f;
                _velocity.z = 0f;
                _controller.Move(_velocity * Time.deltaTime);
                LookAtPosition(_playerTransform.position);
                return;
            }

            bool canSee = CanSeePlayer();
            if (_isHunting)
            {
                _loseSightTimer = loseSightDuration;
                _lastKnownPlayerPos = _playerTransform.position;
            }
            else if (canSee)
            {
                _loseSightTimer = loseSightDuration;
                _lastKnownPlayerPos = _playerTransform.position;
            }
            else
            {
                _loseSightTimer -= Time.deltaTime;

                // Oyuncu görüşten çok uzun süre kaybolduysa veya aşırı uzaklaştıysa takibi bırak
                if (_loseSightTimer <= 0f || distToPlayer > loseSightDistance)
                {
                    ReleaseSurroundSlot();
                    _waitingForToken = false;
                    _waitTokenTimer = 0f;
                    CancelFeint();
                    _currentState = EnemyState.Idle;
                    _stateTimer = Random.Range(idleDurationMin, idleDurationMax);
                    _velocity.x = 0f;
                    _velocity.z = 0f;
                    return;
                }
            }

            bool inReach = EnemyNavigator.IsWithinVerticalReach(
                transform.position, _playerTransform.position, navSettings.ReachableHeightTolerance);
            bool isAmbush = _nav.Intent == ChaseIntent.Ambush;

            GhoulAttackKind kind = (inReach && !isAmbush)
                ? _attack.ChooseAttack(distToPlayer, canSee)
                : GhoulAttackKind.None;
            bool tokenDenied = false;
            if (kind != GhoulAttackKind.None)
            {
                if (AcquireToken())
                {
                    ReleaseSurroundSlot();
                    _waitingForToken = false;
                    _waitTokenTimer = 0f;
                    CancelFeint();
                    _attack.SetCooldownJitter(Random.Range(-1f, 1f));
                    _attack.Begin(kind);
                    AlertNearbyAllies();
                    return;
                }
                tokenDenied = true;
            }

            if (!inReach || isAmbush)
            {
                if (_waitingForToken)
                {
                    ReleaseSurroundSlot();
                    _waitingForToken = false;
                    _waitTokenTimer = 0f;
                    CancelFeint();
                }
            }
            else
            {
                bool huntCooldownWait = _isHunting && distToPlayer < surroundEngageDistance
                    && _attack.ClawCooldownRemaining > 0f
                    && (_attack.LungeCooldownRemaining > 0f || distToPlayer < attackSettings.LungeMinRange);
                bool shouldWait = tokenDenied || huntCooldownWait;

                if (shouldWait && !_waitingForToken)
                {
                    _waitingForToken = true;
                    _waitTokenTimer = tokenWaitMinTime;
                }

                if (_waitingForToken)
                {
                    _waitTokenTimer = Mathf.Max(0f, _waitTokenTimer - Time.deltaTime);
                    if (_waitTokenTimer <= 0f && !shouldWait)
                    {
                        _waitingForToken = false;
                        ReleaseSurroundSlot();
                        CancelFeint();
                        _nav?.Invalidate();
                    }
                }
            }

            if (_waitingForToken)
            {
                ExecuteTokenWait(distToPlayer, canSee);
                return;
            }

            if (!_isHunting && !canSee)
            {
                // Reached the last known spot without sight: refresh it so the ghoul keeps closing in instead of
                // standing until loseSightDuration expires (tower 3-8 m idle bug, 2026-11-26).
                Vector3 toLastKnown = _lastKnownPlayerPos - transform.position;
                toLastKnown.y = 0f;
                if (toLastKnown.sqrMagnitude <= lastKnownArriveDistance * lastKnownArriveDistance)
                {
                    _lastKnownPlayerPos = _playerTransform.position;
                }
            }

            Vector3 target = (_isHunting || canSee) ? _playerTransform.position : _lastKnownPlayerPos;
            float speed = (!isAmbush && canSee && distToPlayer > sprintDistance)
                ? chaseSpeed * sprintSpeedMultiplier
                : chaseSpeed;
            Vector3 steer = MoveAlongPath(target, speed, true);
            if (_nav.Intent == ChaseIntent.Ambush && _nav.HasArrived(transform.position))
            {
                LookAtPosition(_playerTransform.position);
            }
            else if (canSee && (_nav.Intent == ChaseIntent.Direct || _nav.CurrentCorner >= _nav.CornerCount - 1))
            {
                LookAtPosition(_playerTransform.position);
            }
            else
            {
                Vector3 flatSteer = steer - transform.position;
                flatSteer.y = 0f;
                if (flatSteer.sqrMagnitude > 0.05f * 0.05f)
                {
                    LookAtPosition(steer);
                }
            }
        }

        private float GetSurroundRadius()
        {
            float minR = (_isHunting && _huntProfile != null) ? _huntProfile.SurroundRadiusMin : surroundRadiusMin;
            float maxR = (_isHunting && _huntProfile != null) ? _huntProfile.SurroundRadiusMax : surroundRadiusMax;
            if (maxR < minR) maxR = minR;
            return Mathf.Lerp(minR, maxR, _surroundRadiusT);
        }

        private void CancelFeint()
        {
            if (!_isFeinting) return;
            _isFeinting = false;
            _feintTimer = 0f;
            if (_currentState != EnemyState.Windup && _currentState != EnemyState.Stagger)
            {
                _flashTimer = 0f;
                ClearFlash();
            }
        }

        private void ExecuteTokenWait(float distToPlayer, bool canSee)
        {
            if (_isFeinting)
            {
                _feintTimer -= Time.deltaTime;
                LookAtPosition(_playerTransform.position);
                if (_feintTimer <= 0f)
                {
                    _isFeinting = false;
                    _feintTimer = 0f;
                    _feintCooldownTimer = feintMinInterval;
                    if (_flashTimer <= 0f && _currentState != EnemyState.Windup && _currentState != EnemyState.Stagger)
                    {
                        ClearFlash();
                    }
                }
                else
                {
                    float fSpeed = _huntProfile != null ? _huntProfile.FeintSpeed : 0f;
                    if (distToPlayer > feintStopDistance && fSpeed > 0f)
                    {
                        MoveDirect(_playerTransform.position, fSpeed);
                    }
                    else
                    {
                        _velocity.x = 0f;
                        _velocity.z = 0f;
                        _controller.Move(_velocity * Time.deltaTime);
                    }
                    return;
                }
            }

            float radius = GetSurroundRadius();
            int slot = _slotOwnerKey != 0
                ? MeleeSurroundSlots.Shared.Claim(_slotOwnerKey, _playerTransform.position, transform.position)
                : -1;

            LookAtPosition(_playerTransform.position);

            if (slot >= 0)
            {
                Vector3 slotPos = MeleeSurroundSlots.SlotPosition(slot, _playerTransform.position, radius);
                Vector3 toSlot = slotPos - transform.position;
                toSlot.y = 0f;
                if (toSlot.sqrMagnitude <= slotArriveDistance * slotArriveDistance)
                {
                    if (_isHunting && _huntProfile != null
                        && _huntProfile.FeintChancePerSecond > 0f && _huntProfile.FeintDuration > 0f
                        && canSee && _feintCooldownTimer <= 0f
                        && Random.value < _huntProfile.FeintChancePerSecond * Time.deltaTime)
                    {
                        _isFeinting = true;
                        _feintTimer = _huntProfile.FeintDuration;
                        _flashTimer = _huntProfile.FeintDuration;
                        SetColor(windupGlowColor);
                        float fSpeed = _huntProfile.FeintSpeed;
                        if (distToPlayer > feintStopDistance && fSpeed > 0f)
                        {
                            MoveDirect(_playerTransform.position, fSpeed);
                        }
                        else
                        {
                            _velocity.x = 0f;
                            _velocity.z = 0f;
                            _controller.Move(_velocity * Time.deltaTime);
                        }
                        return;
                    }

                    Vector3 radial = transform.position - _playerTransform.position;
                    radial.y = 0f;
                    float r = radial.magnitude;
                    radial = r > 0.001f ? radial / r : -FlatForward();
                    Vector3 tangent = Vector3.Cross(Vector3.up, radial) * _orbitSign;
                    MoveDirect(transform.position + tangent, flankSpeed * 0.5f);
                }
                else
                {
                    MoveAlongPath(slotPos, flankSpeed, false);
                }
            }
            else
            {
                Vector3 radial = transform.position - _playerTransform.position;
                radial.y = 0f;
                float r = radial.magnitude;
                radial = r > 0.001f ? radial / r : -FlatForward();
                Vector3 tangent = Vector3.Cross(Vector3.up, radial) * _orbitSign;
                Vector3 direction = (tangent + radial * Mathf.Clamp((radius - r) / Mathf.Max(radius, 0.01f), -1f, 1f)).normalized;
                MoveDirect(transform.position + direction, flankSpeed);
            }
        }

        private static AudioClip GetOrCreateGlintClip()
        {
            if (_cachedGlintClip != null) return _cachedGlintClip;

            int sampleRate = 44100;
            float duration = 0.16f;
            int sampleCount = (int)(sampleRate * duration);
            float[] samples = new float[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                float t = (float)i / sampleRate;
                float envelope = Mathf.Exp(-t * 18f);

                // Yüksek frekanslı kristal kılıç parıltısı: 1950 Hz ve 3900 Hz
                float tone1 = Mathf.Sin(2f * Mathf.PI * 1950f * t);
                float tone2 = Mathf.Sin(2f * Mathf.PI * 3900f * t) * 0.5f;

                samples[i] = Mathf.Clamp((tone1 + tone2) * envelope * 0.85f, -1f, 1f);
            }

            _cachedGlintClip = AudioClip.Create("Synthesized_GlintChime", sampleCount, 1, sampleRate, false);
            _cachedGlintClip.SetData(samples, 0);
            return _cachedGlintClip;
        }

        private bool AcquireToken()
        {
            if (_hasAttackToken) return true;
            int limit = _isHunting && _huntProfile != null ? _huntProfile.MeleeTokenLimit : 0;
            _hasAttackToken = EnemyAttackTokens.TryAcquire(AttackTokenChannel.Melee, limit);
            return _hasAttackToken;
        }

        private void ReleaseToken()
        {
            if (!_hasAttackToken) return;
            _hasAttackToken = false;
            EnemyAttackTokens.Release(AttackTokenChannel.Melee);
        }

        private void ReleaseSurroundSlot()
        {
            if (_slotOwnerKey != 0)
            {
                MeleeSurroundSlots.Shared.Release(_slotOwnerKey);
            }
        }

        private void OnAttackGlint()
        {
            Vector3 eyePos = transform.position + Vector3.up * 1.70f + transform.forward * 0.35f;
            if (CombatVFXManager.Instance != null)
                CombatVFXManager.Instance.SpawnSignalBurst(eyePos, glintColor, 12);
            AudioClip chime = customGlintSound != null ? customGlintSound : _cachedGlintClip;
            if (chime != null && CombatAudio.Instance != null)
                CombatAudio.Instance.PlayClipAt(chime, eyePos);
            _telegraphColor = glintColor;
            SetColor(glintColor);
        }

        private void OnAttackStrikeStarted()
        {
            ClearFlash();
        }

        private void OnAttackPhaseChanged(GhoulAttackPhase phase)
        {
            switch (phase)
            {
                case GhoulAttackPhase.ClawWindup:
                case GhoulAttackPhase.LungeWindup:
                    _currentState = EnemyState.Windup;
                    _velocity.x = 0f;
                    _velocity.z = 0f;
                    _telegraphColor = windupGlowColor;
                    SetColor(windupGlowColor);
                    break;
                case GhoulAttackPhase.ClawRecover:
                case GhoulAttackPhase.LungeRecover:
                    if (_isHunting && _huntProfile != null && _huntProfile.ReleaseMeleeTokenOnRecover)
                    {
                        ReleaseToken();
                    }
                    _currentState = EnemyState.Attack;
                    break;
                case GhoulAttackPhase.None:
                    ReleaseToken();
                    _currentState = EnemyState.Chase;
                    _targetVisualTilt = 0f;
                    break;
                default:
                    _currentState = EnemyState.Attack;
                    break;
            }
        }

        private Vector3 FlatForward()
        {
            Vector3 forward = transform.forward;
            forward.y = 0f;
            return forward.sqrMagnitude > 0.001f ? forward.normalized : Vector3.forward;
        }

        private bool HasGroundAhead(Vector3 horizontalDir)
        {
            return LedgeProbe.HasGroundAhead(transform.position, horizontalDir, ledgeLookAhead, ledgeMaxDrop, _sightHits, _colliders);
        }

        private void MoveAttackForward(float speed)
        {
            Vector3 forward = FlatForward();
            transform.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(_visualTilt, 0f, 0f);
            if (speed > 0f && !HasGroundAhead(forward))
            {
                _velocity.x = 0f;
                _velocity.z = 0f;
                _controller.Move(_velocity * Time.deltaTime);
                if (_attack.Phase == GhoulAttackPhase.Lunging)
                {
                    _attack.ReportLungeBlocked();
                }
                return;
            }
            Vector3 move = forward * speed;
            _velocity.x = move.x;
            _velocity.z = move.z;
            _controller.Move(_velocity * Time.deltaTime);
        }

        private void ExecuteAttackLoop()
        {
            _attack.Tick(Time.deltaTime);
            if (!_attack.IsActive || !isActiveAndEnabled || !_controller.enabled) return;

            switch (_attack.Phase)
            {
                case GhoulAttackPhase.ClawWindup:
                    _targetVisualTilt = -16f;
                    LookAtPosition(_playerTransform.position);
                    MoveAttackForward(attackSettings.ClawWindupCreepSpeed);
                    break;
                case GhoulAttackPhase.ClawStrike:
                    _targetVisualTilt = 22f;
                    Vector3 toPlayer = _playerTransform.position - transform.position;
                    toPlayer.y = 0f;
                    MoveAttackForward(toPlayer.sqrMagnitude > 1.1f * 1.1f ? attackSettings.ClawStrikeStepSpeed : 0f);
                    TryAttackHit(attackSettings.ClawHitRange, attackSettings.ClawHitHalfAngle);
                    break;
                case GhoulAttackPhase.ClawRecover:
                    _targetVisualTilt = 10f;
                    LookAtPosition(_playerTransform.position, 0.25f);
                    MoveAttackForward(0f);
                    break;
                case GhoulAttackPhase.LungeWindup:
                    _targetVisualTilt = -24f;
                    LookAtPosition(_playerTransform.position);
                    MoveAttackForward(0f);
                    break;
                case GhoulAttackPhase.Lunging:
                    _targetVisualTilt = 28f;
                    Vector3 targetDirection = _playerTransform.position - transform.position;
                    targetDirection.y = 0f;
                    Vector3 forward = FlatForward();
                    if (targetDirection.sqrMagnitude > 0.001f)
                        forward = Vector3.RotateTowards(forward, targetDirection.normalized,
                            attackSettings.LungeTurnRate * Mathf.Deg2Rad * Time.deltaTime, 0f);
                    transform.rotation = Quaternion.LookRotation(forward) * Quaternion.Euler(_visualTilt, 0f, 0f);
                    MoveAttackForward(attackSettings.LungeSpeed);
                    // Önce isabet testi: oyuncunun kapsülüne çarpmak da Sides bayrağını kaldırır, bu bir ıska sayılmamalı.
                    TryAttackHit(attackSettings.LungeHitRange, attackSettings.LungeHitHalfAngle);
                    if (!_attack.IsActive || !isActiveAndEnabled || !_controller.enabled) return;
                    if (_attack.Phase == GhoulAttackPhase.Lunging && (_controller.collisionFlags & CollisionFlags.Sides) != 0)
                        _attack.ReportLungeBlocked();
                    break;
                case GhoulAttackPhase.LungeRecover:
                    _targetVisualTilt = -10f;
                    LookAtPosition(_playerTransform.position, 0.2f);
                    MoveAttackForward(0f);
                    break;
            }
        }

        private void TryAttackHit(float range, float halfAngle)
        {
            if (!_attack.HitWindowOpen || _playerHealth == null || _playerTransform == null) return;
            if (!EnemyNavigator.IsWithinVerticalReach(transform.position, _playerTransform.position, navSettings.ReachableHeightTolerance)) return;
            Vector3 toPlayer = _playerTransform.position - transform.position;
            toPlayer.y = 0f;
            if (toPlayer.sqrMagnitude > range * range || Vector3.Angle(FlatForward(), toPlayer) > halfAngle) return;

            Vector3 hitPoint = _playerTransform.position + Vector3.up;
            _playerHealth.TakeDamage(attackDamage * _attack.CurrentDamageScale, hitPoint,
                (transform.position - _playerTransform.position).normalized, gameObject);
            if (!isActiveAndEnabled || !_controller.enabled) return;
            // Parry can synchronously cancel this attack from inside TakeDamage.
            if (!_attack.IsActive || _currentState == EnemyState.Stagger || IsDead) return;
            _attack.ReportHit();
        }

        private void ExecuteStagger()
        {
            // Sersemleme/tökezleme eğimini uygula (aksi halde saldırının ileri eğimi stun boyunca donuk kalır).
            transform.rotation = Quaternion.LookRotation(FlatForward()) * Quaternion.Euler(_visualTilt, 0f, 0f);
            _controller.Move(_velocity * Time.deltaTime);
            float decay = Mathf.Exp(-8f * Time.deltaTime);
            _velocity.x *= decay;
            _velocity.z *= decay;
            _stateTimer -= Time.deltaTime;
            if (_stateTimer <= 0f)
            {
                _targetVisualTilt = 0f;
                ClearFlash();
                _currentState = EnemyState.Chase;
                _nav?.Invalidate();
            }
        }

        private Vector3 MoveAlongPath(Vector3 target, float speed, bool useUnreachableResponse)
        {
            Vector3 steer = _nav.Tick(Time.deltaTime, transform.position, target, useUnreachableResponse);
            if (useUnreachableResponse && _nav.Intent == ChaseIntent.Ambush && _nav.HasArrived(transform.position))
            {
                _velocity.x = 0f;
                _velocity.z = 0f;
                _controller.Move(_velocity * Time.deltaTime);
                return steer;
            }

            Vector3 dir = steer - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude <= 0.05f * 0.05f)
            {
                _velocity.x = 0f;
                _velocity.z = 0f;
                _controller.Move(_velocity * Time.deltaTime);
                return steer;
            }

            float remainingDistance = dir.magnitude;
            dir.Normalize();
            if (_nav.Intent == ChaseIntent.Direct)
            {
                Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
                if (CombatRaycast.Nearest(rayOrigin, dir, 1.2f, GameLayers.EnemyObstacleMask, _sightHits, out _))
                {
                    dir = Quaternion.Euler(0f, 45f, 0f) * dir;
                }
            }

            if (!HasGroundAhead(dir))
            {
                _velocity.x = 0f;
                _velocity.z = 0f;
                _controller.Move(_velocity * Time.deltaTime);
                return steer;
            }

            float moveSpeed = Time.deltaTime > 0f ? Mathf.Min(speed, remainingDistance / Time.deltaTime) : 0f;
            Vector3 move = dir * moveSpeed;
            _velocity.x = move.x;
            _velocity.z = move.z;
            _controller.Move(_velocity * Time.deltaTime);
            return steer;
        }

        private void MoveDirect(Vector3 targetPos, float speed)
        {
            Vector3 dir = (targetPos - transform.position);
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.0001f) dir.Normalize();

            Vector3 rayOrigin = transform.position + Vector3.up * 0.5f;
            if (CombatRaycast.Nearest(rayOrigin, dir, 1.2f, GameLayers.EnemyObstacleMask, _sightHits, out _))
            {
                dir = Quaternion.Euler(0f, 45f, 0f) * dir;
            }

            if (!HasGroundAhead(dir))
            {
                _velocity.x = 0f;
                _velocity.z = 0f;
                _controller.Move(_velocity * Time.deltaTime);
                return;
            }

            Vector3 move = dir * speed;
            _velocity.x = move.x;
            _velocity.z = move.z;
            _controller.Move(_velocity * Time.deltaTime);
        }

        private void LookAtPosition(Vector3 targetPos, float speedScale = 1f)
        {
            targetPos.y = transform.position.y;
            Vector3 dir = (targetPos - transform.position).normalized;

            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir) * Quaternion.Euler(_visualTilt, 0f, 0f);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * rotationSpeed * speedScale);
            }
        }

        private bool IsPlayerCollider(Collider hitCollider)
        {
            if (hitCollider == null) return false;
            if (_playerColliders != null && _playerColliders.Length > 0)
            {
                for (int i = 0; i < _playerColliders.Length; i++)
                {
                    if (_playerColliders[i] == hitCollider) return true;
                }
                return false;
            }
            Transform hitTransform = hitCollider.transform;
            return hitTransform == _playerTransform || hitTransform.IsChildOf(_playerTransform);
        }

        public bool CanSeePlayer()
        {
            if (_playerTransform == null) return false;

            // Göz seviyesi
            Vector3 eyePos = transform.position + transform.forward * 0.35f + Vector3.up * 1.70f;
            Vector3 targetPos = _playerTransform.position + Vector3.up * EnemySightUtility.GetTargetHeight(_playerMovement, 1.10f);
            Vector3 toPlayer = targetPos - eyePos;
            float dist = toPlayer.magnitude;

            bool isAlerted = _isHunting || _currentState == EnemyState.Chase || _currentState == EnemyState.Windup
                || _currentState == EnemyState.Attack || _currentState == EnemyState.Stagger;
            float range = EnemySightUtility.GetEffectiveDetectionRange(detectionRange, proximityRange,
                _playerMovement != null && _playerMovement.IsStealthCrouched, isAlerted, crouchDetectionMultiplier);
            if (!EnemySightUtility.IsWithinVisionCone(transform.forward, toPlayer, dist, range,
                proximityRange, fieldOfView, flattenAngles: false)) return false;

            return CombatRaycast.Nearest(eyePos, toPlayer.normalized, dist, GameLayers.EnemySightMask,
                _sightHits, out RaycastHit hit) && IsPlayerCollider(hit.collider);
        }

        public void AlertNearbyAllies()
        {
            EnemyAlertHub.BroadcastAlert(this, transform.position, _playerTransform, alertRadius);
        }

        public void ReceiveAlert(Transform target)
        {
            // Sadece boşta bekleyen (Idle) veya devriye gezen (Patrol) müttefikler uyarılır
            if (_currentState == EnemyState.Idle || _currentState == EnemyState.Patrol)
            {
                CachePlayerTarget(target, null);
                StartChase(false);
                if (_playerTransform != null)
                {
                    LookAtPosition(_playerTransform.position);
                }
            }
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, bool isCritical = false)
        {
            if (_currentState == EnemyState.Dead) return;

            _currentHealth -= amount;
            _flashTimer = isCritical ? 0.12f : 0.06f;
            if (_animation == null) _squashTimer = 0.18f;
            SetColor(isCritical ? criticalHitFlashColor : hitFlashColor);

            // Hasar alındığında oyuncuya kilitlen ve yakındaki müttefikleri savaşa çağır!
            bool wasStaggered = _currentState == EnemyState.Stagger;
            if (_attack.IsActive)
            {
                if (_playerTransform != null) _lastKnownPlayerPos = _playerTransform.position;
            }
            else if (!wasStaggered) StartChase(true);

            // Poise eşiği ve kararlı saldırı evreleri tökezlemeyi belirler.
            if (_attack.RegisterDamageForPoise(amount, isCritical, Time.time))
            {
                _attack.Cancel(Random.Range(-1f, 1f));
                ReleaseToken();
                ReleaseSurroundSlot();
                _waitingForToken = false;
                _waitTokenTimer = 0f;
                CancelFeint();
                _currentState = EnemyState.Stagger;
                _stateTimer = wasStaggered ? Mathf.Max(_stateTimer, 0.35f) : 0.35f;
                if (!wasStaggered) _stunSequence++;
                Vector3 impulse = -hitNormal;
                impulse.y = 0f;
                impulse = impulse.normalized * Mathf.Clamp(amount * 0.09f, 2.5f, 10f);
                _velocity.x = impulse.x;
                _velocity.z = impulse.z;
                if (amount >= 60f) _velocity.y = 1.5f;
            }

            // Kritik darbede veya ölümde mikro Hitstop
            if (HitstopManager.Instance != null)
            {
                if (_currentHealth > 0f && isCritical)
                    HitstopManager.Instance.TriggerHitstop(0.04f, 0.04f);
            }


            if (CombatVFXManager.Instance != null)
                CombatVFXManager.Instance.SpawnHitImpact(hitPoint, hitNormal, isCritical, true);
            if (CombatAudio.Instance != null)
                CombatAudio.Instance.PlayFleshImpact(hitPoint, isCritical);
            if (_currentHealth <= 0f)
                Die(hitPoint, hitNormal, amount, isCritical);
        }

        public void Stun(float duration, Vector3 knockbackDir)
        {
            _attack.Cancel(Random.Range(-1f, 1f));
            ReleaseToken();
            ReleaseSurroundSlot();
            _waitingForToken = false;
            _waitTokenTimer = 0f;
            CancelFeint();
            if (_currentState == EnemyState.Dead) return;

            _currentState = EnemyState.Stagger;
            _stateTimer = duration;
            _stunSequence++;
            _flashTimer = 0f; // Bekleyen hit flash süresi sersemleme rengini silmesin.
            // knockbackDir bir yöndür (çağıranlar normalize gönderir); güç stunKnockbackSpeed'den gelir.
            _velocity = knockbackDir.sqrMagnitude > 0.0001f
                ? knockbackDir.normalized * stunKnockbackSpeed
                : Vector3.zero;
            _targetVisualTilt = -25f; // Sersemleme duruşu (geriye yığılma)

            SetColor(new Color(1f, 0.9f, 0.2f));

            // Baş üzerinde dönen altın sersemleme yıldızları efekti
            if (CombatVFXManager.Instance != null)
                CombatVFXManager.Instance.SpawnSignalBurst(transform.position + Vector3.up * 2.05f, glintColor, 6);

            if (HitstopManager.Instance != null)
            {
                HitstopManager.Instance.TriggerHitstop(0.08f, 0.02f);
            }

        }

        private void Die(Vector3 hitPoint, Vector3 hitNormal, float killingDamage, bool isCritical)
        {
            if (!IsAlive) return;
            _attack.Cancel(0f);
            ReleaseToken();
            ReleaseSurroundSlot();
            ClearHunt();
            _currentState = EnemyState.Dead;
            _stateTimer = respawnTime;
            _squashTimer = 0f;
            _targetVisualTilt = 0f;
            _visualTilt = 0f;
            ClearFlash();


            // İnfaz öldürmesi = yakın dövüş silahından gelen son darbe (hasar miktarı değil, kaynak belirler)
            bool isMeleeKill = MeleeDamageScope.IsActive;

            // Can Küresi Düşüşü (Adaptif Dengeleme & Ödül)
            EnemyHealthDropper dropper = _healthDropper;
            if (dropper != null)
            {
                dropper.TriggerDrop(isCritical, isMeleeKill);
            }
            else if (HealthOrbManager.Instance != null)
            {
                HealthOrbManager.Instance.TryDropOrbs(transform.position + Vector3.up * 0.8f, 1, isCritical, isMeleeKill);
            }

            // Cephane Düşüşü (DOOM Kaynak Döngüsü)
            EnemyAmmoDropper ammoDropper = _ammoDropper;
            if (ammoDropper != null)
            {
                ammoDropper.TriggerDrop(isCritical, isMeleeKill);
            }

            // 1. Çarpışma kutularını devre dışı bırak (Yerde takılma ve hayalet mermi bloklama yok)
            SetCollidersActive(false);

            // 2. Kafa Kopması (Decapitation) veya Parçalanma (Gibs) Kontrolü
            bool shouldGib = killingDamage >= 50f || _currentHealth <= -25f || (isCritical && killingDamage >= 35f);
            bool isHeadHit = hitPoint.y >= transform.position.y + 1.45f;
            bool shouldDecapitate = !shouldGib && (isCritical || isHeadHit);

            Vector3 blastDir = hitNormal.sqrMagnitude > 0.01f ? -hitNormal : transform.forward;

            if (shouldGib)
            {
                _isGibbed = true;

                if (CombatVFXManager.Instance != null)
                {
                    CombatVFXManager.Instance.SpawnFleshGibs(transform.position + Vector3.up * 1.0f, blastDir, 7);
                }

                if (CombatAudio.Instance != null)
                {
                    CombatAudio.Instance.PlayGibExplosion(transform.position);
                }

                // Modeli anında gizle, ölçeği orijinal bırak (Yerde yamuk model kalmaz)
                SetRenderersActive(false);
                transform.localScale = _initialScale;

            }
            else if (shouldDecapitate)
            {
                _isGibbed = false;
                _deathAnimTimer = 0f;
                _deathStartRot = transform.rotation;
                _deathStartPos = transform.position;

                // Kafayı gizle ve uçan kafa / boyun kan fıskiyesi başlat
                if (_headTransform != null)
                {
                    _headTransform.gameObject.SetActive(false);
                    if (CombatVFXManager.Instance != null)
                    {
                        CombatVFXManager.Instance.SpawnSeveredHead(_headTransform.position, blastDir);
                    }
                }

                if (CombatVFXManager.Instance != null)
                {
                    CombatVFXManager.Instance.SpawnNeckBloodFountain(transform.position + Vector3.up * 1.55f);
                }

                if (CombatAudio.Instance != null)
                {
                    CombatAudio.Instance.PlayDecapitation(transform.position);
                }

                // Dizüstü çökme ve arkaya yığılma rotasyonu
                Vector3 knockbackDir = hitNormal.sqrMagnitude > 0.01f ? -hitNormal : -transform.forward;
                knockbackDir.y = 0f;
                if (knockbackDir.sqrMagnitude < 0.01f) knockbackDir = -transform.forward;
                knockbackDir.Normalize();

                _deathTargetRot = Quaternion.LookRotation(knockbackDir) * Quaternion.Euler(60f, 0f, 0f);
                _deathTargetPos = transform.position + knockbackDir * 0.35f - Vector3.up * 0.40f;

            }
            else
            {
                _isGibbed = false;
                _deathAnimTimer = 0f;
                _deathStartRot = transform.rotation;
                _deathStartPos = transform.position;

                Vector3 knockbackDir = hitNormal.sqrMagnitude > 0.01f ? -hitNormal : -transform.forward;
                knockbackDir.y = 0f;
                if (knockbackDir.sqrMagnitude < 0.01f) knockbackDir = -transform.forward;
                knockbackDir.Normalize();

                // Yere yatma açısı ve zemin teması
                _deathTargetRot = Quaternion.LookRotation(knockbackDir) * Quaternion.Euler(75f, 0f, 0f);
                _deathTargetPos = transform.position + knockbackDir * 0.45f - Vector3.up * 0.35f;



            }
            if (HitstopManager.Instance != null)
                HitstopManager.Instance.TriggerHitstop(0.07f, 0.03f);
            CombatEvents.RaiseEnemyKilled(transform.position, isCritical, _isGibbed);
            OnEnemyDeath?.Invoke(this);
        }

        private void Respawn()
        {
            _attack.Cancel(0f);
            ReleaseToken();
            ReleaseSurroundSlot();
            ClearHunt();
            _attack.ResetAll();
            _orbitSign = Random.value < 0.5f ? -1f : 1f;
            _surroundRadiusT = Random.value;
            ResetEliteScaling();
            RefreshDifficulty();
            if (_controller != null) _controller.enabled = false;
            transform.position = _spawnPosition;
            transform.rotation = _spawnRotation;
            if (_controller != null) _controller.enabled = true;

            transform.localScale = _initialScale;
            _squashTimer = 0f;
            _deathAnimTimer = 0f;
            _isGibbed = false;
            _targetVisualTilt = 0f;
            _visualTilt = 0f;

            if (_headTransform == null) _headTransform = ResolveHeadTransform();
            if (_headTransform != null) _headTransform.gameObject.SetActive(true);

            _currentHealth = maxHealth;
            _currentState = EnemyState.Idle;
            _velocity = Vector3.zero;
            _nav?.Invalidate();
            ClearFlash();

            SetRenderersActive(true);
            SetCollidersActive(true);
            _respawnPopTimer = 0.22f;

            if (CombatVFXManager.Instance != null)
            {
                if (autoRespawn) CombatVFXManager.Instance.SpawnEnemySpawnBurst(transform.position, false);
            }

        }

        /// <summary>
        /// WaveSpawnDirector tarafından havuzdan çağrıldığında düşmanı hazır konuma getirir.
        /// </summary>
        public void OnSpawnFromDirector(Vector3 spawnPosition, Quaternion spawnRotation)
        {
            autoRespawn = false;
            _spawnPosition = spawnPosition;
            _spawnRotation = spawnRotation;

            _patrolTarget = spawnPosition;
            _lastKnownPlayerPos = spawnPosition;

            if (_controller != null) _controller.enabled = false;
            transform.position = spawnPosition;
            transform.rotation = spawnRotation;
            if (_controller != null) _controller.enabled = true;

            if (_playerTransform == null)
            {
                FindPlayer();
            }

            gameObject.SetActive(true);
            Respawn();
            _nav?.Invalidate();
            StartChase(true);
        }

        /// <summary>
        /// WaveSpawnDirector tarafından dalga bittiğinde veya havuz temizliğinde çağrılır.
        /// </summary>
        public void OnDespawnToDirector()
        {
            _attack?.Cancel(0f); // Hiç aktive edilmemiş havuz örneğinde Awake çalışmamış olabilir.
            ReleaseToken();
            ReleaseSurroundSlot();
            ClearHunt();
            autoRespawn = false;
            _currentState = EnemyState.Dead;
            gameObject.SetActive(false);
        }

        private void ApplyGravity()
        {
            if (_controller.isGrounded && _velocity.y < 0f)
            {
                _velocity.y = -2f;
            }
            else
            {
                _velocity.y -= gravity * Time.deltaTime;
            }
        }

        private void SetColor(Color col)
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _renderers[i].GetPropertyBlock(_propBlock);
                _propBlock.SetColor(BaseColorId, col);
                _propBlock.SetColor(ColorId, col);
                if (_supportsEmission != null && i < _supportsEmission.Length && _supportsEmission[i]) _propBlock.SetColor(EmissionColorId, col);
                _renderers[i].SetPropertyBlock(_propBlock);
            }
        }

        private void ClearFlash()
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++)
            {
                if (_renderers[i] == null) continue;
                _renderers[i].SetPropertyBlock(null);
            }
        }

        private void OnDrawGizmosSelected()
        {
            if (_nav == null || _nav.CornerCount < 2) return;
            Gizmos.color = Color.cyan;
            for (int i = 0; i < _nav.CornerCount - 1; i++)
            {
                Gizmos.DrawLine(_nav.GetCorner(i), _nav.GetCorner(i + 1));
            }
        }

        #region Fallback / Eksik Materyal Onarımı (Anti-Purple Defense)

        private static Material _sharedFallbackSkin;
        private static Material _sharedFallbackArmor;
        private static Material _sharedFallbackClaw;
        private static Material _sharedFallbackEye;

        /// <summary>
        /// Model üzerindeki parçaların materyallerini denetler. Eksik veya mor hata shader'ı (Missing Material)
        /// tespit edilirse otomatik olarak URP Dark Fantasy materyali ile anında onarır.
        /// </summary>
        public void ValidateAndRepairMaterials()
        {
            EnsureLimbsExist();

            if (_renderers == null || _renderers.Length == 0)
            {
                _renderers = GetComponentsInChildren<Renderer>(true);
            }

            if (_renderers == null) return;

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null) continue;

                Material m = r.sharedMaterial;
                bool isBroken = m == null || m.shader == null || m.shader.name.Contains("InternalError") || m.shader.name.Contains("Error");

                if (isBroken)
                {
                    string n = r.gameObject.name;
                    if (n.Contains("Eye"))
                    {
                        if (_sharedFallbackEye == null)
                            _sharedFallbackEye = CreateFallbackMaterial("Fallback_Ghoul_Eye", new Color(1.0f, 0.20f, 0.05f), true);
                        r.material = _sharedFallbackEye;
                    }
                    else if (n.Contains("Armor") || n.Contains("Chest") || n.Contains("Shoulder"))
                    {
                        if (_sharedFallbackArmor == null)
                            _sharedFallbackArmor = CreateFallbackMaterial("Fallback_Ghoul_Armor", new Color(0.18f, 0.14f, 0.14f), false, 0.25f, 0.5f);
                        r.material = _sharedFallbackArmor;
                    }
                    else if (n.Contains("Claw") || n.Contains("Spike"))
                    {
                        if (_sharedFallbackClaw == null)
                            _sharedFallbackClaw = CreateFallbackMaterial("Fallback_Ghoul_Claw", new Color(0.40f, 0.10f, 0.10f), false, 0.30f);
                        r.material = _sharedFallbackClaw;
                    }
                    else
                    {
                        if (_sharedFallbackSkin == null)
                            _sharedFallbackSkin = CreateFallbackMaterial("Fallback_Ghoul_Skin", new Color(0.14f, 0.15f, 0.16f), false, 0.15f);
                        r.material = _sharedFallbackSkin;
                    }
                }
            }
        }

        private bool HasCustomVisualModel() => transform.Find("Visual/Ghoul_Model") != null;

        private Transform ResolveHeadTransform() => transform.Find("Hitboxes/Hitbox_Head")
            ?? transform.Find("Sockets/Socket_Head") ?? transform.Find("Head");

        /// <summary>
        /// Ghoul modelinin kollarını, bacaklarını, pençelerini ve omuzlarını denetler;
        /// eksik uzuv tespit edilirse anında 3D parçaları tamamlar.
        /// </summary>
        public void EnsureLimbsExist()
        {
            if (HasCustomVisualModel()) return;

            bool needRefresh = false;

            Transform head = transform.Find("Head");
            if (head != null)
            {
                if (head.Find("Eye_Left") == null)
                {
                    CreatePrimitivePart(head, PrimitiveType.Sphere, "Eye_Left", new Vector3(-0.10f, 0.05f, 0.21f), Quaternion.identity, new Vector3(0.08f, 0.08f, 0.08f), _sharedFallbackEye ?? GetOrCreateFallbackEye());
                    needRefresh = true;
                }
                if (head.Find("Eye_Right") == null)
                {
                    CreatePrimitivePart(head, PrimitiveType.Sphere, "Eye_Right", new Vector3(0.10f, 0.05f, 0.21f), Quaternion.identity, new Vector3(0.08f, 0.08f, 0.08f), _sharedFallbackEye ?? GetOrCreateFallbackEye());
                    needRefresh = true;
                }
            }

            if (transform.Find("Spine_Spike") == null)
            {
                CreatePrimitivePart(transform, PrimitiveType.Cube, "Spine_Spike", new Vector3(0f, 1.38f, -0.22f), Quaternion.Euler(-25f, 0f, 0f), new Vector3(0.10f, 0.45f, 0.12f), _sharedFallbackClaw ?? GetOrCreateFallbackClaw());
                needRefresh = true;
            }

            if (transform.Find("Shoulder_L") == null)
            {
                CreatePrimitivePart(transform, PrimitiveType.Cube, "Shoulder_L", new Vector3(-0.46f, 1.50f, 0.08f), Quaternion.Euler(0f, 0f, 22f), new Vector3(0.24f, 0.26f, 0.32f), _sharedFallbackArmor ?? GetOrCreateFallbackArmor());
                needRefresh = true;
            }
            if (transform.Find("Shoulder_R") == null)
            {
                CreatePrimitivePart(transform, PrimitiveType.Cube, "Shoulder_R", new Vector3(0.46f, 1.50f, 0.08f), Quaternion.Euler(0f, 0f, -22f), new Vector3(0.24f, 0.26f, 0.32f), _sharedFallbackArmor ?? GetOrCreateFallbackArmor());
                needRefresh = true;
            }

            if (transform.Find("Arm_L") == null)
            {
                CreateArmHierarchy(transform, "Arm_L", new Vector3(-0.48f, 1.15f, 0.12f), -1);
                needRefresh = true;
            }
            if (transform.Find("Arm_R") == null)
            {
                CreateArmHierarchy(transform, "Arm_R", new Vector3(0.48f, 1.15f, 0.12f), 1);
                needRefresh = true;
            }

            if (transform.Find("Leg_L") == null)
            {
                CreatePrimitivePart(transform, PrimitiveType.Cylinder, "Leg_L", new Vector3(-0.20f, 0.36f, 0f), Quaternion.identity, new Vector3(0.16f, 0.36f, 0.16f), _sharedFallbackSkin ?? GetOrCreateFallbackSkin());
                needRefresh = true;
            }
            if (transform.Find("Leg_R") == null)
            {
                CreatePrimitivePart(transform, PrimitiveType.Cylinder, "Leg_R", new Vector3(0.20f, 0.36f, 0f), Quaternion.identity, new Vector3(0.16f, 0.36f, 0.16f), _sharedFallbackSkin ?? GetOrCreateFallbackSkin());
                needRefresh = true;
            }

            if (needRefresh)
            {
                _renderers = GetComponentsInChildren<Renderer>(true);
            }
        }

        private static GameObject CreatePrimitivePart(Transform parent, PrimitiveType type, string name, Vector3 pos, Quaternion rot, Vector3 scale, Material mat)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.transform.SetParent(parent);
            obj.transform.localPosition = pos;
            obj.transform.localRotation = rot;
            obj.transform.localScale = scale;
            if (mat != null) obj.GetComponent<Renderer>().material = mat;
            Collider c = obj.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
            return obj;
        }

        private static void CreateArmHierarchy(Transform parent, string armName, Vector3 pos, int side)
        {
            GameObject armRoot = new GameObject(armName);
            armRoot.transform.SetParent(parent);
            armRoot.transform.localPosition = pos;
            armRoot.transform.localRotation = Quaternion.identity;

            Material skin = _sharedFallbackSkin ?? GetOrCreateFallbackSkin();
            Material claw = _sharedFallbackClaw ?? GetOrCreateFallbackClaw();

            CreatePrimitivePart(armRoot.transform, PrimitiveType.Cube, "UpperArm", new Vector3(0f, -0.15f, 0.05f), Quaternion.Euler(22f, 0f, side * 8f), new Vector3(0.14f, 0.38f, 0.14f), skin);
            CreatePrimitivePart(armRoot.transform, PrimitiveType.Cube, "ClawBlade", new Vector3(0f, -0.42f, 0.22f), Quaternion.Euler(42f, 0f, 0f), new Vector3(0.12f, 0.44f, 0.09f), claw);
        }

        private static Material GetOrCreateFallbackSkin() => _sharedFallbackSkin ?? (_sharedFallbackSkin = CreateFallbackMaterial("Fallback_Ghoul_Skin", new Color(0.14f, 0.15f, 0.16f), false, 0.15f));
        private static Material GetOrCreateFallbackArmor() => _sharedFallbackArmor ?? (_sharedFallbackArmor = CreateFallbackMaterial("Fallback_Ghoul_Armor", new Color(0.18f, 0.14f, 0.14f), false, 0.25f, 0.5f));
        private static Material GetOrCreateFallbackClaw() => _sharedFallbackClaw ?? (_sharedFallbackClaw = CreateFallbackMaterial("Fallback_Ghoul_Claw", new Color(0.40f, 0.10f, 0.10f), false, 0.30f));
        private static Material GetOrCreateFallbackEye() => _sharedFallbackEye ?? (_sharedFallbackEye = CreateFallbackMaterial("Fallback_Ghoul_Eye", new Color(1.0f, 0.20f, 0.05f), true));

        private static Material CreateFallbackMaterial(string matName, Color color, bool unlit = false, float smoothness = 0.15f, float metallic = 0f)
        {
            Shader shader = unlit
                ? Shader.Find("Universal Render Pipeline/Unlit")
                : Shader.Find("Universal Render Pipeline/Lit");

            if (shader == null) shader = Shader.Find("Standard");

            Material mat = new Material(shader)
            {
                name = matName,
                hideFlags = HideFlags.DontSave
            };

            mat.color = color;
            if (mat.HasProperty(BaseColorId)) mat.SetColor(BaseColorId, color);
            if (mat.HasProperty(Shader.PropertyToID("_Smoothness"))) mat.SetFloat(Shader.PropertyToID("_Smoothness"), smoothness);
            if (mat.HasProperty(Shader.PropertyToID("_Metallic"))) mat.SetFloat(Shader.PropertyToID("_Metallic"), metallic);
            return mat;
        }

        #endregion
    }

    /// <summary>
    /// Geriye dönük uyumluluk için Hitbox türevi.
    /// </summary>
    public class EnemyHitbox : Hitbox
    {
    }
}
