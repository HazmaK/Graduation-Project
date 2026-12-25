using RetroFPS.Combat;
using RetroFPS.Pause;
using RetroFPS.Relics;
using RetroFPS.Run;
using RetroFPS.Run.Relics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RetroFPS.Player
{
    /// <summary>Converts combat rewards and player input into run relic actions.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerRelicController : MonoBehaviour
    {
        [SerializeField] private float bellRadius = 10f;
        [SerializeField] private float bellStun = 3f;
        [SerializeField] private float chaliceCost = 15f;
        [SerializeField] private float chaliceDuration = 4f;
        [SerializeField] private float mirrorDuration = 5f;
        [SerializeField] private CinderFlaskProjectile flaskPrefab;
        private readonly Collider[] _overlapResults = new Collider[24];
        private readonly IStunnable[] _stunned = new IStunnable[24];
        private PlayerHealth _health;
        private PlayerEnergy _energy;
        private PlayerParryController _parry;
        private PlayerLook _look;
        private CinderFlaskProjectile _flask;

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _energy = GetComponent<PlayerEnergy>();
            _parry = GetComponent<PlayerParryController>();
            _look = GetComponent<PlayerLook>();
            if (flaskPrefab != null) _flask = Instantiate(flaskPrefab);
            else
            {
                GameObject flask = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flask.name = "Cinder Flask";
                flask.transform.localScale = Vector3.one * 0.42f;
                var tint = new MaterialPropertyBlock();
                tint.SetColor("_BaseColor", ActiveRelicCatalog.Get(ActiveRelicId.CinderFlask).AccentColor);
                flask.GetComponent<Renderer>().SetPropertyBlock(tint);
                _flask = flask.AddComponent<CinderFlaskProjectile>();
            }
            _flask.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            CombatEvents.OnEnemyKilled += OnKill;
            if (_parry != null) _parry.OnParrySuccess += OnParry;
            RunEvents.OnRunChanged += ResetProjectile;
        }

        private void OnDisable()
        {
            CombatEvents.OnEnemyKilled -= OnKill;
            if (_parry != null) _parry.OnParrySuccess -= OnParry;
            RunEvents.OnRunChanged -= ResetProjectile;
            ResetProjectile(null);
        }

        private void ResetProjectile(RunState run)
        {
            if (_flask != null) _flask.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_flask != null) Destroy(_flask.gameObject);
        }

        private void OnKill(Vector3 position, bool critical, bool gibbed) => RunEvents.CurrentRun?.ActiveRelic.AddCharge(1);
        private void OnParry(bool perfect) => RunEvents.CurrentRun?.ActiveRelic.AddCharge(2);

        private void Update()
        {
            if (GamePause.IsGameplayInputBlocked || GamePause.IsSimulationBlocked || _health == null || _health.IsDead) return;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if ((keyboard != null && keyboard.fKey.wasPressedThisFrame) ||
                (pad != null && pad.leftShoulder.wasPressedThisFrame)) Activate();
        }

        private void Activate()
        {
            ActiveRelicState slot = RunEvents.CurrentRun?.ActiveRelic;
            if (slot == null || !slot.IsReady) return;
            ActiveRelicId id = slot.Equipped;
            if (id == ActiveRelicId.BloodChalice && (_energy == null || _health.CurrentHealth <= 1f)) return;
            if (id == ActiveRelicId.CinderFlask && (_flask == null || _flask.gameObject.activeSelf)) return;
            if (!slot.TryConsumeCharge()) return;
            switch (id)
            {
                case ActiveRelicId.BellOfPenance:
                    RingBell();
                    break;
                case ActiveRelicId.BloodChalice:
                    _health.ConsumeHealthOrOverheal(chaliceCost);
                    _energy.GrantInfiniteEnergy(chaliceDuration);
                    break;
                case ActiveRelicId.CinderFlask:
                    Transform aim = _look != null && _look.CameraHolder != null ? _look.CameraHolder : transform;
                    _flask.Launch(transform, aim.position, aim.forward);
                    break;
                case ActiveRelicId.PurgatoryMirror:
                    _health.GrantReflectShield(mirrorDuration);
                    break;
                case ActiveRelicId.BoneMagnet:
                    HealthOrbManager manager = HealthOrbManager.Instance;
                    if (manager != null) manager.PullAllActiveOrbsToPlayer();
                    AmmoPickup.PullAllActiveToPlayer(transform);
                    _health.Heal(35f, true, _health.MaxHealth + 35f);
                    break;
            }
            RunEvents.RaiseActiveRelicUsed(id);
        }

        private void RingBell()
        {
            Vector3 center = transform.position;
            int count = Physics.OverlapSphereNonAlloc(center, bellRadius, _overlapResults,
                GameLayers.PlayerAttackMask, QueryTriggerInteraction.Ignore);
            int used = 0;
            for (int i = 0; i < count; i++)
            {
                Collider hit = _overlapResults[i];
                _overlapResults[i] = null;
                if (hit == null || hit.transform.IsChildOf(transform)) continue;
                CombatTargetLookup.Binding binding = CombatTargetLookup.Get(hit);
                IStunnable target = binding.Entity as IStunnable ?? binding.Stunnable;
                if (target == null) continue;
                int j = 0;
                while (j < used && !ReferenceEquals(_stunned[j], target)) j++;
                if (j < used) continue;
                _stunned[used++] = target;
                if (target is IGuardBreakable guard) guard.BreakGuard(bellStun);
                else target.Stun(bellStun, (hit.transform.position - center).normalized);
            }
            System.Array.Clear(_stunned, 0, used);
        }
    }
}
