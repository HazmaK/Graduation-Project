using RetroFPS.Combat;
using UnityEngine;

namespace RetroFPS.Run.Relics
{
    /// <summary>The last guardian's death unlocks the one-shot reward.</summary>
    public sealed class CursedReliquaryInteractable : ReliquaryInteraction
    {
        [SerializeField] private GameObject ghoulPrefab;
        [SerializeField] private GameObject flyingEyePrefab;
        private readonly IEncounterEnemy[] _guardians = new IEncounterEnemy[3];
        private EncounterSpawnPoint[] _points;
        private RunState _trial;

        private void Awake()
        {
            WaveSpawnDirector director = GetComponentInParent<WaveSpawnDirector>();
            if (director != null) _points = director.PeekRoomSpawnPoints();
        }

        protected override string Prompt(RunState run) => "hud.prompt.cursed_open";

        protected override void Interact(RunState run, Transform player)
        {
            if (_trial != null || _points == null || ghoulPrefab == null || flyingEyePrefab == null) return;
            EncounterSpawnPoint left = PickPoint(player.position, false, null);
            EncounterSpawnPoint right = PickPoint(player.position, false, left);
            EncounterSpawnPoint air = PickPoint(player.position, true, null);
            if (left == null || right == null || air == null) return;

            _trial = run;
            enabled = false;
            Spawn(0, ghoulPrefab, left.Position, player, false);
            Spawn(1, ghoulPrefab, right.Position, player, false);
            Spawn(2, flyingEyePrefab, air.Position, player, true);
        }

        // Use the room's authored positions, not offsets that can land inside adjacent rooms.
        private EncounterSpawnPoint PickPoint(Vector3 player, bool air, EncounterSpawnPoint first)
        {
            EncounterSpawnPoint best = null;
            float bestScore = float.PositiveInfinity;
            foreach (var point in _points)
            {
                if (point == null || (air ? !point.AllowAirEnemies : !point.AllowGroundEnemies)) continue;
                float distance = (point.Position - player).sqrMagnitude;
                if (distance < 16 || !point.IsClearOfStaticGeometry(GameLayers.GroundMask)) continue;
                if (first != null)
                {
                    float spacing = (point.Position - first.Position).sqrMagnitude;
                    if (spacing < 16) continue;
                    distance -= spacing * .25f;
                }
                if (distance >= bestScore) continue;
                bestScore = distance;
                best = point;
            }
            return best;
        }

        private void Spawn(int index, GameObject prefab, Vector3 point, Transform player, bool isAir)
        {
            GameObject enemy = Instantiate(prefab, point, transform.rotation, transform.parent);
            enemy.SetActive(true);
            var encounter = enemy.GetComponent<IEncounterEnemy>();
            _guardians[index] = encounter;
            encounter.OnSpawnFromDirector(point, transform.rotation);
            encounter.OnEnemyDeath += GuardianDefeated;
            if (enemy.TryGetComponent(out IEliteScalable elite)) elite.ApplyEliteScaling(1.3f, 1.15f, 1.5f);
            if (enemy.TryGetComponent(out IAlertableEnemy alert)) alert.ReceiveAlert(player);
            CombatVFXManager vfx = CombatVFXManager.Instance;
            if (vfx != null) vfx.SpawnEnemySpawnBurst(point, isAir);
            CombatAudio audio = CombatAudio.Instance;
            if (audio != null) audio.PlayEnemySpawnBurst(point, isAir);
        }

        private void GuardianDefeated(IEncounterEnemy enemy)
        {
            int index = System.Array.IndexOf(_guardians, enemy);
            if (index < 0) return;
            enemy.OnEnemyDeath -= GuardianDefeated;
            _guardians[index] = null;
            foreach (var remaining in _guardians)
                if (remaining != null) return;
            if (_trial != null && _trial == RunEvents.CurrentRun && _trial.Phase == RunPhase.Tower)
                Open(_trial, 14);
        }

        private void OnDestroy()
        {
            foreach (var enemy in _guardians)
                if (enemy != null) enemy.OnEnemyDeath -= GuardianDefeated;
        }
    }
}
