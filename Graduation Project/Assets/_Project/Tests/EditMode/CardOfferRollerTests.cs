using System.Collections.Generic;
using NUnit.Framework;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Stats;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Determinism, eligibility and visit limits for card offers.</summary>
    public sealed class CardOfferRollerTests : CardTestFixture
    {
        /// <summary>A disabled tier is excluded from every offer slot and does not consume an offer.</summary>
        [TestCase(CardRarity.Common)]
        [TestCase(CardRarity.Rare)]
        [TestCase(CardRarity.Relic)]
        public void ZeroWeightTierIsNeverOffered(CardRarity disabledTier)
        {
            var common = CreateRarityCard("common", CardRarity.Common);
            var rare = CreateRarityCard("rare", CardRarity.Rare);
            var relic = CreateRarityCard("relic", CardRarity.Relic);
            var cards = new[] { common, rare, relic };
            var catalog = CreateCatalog(cards);
            catalog.Configure(cards, disabledTier == CardRarity.Common ? 0f : 10f,
                disabledTier == CardRarity.Rare ? 0f : 5f,
                disabledTier == CardRarity.Relic ? 0f : 1.5f);
            for (ulong seed = 0; seed < 64; seed++)
            {
                var roller = new CardOfferRoller(new RunRandom(seed));
                Assert.That(roller.TryRoll(catalog, null, out CardOffer offer), Is.True);
                Assert.That(offer.Count, Is.EqualTo(2));
                for (int i = 0; i < offer.Count; i++)
                    Assert.That(offer.Get(i).Rarity, Is.Not.EqualTo(disabledTier));
                Assert.That(roller.TryRoll(catalog, null, out _), Is.False);
                Assert.That(roller.OffersMade, Is.EqualTo(1));
            }
        }

        /// <summary>First picks follow per-card weights rather than a uniform rarity distribution.</summary>
        [Test]
        public void RelicShareMatchesWeightAcrossTwoThousandSeededPicks()
        {
            var common = CreateRarityCard("common", CardRarity.Common);
            var relic = CreateRarityCard("relic", CardRarity.Relic);
            var catalog = CreateCatalog(common, relic);
            int relicPicks = 0;
            const int picks = 2000;
            for (ulong seed = 0; seed < picks; seed++)
            {
                var roller = new CardOfferRoller(new RunRandom(seed));
                Assert.That(roller.TryRoll(catalog, null, out CardOffer offer), Is.True);
                // Only the first pick is sampled: the second must be the remaining card.
                if (offer.Get(0) == relic) relicPicks++;
            }
            Assert.That((float)relicPicks / picks, Is.InRange(0.08f, 0.18f));
        }

        /// <summary>Mixed-rarity catalogs preserve determinism across both offers in a visit.</summary>
        [Test]
        public void SameSeedProducesSameMixedRarityOffers()
        {
            var catalog = CreateCatalog(CreateRarityCard("common_a", CardRarity.Common),
                CreateRarityCard("rare_a", CardRarity.Rare), CreateRarityCard("relic_a", CardRarity.Relic),
                CreateRarityCard("common_b", CardRarity.Common), CreateRarityCard("rare_b", CardRarity.Rare),
                CreateRarityCard("relic_b", CardRarity.Relic));
            for (ulong seed = 0; seed < 32; seed++)
            {
                var first = new CardOfferRoller(new RunRandom(seed));
                var second = new CardOfferRoller(new RunRandom(seed));
                for (int i = 0; i < first.MaxOffers; i++)
                {
                    Assert.That(first.TryRoll(catalog, null, out CardOffer left), Is.True);
                    Assert.That(second.TryRoll(catalog, null, out CardOffer right), Is.True);
                    Assert.That(left.Count, Is.EqualTo(2));
                    Assert.That(right.Count, Is.EqualTo(left.Count));
                    for (int j = 0; j < left.Count; j++)
                        Assert.That(right.Get(j), Is.SameAs(left.Get(j)));
                }
            }
        }

        /// <summary>Existing configure callers retain Common rarity and default weights; negative weights clamp to zero.</summary>
        [Test]
        public void DefaultRarityAndCatalogWeightClampingMatchContract()
        {
            var card = CreateCard("default");
            var catalog = CreateCatalog(card);
            Assert.That(card.Rarity, Is.EqualTo(CardRarity.Common));
            Assert.That(catalog.GetWeight(CardRarity.Common), Is.EqualTo(10f));
            Assert.That(catalog.GetWeight(CardRarity.Rare), Is.EqualTo(5f));
            Assert.That(catalog.GetWeight(CardRarity.Relic), Is.EqualTo(1.5f));
            catalog.Configure(new[] { card }, -10f, -5f, -1.5f);
            Assert.That(catalog.GetWeight(CardRarity.Common), Is.Zero);
            Assert.That(catalog.GetWeight(CardRarity.Rare), Is.Zero);
            Assert.That(catalog.GetWeight(CardRarity.Relic), Is.Zero);
            var roller = new CardOfferRoller(new RunRandom(7));
            Assert.That(roller.TryRoll(catalog, null, out _), Is.False);
            Assert.That(roller.OffersMade, Is.Zero);
        }

        private CurseBlessingDefinition CreateRarityCard(string id, CardRarity rarity)
        {
            var card = CreateCard(id);
            card.Configure(card.Id, card.NameKey, card.BoonKey, card.CurseKey, card.FlavorKey,
                card.AccentColor, null, rarity);
            return card;
        }

        /// <summary>Matching seeds and calls produce identical offers.</summary>
        [Test]
        public void SameSeedAndCallOrderProduceSameOffers()
        {
            var catalog = CreateCatalog(CreateCard("a"), CreateCard("b"), CreateCard("c"),
                CreateCard("d"), CreateCard("e"), CreateCard("f"));
            for (ulong seed = 0; seed < 32; seed++)
            {
                var first = new CardOfferRoller(new RunRandom(seed));
                var second = new CardOfferRoller(new RunRandom(seed));
                var inventory = new CardInventory(new StatSheet());
                for (int i = 0; i < first.MaxOffers; i++)
                {
                    Assert.That(first.TryRoll(catalog, inventory, out CardOffer left), Is.True);
                    Assert.That(second.TryRoll(catalog, inventory, out CardOffer right), Is.True);
                    Assert.That(left.Count, Is.EqualTo(2));
                    Assert.That(right.Count, Is.EqualTo(left.Count));
                    Assert.That(right.Get(0), Is.SameAs(left.Get(0)));
                    Assert.That(right.Get(1), Is.SameAs(left.Get(1)));
                }
            }
        }

        /// <summary>Nulls, owned identities, duplicate entries and earlier offers are excluded.</summary>
        [Test]
        public void OffersExcludeOwnedAndPreviouslyShownCardsByIdentity()
        {
            var owned = CreateCard("owned");
            var a = CreateCard("a");
            var catalog = CreateCatalog(null, owned, CreateCard("owned"), a, a, CreateCard("a"),
                CreateCard("b"), CreateCard("c"), CreateCard("d"));
            for (ulong seed = 0; seed < 32; seed++)
            {
                var inventory = new CardInventory(new StatSheet());
                inventory.TryAcquire(owned);
                var roller = new CardOfferRoller(new RunRandom(seed));
                var shown = new HashSet<string>();
                for (int i = 0; i < 2; i++)
                {
                    Assert.That(roller.TryRoll(catalog, inventory, out CardOffer offer), Is.True);
                    Assert.That(offer.Count, Is.EqualTo(2));
                    for (int j = 0; j < offer.Count; j++)
                    {
                        Assert.That(inventory.Has(offer.Get(j)), Is.False);
                        Assert.That(shown.Add(offer.Get(j).Id), Is.True);
                    }
                }
                Assert.That(shown.Count, Is.EqualTo(4));
            }
        }

        /// <summary>Two successful offers exhaust the visit even when more candidates remain.</summary>
        [Test]
        public void MaximumTwoOffersPerVisit()
        {
            var roller = new CardOfferRoller(new RunRandom(42));
            Assert.That(roller.MaxOffers, Is.EqualTo(2));
            var catalog = CreateCatalog(CreateCard("a"), CreateCard("b"), CreateCard("c"),
                CreateCard("d"), CreateCard("e"));
            Assert.That(roller.OffersMade, Is.Zero);
            Assert.That(roller.CanOffer, Is.True);
            Assert.That(roller.TryRoll(catalog, null, out _), Is.True);
            Assert.That(roller.OffersMade, Is.EqualTo(1));
            Assert.That(roller.CanOffer, Is.True);
            Assert.That(roller.TryRoll(catalog, null, out _), Is.True);
            Assert.That(roller.OffersMade, Is.EqualTo(2));
            Assert.That(roller.CanOffer, Is.False);
            Assert.That(roller.TryRoll(catalog, null, out CardOffer rejected), Is.False);
            Assert.That(rejected.Count, Is.Zero);
            Assert.That(roller.OffersMade, Is.EqualTo(2));
        }

        /// <summary>The configured cap supports three distinct two-card offers.</summary>
        [Test]
        public void ConfigureVisitThreeAllowsThreeOffers()
        {
            var roller = new CardOfferRoller(new RunRandom(42));
            roller.ConfigureVisit(3);
            var catalog = CreateCatalog(CreateCard("a"), CreateCard("b"), CreateCard("c"),
                CreateCard("d"), CreateCard("e"), CreateCard("f"), CreateCard("g"));
            var shown = new HashSet<string>();
            Assert.That(roller.MaxOffers, Is.EqualTo(3));
            for (int i = 0; i < roller.MaxOffers; i++)
            {
                Assert.That(roller.TryRoll(catalog, null, out CardOffer offer), Is.True);
                Assert.That(offer.Count, Is.EqualTo(2));
                for (int j = 0; j < offer.Count; j++) Assert.That(shown.Add(offer.Get(j).Id), Is.True);
            }
            Assert.That(shown.Count, Is.EqualTo(6));
            Assert.That(roller.CanOffer, Is.False);
            Assert.That(roller.TryRoll(catalog, null, out _), Is.False);
        }

        /// <summary>Twelve offers retain twenty-four distinct cards and repeated configuration preserves progress.</summary>
        [Test]
        public void ConfigureVisitTwelveAllowsTwelveDistinctOffers()
        {
            var cards = new CurseBlessingDefinition[CardOfferRoller.MaxOffersCap * 2];
            for (int i = 0; i < cards.Length; i++) cards[i] = CreateCard("arena_" + i);
            var catalog = CreateCatalog(cards);
            var roller = new CardOfferRoller(new RunRandom(42));
            var shown = new HashSet<string>();
            for (int i = 0; i < CardOfferRoller.MaxOffersCap; i++)
            {
                roller.ConfigureVisit(CardOfferRoller.MaxOffersCap);
                Assert.That(roller.TryRoll(catalog, null, out CardOffer offer), Is.True);
                Assert.That(offer.Count, Is.EqualTo(2));
                for (int j = 0; j < offer.Count; j++) Assert.That(shown.Add(offer.Get(j).Id), Is.True);
            }
            Assert.That(shown.Count, Is.EqualTo(cards.Length));
            Assert.That(roller.TryRoll(catalog, null, out _), Is.False);
        }

        /// <summary>Visit configuration clamps both ends without resetting existing offers.</summary>
        [Test]
        public void ConfigureVisitClampsToSupportedRange()
        {
            var roller = new CardOfferRoller(new RunRandom(42));
            Assert.That(CardOfferRoller.MaxOffersCap, Is.EqualTo(12));
            roller.ConfigureVisit(int.MaxValue);
            Assert.That(roller.MaxOffers, Is.EqualTo(12));
            var catalog = CreateCatalog(CreateCard("a"), CreateCard("b"));
            Assert.That(roller.TryRoll(catalog, null, out _), Is.True);
            roller.ConfigureVisit(-1);
            Assert.That(roller.MaxOffers, Is.Zero);
            Assert.That(roller.CanOffer, Is.False);
            Assert.That(roller.TryRoll(catalog, null, out _), Is.False);
            roller.ConfigureVisit(3);
            Assert.That(roller.OffersMade, Is.EqualTo(1));
            Assert.That(roller.TryRoll(catalog, null, out _), Is.False);
        }

        /// <summary>Tower offers share seen identities with Araf while preserving its full budget, even after it is exhausted.</summary>
        [Test]
        public void TowerAndArafShareSeenCardsWithoutSharingVisitBudget()
        {
            var owned = CreateCard("owned");
            var cards = new CurseBlessingDefinition[15];
            cards[0] = owned;
            cards[1] = CreateCard("owned");
            for (int i = 2; i < cards.Length; i++) cards[i] = CreateCard("mixed_" + i);
            var catalog = CreateCatalog(cards);
            var inventory = new CardInventory(new StatSheet());
            Assert.That(inventory.TryAcquire(owned), Is.True);
            var roller = new CardOfferRoller(new RunRandom(42));
            var rarity = CardRarityMultipliers.One;
            var shown = new HashSet<string>();
            roller.ConfigureVisit(3);
            for (int i = 0; i < 7; i++)
            {
                bool tower = i == 0 || i > 3;
                bool success = tower
                    ? roller.TryRollTower(catalog, inventory, in rarity, out CardOffer offer)
                    : roller.TryRoll(catalog, inventory, in rarity, out offer);
                Assert.That(success, Is.True);
                Assert.That(offer.Count, Is.EqualTo(i == 6 ? 1 : 2));
                for (int j = 0; j < offer.Count; j++)
                {
                    Assert.That(inventory.Has(offer.Get(j)), Is.False);
                    Assert.That(shown.Add(offer.Get(j).Id), Is.True);
                }
                Assert.That(roller.OffersMade, Is.EqualTo(System.Math.Min(i, 3)));
                Assert.That(roller.CanOffer, Is.EqualTo(i < 3));
            }
            Assert.That(shown.Count, Is.EqualTo(13));
            Assert.That(roller.TryRollTower(catalog, inventory, in rarity, out CardOffer exhausted), Is.False);
            Assert.That(exhausted.Count, Is.Zero);
        }

        /// <summary>A zero Araf budget cannot block Tower, and empty or null catalogs leave its counter unchanged.</summary>
        [Test]
        public void TowerIgnoresDisabledBudgetAndRejectsEmptyCatalogs()
        {
            var roller = new CardOfferRoller(new RunRandom(7));
            roller.ConfigureVisit(0);
            var rarity = CardRarityMultipliers.One;
            Assert.That(roller.TryRollTower(null, null, in rarity, out CardOffer offer), Is.False);
            Assert.That(offer.Count, Is.Zero);
            Assert.That(roller.TryRollTower(CreateCatalog(), null, in rarity, out offer), Is.False);
            Assert.That(offer.Count, Is.Zero);
            var card = CreateCard("only");
            var catalog = CreateCatalog(null, card, card, CreateCard("only"));
            Assert.That(roller.TryRollTower(catalog, null, in rarity, out offer), Is.True);
            Assert.That(offer.Count, Is.EqualTo(1));
            Assert.That(offer.Get(0), Is.SameAs(card));
            Assert.That(roller.TryRollTower(catalog, null, in rarity, out offer), Is.False);
            Assert.That(offer.Count, Is.Zero);
            Assert.That(roller.OffersMade, Is.Zero);
            Assert.That(roller.CanOffer, Is.False);
        }

        /// <summary>Tower uses default rarity weights for each pick when the requested tier is exhausted.</summary>
        [Test]
        public void TowerUsesRarityFallbackAndDeterministicPicks()
        {
            var common = CreateRarityCard("common", CardRarity.Common);
            var catalog = CreateCatalog(common, CreateRarityCard("rare", CardRarity.Rare),
                CreateRarityCard("relic", CardRarity.Relic));
            var rarity = new CardRarityMultipliers(1f, 0f, 0f);
            var first = new CardOfferRoller(new RunRandom(7));
            var second = new CardOfferRoller(new RunRandom(7));
            for (int i = 0; i < 2; i++)
            {
                Assert.That(first.TryRollTower(catalog, null, in rarity, out CardOffer left), Is.True);
                Assert.That(second.TryRollTower(catalog, null, in rarity, out CardOffer right), Is.True);
                Assert.That(left.Count, Is.EqualTo(i == 0 ? 2 : 1));
                if (i == 0) Assert.That(left.Get(0), Is.SameAs(common));
                Assert.That(left.Get(left.Count - 1).Rarity, Is.Not.EqualTo(CardRarity.Common));
                Assert.That(right.Count, Is.EqualTo(left.Count));
                for (int j = 0; j < left.Count; j++) Assert.That(right.Get(j), Is.SameAs(left.Get(j)));
            }
            Assert.That(first.OffersMade, Is.Zero);
        }

        /// <summary>Mixed rolls safely fill all twenty-four seen slots and reject subsequent offers without overflowing.</summary>
        [TestCase(24)]
        [TestCase(25)]
        public void TowerAndArafCannotOverflowSeenBuffer(int cardCount)
        {
            var cards = new CurseBlessingDefinition[cardCount];
            for (int i = 0; i < cards.Length; i++) cards[i] = CreateCard("capacity_" + i);
            var catalog = CreateCatalog(cards);
            var roller = new CardOfferRoller(new RunRandom(42));
            roller.ConfigureVisit(3);
            var rarity = CardRarityMultipliers.One;
            var shown = new HashSet<string>();
            for (int i = 0; i < 12; i++)
            {
                bool success = i < 3
                    ? roller.TryRoll(catalog, null, in rarity, out CardOffer offer)
                    : roller.TryRollTower(catalog, null, in rarity, out offer);
                Assert.That(success, Is.True);
                Assert.That(offer.Count, Is.EqualTo(2));
                for (int j = 0; j < offer.Count; j++) Assert.That(shown.Add(offer.Get(j).Id), Is.True);
            }
            Assert.That(shown.Count, Is.EqualTo(24));
            Assert.That(roller.OffersMade, Is.EqualTo(3));
            Assert.That(roller.TryRollTower(catalog, null, in rarity, out CardOffer exhausted), Is.False);
            Assert.That(exhausted.Count, Is.Zero);
            roller.ConfigureVisit(12);
            Assert.That(roller.TryRoll(catalog, null, out exhausted), Is.False);
            Assert.That(exhausted.Count, Is.Zero);
            Assert.That(roller.OffersMade, Is.EqualTo(3));
        }

        /// <summary>A final free seen slot accepts a one-card offer even if more candidates exist.</summary>
        [Test]
        public void TowerUsesLastSeenSlotWithoutOverflow()
        {
            var cards = new CurseBlessingDefinition[23];
            for (int i = 0; i < cards.Length; i++) cards[i] = CreateCard("odd_" + i);
            var roller = new CardOfferRoller(new RunRandom(42));
            var catalog = CreateCatalog(cards);
            var rarity = CardRarityMultipliers.One;
            for (int i = 0; i < 12; i++)
                Assert.That(roller.TryRollTower(catalog, null, in rarity, out _), Is.True);
            var extra = CreateCatalog(CreateCard("extra_a"), CreateCard("extra_b"));
            Assert.That(roller.TryRollTower(extra, null, in rarity, out CardOffer offer), Is.True);
            Assert.That(offer.Count, Is.EqualTo(1));
            Assert.That(roller.TryRollTower(extra, null, in rarity, out _), Is.False);
            Assert.That(roller.OffersMade, Is.Zero);
        }

        /// <summary>Common-only weights exclude rare and relic cards while eligible commons remain.</summary>
        [Test]
        public void CommonOnlyMultipliersOfferOnlyCommonsWhenAvailable()
        {
            var catalog = CreateCatalog(CreateRarityCard("a", CardRarity.Common),
                CreateRarityCard("b", CardRarity.Common), CreateRarityCard("c", CardRarity.Common),
                CreateRarityCard("d", CardRarity.Common), CreateRarityCard("rare", CardRarity.Rare),
                CreateRarityCard("relic", CardRarity.Relic));
            var rarity = new CardRarityMultipliers(1f, 0f, 0f);
            for (ulong seed = 0; seed < 64; seed++)
            {
                var roller = new CardOfferRoller(new RunRandom(seed));
                for (int i = 0; i < roller.MaxOffers; i++)
                {
                    Assert.That(roller.TryRoll(catalog, null, in rarity, out CardOffer offer), Is.True);
                    Assert.That(offer.Count, Is.EqualTo(2));
                    for (int j = 0; j < offer.Count; j++)
                        Assert.That(offer.Get(j).Rarity, Is.EqualTo(CardRarity.Common));
                }
            }
        }

        /// <summary>Each pick retries default weights as soon as the common tier is exhausted.</summary>
        [Test]
        public void CommonOnlyMultipliersFallBackForSecondPickAndLaterOffers()
        {
            var common = CreateRarityCard("common", CardRarity.Common);
            var catalog = CreateCatalog(common, CreateRarityCard("rare_a", CardRarity.Rare),
                CreateRarityCard("rare_b", CardRarity.Rare), CreateRarityCard("relic", CardRarity.Relic));
            var rarity = new CardRarityMultipliers(1f, 0f, 0f);
            var roller = new CardOfferRoller(new RunRandom(7));
            Assert.That(roller.TryRoll(catalog, null, in rarity, out CardOffer first), Is.True);
            Assert.That(first.Get(0), Is.SameAs(common));
            Assert.That(first.Count, Is.EqualTo(2));
            Assert.That(first.Get(1).Rarity, Is.Not.EqualTo(CardRarity.Common));
            Assert.That(roller.TryRoll(catalog, null, in rarity, out CardOffer second), Is.True);
            Assert.That(second.Count, Is.EqualTo(2));
            Assert.That(second.Get(0).Rarity, Is.Not.EqualTo(CardRarity.Common));
            Assert.That(second.Get(1).Rarity, Is.Not.EqualTo(CardRarity.Common));
        }

        /// <summary>Configured three-offer visits remain deterministic through weighted and fallback picks.</summary>
        [Test]
        public void SameSeedAndSealMultipliersProduceSameThreeOffers()
        {
            var catalog = CreateCatalog(CreateRarityCard("a", CardRarity.Common),
                CreateRarityCard("b", CardRarity.Common), CreateRarityCard("c", CardRarity.Rare),
                CreateRarityCard("d", CardRarity.Rare), CreateRarityCard("e", CardRarity.Relic),
                CreateRarityCard("f", CardRarity.Relic));
            var rarities = new[] { new CardRarityMultipliers(1f, 0f, 0f),
                new CardRarityMultipliers(1f, 1f, 0f), new CardRarityMultipliers(0.5f, 1.5f, 1f) };
            for (ulong seed = 0; seed < 32; seed++)
            {
                var first = new CardOfferRoller(new RunRandom(seed));
                var second = new CardOfferRoller(new RunRandom(seed));
                first.ConfigureVisit(3);
                second.ConfigureVisit(3);
                for (int i = 0; i < first.MaxOffers; i++)
                {
                    Assert.That(first.TryRoll(catalog, null, in rarities[i], out CardOffer left), Is.True);
                    Assert.That(second.TryRoll(catalog, null, in rarities[i], out CardOffer right), Is.True);
                    Assert.That(right.Count, Is.EqualTo(left.Count));
                    for (int j = 0; j < left.Count; j++) Assert.That(right.Get(j), Is.SameAs(left.Get(j)));
                }
            }
        }

        /// <summary>Negative multipliers and unknown tiers are disabled; neutral multipliers preserve all tiers.</summary>
        [Test]
        public void RarityMultipliersClampNegativeAndUnknownTiers()
        {
            var rarity = new CardRarityMultipliers(-1f, -2f, -3f);
            Assert.That(rarity.Get(CardRarity.Common), Is.Zero);
            Assert.That(rarity.Get(CardRarity.Rare), Is.Zero);
            Assert.That(rarity.Get(CardRarity.Relic), Is.Zero);
            Assert.That(rarity.Get((CardRarity)99), Is.Zero);
            Assert.That(CardRarityMultipliers.One.Get(CardRarity.Common), Is.EqualTo(1f));
            Assert.That(CardRarityMultipliers.One.Get(CardRarity.Rare), Is.EqualTo(1f));
            Assert.That(CardRarityMultipliers.One.Get(CardRarity.Relic), Is.EqualTo(1f));
        }

        /// <summary>A lone eligible card is a valid offer and cannot appear again after refusal.</summary>
        [Test]
        public void SingleCandidateProducesOneCardOffer()
        {
            var card = CreateCard("only");
            var catalog = CreateCatalog(null, card, card);
            var roller = new CardOfferRoller(new RunRandom(1));
            Assert.That(roller.TryRoll(catalog, null, out CardOffer offer), Is.True);
            Assert.That(offer.Count, Is.EqualTo(1));
            Assert.That(offer.Get(0), Is.SameAs(card));
            Assert.That(roller.OffersMade, Is.EqualTo(1));
            Assert.That(roller.TryRoll(catalog, null, out offer), Is.False);
            Assert.That(offer.Count, Is.Zero);
            Assert.That(roller.OffersMade, Is.EqualTo(1));
        }

        /// <summary>Invalid or exhausted catalogs do not consume an offer or advance the RNG.</summary>
        [Test]
        public void ZeroCandidatesAndNullCatalogDoNotConsumeOffer()
        {
            var roller = new CardOfferRoller(new RunRandom(7));
            var inventory = new CardInventory(new StatSheet());
            var owned = CreateCard("owned");
            inventory.TryAcquire(owned);
            Assert.That(roller.TryRoll(null, inventory, out CardOffer offer), Is.False);
            Assert.That(offer.Count, Is.Zero);
            Assert.That(roller.TryRoll(CreateCatalog(), inventory, out offer), Is.False);
            Assert.That(roller.TryRoll(CreateCatalog(null, owned), inventory, out offer), Is.False);
            Assert.That(roller.OffersMade, Is.Zero);
            Assert.That(roller.CanOffer, Is.True);
            var catalog = CreateCatalog(CreateCard("a"), CreateCard("b"), CreateCard("c"));
            var fresh = new CardOfferRoller(new RunRandom(7));
            Assert.That(roller.TryRoll(catalog, inventory, out offer), Is.True);
            Assert.That(fresh.TryRoll(catalog, inventory, out CardOffer expected), Is.True);
            Assert.That(offer.Get(0), Is.SameAs(expected.Get(0)));
            Assert.That(offer.Get(1), Is.SameAs(expected.Get(1)));
        }

        /// <summary>Offer slots compact nulls and containment requires the actual offered definition.</summary>
        [Test]
        public void OfferCompactsNullEntriesAndChecksExactMembership()
        {
            var card = CreateCard("card");
            var duplicate = CreateCard("card");
            CardOffer empty = default;
            Assert.That(empty.Count, Is.Zero);
            Assert.That(empty.Contains(null), Is.False);
            var offer = new CardOffer(null, card);
            Assert.That(offer.Count, Is.EqualTo(1));
            Assert.That(offer.Get(0), Is.SameAs(card));
            Assert.That(offer.Contains(card), Is.True);
            Assert.That(offer.Contains(duplicate), Is.False);
            Assert.That(offer.Contains(null), Is.False);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => offer.Get(1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => offer.Get(-1));
        }
    }
}
