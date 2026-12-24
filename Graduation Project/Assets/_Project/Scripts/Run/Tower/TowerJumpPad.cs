using RetroFPS.Combat;
using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Launches the player along the pad's local axes.</summary>
    [DisallowMultipleComponent]
    public sealed class TowerJumpPad : MonoBehaviour
    {
        [SerializeField] private Vector3 localLaunchVelocity = new Vector3(0f, 16f, 2f);
        [SerializeField, Min(0f)] private float cooldown = 0.35f;
        private float _nextUseTime;

        /// <summary>Sets the local impulse and minimum delay between launches.</summary>
        public void Configure(Vector3 launchVelocity, float padCooldown = 0.35f)
        {
            localLaunchVelocity = launchVelocity;
            cooldown = Mathf.Max(0f, padCooldown);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (Time.time < _nextUseTime) return;
            PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
            if (player == null) return;
            _nextUseTime = Time.time + cooldown;
            player.Launch(transform.TransformDirection(localLaunchVelocity));
            if (CombatAudio.Instance != null) CombatAudio.Instance.PlayDash();
        }
    }
}
