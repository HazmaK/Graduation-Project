using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using RetroFPS.Weapons;
using RetroFPS.Stats;
using RetroFPS.Meta;

namespace RetroFPS
{
    /// <summary>
    /// Oyuncunun can ve hasar alma sistemi.
    /// - Can 0'a indiğinde karakter ölür, kontroller ve silahlar kapanır, imleç serbest kalır.
    /// - Dash I-Frame (Hasar Almama Penceresi) ile entegre çalışır.
    /// - Darbe anında kamera sarsıntısı ve hasar geribildirimi tetikler.
    /// - Otomatik can yenilenmesi varsayılan olarak kapalıdır (enableAutoHeal); can yalnızca savaşarak kazanılır.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement))]
    public class PlayerHealth : MonoBehaviour, IDamageable, IStatContext
    {
        [Header("Can Ayarları")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField, Min(0f)] private float overhealDecayRate = 3.5f;

        [Tooltip("Çatışma dışı otomatik can yenilenmesi. Kaynak ekonomisi gereği KAPALI: can yalnızca savaşarak (küre/infaz) kazanılır.")]
        [SerializeField] private bool enableAutoHeal = false;
        [SerializeField] private float autoHealDelay = 4.5f;
        [SerializeField] private float autoHealRate = 12f;

        private float _currentHealth;
        private float _timeSinceLastDamage;
        private bool _isDead = false;
        private PlayerMovement _movement;
        private Player.PlayerEnergy _energy;
        private float _shieldRemaining;
        private float _reflectMultiplier;
        private int _willRefund;

        /// <summary>Whether the next eligible hit will be reflected.</summary>
        public bool IsReflectShieldActive => _shieldRemaining > 0f;

        /// <summary>Arms a single timed block.</summary>
        public void GrantReflectShield(float duration, float reflectMultiplier = 3f, int willRefundOnBlock = 1)
        {
            if (duration <= 0f || _isDead) return;
            _shieldRemaining = duration;
            _reflectMultiplier = Mathf.Max(0f, reflectMultiplier);
            _willRefund = Mathf.Max(0, willRefundOnBlock);
        }

        /// <summary>Spends overheal first and returns the health actually paid.</summary>
        public float ConsumeHealthOrOverheal(float amount, float minRemainingHealth = 1f)
        {
            if (_isDead || !(amount > 0f)) return 0f;
            float floor = Mathf.Max(1f, minRemainingHealth);
            if (_currentHealth <= floor) return 0f;
            float before = _currentHealth;
            _currentHealth = Mathf.Max(floor, before - amount);
            OnHealthChanged?.Invoke(_currentHealth, MaxHealth);
            return before - _currentHealth;
        }

        private void ReflectHit(GameObject attacker, float amount)
        {
            _shieldRemaining = 0f;
            if (attacker != null && attacker != gameObject)
            {
                IDamageable target = attacker.TryGetComponent(out Collider hit)
                    ? Combat.CombatTargetLookup.Get(hit).Entity : null;
                if (target == null) target = attacker.GetComponentInParent<IDamageable>();
                if (target != null && !ReferenceEquals(target, this))
                    target.TakeDamage(amount * _reflectMultiplier, attacker.transform.position,
                        (transform.position - attacker.transform.position).normalized);
            }
            if (_energy != null) _energy.Restore(_willRefund);
            if (!Application.isPlaying) return;
            Combat.CombatVFXManager vfx = Combat.CombatVFXManager.Instance;
            if (vfx != null) vfx.SpawnOccultEnergyBurst(transform.position + Vector3.up, true);
        }
        private PlayerLook _look;
        private PlayerParryController _parry;
        private PlayerDamageFeedback _damageFeedback;
        private WeaponController _weapons;

        private StatSheet _statSheet;
        private float _previousMaxHealth;

