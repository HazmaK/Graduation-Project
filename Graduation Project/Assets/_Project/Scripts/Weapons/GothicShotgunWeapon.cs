using UnityEngine;
using UnityEngine.Rendering;
using RetroFPS.Stats;
using RetroFPS.Player;
using RetroFPS.Combat;
using RetroFPS.UI;
using RetroFPS.Meta;
using RetroFPS.Run.Cards;

namespace RetroFPS.Weapons
{
    /// <summary>Double-barrel blast, enemy meat hook and level-anchor swing.</summary>
    [DefaultExecutionOrder(100)]
    public class GothicShotgunWeapon : WeaponBase
    {
        [Header("Double Blast")]
        [SerializeField] private float damagePerPellet = 18f;
        [SerializeField] private int pelletCount = 18;
        [SerializeField] private float fireRate = 0.95f;
        [SerializeField] private float range = 42f;
        [SerializeField] private float spreadAngle = 5.8f;
        [SerializeField] private float airborneKnockback = 13.5f;
        [SerializeField] private float groundedKnockback = 5.0f;
        [SerializeField] private float fallLaunchUpwardSpeed = 8.5f;
        [SerializeField] private float fallLaunchDownwardThreshold = 0.25f;
        [SerializeField] private float maxUpwardLaunchHeight = 3.5f;

        [Header("Meat Hook")]
        [SerializeField] private float hookRange = 32f;
        [SerializeField] private float hookPullSpeed = 29f;
        [SerializeField] private float hookCooldown = 0.30f;
        [SerializeField] private float hookImpactDamage = 10f;
        [SerializeField] private Transform hookFirePoint;
        [SerializeField] private Mesh chainLinkMesh;
        [SerializeField] private Texture2D chainLinkTexture;
        [SerializeField] private float chainLinkLength = 0.095f;
        [SerializeField] private float chainLinkScale = 1.0f;

        private const int MaxChainLinks = 320;
        private const float ChainLinkPitchRatio = 0.56f;
        private const string DefaultChainMeshResource = "Weapons/ChainLink";
        private const string DefaultChainTextureResource = "Weapons/Chain_Texture";

        private float _primaryCooldownTimer;
        private float _altCooldownTimer;
        private float _hookLockoutDuration;
        private LineRenderer _chainLine;
        private Material _chainMaterial;
        private Mesh _resolvedChainMesh;
        private Material _chainMeshMaterial;
        private Transform _chainPoolRoot;
        private Transform[] _linkTransforms;
        private GameObject[] _linkObjects;
        private int _activeLinkCount;
        private readonly Vector3[] _chainPoints = new Vector3[12];
        private PlayerMovement _movement;
        private CrosshairHUD _crosshairHUD;

        private const int BlastTargetCapacity = 12;
        private readonly IDamageable[] _blastTargets = new IDamageable[BlastTargetCapacity];
        private readonly float[] _blastDamage = new float[BlastTargetCapacity];
        private readonly float[] _blastDisplayDamage = new float[BlastTargetCapacity];
        private readonly bool[] _blastCrit = new bool[BlastTargetCapacity];
        private readonly Vector3[] _blastPoints = new Vector3[BlastTargetCapacity];
        private readonly Vector3[] _blastNormals = new Vector3[BlastTargetCapacity];
        private readonly RaycastHit[] _rayHits = new RaycastHit[32];
        private readonly RaycastHit[] _hookHitsBuffer = new RaycastHit[16];
        private int _blastTargetCount;
        private int _wallImpactCount;
        private bool _blastHit;
        private bool _blastAnyCrit;

