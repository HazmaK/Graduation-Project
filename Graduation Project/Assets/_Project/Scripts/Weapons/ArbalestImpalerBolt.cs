using RetroFPS.Combat;
using RetroFPS.Meta;
using RetroFPS.Pause;
using RetroFPS.Run.Cards;
using RetroFPS.Stats;
using UnityEngine;

namespace RetroFPS.Weapons
{
    internal interface IImpalerStake { }

    /// <summary>A pooled, shootable stake that follows its host without inheriting its hitboxes.</summary>
    public sealed class ArbalestImpalerBolt : MonoBehaviour, IDamageable, IImpalerStake
    {
        /// <summary>Raised when an impaler bolt detonates; bool indicates super-detonation.</summary>
        public static event System.Action<bool> OnImpalerDetonated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => OnImpalerDetonated = null;

        private readonly Collider[] _blastHits = new Collider[32];
        private readonly IDamageable[] _blastTargets = new IDamageable[16];
        private readonly IEncounterEnemy[] _enemies = new IEncounterEnemy[16];
        private readonly ArbalestImpalerBolt[] _chain = new ArbalestImpalerBolt[6];
        private RepeaterArbalestWeapon _weapon;
        private SphereCollider _hitCollider;
        private Collider[] _playerColliders;
        private Collider _ignoredHost;
        private Transform _core, _attachedTransform, _ownerRoot;
        private IDamageable _attachedRoot;
        private IEncounterEnemy _attachedEnemy;
        private Vector3 _localPosition;
        private Quaternion _localRotation;
        private PlayerAmmoInventory _ammo;
        private PlayerLook _look;
        private bool _wasMarkedOnStick, _detonating, _hasAttachedTransform;
        private float _fuseTimer, _phase;

        internal bool IsArmed { get; private set; }
        internal ulong Sequence { get; private set; }

        private void Awake()
        {
            int projLayer = GameLayers.Projectile;
            gameObject.layer = projLayer;
            // Prevent the solid hit-sphere from ever physically pushing CharacterControllers or Rigidbodies
            // on any layer (including Default), while keeping raycast/overlap weapon hits intact.
            for (int layer = 0; layer < 32; layer++)
                Physics.IgnoreLayerCollision(projLayer, layer, true);
            _hitCollider = gameObject.AddComponent<SphereCollider>();
            _hitCollider.radius = 0.28f;
            _hitCollider.isTrigger = false;
            CombatTargetLookup.RegisterHierarchy(this);
        }

        internal void Initialize(RepeaterArbalestWeapon weapon, Collider[] playerColliders, Material ember)
        {
            if (_hitCollider == null) Awake(); // EditMode does not dispatch Awake.
            _weapon = weapon;
            _playerColliders = playerColliders;
            if (weapon.BoltVisualPrefab != null)
            {
                GameObject visual = Instantiate(weapon.BoltVisualPrefab, transform);
                visual.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                foreach (Collider col in visual.GetComponentsInChildren<Collider>(true))
                    StripCollider(col);
            }
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            StripCollider(core.GetComponent<Collider>());
            core.GetComponent<Renderer>().sharedMaterial = ember;
            _core = core.transform;
            _core.SetParent(transform, false);
            _core.localPosition = Vector3.back * 0.1f;
            _core.localScale = Vector3.one * 0.19f;
            IgnorePlayer();
            gameObject.SetActive(false);
        }

        private static void StripCollider(Collider col)
        {
            col.enabled = false;
            RepeaterArbalestWeapon.ReleaseObject(col);
        }

        private void IgnorePlayer()
        {
            for (int i = 0; i < _playerColliders.Length; i++)
                if (_playerColliders[i] != null)
                    Physics.IgnoreCollision(_hitCollider, _playerColliders[i], true);
        }

        internal void Stick(Vector3 point, Vector3 direction, Collider host, IDamageable root,
            IEncounterEnemy enemy, bool marked, Transform owner, PlayerAmmoInventory ammo, PlayerLook look, ulong sequence)
        {
            Sequence = sequence;
            _ownerRoot = owner;
            _ammo = ammo;
            _look = look;
            _attachedRoot = root;
            _attachedEnemy = enemy;
            _wasMarkedOnStick = marked;
            _ignoredHost = host;
            _attachedTransform = host != null ? host.transform : null;
            _hasAttachedTransform = _attachedTransform != null;
            Quaternion rotation = Quaternion.LookRotation(direction);
            transform.SetPositionAndRotation(point, rotation);
            if (_attachedTransform != null)
            {
                _localPosition = _attachedTransform.InverseTransformPoint(point);
                _localRotation = Quaternion.Inverse(_attachedTransform.rotation) * rotation;
            }
            _phase = 0f;
            _fuseTimer = _weapon.ImpalerFuseDuration;
            IsArmed = true;
            gameObject.SetActive(true);
            // Deactivation can discard pairwise collision ignores; keep host root colliders ignored too.
            IgnorePlayer();
            if (host != null) Physics.IgnoreCollision(_hitCollider, host, true);
        }

        private void LateUpdate() => TickStake(Time.deltaTime);

        internal void TickStake(float dt)
        {
            if (!IsArmed || GamePause.IsSimulationBlocked) return;
            if ((_hasAttachedTransform && _attachedTransform == null) ||
                (_attachedEnemy != null && (_attachedRoot is Object target && target == null ||
                _attachedEnemy is Object host && host == null || !_attachedEnemy.IsAlive)))
            {
                Detonate(false);
                return;
            }
            if (_attachedTransform != null)
                transform.SetPositionAndRotation(_attachedTransform.TransformPoint(_localPosition),
                    _attachedTransform.rotation * _localRotation);
            _fuseTimer -= dt;
            if (_fuseTimer <= 0f)
            {
                Detonate(false);
                return;
            }
            _phase += dt * (_fuseTimer < 0.7f ? 26f : 8f);
            _core.localScale = Vector3.one * (0.19f + 0.033f * Mathf.Sin(_phase));
        }

