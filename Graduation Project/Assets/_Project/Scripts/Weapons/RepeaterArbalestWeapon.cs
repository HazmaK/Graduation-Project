using RetroFPS.Pause;
using UnityEngine;
using RetroFPS.Stats;
using RetroFPS.Combat;
using RetroFPS.UI;
using RetroFPS.Meta;
using RetroFPS.Run.Cards;

namespace RetroFPS.Weapons
{
    /// <summary>
    /// Slot 1: Hızlı Menzilli Arbalest / Nailgun.
    /// Birincil Atış: Namludan çıkan parlayan arbalet okları (3D Bolt & Tracer) fırlatır (Full-Auto).
    /// İkincil Atış: Patlatılabilir Kor Kazığı.
    /// </summary>
    public class RepeaterArbalestWeapon : WeaponBase
    {
        [Header("Birincil Seri Atış Ayarları")]
        [SerializeField] private float primaryDamage = 22f;
        [SerializeField] private float primaryFireRate = 0.12f;
        [SerializeField] private float primaryRange = 60f;
        [SerializeField] private float primarySpread = 0.8f;

        [Header("Impaler Detonator Bolt")]
        [SerializeField] private float altCooldown = 0.30f;
        [SerializeField] private float altDirectDamage = 28f;
        [SerializeField] private float altRange = 60f;
        [SerializeField] private float impalerFuseDuration = 2.6f;
        [SerializeField] private float autoBlastRadius = 3.5f;
        [SerializeField] private float autoBlastDamage = 65f;
        [SerializeField] private float autoStunDuration = 0.6f;
        [SerializeField] private float superBlastRadius = 5.2f;
        [SerializeField] private float superBlastDamage = 120f;
        [SerializeField] private float superStunDuration = 1.4f;
        [SerializeField] private float superGuardBreakDuration = 2.2f;
        [SerializeField] private int superAmmoRefund = 3;
        [SerializeField] private float runeBonusRadius = 1.5f;
        [SerializeField] private float runeBonusDamage = 35f;
        [SerializeField] private float runeSunderDuration = 4f;

        [Header("Görsel Ok (Bolt) Efekti")]
        [SerializeField] private GameObject boltVisualPrefab;
        [SerializeField] private Color tracerColor = new Color(0.95f, 0.72f, 0.35f, 0.85f);
        [SerializeField] private Color primaryMuzzleFlashColor = new Color(1f, 0.72f, 0.32f, 1f);
        [SerializeField] private Color altMuzzleFlashColor = new Color(1f, 0.85f, 0.25f, 1f);
        [SerializeField] private bool spawnVisualArrow = true;
        [SerializeField] private float boltFlightSpeed = 110f; // Görsel okun uçuş hızı

        private float _primaryCooldownTimer = 0f;
        private float _altCooldownTimer = 0f;

        // Parlayan Ok İzi (Line Tracer)
        private LineRenderer _tracerLine;
        private float _tracerTimer = 0f;

        [Header("Sustained Fire Bloom")]
        [SerializeField] private float maxBloomSpread = 2.2f;
        [SerializeField] private float bloomPerShot = 0.22f;
        [SerializeField] private float bloomRecovery = 4.5f;

        private float _bloom;
        private readonly VisualArrowFlyer[] _arrowPool = new VisualArrowFlyer[16];
        private readonly RaycastHit[] _rayHits = new RaycastHit[32];
        private readonly ArbalestImpalerBolt[] _stakes = new ArbalestImpalerBolt[6];
        private Transform _impalerRoot;
        private Material _emberMaterial;
        private ulong _shotSequence;

        internal float ImpalerFuseDuration => impalerFuseDuration;
        internal float AutoBlastRadius => autoBlastRadius;
        internal float AutoBlastDamage => autoBlastDamage;
        internal float AutoStunDuration => autoStunDuration;
        internal float SuperBlastRadius => superBlastRadius;
        internal float SuperBlastDamage => superBlastDamage;
        internal float SuperStunDuration => superStunDuration;
        internal float SuperGuardBreakDuration => superGuardBreakDuration;
        internal int SuperAmmoRefund => superAmmoRefund;
        internal float RuneBonusRadius => runeBonusRadius;
        internal float RuneBonusDamage => runeBonusDamage;
        internal float RuneSunderDuration => runeSunderDuration;

