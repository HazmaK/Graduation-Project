using System.Collections.Generic;
using RetroFPS.Weapons;
using UnityEngine;

namespace RetroFPS.Combat
{
    /// <summary>Routes static world contacts from a blood emitter to the shared decal budget.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    [DisallowMultipleComponent]
    public sealed class BloodParticleSplatterRelay : MonoBehaviour
    {
        private readonly List<ParticleCollisionEvent> _events = new List<ParticleCollisionEvent>(32);
        private ParticleSystem _ps;
        private float _splatterChance;
        private float _scaleMin;
        private float _scaleMax;

        /// <summary>Caches the emitter and reserves room for a full burst before simulation.</summary>
        public void Setup(ParticleSystem ps, float splatterChance, float scaleMin, float scaleMax)
        {
            _ps = ps;
            _splatterChance = Mathf.Clamp01(splatterChance);
            _scaleMin = scaleMin;
            _scaleMax = scaleMax;
            _events.Capacity = Mathf.Max(_events.Capacity, ps.main.maxParticles);
        }

        private void OnParticleCollision(GameObject other)
        {
            if (_ps == null || other == null || (GameLayers.GroundMask & (1 << other.layer)) == 0) return;
            BloodDecalManager manager = BloodDecalManager.Instance;
            if (manager == null) return;

            int count = _ps.GetCollisionEvents(other, _events);
            for (int i = 0; i < count; i++)
            {
                if (_splatterChance <= 0f || Random.value > _splatterChance) continue;
                ParticleCollisionEvent evt = _events[i];
                Collider col = evt.colliderComponent as Collider;
                if (col == null || col is CharacterController || col.attachedRigidbody != null ||
                    CombatTargetLookup.Get(col).Damageable != null) continue;
                manager.TryStampParticleDroplet(evt.intersection, evt.normal, Random.Range(_scaleMin, _scaleMax));
            }
        }
    }
}
