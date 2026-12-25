using System;
using RetroFPS.Meta;

namespace RetroFPS.Run.Cards
{
    /// <summary>Deterministic, rarity-weighted offers without repeated identities or allocations during picks.</summary>
    public sealed class CardOfferRoller
    {
        /// <summary>Maximum successful offers during the run's Araf visit.</summary>
        public const int MaxOffersCap = 12;

        private readonly RunRandom _rng;
        private readonly string[] _seenIds = new string[MaxOffersCap * 3];
        private int _seenCount;
        private int _offersMade;
        private int _consecutiveCommonOnlyOffers;
        private int _maxOffers = 2;
        private int _choiceCount = 2;

        /// <summary>Maximum cards drawn for one offer.</summary>
        public int ChoiceCount => _choiceCount;

        /// <summary>Changes future offer sizes without resetting the seen history or visit budget.</summary>
        public void ConfigureChoiceCount(int count) => _choiceCount = Math.Clamp(count, 2, 3);

        /// <summary>Creates a roller using the run's dedicated card random stream.</summary>
        public CardOfferRoller(RunRandom rng)
        {
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
        }

        /// <summary>Number of successful offers made so far.</summary>
        public int OffersMade => _offersMade;
        /// <summary>Whether the offer limit permits another roll.</summary>
        public bool CanOffer => _offersMade < MaxOffers;

        /// <summary>Maximum successful offers permitted for this visit.</summary>
        public int MaxOffers => _maxOffers;

        /// <summary>Sets the visit limit, clamped between zero and the supported cap.</summary>
        public void ConfigureVisit(int maxOffers)
            => _maxOffers = Math.Max(0, Math.Min(MaxOffersCap, maxOffers));

        /// <summary>Offers distinct unseen, unowned cards without allocating candidate storage.</summary>
        public bool TryRoll(CardCatalog catalog, CardInventory inventory, out CardOffer offer)
            => TryRoll(catalog, inventory, CardRarityMultipliers.One, out offer);

        /// <summary>Offers unseen cards using rarity multipliers, retrying each empty pick with default weights.</summary>
        public bool TryRoll(CardCatalog catalog, CardInventory inventory, in CardRarityMultipliers rarity, out CardOffer offer)
        {
            offer = default;
            if (!CanOffer || !TryDraw(catalog, inventory, in rarity, out offer)) return false;
            _offersMade++;
            return true;
        }

        /// <summary>Offers unseen, unowned cards using the shared seen buffer without consuming the Araf visit budget.</summary>
        public bool TryRollTower(CardCatalog catalog, CardInventory inventory, in CardRarityMultipliers rarity, out CardOffer offer)
            => TryDraw(catalog, inventory, in rarity, out offer);

        /// <summary>Draws a replacement using the shared seen history independently of Araf's visit budget.</summary>
        public bool TryReroll(CardCatalog catalog, CardInventory inventory, in CardRarityMultipliers rarity, out CardOffer offer)
            => TryDraw(catalog, inventory, in rarity, out offer);

        private bool TryDraw(CardCatalog catalog, CardInventory inventory, in CardRarityMultipliers rarity, out CardOffer offer)
        {
            offer = default;
            if (catalog == null) return false;
            CurseBlessingDefinition first = PickAndRemember(catalog, inventory, in rarity,
                preferRare: _consecutiveCommonOnlyOffers >= 2);
            if (first == null) return false;
            CurseBlessingDefinition second = PickAndRemember(catalog, inventory, in rarity);
            CurseBlessingDefinition third = _choiceCount == 3 && second != null
                ? PickAndRemember(catalog, inventory, in rarity) : null;
            offer = new CardOffer(first, second, third);
            bool hasRareOrRelic = first.Rarity != CardRarity.Common
                || (second != null && second.Rarity != CardRarity.Common)
                || (third != null && third.Rarity != CardRarity.Common);
            _consecutiveCommonOnlyOffers = hasRareOrRelic ? 0 : _consecutiveCommonOnlyOffers + 1;
            return true;
        }

