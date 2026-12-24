using RetroFPS.Combat;
using UnityEngine;

namespace RetroFPS.Run.Cards
{
    /// <summary>Delivers one card offer per cleared Tower encounter, outside the Araf offer budget.</summary>
    [DisallowMultipleComponent]
    public sealed class TowerRoomCardAltarSpawner : MonoBehaviour
    {
        [SerializeField] private WaveSpawnDirector waveDirector;
        [SerializeField] private CardCatalog cardCatalog;
        [SerializeField] private ArafCardAltar altarPrefab;
        [SerializeField] private Transform spawnAnchor;
        [SerializeField] private bool deliverDirectToScreen = true;
        [SerializeField] private float commonWeightMultiplier = 1f;
        [SerializeField] private float rareWeightMultiplier = 0.5f;
        [SerializeField] private float relicWeightMultiplier = 0f;

        private readonly RaycastHit[] _groundHits = new RaycastHit[8];
        private bool _completionRecorded;
        private bool _listening;

        /// <summary>Optional placement override preserved by the editor wiring command.</summary>
        public Transform SpawnAnchor => spawnAnchor;

        private void Awake()
        {
            if (waveDirector == null) waveDirector = GetComponent<WaveSpawnDirector>();
        }

        private void OnEnable()
        {
            _listening = true;
            Subscribe();
        }

        private void OnDisable()
        {
            _listening = false;
            Unsubscribe();
        }

        /// <summary>Assigns room dependencies and rebinds an enabled spawner if the director changes.</summary>
        public void Configure(WaveSpawnDirector director, CardCatalog catalog, ArafCardAltar prefab, Transform anchor = null)
        {
            if (waveDirector != director)
            {
                Unsubscribe();
                waveDirector = director;
                _completionRecorded = false;
                if (_listening) Subscribe();
            }

            cardCatalog = catalog;
            altarPrefab = prefab;
            spawnAnchor = anchor;
        }

        /// <summary>Sets the weights used for this room's next altar offer.</summary>
        public void SetRarityMultipliers(float common, float rare, float relic)
        {
            commonWeightMultiplier = Mathf.Max(0f, common);
            rareWeightMultiplier = Mathf.Max(0f, rare);
            relicWeightMultiplier = Mathf.Max(0f, relic);
        }

        private void Subscribe()
        {
            if (waveDirector == null) return;
            waveDirector.OnEncounterStarted -= HandleEncounterStarted;
            waveDirector.OnEncounterCompleted -= HandleEncounterCompleted;
            waveDirector.OnEncounterStarted += HandleEncounterStarted;
            waveDirector.OnEncounterCompleted += HandleEncounterCompleted;
        }

        private void Unsubscribe()
        {
            if (waveDirector == null) return;
            waveDirector.OnEncounterStarted -= HandleEncounterStarted;
            waveDirector.OnEncounterCompleted -= HandleEncounterCompleted;
        }

        private void HandleEncounterStarted() => _completionRecorded = false;

        private void HandleEncounterCompleted()
        {
            RunState run = RunEvents.CurrentRun;
            if (_completionRecorded || run == null || run.Phase != RunPhase.Tower) return;
            _completionRecorded = true;
            if (cardCatalog == null || (!deliverDirectToScreen && altarPrefab == null)) return;

            if (deliverDirectToScreen)
            {
                if (!ArenaClearCardOfferDirector.CanTriggerDirectOffer()) return;
                var rarityDirect = new CardRarityMultipliers(commonWeightMultiplier, rareWeightMultiplier, relicWeightMultiplier);
                if (!run.CardOffers.TryRollTower(cardCatalog, run.Cards, in rarityDirect, out CardOffer directOffer)) return;
                CardCatalog catalog = cardCatalog;
                bool Reroll(out CardOffer next) => run.CardOffers.TryReroll(catalog, run.Cards, in rarityDirect, out next);
                ArenaClearCardOfferDirector.TriggerDirectOffer(directOffer, Reroll);
                return;
            }

            var rarity = new CardRarityMultipliers(commonWeightMultiplier, rareWeightMultiplier, relicWeightMultiplier);
            if (!run.CardOffers.TryRollTower(cardCatalog, run.Cards, in rarity, out CardOffer offer)) return;

            Transform anchor = spawnAnchor != null ? spawnAnchor : transform;
            ArafCardAltar altar = Instantiate(altarPrefab, GroundPosition(anchor.position), anchor.rotation, transform);
            altar.Initialize(offer, cardCatalog, in rarity);
        }

        private Vector3 GroundPosition(Vector3 position)
        {
            return CombatRaycast.Nearest(position + Vector3.up * 0.5f, Vector3.down, 200f,
                GameLayers.GroundMask, _groundHits, out RaycastHit hit) ? hit.point : position;
        }
    }
}