        public override WeaponSlot Slot => WeaponSlot.GothicShotgun;
        public override bool IsFullAuto => false;
        public override AmmoType RequiredAmmoType => AmmoType.Shells;
        public override int PrimaryAmmoCost => 2;
        public override int AltAmmoCost => 0;
        public override bool CanFirePrimary => _primaryCooldownTimer <= 0f;
        /// <summary>Hook readiness independent of the target's Will cost.</summary>
        public override bool CanFireAlt => (_movement != null && _movement.IsGrappling)
            || _altCooldownTimer <= 0f;
        /// <summary>Remaining hook cooldown fraction; zero is ready.</summary>
        public float HookCooldownNormalized => _hookLockoutDuration <= 0f ? 0f : Mathf.Clamp01(_altCooldownTimer / _hookLockoutDuration);
        private bool HasSunderHook => MetaRuntime.Profile.IsRuneEquipped(WeaponRuneId.ShotgunSunderHook);
        private float HookCooldownSeconds => (hookCooldown + (HasSunderHook ? 0.30f : 0f))
            / Mathf.Max(0.05f, PlayerStats.Get(StatId.FireRate, 1f));

        private void Awake()
        {
            if (string.IsNullOrEmpty(weaponDisplayName) || weaponDisplayName == "Weapon")
                weaponDisplayName = "Gothic Super Shotgun";
            SetupChainRenderer();
        }

        public override void Initialize(PlayerLook look, Camera playerCamera)
        {
            base.Initialize(look, playerCamera);
            ResolveMovement();
        }

        protected override void Start()
        {
            base.Start();
            ResolveMovement();
            _crosshairHUD = FindAnyObjectByType<CrosshairHUD>();
            SetupChainRenderer();
        }

        private void ResolveMovement()
        {
            if (_movement == null)
                _movement = GetComponentInParent<PlayerMovement>() ?? FindAnyObjectByType<PlayerMovement>();
        }

        private void SetupChainRenderer()
        {
            ResolveChainMeshAssets();
            if (_chainLine != null) return;
            GameObject chainObj = new GameObject("Gothic_MeatHook_Chain");
            _chainLine = chainObj.AddComponent<LineRenderer>();
            _chainLine.useWorldSpace = true;
            _chainLine.startWidth = 0.018f;
            _chainLine.endWidth = 0.032f;
            _chainLine.positionCount = _chainPoints.Length;
            _chainLine.numCapVertices = 2;
            _chainLine.numCornerVertices = 2;
            _chainLine.shadowCastingMode = ShadowCastingMode.Off;
            _chainLine.receiveShadows = false;
            _chainLine.enabled = false;
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
                         ?? Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
            _chainMaterial = new Material(shader);
            Color color = new Color(0.28f, 0.25f, 0.24f, 1f);
            if (_chainMaterial.HasProperty("_BaseColor")) _chainMaterial.SetColor("_BaseColor", color);
            if (_chainMaterial.HasProperty("_Color")) _chainMaterial.color = color;
            _chainLine.sharedMaterial = _chainMaterial;
        }

