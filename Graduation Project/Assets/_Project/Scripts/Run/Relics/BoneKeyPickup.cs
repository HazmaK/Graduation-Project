using RetroFPS.Combat;
using RetroFPS.Pause;
using UnityEngine;

namespace RetroFPS.Run.Relics
{
    /// <summary>Magnetic, single-use run key.</summary>
    [DisallowMultipleComponent]
    public sealed class BoneKeyPickup : MonoBehaviour
    {
        private PlayerHealth _player;
        private bool _pulling;

        private void Awake() => gameObject.layer = GameLayers.Pickup;
        private void Start() => _player = FindAnyObjectByType<PlayerHealth>();

        private void Update()
        {
            RunState run = RunEvents.CurrentRun;
            if (run == null || GamePause.IsSimulationBlocked || _player == null || _player.IsDead) return;
            Vector3 target = _player.transform.position + Vector3.up;
            float distanceSq = (target - transform.position).sqrMagnitude;
            if (!_pulling && distanceSq > 9f) return;
            if (!RelicAccess.HasSight(target, transform.position + Vector3.up * .15f))
            {
                _pulling = false;
                return;
            }
            _pulling = true;
            transform.position = Vector3.MoveTowards(transform.position, target, 14f * Time.deltaTime);
            if (distanceSq > 0.25f) return;
            gameObject.SetActive(false);
            run.AddBoneKeys();
            CombatAudio audio = CombatAudio.Instance;
            if (audio != null) audio.PlayHealthPickup();
            Destroy(gameObject);
        }
    }
}
