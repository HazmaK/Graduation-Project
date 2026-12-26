using RetroFPS.Combat;
using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Keeps loot out of the arena until its own encounter has been won.</summary>
    [DisallowMultipleComponent]
    public sealed class TowerClearReward : MonoBehaviour
    {
        private WaveSpawnDirector _director;
        private GameObject _reward;
        private bool _isKey;

        public void Configure(WaveSpawnDirector director, GameObject reward, bool isKey)
        {
            if (_director != null) _director.OnEncounterCompleted -= Reveal;
            _director = director;
            _reward = reward;
            _isKey = isKey;
            reward.SetActive(false);
            _director.OnEncounterCompleted += Reveal;
        }

        private void Reveal()
        {
            _director.OnEncounterCompleted -= Reveal;
            if (_reward == null) return;
            _reward.SetActive(true);
            if (_isKey)
                RunEvents.RaiseTowerBanner("KEMİK ANAHTAR", "Çıkışta seni bekliyor. Şimdi ikmal yap veya yadigâr için sakla.");
        }

        private void OnDestroy()
        {
            if (_director != null) _director.OnEncounterCompleted -= Reveal;
        }
    }
}