        private void ResolveChainMeshAssets()
        {
            if (_resolvedChainMesh == null)
            {
                if (chainLinkMesh != null)
                {
                    _resolvedChainMesh = chainLinkMesh;
                }
                else
                {
                    _resolvedChainMesh = Resources.Load<Mesh>(DefaultChainMeshResource);
                    if (_resolvedChainMesh == null)
                    {
                        GameObject prefab = Resources.Load<GameObject>(DefaultChainMeshResource);
                        if (prefab != null)
                        {
                            MeshFilter mf = prefab.GetComponentInChildren<MeshFilter>(true);
                            if (mf != null) _resolvedChainMesh = mf.sharedMesh;
                        }
                    }
                }
            }

            if (_resolvedChainMesh != null && _chainMeshMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                             ?? Shader.Find("Universal Render Pipeline/Simple Lit")
                             ?? Shader.Find("Universal Render Pipeline/Unlit")
                             ?? Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    _chainMeshMaterial = new Material(shader) { enableInstancing = true };
                    Texture2D tex = chainLinkTexture != null
                        ? chainLinkTexture
                        : Resources.Load<Texture2D>(DefaultChainTextureResource);
                    if (tex != null)
                    {
                        Color matteTint = new Color(0.55f, 0.53f, 0.51f, 1f);
                        if (_chainMeshMaterial.HasProperty("_BaseMap")) _chainMeshMaterial.SetTexture("_BaseMap", tex);
                        if (_chainMeshMaterial.HasProperty("_MainTex")) _chainMeshMaterial.SetTexture("_MainTex", tex);
                        if (_chainMeshMaterial.HasProperty("_BaseColor")) _chainMeshMaterial.SetColor("_BaseColor", matteTint);
                        if (_chainMeshMaterial.HasProperty("_Color")) _chainMeshMaterial.color = matteTint;
                    }
                    else
                    {
                        Color iron = new Color(0.24f, 0.22f, 0.21f, 1f);
                        if (_chainMeshMaterial.HasProperty("_BaseColor")) _chainMeshMaterial.SetColor("_BaseColor", iron);
                        if (_chainMeshMaterial.HasProperty("_Color")) _chainMeshMaterial.color = iron;
                    }
                    if (_chainMeshMaterial.HasProperty("_Metallic")) _chainMeshMaterial.SetFloat("_Metallic", 0f);
                    if (_chainMeshMaterial.HasProperty("_Smoothness")) _chainMeshMaterial.SetFloat("_Smoothness", 0.05f);
                    if (_chainMeshMaterial.HasProperty("_SpecularHighlights")) _chainMeshMaterial.SetFloat("_SpecularHighlights", 0f);
                    if (_chainMeshMaterial.HasProperty("_EnvironmentReflections")) _chainMeshMaterial.SetFloat("_EnvironmentReflections", 0f);
                    _chainMeshMaterial.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                    _chainMeshMaterial.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                }
            }
        }

        /// <inheritdoc/>
        public override void TickHolstered(float deltaTime)
        {
            _primaryCooldownTimer = Mathf.Max(0f, _primaryCooldownTimer - deltaTime);
            _altCooldownTimer = Mathf.Max(0f, _altCooldownTimer - deltaTime);
        }

        public override void Tick(float deltaTime)
        {
            TickHolstered(deltaTime);
        }

        private void LateUpdate()
        {
            UpdateChainVisual();
        }

        private void OnDisable()
        {
            HideChainVisuals();
        }

        private void HideChainVisuals()
        {
            if (_chainLine != null && _chainLine.enabled) _chainLine.enabled = false;
            if (_linkObjects != null && _activeLinkCount > 0)
            {
                for (int i = 0; i < _activeLinkCount; i++)
                {
                    if (_linkObjects[i] != null) _linkObjects[i].SetActive(false);
                }
                _activeLinkCount = 0;
            }
        }

        private void EnsureChainLinkPool()
        {
            if (_linkObjects != null || _resolvedChainMesh == null || _chainMeshMaterial == null) return;
            GameObject root = new GameObject("Gothic_MeatHook_ChainLinks");
            _chainPoolRoot = root.transform;
            _linkTransforms = new Transform[MaxChainLinks];
            _linkObjects = new GameObject[MaxChainLinks];
            for (int i = 0; i < MaxChainLinks; i++)
            {
                GameObject link = new GameObject("Link");
                Transform tr = link.transform;
                tr.SetParent(_chainPoolRoot, false);
                MeshFilter mf = link.AddComponent<MeshFilter>();
                mf.sharedMesh = _resolvedChainMesh;
                MeshRenderer mr = link.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _chainMeshMaterial;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                link.SetActive(false);
                _linkTransforms[i] = tr;
                _linkObjects[i] = link;
            }
        }

