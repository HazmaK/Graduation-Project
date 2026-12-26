using System.Collections.Generic;
using UnityEngine;

namespace RetroFPS.Combat
{
    /// <summary>A solid world obstacle. Only blade specials can release the hidden reward.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class BladeSecretWall : MonoBehaviour
    {
        private static readonly Dictionary<Collider, BladeSecretWall> ActiveWalls = new Dictionary<Collider, BladeSecretWall>(8);
        [SerializeField] private GameObject reward;
        private BoxCollider _surface;

        /// <summary>The reward must be outside the disappearing wall's hierarchy.</summary>
        public void Configure(GameObject hiddenReward)
        {
            reward = hiddenReward;
            if (reward != null) reward.SetActive(false);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => ActiveWalls.Clear();

        private void OnEnable()
        {
            _surface = GetComponent<BoxCollider>();
            ActiveWalls[_surface] = this;
        }

        private void OnDisable()
        {
            if (_surface != null) ActiveWalls.Remove(_surface);
        }

        internal static bool TryGet(Collider surface, out BladeSecretWall wall)
            => ActiveWalls.TryGetValue(surface, out wall);

        internal void BreakSeal(Vector3 point, Vector3 normal, bool playImpact)
        {
            if (!isActiveAndEnabled) return;
            gameObject.SetActive(false);
            if (reward != null) reward.SetActive(true);
            if (CombatVFXManager.Instance != null)
                CombatVFXManager.Instance.SpawnHitImpact(point, normal, false, isFlesh: false);
            if (playImpact && CombatAudio.Instance != null)
                CombatAudio.Instance.PlayBladeSlam(point);
        }
    }
}
