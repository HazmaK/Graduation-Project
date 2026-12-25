using RetroFPS.Combat;
using RetroFPS.Pause;
using RetroFPS.Run.Cards;
using UnityEngine;

namespace RetroFPS.Run.Relics
{
    /// <summary>Reusable shootable flask with a swept flight path and timed fuse.</summary>
    [RequireComponent(typeof(SphereCollider))]
    public sealed class CinderFlaskProjectile : MonoBehaviour, IDamageable
    {
        private readonly RaycastHit[] _hits = new RaycastHit[8];
        private Transform _owner;
        private Vector3 _velocity;
        private float _remaining;

        private void Awake()
        {
            gameObject.layer = GameLayers.Projectile;
            Physics.IgnoreLayerCollision(GameLayers.Projectile, GameLayers.Player, true);
            Physics.IgnoreLayerCollision(GameLayers.Projectile, GameLayers.Enemy, true);
            Physics.IgnoreLayerCollision(GameLayers.Projectile, GameLayers.Projectile, true);
            GetComponent<SphereCollider>().isTrigger = false;
            CombatTargetLookup.RegisterHierarchy(this);
        }

        /// <summary>Starts a fresh throw from the player's aim point.</summary>
        public void Launch(Transform owner, Vector3 origin, Vector3 direction)
        {
            _owner = owner;
            transform.position = origin;
            _velocity = direction * 16f + Vector3.up * 3f;
            _remaining = 1.5f;
            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (GamePause.IsSimulationBlocked) return;
            float dt = Time.deltaTime;
            _remaining -= dt;
            _velocity += Physics.gravity * dt;
            Vector3 step = _velocity * dt;
            float distance = step.magnitude;
            bool impact = false;
            if (distance > 0.0001f)
            {
                Vector3 direction = step / distance;
                int count = Physics.SphereCastNonAlloc(transform.position, 0.18f, direction, _hits,
                    distance, GameLayers.PlayerAttackMask, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    Transform hit = _hits[i].transform;
                    if (hit == transform || (_owner != null && hit.IsChildOf(_owner))) continue;
                    distance = Mathf.Min(distance, _hits[i].distance);
                    impact = true;
                }
                transform.position += direction * distance;
            }
            if (impact || _remaining <= 0f) Detonate(false);
        }

        /// <summary>Shooting a live flask triggers the larger blast.</summary>
        public void TakeDamage(float amount, Vector3 hitPoint, Vector3 hitNormal, bool isCritical = false)
        {
            if (amount > 0f && isActiveAndEnabled && !GamePause.IsSimulationBlocked) Detonate(true);
        }

        private void Detonate(bool enhanced)
        {
            Vector3 center = transform.position;
            gameObject.SetActive(false);
            MechanicalCardEffects.TriggerAoEBlast(center, enhanced ? 7f : 5.5f,
                enhanced ? 140f : 85f, 0f, 0f, _owner);
            CombatVFXManager vfx = CombatVFXManager.Instance;
            if (vfx != null) vfx.SpawnOccultEnergyBurst(center, enhanced);
        }
    }
}