        private void UpdateChainVisual()
        {
            if (_movement == null) ResolveMovement();
            bool grappling = _movement != null && _movement.IsGrappling;
            if (!grappling)
            {
                HideChainVisuals();
                return;
            }

            if (_resolvedChainMesh == null || _chainMeshMaterial == null)
            {
                ResolveChainMeshAssets();
            }

            Camera cam = PlayerCamera;
            Vector3 startPos;
            if (hookFirePoint != null)
            {
                startPos = hookFirePoint.position;
            }
            else if (firePoint != null)
            {
                startPos = firePoint.position;
            }
            else if (cam != null)
            {
                Transform ct = cam.transform;
                startPos = ct.position + ct.forward * 0.55f - ct.up * 0.16f + ct.right * 0.14f;
            }
            else
            {
                startPos = transform.position;
            }

            if (cam != null)
            {
                Vector3 camPos = cam.transform.position;
                Vector3 camFwd = cam.transform.forward;
                float forwardDepth = Vector3.Dot(startPos - camPos, camFwd);
                if (forwardDepth < 0.45f)
                {
                    startPos += camFwd * (0.45f - forwardDepth);
                }
            }

            Vector3 endPos = _movement.GrappleTargetPoint;
            float dist = Vector3.Distance(startPos, endPos);
            float sag = _movement.IsSwingGrappling ? Mathf.Min(0.32f, dist * 0.025f) : 0.04f;
            Vector3 midControl = (startPos + endPos) * 0.5f - Vector3.up * sag;

            if (_resolvedChainMesh != null && _chainMeshMaterial != null)
            {
                if (_chainLine != null && _chainLine.enabled) _chainLine.enabled = false;
                EnsureChainLinkPool();
                UpdatePooledChainLinks(startPos, midControl, endPos, dist);
                return;
            }

            if (_chainLine == null) return;
            int count = _chainPoints.Length;
            float inv = 1f / (count - 1);
            for (int i = 0; i < count; i++)
            {
                float t = i * inv;
                float omt = 1f - t;
                _chainPoints[i] = (omt * omt) * startPos + (2f * omt * t) * midControl + (t * t) * endPos;
            }

            _chainLine.enabled = true;
            _chainLine.SetPositions(_chainPoints);
        }

        private void UpdatePooledChainLinks(Vector3 startPos, Vector3 midControl, Vector3 endPos, float dist)
        {
            if (_linkObjects == null) return;
            Vector3 rawSize = _resolvedChainMesh.bounds.size;
            float rawLength = Mathf.Max(0.0001f, Mathf.Max(rawSize.x, Mathf.Max(rawSize.y, rawSize.z)));
            float desiredLength = Mathf.Max(0.02f, chainLinkLength * Mathf.Max(0.1f, chainLinkScale));
            float uniformScale = desiredLength / rawLength;
            float spacing = Mathf.Max(0.015f, desiredLength * ChainLinkPitchRatio);
            int linkCount = Mathf.Clamp(Mathf.CeilToInt(dist / spacing), 1, MaxChainLinks);
            Vector3 linkScale = Vector3.one * uniformScale;
            Vector3 fallbackForward = (endPos - startPos).sqrMagnitude > 0.0001f
                ? (endPos - startPos).normalized : transform.forward;
            Quaternion quarterTurn = Quaternion.AngleAxis(90f, Vector3.forward);

            for (int i = 0; i < linkCount; i++)
            {
                float t = (i + 0.5f) / linkCount;
                float omt = 1f - t;
                Vector3 pos = (omt * omt) * startPos + (2f * omt * t) * midControl + (t * t) * endPos;
                Vector3 tangent = (2f * omt) * (midControl - startPos) + (2f * t) * (endPos - midControl);
                if (tangent.sqrMagnitude < 0.0001f) tangent = fallbackForward;

                Vector3 up = Mathf.Abs(Vector3.Dot(tangent.normalized, Vector3.up)) > 0.98f ? Vector3.right : Vector3.up;
                Quaternion rot = Quaternion.LookRotation(tangent, up);
                if ((i & 1) == 1) rot *= quarterTurn;

                Transform tr = _linkTransforms[i];
                tr.SetPositionAndRotation(pos, rot);
                tr.localScale = linkScale;
                if (!_linkObjects[i].activeSelf) _linkObjects[i].SetActive(true);
            }

            for (int i = linkCount; i < _activeLinkCount; i++)
            {
                if (_linkObjects[i].activeSelf) _linkObjects[i].SetActive(false);
            }
            _activeLinkCount = linkCount;
        }