        private CurseBlessingDefinition PickAndRemember(CardCatalog catalog, CardInventory inventory,
            in CardRarityMultipliers rarity, bool preferRare = false)
        {
            // Preserve the original 24-card limit for two-choice runs.
            if (_seenCount >= MaxOffersCap * _choiceCount) return null;
            CurseBlessingDefinition card = preferRare ? PickRareOrRelic(catalog, inventory, in rarity) : null;
            if (card == null) card = PickWithFallback(catalog, inventory, in rarity);
            if (card != null) _seenIds[_seenCount++] = card.Id;
            return card;
        }

        private CurseBlessingDefinition PickWithFallback(CardCatalog catalog, CardInventory inventory,
            in CardRarityMultipliers rarity)
            => Pick(catalog, inventory, in rarity) ?? Pick(catalog, inventory, CardRarityMultipliers.One);

        private CurseBlessingDefinition PickRareOrRelic(CardCatalog catalog, CardInventory inventory,
            in CardRarityMultipliers rarity)
            => Pick(catalog, inventory, in rarity, rareOnly: true)
                ?? Pick(catalog, inventory, CardRarityMultipliers.One, rareOnly: true);

        private CurseBlessingDefinition Pick(CardCatalog catalog, CardInventory inventory,
            in CardRarityMultipliers rarity, bool rareOnly = false)
        {
            CurseBlessingDefinition selected = null;
            float total = 0f;
            for (int i = 0; i < catalog.Count; i++)
            {
                CurseBlessingDefinition card = catalog.Get(i);
                if (rareOnly && (card == null || card.Rarity == CardRarity.Common)) continue;
                if (!IsCandidate(catalog, i, card, inventory)) continue;
                float weight = catalog.GetWeight(card.Rarity) * rarity.Get(card.Rarity);
                if (weight <= 0f) continue;
                if (inventory != null)
                {
                    int owned = inventory.GetArchetypeCount(card.Archetype);
                    float synergy = owned == 1 ? 1.28f : owned == 2 ? 1.45f : owned >= 3 ? 1.15f : 1f;
                    weight *= synergy;
                }
                total += weight;
                // Weighted reservoir sampling retains candidates in proportion to their tier weight.
                if (_rng.Value01 * total < weight) selected = card;
            }
            return selected;
        }

        private bool IsCandidate(CardCatalog catalog, int index, CurseBlessingDefinition card, CardInventory inventory)
        {
            if (card == null || (inventory != null && inventory.Has(card))) return false;
            if (card.RequiresUnlock && !MetaRuntime.Profile.IsCardUnlocked(card.Id)) return false;
            for (int i = 0; i < _seenCount; i++)
            {
                if (string.Equals(_seenIds[i], card.Id, StringComparison.Ordinal)) return false;
            }
            for (int i = 0; i < index; i++)
            {
                CurseBlessingDefinition previous = catalog.Get(i);
                if (previous != null && string.Equals(previous.Id, card.Id, StringComparison.Ordinal)) return false;
            }
            return true;
        }

        internal void Capture(Save.RunSaveData data)
        {
            data.SeenCardIds = new string[_seenCount];
            Array.Copy(_seenIds, data.SeenCardIds, _seenCount);
            data.OffersMade = _offersMade;
            data.ConsecutiveCommonOnlyOffers = _consecutiveCommonOnlyOffers;
            data.MaxOffers = _maxOffers;
        }

        internal void Restore(Save.RunSaveData data)
        {
            ConfigureVisit(data.MaxOffers);
            _seenCount = Math.Min(data.SeenCardIds.Length, _seenIds.Length);
            Array.Copy(data.SeenCardIds, _seenIds, _seenCount);
            _offersMade = data.OffersMade;
            _consecutiveCommonOnlyOffers = data.ConsecutiveCommonOnlyOffers;
        }
    }
}