        /// <summary>Any weapon impact sets off the empowered blast.</summary>
        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, bool isCritical = false)
        {
            if (GamePause.IsSimulationBlocked) return;
            Detonate(true);
        }

        internal void Detonate(bool superDetonate)
        {
            if (!IsArmed || _detonating) return;
            _detonating = true;
            IsArmed = false;
            Vector3 origin = transform.position;
            gameObject.SetActive(false);
            bool rune = superDetonate && MetaRuntime.Profile.IsRuneEquipped(WeaponRuneId.ArbalestEmberFan);
            float radius = superDetonate ? _weapon.SuperBlastRadius : _weapon.AutoBlastRadius;
            float damage = superDetonate ? _weapon.SuperBlastDamage : _weapon.AutoBlastDamage;
            float stun = superDetonate ? _weapon.SuperStunDuration : _weapon.AutoStunDuration;
            if (rune)
            {
                radius += _weapon.RuneBonusRadius;
                damage += _weapon.RuneBonusDamage;
            }
            damage *= PlayerStats.Get(StatId.DamageDealt, 1f) * WeaponController.GetBriefEmberMultiplier();
            int hits = Physics.OverlapSphereNonAlloc(origin, radius, _blastHits,
                GameLayers.PlayerAttackMask, QueryTriggerInteraction.Ignore);
            int targets = 0, chains = 0;
            bool spread = _wasMarkedOnStick;
            for (int i = 0; i < hits; i++)
            {
                Collider col = _blastHits[i];
                _blastHits[i] = null;
                if (col == null || col == _hitCollider || (_ownerRoot != null && col.transform.IsChildOf(_ownerRoot))) continue;
                CombatTargetLookup.Binding binding = CombatTargetLookup.Get(col);
                if (binding.Entity is ArbalestImpalerBolt stake)
                {
                    if (stake != this && stake.IsArmed && chains < _chain.Length) _chain[chains++] = stake;
                    continue;
                }
                IDamageable root = MechanicalCardEffects.RootTarget(binding.Entity);
                IEncounterEnemy enemy = root as IEncounterEnemy ?? binding.Enemy;
                if (root == null || root is PlayerHealth || (enemy != null && !enemy.IsAlive) ||
                    targets == _blastTargets.Length || AlreadyHit(root, targets)) continue;
                _blastTargets[targets] = root;
                _enemies[targets++] = enemy;
                float sunder = SunderMarks.GetMultiplier(root);
                bool marked = enemy != null && sunder > 1f;
                spread |= marked;
                Vector3 point = col.bounds.ClosestPoint(origin);
                Vector3 away = (col.bounds.center - origin).normalized;
                float finalDamage = damage * sunder;
                if (superDetonate && _weapon.SuperGuardBreakDuration > 0f && root is IGuardBreakable guard)
                    guard.BreakGuard(_weapon.SuperGuardBreakDuration);
                root.TakeDamage(finalDamage, point, away, superDetonate);
                if (marked && !enemy.IsAlive) MechanicalCardEffects.OnSunderKill(root, point, _ownerRoot);
                if (stun > 0f && (enemy == null || enemy.IsAlive))
                {
                    IStunnable stunnable = root as IStunnable ?? binding.Stunnable;
                    if (stunnable != null && (!(stunnable is Object stunObj) || stunObj != null))
                        stunnable.Stun(stun, away * 6f);
                }
                DamageNumberSystem damageNumbers = DamageNumberSystem.Instance;
                if (damageNumbers != null) damageNumbers.SpawnDamageNumber(point, finalDamage, superDetonate);
                _weapon.NotifyStakeHit(superDetonate);
            }
            for (int i = 0; i < targets; i++)
            {
                IEncounterEnemy enemy = _enemies[i];
                if (rune && spread && enemy != null && enemy.IsAlive)
                    SunderMarks.Apply(_blastTargets[i], enemy.EnemyTransform, _weapon.RuneSunderDuration, 1.25f);
                _blastTargets[i] = null;
                _enemies[i] = null;
            }
            if (superDetonate && _ammo != null) _ammo.AddAmmo(AmmoType.Bolts, _weapon.SuperAmmoRefund);
            Feedback(origin, superDetonate);
            OnImpalerDetonated?.Invoke(superDetonate);
            for (int i = 0; i < chains; i++)
            {
                _chain[i].Detonate(true);
                _chain[i] = null;
            }
            _attachedTransform = null;
            _hasAttachedTransform = false;
            _ignoredHost = null;
            _attachedRoot = null;
            _attachedEnemy = null;
            _detonating = false;
        }

        private bool AlreadyHit(IDamageable target, int count)
        {
            for (int i = 0; i < count; i++)
                if (ReferenceEquals(_blastTargets[i], target)) return true;
            return false;
        }

        private void Feedback(Vector3 origin, bool super)
        {
            CombatVFXManager vfx = CombatVFXManager.Instance;
            if (vfx != null) vfx.SpawnEmberExplosion(origin, super);
            CombatAudio audio = CombatAudio.Instance;
            if (audio != null)
            {
                audio.PlayBladeSlam(origin);
                if (super) audio.PlayGibExplosion(origin);
            }
            if (super)
            {
                HitstopManager hitstop = HitstopManager.Instance;
                if (hitstop != null) hitstop.TriggerHitstop(0.045f, 0.08f);
            }
            if (_look != null) _look.AddTrauma(super ? 0.35f : 0.14f);
        }
    }
}