        public override void FirePrimary()
        {
            Camera cam = PlayerCamera;
            if (cam == null || !CanFirePrimary) return;
            if (!TryConsumeAmmo(PrimaryAmmoCost))
            {
                _primaryCooldownTimer = 0.25f / Mathf.Max(0.05f, PlayerStats.Get(StatId.FireRate, 1f));
                if (CombatAudio.Instance != null) CombatAudio.Instance.PlayDryFire();
                return;
            }

            _primaryCooldownTimer = fireRate / Mathf.Max(0.05f, PlayerStats.Get(StatId.FireRate, 1f));
            Vector3 startPos = FirePoint.position;
            Vector3 camForward = cam.transform.forward;
            Vector3 camRight = cam.transform.right;
            Vector3 camUp = cam.transform.up;
            _blastTargetCount = 0;
            _wallImpactCount = 0;
            _blastHit = false;
            _blastAnyCrit = false;
            bool boost = MetaRuntime.Profile.IsRuneEquipped(WeaponRuneId.ShotgunRecoilBoost);
            float spread = spreadAngle * (boost ? 1.15f : 1f) * Mathf.Deg2Rad;
            float pelletDamage = damagePerPellet * PlayerStats.Get(StatId.DamageDealt, 1f)
                * WeaponController.GetBriefEmberMultiplier();

            // Resolve all pellet rays before applying accumulated damage.
            for (int i = 0; i < pelletCount; i++)
            {
                Vector2 circle = Random.insideUnitCircle * spread;
                Vector3 direction = (camForward + camRight * circle.x + camUp * circle.y).normalized;
                Vector3 endPos = startPos + direction * range;
                Vector3 origin = cam.transform.position + direction * 0.35f;
                if (CombatRaycast.Nearest(origin, direction, range, GameLayers.PlayerAttackMask, _rayHits, out RaycastHit hit)
                    && !hit.collider.transform.IsChildOf(transform.root))
                {
                    endPos = hit.point;
                    AccumulatePellet(hit, pelletDamage);
                }
                if (i % 3 == 0 && CombatVFXManager.Instance != null)
                    CombatVFXManager.Instance.SpawnBulletTracer(startPos, endPos, new Color(1f, 0.65f, 0.15f));
            }
            for (int i = 0; i < _blastTargetCount; i++)
            {
                ApplyBlastTarget(_blastTargets[i], _blastDamage[i], _blastDisplayDamage[i],
                    _blastPoints[i], _blastNormals[i], _blastCrit[i]);
                _blastTargets[i] = null;
            }
            if (_blastHit) NotifyHit(_blastAnyCrit);

            // AddImpulse kanca sırasında yok sayılır: önce kancayı bırak, sonra geri tepmeyi uygula.
            if (_movement != null && _movement.IsGrappling) _movement.StopGrapple(true);
            ApplyShotgunKnockback(camForward, boost);
            if (Viewmodel != null) Viewmodel.AddRecoil(0.24f, 16f, 4f);
            if (_look != null)
            {
                _look.AddTrauma(0.35f);
                _look.AddViewPunch(4.2f, Random.Range(-1.1f, 1.1f));
            }
            if (_crosshairHUD != null) _crosshairHUD.TriggerRecoilBloom(24f);
            if (CombatVFXManager.Instance != null)
                CombatVFXManager.Instance.TriggerMuzzleFlash(startPos, new Color(1f, 0.5f, 0.08f), 6.5f);
            if (CombatAudio.Instance != null) CombatAudio.Instance.PlayShotgunFire();
        }