        /// <summary>When true (e.g. Tutorial), damage cannot reduce health below 1 or trigger death.</summary>
        public bool PreventDeath { get; set; }
        public float CurrentHealth => _currentHealth;
        public float MaxHealth => Mathf.Max(1f, PlayerStats.Get(StatId.MaxHealth, maxHealth));
        public float BaseMaxHealth => maxHealth;
        public float HealthFraction
        {
            get
            {
                float maximum = MaxHealth;
                return maximum > 0f ? _currentHealth / maximum : 0f;
            }
        }
        public bool IsOverhealed => _currentHealth > MaxHealth;
        public float HealthPercent
        {
            get
            {
                float maximum = MaxHealth;
                return maximum > 0f ? Mathf.Clamp01(_currentHealth / maximum) : 0f;
            }
        }
        public bool IsDead => _isDead;

        public event System.Action<float> OnDamageTaken;
        public event System.Action<float> OnHealed;
        /// <summary>Reports current and maximum health after every actual health mutation.</summary>
        public event System.Action<float, float> OnHealthChanged;
        public event System.Action OnDied;
        public event System.Action OnRevived;

        /// <summary>
        /// Yeniden başlatma isteğini üstlenebilecek dış sistem (Örn: savaştaki odanın checkpoint/retry'ı).
        /// true dönerse sahne yeniden YÜKLENMEZ. Aynı anda tek bir sahip olabilir.
        /// </summary>
        public System.Func<bool> RetryInterceptor { get; set; }

        /// <summary>
        /// true olduğunda ölüm ve yeniden başlatma akışı dış bir sistem (RunDirector) tarafından yönetilir;
        /// yerel yeniden başlatma tuşları ve <see cref="RestartGame"/> çağrıları yok sayılır.
        /// </summary>
        public bool ExternalDeathControl { get; set; }

        private void Awake()
        {
            float initialMax = MaxHealth;
            _previousMaxHealth = initialMax;
            _currentHealth = initialMax;
            _isDead = false;
            _movement = GetComponent<PlayerMovement>();
            _look = GetComponent<PlayerLook>();
            _energy = GetComponent<Player.PlayerEnergy>();
            _parry = GetComponent<PlayerParryController>();
            _weapons = GetComponent<WeaponController>();
            _damageFeedback = GetComponent<PlayerDamageFeedback>();
            if (_damageFeedback == null) _damageFeedback = gameObject.AddComponent<PlayerDamageFeedback>();
        }

        private void OnEnable() => BindStats();

        private void Start()
        {
            BindStats();
            float maximum = MaxHealth;
            if (!_snapshotApplied && _currentHealth == maxHealth && maximum > maxHealth)
            {
                _currentHealth = maximum;
                OnHealthChanged?.Invoke(_currentHealth, maximum);
            }
        }

        private void OnDisable() => UnbindStats();
        private void OnDestroy() => UnbindStats();

        private void BindStats()
        {
            StatSheet current = PlayerStats.Current;
            if (ReferenceEquals(_statSheet, current) && (_statSheet == null || ReferenceEquals(_statSheet.Context, this)))
                return;
            UnbindStats();
            _statSheet = current;
            if (_statSheet != null)
            {
                _statSheet.SetContext(this);
                _statSheet.OnChanged += OnStatsChanged;
            }
            OnStatsChanged();
        }

        private void UnbindStats()
        {
            if (_statSheet == null) return;
            _statSheet.OnChanged -= OnStatsChanged;
            if (ReferenceEquals(_statSheet.Context, this))
                _statSheet.SetContext(null);
            _statSheet = null;
        }

        private void OnStatsChanged()
        {
            float newMax = MaxHealth;
            if (newMax < _previousMaxHealth)
            {
                float overheal = Mathf.Max(0f, _currentHealth - _previousMaxHealth);
                _currentHealth = Mathf.Min(_currentHealth, newMax + overheal);
                if (!_isDead) _currentHealth = Mathf.Max(1f, _currentHealth);
            }
            _previousMaxHealth = newMax;
            OnHealthChanged?.Invoke(_currentHealth, newMax);
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, bool isCritical = false)
        {
            TakeDamage(amount, hitPoint, hitNormal, null, isCritical);
        }

        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, GameObject attacker, bool isCritical = false)
        {
            if (Pause.GamePause.IsSimulationBlocked) return;
            if (_isDead) return;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Dev.DevCheatsState.GodMode) return;
#endif