        internal int ActiveImpalerCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _stakes.Length; i++)
                    if (_stakes[i] != null && _stakes[i].IsArmed) count++;
                return count;
            }
        }

        private int _nextArrow;
        private Transform _arrowRoot;
        private Material _boltMaterial;
        private CrosshairHUD _crosshairHUD;

        public override WeaponSlot Slot => WeaponSlot.RepeaterArbalest;
        public override bool IsFullAuto => true;
        public override AmmoType RequiredAmmoType => AmmoType.Bolts;
        public override int PrimaryAmmoCost => 1;
        public override int AltAmmoCost => MetaRuntime.Profile.IsRuneEquipped(WeaponRuneId.ArbalestEmberFan) ? 4 : 3;
        public override bool CanFirePrimary => _primaryCooldownTimer <= 0f;
        public override bool CanFireAlt => _altCooldownTimer <= 0f && HasEnergy(1);
        public GameObject BoltVisualPrefab => boltVisualPrefab;
        public Color TracerColor => tracerColor;
        public Color PrimaryMuzzleFlashColor => primaryMuzzleFlashColor;

        private void Awake()
        {
            if (string.IsNullOrEmpty(weaponDisplayName) || weaponDisplayName == "Weapon")
            {
                weaponDisplayName = "Repeater Arbalest";
            }
            SetupBoltMaterial();
            SetupTracer();
        }

        protected override void Start()
        {
            base.Start();
            SetupBoltMaterial();
            SetupTracer();
            SetupArrowPool();
            SetupImpalerPool();
            _crosshairHUD = FindAnyObjectByType<CrosshairHUD>();
        }

        /// <inheritdoc/>
        public override void Initialize(PlayerLook look, Camera playerCamera)
        {
            base.Initialize(look, playerCamera);
            SetupBoltMaterial();
            SetupArrowPool();
            SetupImpalerPool();
        }

        private void SetupBoltMaterial()
        {
            if (_boltMaterial != null) return;

            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");

            _boltMaterial = new Material(shader);
            if (_boltMaterial.HasProperty("_BaseColor")) _boltMaterial.SetColor("_BaseColor", tracerColor);
            if (_boltMaterial.HasProperty("_Color")) _boltMaterial.SetColor("_Color", tracerColor);
        }

        private void SetupTracer()
        {
            if (_tracerLine != null) return;

            GameObject tracerObj = new GameObject("Tracer_Arbalest_Bolt");
            tracerObj.transform.SetParent(null);
            _tracerLine = tracerObj.AddComponent<LineRenderer>();
            _tracerLine.useWorldSpace = true;
            _tracerLine.startWidth = 0.022f;
            _tracerLine.endWidth = 0.006f;
            _tracerLine.positionCount = 2;
            _tracerLine.enabled = false;

            if (_boltMaterial == null) SetupBoltMaterial();
            _tracerLine.sharedMaterial = _boltMaterial;
        }

        /// <inheritdoc/>
        public override void Tick(float deltaTime)
        {
            // Recover after the firing interval; continuous fire must accumulate bloom.
            RecoverBloom(deltaTime);
            AdvanceTimers(deltaTime);
        }

        /// <inheritdoc/>
        public override void TickHolstered(float deltaTime)
        {
            AdvanceTimers(deltaTime);
            RecoverBloom(deltaTime);
        }

        private void RecoverBloom(float deltaTime)
        {
            if (_primaryCooldownTimer <= 0f)
                _bloom = Mathf.MoveTowards(_bloom, 0f, bloomRecovery * deltaTime);
        }

        private void AdvanceTimers(float deltaTime)
        {
            _primaryCooldownTimer = Mathf.Max(0f, _primaryCooldownTimer - deltaTime);
            _altCooldownTimer = Mathf.Max(0f, _altCooldownTimer - deltaTime);

            if (_tracerTimer > 0f)
            {
                _tracerTimer = Mathf.Max(0f, _tracerTimer - deltaTime);
                if (_tracerTimer <= 0f && _tracerLine != null)
                {
                    _tracerLine.enabled = false;
                }
            }
        }

        /// <inheritdoc/>
        public override void FirePrimary()
        {
            Camera cam = PlayerCamera;
            if (cam == null || !CanFirePrimary) return;

            // Cephane kontrolü: Ok yoksa kuru tetik tıkı çal
            if (!HasAmmo(PrimaryAmmoCost))
            {
                _primaryCooldownTimer = 0.22f / Mathf.Max(0.05f, PlayerStats.Get(StatId.FireRate, 1f));
                if (CombatAudio.Instance != null) CombatAudio.Instance.PlayDryFire();
                return;
            }

            TryConsumeAmmo(PrimaryAmmoCost);
            bool piercing = MetaRuntime.Profile.IsRuneEquipped(WeaponRuneId.ArbalestPiercing);
            _primaryCooldownTimer = primaryFireRate * (piercing ? 1.12f : 1f)
                / Mathf.Max(0.05f, PlayerStats.Get(StatId.FireRate, 1f));

            Vector3 shootDir = cam.transform.forward;
            Vector2 spread = Random.insideUnitCircle * ((primarySpread + _bloom) * 0.015f);
            shootDir += cam.transform.right * spread.x + cam.transform.up * spread.y;
            shootDir.Normalize();
            _bloom = Mathf.Min(maxBloomSpread, _bloom + bloomPerShot);

            Vector3 startPos = FirePoint != null ? FirePoint.position : cam.transform.position + cam.transform.forward * 0.4f;
            Vector3 endPos = startPos + shootDir * primaryRange;

            // Oyuncunun kendi gövdesini (CharacterController) atlamak için ışını hafifçe önden başlat
            Vector3 rayOrigin = cam.transform.position + shootDir * 0.35f;

            if (piercing)
                endPos = FirePiercingBolt(rayOrigin, shootDir, endPos);
            else if (CombatRaycast.Nearest(rayOrigin, shootDir, primaryRange, GameLayers.PlayerAttackMask, _rayHits, out RaycastHit hit))
            {
                // Kendi parçalarımıza çarpmayı engelle
                if (!hit.collider.transform.IsChildOf(transform.root))
                {
                    endPos = hit.point;
                    ApplyHitDamage(hit, primaryDamage);
                }
            }

            // 1. Parlayan anlık ışık izi
            ShowTracer(startPos, endPos);

            // 2. Namludan fırlayan görsel ok (3D Visual Arrow)
            if (spawnVisualArrow)
            {
                SpawnFlyingArrow(startPos, endPos, shootDir);
            }

            // 3. Tepme ve kamera sarsıntısı
            if (Viewmodel != null) Viewmodel.AddRecoil(0.06f, 4.0f, 1.2f);
            if (_look != null)
            {
                _look.AddTrauma(0.06f);
                _look.AddViewPunch(0.55f, Random.Range(-0.25f, 0.25f));
            }

            // 4. Combat Juice: Ses, Namlu Flaş Işığı ve Nişangah Geri Tepmesi
            if (CombatAudio.Instance != null) CombatAudio.Instance.PlayArbalestFire();
            if (CombatVFXManager.Instance != null) CombatVFXManager.Instance.TriggerMuzzleFlash(startPos, primaryMuzzleFlashColor);
            if (_crosshairHUD != null) _crosshairHUD.TriggerRecoilBloom(7f);

        }

        /// <inheritdoc/>
        public override void FireAlt()
        {
            Camera cam = PlayerCamera;
            if (cam == null || !CanFireAlt) return;

            int cost = AltAmmoCost;
            if (!HasAmmo(cost))
            {
                _altCooldownTimer = 0.30f / Mathf.Max(0.05f, PlayerStats.Get(StatId.FireRate, 1f));
                if (CombatAudio.Instance != null) CombatAudio.Instance.PlayDryFire();
                return;
            }

            if (!TryConsumeEnergy(1)) return;
            if (!TryConsumeAmmo(cost))
            {
                RestoreEnergy(1);
                return;
            }
            _altCooldownTimer = altCooldown / Mathf.Max(0.05f, PlayerStats.Get(StatId.FireRate, 1f));
            _primaryCooldownTimer = 0.25f / Mathf.Max(0.05f, PlayerStats.Get(StatId.FireRate, 1f));

            Vector3 shootDir = cam.transform.forward;
            Vector3 startPos = FirePoint != null ? FirePoint.position : cam.transform.position + shootDir * 0.4f;
            Vector3 rayOrigin = cam.transform.position + shootDir * 0.35f;
            Vector3 endPos = rayOrigin + shootDir * altRange;
            if (CombatRaycast.Nearest(rayOrigin, shootDir, altRange, GameLayers.PlayerAttackMask, _rayHits, out RaycastHit hit)
                && !hit.collider.transform.IsChildOf(transform.root))
            {
                endPos = hit.point;
                FireImpaler(hit, shootDir);
            }
            ShowTracer(startPos, endPos);
            if (spawnVisualArrow) SpawnFlyingArrow(startPos, endPos, shootDir);

            if (Viewmodel != null) Viewmodel.AddRecoil(0.14f, 9.0f, 2.5f);
            if (_look != null)
            {
                _look.AddTrauma(0.22f);
                _look.AddViewPunch(2.4f, Random.Range(-0.6f, 0.6f));
            }

            // 4. Combat Juice: Ses, Alt-Fire Flaş Işığı ve Geniş Nişangah Açılması
            if (CombatAudio.Instance != null) CombatAudio.Instance.PlayArbalestAlt();
            if (CombatVFXManager.Instance != null) CombatVFXManager.Instance.TriggerMuzzleFlash(startPos, altMuzzleFlashColor, 4.5f);
            if (_crosshairHUD != null) _crosshairHUD.TriggerRecoilBloom(18f);
        }

        private void SetupImpalerPool()
        {
            if (_impalerRoot != null) return;
            _impalerRoot = new GameObject("Arbalest_Impaler_Pool").transform;
            _emberMaterial = new Material(_boltMaterial);
            _emberMaterial.color = new Color(3f, 0.85f, 0.16f, 1f);
            Collider[] playerColliders = transform.root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < _stakes.Length; i++)
            {
                var stake = new GameObject("Impaler").AddComponent<ArbalestImpalerBolt>();
                stake.Initialize(this, playerColliders, _emberMaterial);
                stake.transform.SetParent(_impalerRoot, false);
                _stakes[i] = stake;
            }
        }

        private ArbalestImpalerBolt AcquireStake()
        {
            ArbalestImpalerBolt oldest = _stakes[0];
            for (int i = 0; i < _stakes.Length; i++)
            {
                ArbalestImpalerBolt stake = _stakes[i];
                if (!stake.IsArmed) return stake;
                if (stake.Sequence < oldest.Sequence) oldest = stake;
            }
            oldest.Detonate(false);
            return oldest;
        }

        private void FireImpaler(RaycastHit hit, Vector3 direction)
        {
            Collider col = hit.collider;
            CombatTargetLookup.Binding binding = CombatTargetLookup.Get(col);
            if (binding.Entity is ArbalestImpalerBolt existing)
            {
                existing.Detonate(true);
                return;
            }

            IDamageable root = MechanicalCardEffects.RootTarget(binding.Entity);
            IEncounterEnemy enemy = root as IEncounterEnemy ?? binding.Enemy;
            bool marked = root != null && SunderMarks.GetMultiplier(root) > 1f;
            if (binding.Damageable != null) ApplyHitDamage(hit, altDirectDamage);

            ArbalestImpalerBolt stake = AcquireStake();
            bool lethal = enemy != null && (col == null || !enemy.IsAlive);
            stake.Stick(hit.point, direction, enemy != null && !lethal ? col : null,
                root, enemy, marked, transform.root, _ammoInventory, _look, ++_shotSequence);
            if (lethal) stake.Detonate(false);
        }

        internal void NotifyStakeHit(bool isCrit) => NotifyHit(isCrit);

        private void SetupArrowPool()
        {
            if (_arrowRoot != null) return;
            _arrowRoot = new GameObject("Arbalest_Arrow_Pool").transform;
            for (int i = 0; i < _arrowPool.Length; i++)
            {
                GameObject arrow;
                if (boltVisualPrefab != null)
                {
                    arrow = Instantiate(boltVisualPrefab, _arrowRoot);
                }
                else
                {
                    arrow = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    arrow.transform.SetParent(_arrowRoot, false);
                    arrow.transform.localScale = new Vector3(0.028f, 0.028f, 0.45f);
                    arrow.GetComponent<Renderer>().sharedMaterial = _boltMaterial;
                }
                arrow.name = "Arbalest_Arrow_Bolt";
                foreach (Collider collider in arrow.GetComponentsInChildren<Collider>(true))
                {
                    collider.enabled = false;
                    ReleaseObject(collider);
                }
                _arrowPool[i] = arrow.GetComponent<VisualArrowFlyer>() ?? arrow.AddComponent<VisualArrowFlyer>();
                arrow.SetActive(false);
            }
        }

        private void SpawnFlyingArrow(Vector3 start, Vector3 target, Vector3 dir)
        {
            VisualArrowFlyer flyer = _arrowPool[_nextArrow];
            _nextArrow = (_nextArrow + 1) % _arrowPool.Length;
            if (flyer == null) return;
            flyer.transform.SetPositionAndRotation(start, Quaternion.LookRotation(dir));
            flyer.Initialize(target, boltFlightSpeed);
            flyer.gameObject.SetActive(true);
        }

        private Vector3 FirePiercingBolt(Vector3 origin, Vector3 direction, Vector3 end)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, _rayHits, primaryRange,
                GameLayers.PlayerAttackMask, QueryTriggerInteraction.Ignore);
            // A saturated non-alloc buffer may omit a nearer wall. Do not pierce in that case.
            if (count == _rayHits.Length) return end;
            for (int i = 1; i < count; i++)
            {
                RaycastHit next = _rayHits[i];
                int j = i;
                while (j > 0 && _rayHits[j - 1].distance > next.distance)
                {
                    _rayHits[j] = _rayHits[j - 1];
                    j--;
                }
                _rayHits[j] = next;
            }

            IDamageable first = null;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _rayHits[i];
                Collider col = hit.collider;
                if (col == null || col.transform.IsChildOf(transform.root)) continue;
                CombatTargetLookup.Binding binding = CombatTargetLookup.Get(col);
                IDamageable root = MechanicalCardEffects.RootTarget(binding.Entity);
                if (root != null && (ReferenceEquals(first, root) ||
                    (binding.Enemy != null && !binding.Enemy.IsAlive))) continue;
                ApplyHitDamage(hit, primaryDamage);
                if (root == null || first != null) return hit.point;
                first = root;
            }
            return end;
        }

        private void ApplyHitDamage(RaycastHit hit, float damage)
        {
            CombatTargetLookup.Binding binding = CombatTargetLookup.Get(hit.collider);
            IDamageable damageable = binding.Damageable;
            if (damageable != null)
            {
                IDamageable root = MechanicalCardEffects.RootTarget(binding.Entity);
                IEncounterEnemy enemy = root as IEncounterEnemy ?? binding.Enemy;
                float sunder = SunderMarks.GetMultiplier(root);
                bool wasMarked = sunder > 1f && enemy != null && enemy.IsAlive;
                damage *= PlayerStats.Get(StatId.DamageDealt, 1f) * WeaponController.GetBriefEmberMultiplier() * sunder;
                Hitbox hitbox = binding.Hitbox;
                bool crit = hitbox != null && hitbox.IsCriticalZone;
                float displayDamage = hitbox != null ? damage * hitbox.DamageMultiplier : damage;
                damageable.TakeDamage(damage, hit.point, hit.normal, false);
                if (wasMarked && !enemy.IsAlive)
                    MechanicalCardEffects.OnSunderKill(root, hit.point, transform.root);
                NotifyHit(crit);
                if (DamageNumberSystem.Instance != null)
                    DamageNumberSystem.Instance.SpawnDamageNumber(hit.point, displayDamage, crit);
                return;
            }

            // Çevre / Duvar Sekmesi (Sparks & Dust)
            if (CombatVFXManager.Instance != null)
            {
                CombatVFXManager.Instance.SpawnHitImpact(hit.point, hit.normal, false, false);
            }
        }

        private void ShowTracer(Vector3 start, Vector3 end)
        {
            if (_tracerLine == null) return;

            _tracerLine.SetPosition(0, start);
            _tracerLine.SetPosition(1, end);
            _tracerLine.enabled = true;
            _tracerTimer = 0.08f;
        }

        /// <inheritdoc/>
        public override void OnUnequip()
        {
            base.OnUnequip();
            if (_tracerLine != null)
            {
                _tracerLine.enabled = false;
            }
        }

        internal static void ReleaseObject(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private void OnDestroy()
        {
            if (_impalerRoot != null) ReleaseObject(_impalerRoot.gameObject);
            if (_arrowRoot != null) ReleaseObject(_arrowRoot.gameObject);
            if (_tracerLine != null) ReleaseObject(_tracerLine.gameObject);
            ReleaseObject(_emberMaterial);
            ReleaseObject(_boltMaterial);
        }
    }

    /// <summary>
    /// Namludan hedefe doğru yüksek hızla uçan görsel arbalet oku nesnesi.
    /// </summary>
    public class VisualArrowFlyer : MonoBehaviour
    {
        private Vector3 _targetPoint;
        private float _speed = 110f;
        private float _maxLifetime = 0.8f;
        private float _aliveTime = 0f;

        /// <summary>Starts a pooled arrow flight.</summary>
        public void Initialize(Vector3 target, float speed)
        {
            _targetPoint = target;
            _speed = speed;
            _aliveTime = 0f;
        }

        private void Update()
        {
            if (GamePause.IsSimulationBlocked) return;
            _aliveTime += Time.deltaTime;
            if (_aliveTime >= _maxLifetime)
            {
                gameObject.SetActive(false);
                return;
            }

            float step = _speed * Time.deltaTime;
            transform.position = Vector3.MoveTowards(transform.position, _targetPoint, step);

            if (Vector3.Distance(transform.position, _targetPoint) <= 0.15f)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