        private void ApplyShotgunKnockback(Vector3 camForward, bool boost)
        {
            if (_movement == null) return;
            float multiplier = boost ? 1.65f : 1f;
            if (_movement.IsGrounded)
            {
                Vector3 flatBack = new Vector3(-camForward.x, 0f, -camForward.z);
                if (flatBack.sqrMagnitude > 0.0001f)
                    _movement.AddImpulse(flatBack.normalized * (groundedKnockback * multiplier));
                return;
            }

            Vector3 impulse = -camForward * (airborneKnockback * multiplier);
            if (impulse.y > 0f)
            {
                if (!IsWithinUpwardLaunchHeight())
                {
                    impulse.y = 0f;
                    _movement.AddImpulse(impulse);
                    return;
                }

                float upwardCap = fallLaunchUpwardSpeed * (boost ? 1.3f : 1f);
                bool isFallLaunch = _movement.Velocity.y < 0f && camForward.y <= -fallLaunchDownwardThreshold;
                if (isFallLaunch)
                {
                    impulse.y = Mathf.Clamp(impulse.y, upwardCap * 0.85f, upwardCap);
                    _movement.AddImpulse(impulse, cancelDownwardVelocity: true);
                    if (_look != null) _look.DoFovKick(6f);
                    return;
                }

                // Cap upward velocity so shooting down mid-jump cannot stack to extreme heights.
                float targetY = Mathf.Min(impulse.y, upwardCap);
                float allowedDeltaY = Mathf.Max(0f, upwardCap - _movement.Velocity.y);
                impulse.y = Mathf.Min(targetY, allowedDeltaY);
            }

            _movement.AddImpulse(impulse);
        }