            // 1. Dash sırasında I-Frame kontrolü (Hasar almama penceresi)
            if (_movement != null && _movement.IsInvincible)
            {
                Debug.Log("<color=cyan><b>[DASH I-FRAME DODGE!]</b></color> Enemy attack successfully evaded with Dash!");
                return;
            }

            // 2. Kalkan Savuşturma (Parry) kontrolü (Kalkan aktif ise)
            if (_parry != null && _parry.enabled && _parry.TryParryMelee(hitPoint, hitNormal, amount, attacker))
            {
                _timeSinceLastDamage = 0f;
                return;
            }

            if (IsReflectShieldActive && amount > 0f)
            {
                ReflectHit(attacker, amount);
                return;
            }

            amount = PlayerStats.Get(StatId.DamageTaken, amount) * Combat.GameDifficulty.Current.PlayerDamageTaken;
            _currentHealth = Mathf.Max(PreventDeath ? 1f : 0f, _currentHealth - amount);
            _timeSinceLastDamage = 0f;

            // 3. Darbe Geri Bildirimi & Game Feel (Vignette, Hit Indicator, Flinch, Hurt Audio)
            if (_damageFeedback != null)
            {
                _damageFeedback.OnPlayerDamaged(amount, hitPoint, hitNormal, attacker);
            }
            else if (_look != null)
            {
                _look.AddTrauma(0.35f);
            }

            OnHealthChanged?.Invoke(_currentHealth, MaxHealth);
            OnDamageTaken?.Invoke(amount);

            if (!PreventDeath && _currentHealth <= 0f && !_isDead)
            {
                Die();
            }
        }

        /// <summary>Applies damage without consulting parry; dash invulnerability, feedback and death still apply.</summary>
        /// <returns>Whether damage was applied, including lethal damage.</returns>
        public bool TakeUnparryableDamage(float amount, Vector3 hitPoint, Vector3 hitNormal)
        {
            if (Pause.GamePause.IsSimulationBlocked) return false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Dev.DevCheatsState.GodMode) return false;
