using RetroFPS.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace RetroFPS.Run.Relics
{
    /// <summary>Releases three alerted elites immediately alongside the reward.</summary>
    public sealed class CursedReliquaryInteractable : ReliquaryInteraction
    {
        [SerializeField] private GameObject ghoulPrefab;
        [SerializeField] private GameObject flyingEyePrefab;

        protected override string Prompt(RunState run) => "hud.prompt.cursed_open";

        protected override void Interact(RunState run, Transform player)
        {
            Open(run, 30);
            Spawn(ghoulPrefab, transform.right * 2.5f, player, false);
            Spawn(ghoulPrefab, -transform.right * 2.5f, player, false);
            Spawn(flyingEyePrefab, transform.forward * 2f + Vector3.up * 2.5f, player, true);
        }

        private void Spawn(GameObject prefab, Vector3 offset, Transform player, bool isFlying)
        {
            if (prefab == null) return;
            Vector3 desired = transform.position + offset;
            Vector3 point = ResolveSafeSpawnPoint(desired, player, isFlying);
            GameObject enemy = Instantiate(prefab, point, transform.rotation, transform.parent);
            enemy.SetActive(true);
            if (enemy.TryGetComponent(out IEncounterEnemy encounter)) encounter.OnSpawnFromDirector(point, transform.rotation);
            if (enemy.TryGetComponent(out IEliteScalable elite)) elite.ApplyEliteScaling(1.3f, 1.15f, 1.5f);
            if (enemy.TryGetComponent(out IAlertableEnemy alert)) alert.ReceiveAlert(player);
            CombatVFXManager vfx = CombatVFXManager.Instance;
            if (vfx != null) vfx.SpawnOccultEnergyBurst(point, false);
        }

        private Vector3 ResolveSafeSpawnPoint(Vector3 desired, Transform player, bool isFlying)
        {
            Vector3 query = isFlying ? new Vector3(desired.x, transform.position.y, desired.z) : desired;
            if (NavMesh.SamplePosition(query, out NavMeshHit hit, 4.0f, NavMesh.AllAreas))
                return isFlying ? hit.position + Vector3.up * 2.2f : hit.position;
            if (player != null)
            {
                Vector3 fallback = Vector3.Lerp(transform.position, player.position, 0.45f);
                if (NavMesh.SamplePosition(fallback, out hit, 4.0f, NavMesh.AllAreas))
                    return isFlying ? hit.position + Vector3.up * 2.2f : hit.position;
            }
            return desired;
        }
    }
}