        private bool IsWithinUpwardLaunchHeight()
        {
            if (maxUpwardLaunchHeight <= 0f) return false;
            const float originOffset = 0.25f;
            Vector3 origin = _movement.transform.position + Vector3.up * originOffset;
            int hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, _rayHits,
                maxUpwardLaunchHeight + originOffset, GameLayers.GroundMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _rayHits[i].collider;
                if (col != null && !col.transform.IsChildOf(transform.root))
                    return true;
            }
            return false;
        }

        private void AccumulatePellet(RaycastHit hit, float damage)
        {
            CombatTargetLookup.Binding binding = CombatTargetLookup.Get(hit.collider);
            IDamageable target = binding.Damageable;
            if (target == null)
            {
                if (_wallImpactCount < 6 && CombatVFXManager.Instance != null)
                {
                    CombatVFXManager.Instance.SpawnHitImpact(hit.point, hit.normal, false, false);
                    _wallImpactCount++;
                }
                return;
            }
            bool crit = binding.Hitbox != null && binding.Hitbox.IsCriticalZone;
            damage = ApplySunderDamage(binding.Entity, damage);
            float displayDamage = binding.Hitbox != null ? damage * binding.Hitbox.DamageMultiplier : damage;
            _blastHit = true;
            _blastAnyCrit |= crit;
            for (int i = 0; i < _blastTargetCount; i++)
            {
                if (!ReferenceEquals(_blastTargets[i], target)) continue;
                _blastDamage[i] += damage;
                _blastDisplayDamage[i] += displayDamage;
                _blastCrit[i] |= crit;
                return;
            }
            if (_blastTargetCount == BlastTargetCapacity)
            {
                ApplyBlastTarget(target, damage, displayDamage, hit.point, hit.normal, crit);
                return;
            }
            int index = _blastTargetCount++;
            _blastTargets[index] = target;
            _blastDamage[index] = damage;
            _blastDisplayDamage[index] = displayDamage;
            _blastCrit[index] = crit;
            _blastPoints[index] = hit.point;
            _blastNormals[index] = hit.normal;
        }

        private void ApplyBlastTarget(IDamageable target, float damage, float displayDamage,
            Vector3 point, Vector3 normal, bool crit)
        {
            IDamageable root = MechanicalCardEffects.RootTarget(target);
            IEncounterEnemy enemy = root as IEncounterEnemy;
            bool wasMarked = enemy != null && enemy.IsAlive && SunderMarks.GetMultiplier(root) > 1f;
            // Hitbox multiplies the raw sum exactly once.
            target.TakeDamage(damage, point, normal, crit);
            if (wasMarked && !enemy.IsAlive)
                MechanicalCardEffects.OnSunderKill(root, point, transform.root);
            if (DamageNumberSystem.Instance != null)
                DamageNumberSystem.Instance.SpawnDamageNumber(point, displayDamage, crit);
        }

        /// <summary>Raised when Meat Hook latches onto an enemy (true) or grapple anchor (false).</summary>
        public static event System.Action<bool> OnMeatHookLatched;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetHookEvents() => OnMeatHookLatched = null;

        private void StartHookLockout(float duration)
        {
            _hookLockoutDuration = _altCooldownTimer = duration;
        }

        /// <summary>Releases the grapple or latches onto an enemy or anchor.</summary>
        public override void FireAlt()
        {
            Camera cam = PlayerCamera;
            if (_movement == null || !CanFireAlt) return;
            if (_movement.IsGrappling)
            {
                _movement.StopGrapple(true);
                StartHookLockout(0.25f);
                return;
            }
            if (cam == null) return;
            if (TryFindEnemyHookTarget(cam, out RaycastHit hit, out IDamageable damageable,
                out IStunnable stunnable, out Transform enemyTransform, out IHookAnchor anchor))
            {
                if ((anchor == null || anchor.ConsumesWill) && !TryConsumeEnergy(1)) return;
                if (_look != null) _look.AddViewPunch(0.8f, 0f);
                if (anchor != null)
                {
                    Transform point = anchor.HookPoint;
                    _movement.StartGrapple(point.position, hookPullSpeed, point, GrappleMode.Swing);
                    StartHookLockout(0.25f);
                    if (CombatAudio.Instance != null) CombatAudio.Instance.PlayGrappleHookLatch(point.position);
                    OnMeatHookLatched?.Invoke(false);
                    return;
                }
                StartHookLockout(HookCooldownSeconds);
                if (stunnable != null) stunnable.Stun(1.5f, Vector3.zero);
                if (damageable != null)
                {
                    float hookDamage = ApplySunderDamage(damageable, hookImpactDamage
                        * PlayerStats.Get(StatId.DamageDealt, 1f) * WeaponController.GetBriefEmberMultiplier());
                    damageable.TakeDamage(hookDamage, hit.point, hit.normal, false);
                    IDamageable root = MechanicalCardEffects.RootTarget(damageable);
                    if (HasSunderHook && root is IEncounterEnemy enemy && enemy.IsAlive)
                        SunderMarks.Apply(root, enemyTransform, 3f, 1.25f);
                    NotifyHit(false);
                    if (DamageNumberSystem.Instance != null)
                        DamageNumberSystem.Instance.SpawnDamageNumber(hit.point, hookDamage, false);
                }
                _movement.StartGrapple(hit.point, hookPullSpeed, enemyTransform);
                if (CombatAudio.Instance != null) CombatAudio.Instance.PlayGrappleHookLatch(hit.point);
                OnMeatHookLatched?.Invoke(true);
                if (Viewmodel != null) Viewmodel.AddRecoil(0.08f, 6f, 1.5f);
                if (_look != null) _look.AddTrauma(0.12f);
            }
            else
            {
                if (_look != null) _look.AddViewPunch(0.8f, 0f);
                StartHookLockout(0.30f);
                if (CombatAudio.Instance != null) CombatAudio.Instance.PlayGrappleLaunch();
            }
        }

        private bool TryFindEnemyHookTarget(Camera cam, out RaycastHit bestHit,
            out IDamageable damageable, out IStunnable stunnable, out Transform enemyTransform, out IHookAnchor anchor)
        {
            bestHit = default;
            damageable = null;
            stunnable = null;
            enemyTransform = null;
            anchor = null;
            Vector3 origin = cam.transform.position + cam.transform.forward * 0.35f;
            Vector3 direction = cam.transform.forward;
            int hookMask = GameLayers.PlayerAttackMask & ~(1 << GameLayers.Projectile);
            float maxDistance = hookRange;
            if (CombatRaycast.Nearest(origin, direction, hookRange, hookMask, _rayHits, out RaycastHit directHit))
            {
                if (TryValidateEnemy(directHit.collider, out damageable, out stunnable, out enemyTransform, out anchor))
                {
                    bestHit = directHit;
                    return true;
                }
                maxDistance = directHit.distance;
            }
            int count = Physics.SphereCastNonAlloc(origin, 0.60f, direction, _hookHitsBuffer,
                maxDistance, hookMask, QueryTriggerInteraction.Ignore);
            float closest = float.PositiveInfinity;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                Collider col = _hookHitsBuffer[i].collider;
                if (col == null || _hookHitsBuffer[i].distance >= closest) continue;
                if (!TryValidateEnemy(col, out IDamageable candidate, out IStunnable stun, out Transform target, out IHookAnchor ring)) continue;
                Vector3 toTarget = col.bounds.center - origin;
                if (CombatRaycast.Nearest(origin, toTarget.normalized, toTarget.magnitude,
                    hookMask, _rayHits, out RaycastHit wallHit)
                    && wallHit.collider != col && !wallHit.collider.transform.IsChildOf(target)) continue;
                closest = _hookHitsBuffer[i].distance;
                bestHit = _hookHitsBuffer[i];
                if (bestHit.point == Vector3.zero) bestHit.point = col.bounds.center;
                damageable = candidate;
                stunnable = stun;
                enemyTransform = target;
                anchor = ring;
                found = true;
            }
            return found;
        }

        private bool TryValidateEnemy(Collider col, out IDamageable damageable,
            out IStunnable stunnable, out Transform enemyTransform, out IHookAnchor anchor)
        {
            damageable = null;
            stunnable = null;
            enemyTransform = null;
            anchor = null;
            if (col == null || col.transform.IsChildOf(transform.root)) return false;
            CombatTargetLookup.Binding binding = CombatTargetLookup.Get(col);
            if (binding.Entity is IImpalerStake) return false;
            anchor = binding.HookAnchor;
            if (anchor != null)
            {
                enemyTransform = anchor is Component anchorComp && anchorComp != null ? anchorComp.transform : col.transform;
                return anchor.HookPoint != null;
            }
            damageable = binding.Entity;
            if (damageable is PlayerHealth) return false;
            stunnable = binding.Stunnable;
            IEncounterEnemy enemy = binding.Enemy;
            if (enemy != null && !enemy.IsAlive) return false;
            if (damageable == null && stunnable == null && enemy == null) return false;
            enemyTransform = enemy is Component enemyComp && enemyComp != null ? enemyComp.transform
                : stunnable is Component stunComp && stunComp != null ? stunComp.transform
                : damageable is Component dmgComp && dmgComp != null ? dmgComp.transform
                : col.transform.root;
            return true;
        }

        public override void OnUnequip()
        {
            base.OnUnequip();
            HideChainVisuals();
            if (_movement != null && _movement.IsGrappling) _movement.StopGrapple(true);
        }

        private void OnDestroy()
        {
            if (_chainLine != null)
            {
                if (Application.isPlaying) Destroy(_chainLine.gameObject);
                else DestroyImmediate(_chainLine.gameObject);
            }
            if (_chainPoolRoot != null)
            {
                if (Application.isPlaying) Destroy(_chainPoolRoot.gameObject);
                else DestroyImmediate(_chainPoolRoot.gameObject);
            }
            if (_chainMaterial != null)
            {
                if (Application.isPlaying) Destroy(_chainMaterial);
                else DestroyImmediate(_chainMaterial);
            }
            if (_chainMeshMaterial != null)
            {
                if (Application.isPlaying) Destroy(_chainMeshMaterial);
                else DestroyImmediate(_chainMeshMaterial);
            }
        }
    }
}