#endif
            if (_isDead || (_movement != null && _movement.IsInvincible)) return false;
            amount = PlayerStats.Get(StatId.DamageTaken, amount) * Combat.GameDifficulty.Current.PlayerDamageTaken;
            _currentHealth = Mathf.Max(PreventDeath ? 1f : 0f, _currentHealth - amount);
            _timeSinceLastDamage = 0f;
            if (_damageFeedback != null) _damageFeedback.OnPlayerDamaged(amount, hitPoint, hitNormal, null);
            else if (_look != null) _look.AddTrauma(0.35f);
            OnHealthChanged?.Invoke(_currentHealth, MaxHealth);
            OnDamageTaken?.Invoke(amount);
            if (!PreventDeath && _currentHealth <= 0f && !_isDead) Die();
            return true;
        }

        /// <summary>
        /// Can küresi veya iyileştirici kaynaklardan can yeniler.
        /// Can zaten tavandaysa ve allowOverheal kapalıysa false döner.
        /// </summary>
        /// <param name="amount">Yenilenecek can miktarı</param>
        /// <param name="allowOverheal">100 HP üzerine çıkmaya izin verilsin mi?</param>
        /// <param name="overhealCap">İzin verilen maksimum aşırı can (örn. 125 HP)</param>
        /// <returns>Can yenilendiyse true, yenilenmediyse (tavan doluysa) false döner.</returns>
        public bool Heal(float amount, bool allowOverheal = false, float overhealCap = 125f)
        {
            if (Pause.GamePause.IsSimulationBlocked) return false;
            if (_isDead || amount <= 0f) return false;

            amount = PlayerStats.Get(StatId.HealReceived, amount);
            float effectiveMax = MaxHealth;
            float cap = allowOverheal
                ? Mathf.Max(effectiveMax, PlayerStats.Get(StatId.OverhealCap, overhealCap))
                : effectiveMax;
            if (_currentHealth >= cap) return false;

            float previousHealth = _currentHealth;
            _currentHealth = Mathf.Min(cap, _currentHealth + amount);
            float actualHealed = _currentHealth - previousHealth;

            if (actualHealed <= 0f) return false;

            if (_damageFeedback != null)
            {
                _damageFeedback.TriggerHealFlash(0.35f);
            }

            OnHealthChanged?.Invoke(_currentHealth, effectiveMax);
            OnHealed?.Invoke(actualHealed);
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Dev-only heal that works even while simulation is paused by the F9 panel.</summary>
        public bool DevHeal(float amount, bool allowOverheal = false, float overhealCap = 125f)
        {
            if (_isDead || amount <= 0f) return false;
            float effectiveMax = MaxHealth;
            float cap = allowOverheal
                ? Mathf.Max(effectiveMax, PlayerStats.Get(StatId.OverhealCap, overhealCap))
                : effectiveMax;
            if (_currentHealth >= cap) return false;
            float previousHealth = _currentHealth;
            _currentHealth = Mathf.Min(cap, _currentHealth + amount);
            float actualHealed = _currentHealth - previousHealth;
            if (actualHealed <= 0f) return false;
            OnHealthChanged?.Invoke(_currentHealth, effectiveMax);
            OnHealed?.Invoke(actualHealed);
            return true;
        }

        /// <summary>Dev-only damage helper that works while the F9 panel is open and can optionally bypass God Mode.</summary>
        public void DevApplyDamage(float amount, bool bypassGodMode = false)
        {
            if (_isDead || amount <= 0f) return;
            if (!bypassGodMode && Dev.DevCheatsState.GodMode) return;
            _currentHealth = Mathf.Max(0f, _currentHealth - amount);
            _timeSinceLastDamage = 0f;
            OnHealthChanged?.Invoke(_currentHealth, MaxHealth);
            OnDamageTaken?.Invoke(amount);
            if (_currentHealth <= 0f && !_isDead)
            {
                Die();
            }
        }
#endif

        private void Die()
        {
            if (_isDead) return;
            _isDead = true;
            _currentHealth = 0f;

            // 1. Hareket, Bakış, Silah ve Savunma Kontrollerini Devre Dışı Bırak
            if (_movement != null) _movement.enabled = false;
            if (_look != null)
            {
                _look.UnlockCursor();
                _look.enabled = false;
            }

            if (_weapons != null) _weapons.enabled = false;

            if (_parry != null) _parry.enabled = false;

            // 2. İmleci serbest bırak (Restart butonuna rahat tıklanabilsin)
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            // 3. Retro Ölüm Kamerası: Kamerayı hafifçe yere düşür ve yana yatır
            if (_look != null && _look.CameraHolder != null)
            {
                Vector3 pos = _look.CameraHolder.localPosition;
                pos.y = 0.40f;
                _look.CameraHolder.localPosition = pos;
                _look.CameraHolder.localRotation = Quaternion.Euler(15f, 0f, 22f);
            }

            OnDied?.Invoke();
            Debug.Log("<color=red><b>[PLAYER DIED]</b></color> Player perished. Awaiting restart.");
        }

        /// <summary>
        /// Oyunu/Sahneyi sıfırdan yeniden başlatır.
        /// </summary>
        public void RestartGame()
        {
            if (Pause.GamePause.IsGameplayInputBlocked) return;
            Time.timeScale = 1.0f; // Mikro dondurma varsa zamanı normale çek
            Time.fixedDeltaTime = 0.02f;

            if (ExternalDeathControl)
            {
                return;
            }

            // Savaştaki oda checkpoint retry'ı üstlenirse sahneyi yeniden yükleme
            if (_isDead && RetryInterceptor != null && RetryInterceptor())
            {
                return;
            }

            _isDead = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>
        /// Oyuncuyu verilen noktada tam canla diriltir; kontrolleri, silahları ve kamerayı geri açar (checkpoint retry).
        /// </summary>
        public void Revive(Vector3 position, Quaternion rotation)
        {
            BindStats();
            _isDead = false;
            _currentHealth = MaxHealth;
            _previousMaxHealth = MaxHealth;
            _timeSinceLastDamage = 0f;

            if (_movement != null)
            {
                _movement.enabled = true;
                _movement.TeleportTo(position, rotation);
            }

            if (_look != null)
            {
                _look.enabled = true;
                _look.ResetView(rotation.eulerAngles.y);
            }

            if (_weapons != null) _weapons.enabled = true;

            if (_parry != null) _parry.enabled = true;

            OnHealthChanged?.Invoke(_currentHealth, MaxHealth);
            OnRevived?.Invoke();
            Debug.Log("<color=green><b>[PLAYER REVIVED]</b></color> Checkpoint retry.");
        }

        private void Update()
        {
            if (IsReflectShieldActive && !Pause.GamePause.IsSimulationBlocked && !Pause.GamePause.IsGameplayInputBlocked)
                _shieldRemaining = Mathf.Max(0f, _shieldRemaining - Time.deltaTime);
            if (Pause.GamePause.IsGameplayInputBlocked) return;
            if (_isDead)
            {
                if (ExternalDeathControl)
                {
                    return;
                }

                // Klavye Kısayolu: 'R', 'Space' veya 'Enter' tuşuyla da hemen yeniden başlatılabilir
                if (Keyboard.current != null && (Keyboard.current.rKey.wasPressedThisFrame || 
                                                Keyboard.current.spaceKey.wasPressedThisFrame || 
                                                Keyboard.current.enterKey.wasPressedThisFrame))
                {
                    RestartGame();
                }
                return;
            }

            // Fazla can (Overheal) sönümlenmesi (Retro Quake / DOOM standardı: max üstü yavaşça 100'e iner)
            float effectiveMaxHealth = MaxHealth;
            float previousHealth = _currentHealth;
            if (_currentHealth > effectiveMaxHealth)
            {
                DecayOverheal(effectiveMaxHealth, Time.deltaTime);
            }
            // Çatışma dışı can yenilenmesi (varsayılan kapalı; bkz. enableAutoHeal)
            else if (enableAutoHeal)
            {
                _timeSinceLastDamage += Time.deltaTime;
                if (_timeSinceLastDamage >= autoHealDelay && _currentHealth < effectiveMaxHealth)
                {
                    _currentHealth = Mathf.MoveTowards(_currentHealth, effectiveMaxHealth, autoHealRate * Time.deltaTime);
                }
            }
            if (_currentHealth != previousHealth) OnHealthChanged?.Invoke(_currentHealth, MaxHealth);
        }

        private void DecayOverheal(float maximum, float deltaTime)
        {
            float decay = overhealDecayRate * MetaRuntime.Profile.OverhealDecayMultiplier;
            _currentHealth = Mathf.MoveTowards(_currentHealth, maximum, decay * deltaTime);
        }

        private bool _snapshotApplied;

        /// <summary>Restores health and excess health without emitting combat or healing events.</summary>
        public void ApplySavedSnapshot(float health, float overheal)
        {
            BindStats();
            _snapshotApplied = true;
            _previousMaxHealth = MaxHealth;
            _currentHealth = Mathf.Clamp(health, 0f, _previousMaxHealth) + Mathf.Max(0f, overheal);
            _isDead = _currentHealth <= 0f;
            OnHealthChanged?.Invoke(_currentHealth, _previousMaxHealth);
        }
    }
}
