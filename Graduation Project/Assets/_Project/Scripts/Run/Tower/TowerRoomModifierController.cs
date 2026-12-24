using RetroFPS.Combat;
using RetroFPS.Meta;
using RetroFPS.Run.Cards;
using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Applies floor and room rules to one Tower encounter.</summary>
    [DisallowMultipleComponent]
    public sealed class TowerRoomModifierController : MonoBehaviour
    {
        private WaveSpawnDirector _director;
        private TowerRoomModifierSpec _spec;
        private float _damage, _speed, _health;
        private bool _rewarded;

        /// <summary>Rule selected for this room.</summary>
        public TowerRoomModifierSpec Spec => _spec;

        /// <summary>Combines both scaling sources before any enemies spawn.</summary>
        public void Configure(WaveSpawnDirector director, TowerRoomCardAltarSpawner spawner,
            TowerRoomModifierKind modifier, float floorDamageMul, float floorSpeedMul, float floorHealthMul)
        {
            Unsubscribe();
            if (_director != director) _rewarded = false;
            _director = director;
            _spec = TowerRoomModifierCatalog.GetSpec(modifier);
            _damage = floorDamageMul * _spec.DamageMultiplier;
            _speed = floorSpeedMul * _spec.SpeedMultiplier;
            _health = floorHealthMul * _spec.HealthMultiplier;
            if (_spec.RareWeightBoost > 0f && spawner != null)
                spawner.SetRarityMultipliers(1f, 0.5f + _spec.RareWeightBoost, 0.15f);
            if (isActiveAndEnabled) Subscribe();
        }

        private void OnEnable() => Subscribe();
        private void OnDisable() => Unsubscribe();

        private void Subscribe()
        {
            if (_director == null) return;
            _director.OnEnemySpawned -= ScaleEnemy;
            _director.OnEncounterStarted -= Announce;
            _director.OnEncounterCompleted -= Award;
            _director.OnEnemySpawned += ScaleEnemy;
            _director.OnEncounterStarted += Announce;
            _director.OnEncounterCompleted += Award;
        }

        private void Unsubscribe()
        {
            if (_director == null) return;
            _director.OnEnemySpawned -= ScaleEnemy;
            _director.OnEncounterStarted -= Announce;
            _director.OnEncounterCompleted -= Award;
        }

        private void ScaleEnemy(IEncounterEnemy enemy)
        {
            if ((_damage != 1f || _speed != 1f || _health != 1f) && enemy is IEliteScalable scalable)
                scalable.ApplyEliteScaling(_damage, _speed, _health);
        }

        private void Announce()
        {
            if (_spec.Kind != TowerRoomModifierKind.None)
                RunEvents.RaiseTowerBanner(_spec.Title, _spec.Subtitle);
        }

        private void Award()
        {
            if (_rewarded || _spec.BonusSoulShards <= 0) return;
            var profile = MetaRuntime.Profile;
            if (profile == null) return;
            _rewarded = true;
            profile.AddSoulShards(_spec.BonusSoulShards);
            MetaRuntime.Save();
        }
    }
}
