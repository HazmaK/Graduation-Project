using NUnit.Framework;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Stats;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    public sealed class Step5CardArchetypeAndEconomyTests : CardTestFixture
    {
        private CurseBlessingDefinition SetCard(string id, CardArchetype archetype,
            CardRarity rarity = CardRarity.Common)
        {
            var card = CreateCard(id);
            card.Configure(id, null, null, null, null, Color.white, null, rarity, archetype: archetype);
            return card;
        }

        [TestCase(CardArchetype.Executioner)]
        [TestCase(CardArchetype.Verdict)]
        [TestCase(CardArchetype.Tempest)]
        [TestCase(CardArchetype.BloodOath)]
        public void SetBonusesStackAndUnwindOnSacrifice(CardArchetype archetype)
        {
            var sheet = new StatSheet();
            var inventory = new CardInventory(sheet);
            int notifications = 0;
            sheet.OnChanged += () => notifications++;

            Assert.That(inventory.TryAcquire(SetCard("a", archetype)), Is.True);
            CheckTier(1, 0);
            Assert.That(inventory.TryAcquire(SetCard("b", archetype)), Is.True);
            CheckTier(2, 2);
            Assert.That(inventory.TryAcquire(SetCard("c", archetype)), Is.True);
            CheckTier(3, 3);
            Assert.That(inventory.TrySacrificeCard(1, out var removed), Is.True);
            Assert.That(removed.Id, Is.EqualTo("b"));
            CheckTier(2, 2);
            Assert.That(inventory.TrySacrificeCard(0, out _), Is.True);
            CheckTier(1, 0);
            Assert.That(notifications, Is.EqualTo(4));

            void CheckTier(int count, int tier)
            {
                Assert.That(inventory.GetArchetypeCount(archetype), Is.EqualTo(count));
                Assert.That(inventory.GetActiveSetTier(archetype), Is.EqualTo(tier));
                Assert.That(sheet.Count, Is.EqualTo(tier == 3 ? 4 : tier == 2 ? 2 : 0));
                bool pair = tier >= 2;
                bool triple = tier == 3;
                switch (archetype)
                {
                    case CardArchetype.Executioner:
                        CheckStat(StatId.MeleeDamage, triple ? 135f : pair ? 115f : 100f);
                        CheckStat(StatId.HarvestHeal, pair ? 110f : 100f);
                        CheckStat(StatId.OverhealCap, triple ? 130f : 100f);
                        break;
                    case CardArchetype.Verdict:
                        CheckStat(StatId.DamageTaken, pair ? 90f : 100f);
                        CheckStat(StatId.DamageDealt, triple ? 125f : pair ? 110f : 100f);
                        CheckStat(StatId.DashRechargeTime, triple ? 85f : 100f);
                        break;
                    case CardArchetype.Tempest:
                        CheckStat(StatId.FireRate, triple ? 127f : pair ? 112f : 100f);
                        CheckStat(StatId.MoveSpeed, pair ? 108f : 100f);
                        CheckStat(StatId.AmmoPickupAmount, triple ? 125f : 100f);
                        break;
                    case CardArchetype.BloodOath:
                        CheckStat(StatId.OverhealCap, pair ? 125f : 100f);
                        CheckStat(StatId.HealReceived, pair ? 115f : 100f);
                        CheckStat(StatId.DamageDealt, triple ? 120f : 100f);
                        CheckStat(StatId.OrbDropChance, triple ? 130f : 100f);
                        break;
                }
            }

            void CheckStat(StatId stat, float expected)
                => Assert.That(sheet.Evaluate(stat, 100f), Is.EqualTo(expected).Within(0.001f), stat.ToString());
        }

        [Test]
        public void SetBonusesUseFlatAdditiveAndMultiplicativeOperations()
        {
            var sheet = new StatSheet();
            var inventory = new CardInventory(sheet);
            Assert.That(inventory.TryAcquire(CreateCard("first",
                new StatModifier(StatId.MeleeDamage, StatOp.AddPercent, 0.10f),
                new StatModifier(StatId.HarvestHeal, StatOp.AddPercent, 0.20f),
                new StatModifier(StatId.OverhealCap, StatOp.AddPercent, 0.10f))), Is.True);
            Assert.That(inventory.TryAcquire(CreateCard("second")), Is.True);
            Assert.That(inventory.TryAcquire(CreateCard("third")), Is.True);
            Assert.That(sheet.Evaluate(StatId.MeleeDamage, 50f), Is.EqualTo(72.5f).Within(0.001f));
            Assert.That(sheet.Evaluate(StatId.HarvestHeal, 50f), Is.EqualTo(66f).Within(0.001f));
            Assert.That(sheet.Evaluate(StatId.OverhealCap, 50f), Is.EqualTo(88f).Within(0.001f));
        }

        [Test]
        public void ClearRemovesAllSetsAndPreservesUnrelatedSources()
        {
            var sheet = new StatSheet();
            sheet.Add(100, new StatModifier(StatId.MoveSpeed, StatOp.AddFlat, 5f));
            var inventory = new CardInventory(sheet);
            for (int i = 0; i < CardSetBonusCatalog.Count; i++)
            {
                Assert.That(inventory.TryAcquire(SetCard("a" + i, (CardArchetype)i)), Is.True);
                Assert.That(inventory.TryAcquire(SetCard("b" + i, (CardArchetype)i)), Is.True);
            }
            Assert.That(sheet.Count, Is.EqualTo(9));
            inventory.DevClearAll();
            Assert.That(sheet.Count, Is.EqualTo(1));
            Assert.That(sheet.Evaluate(StatId.MoveSpeed, 100f), Is.EqualTo(105f));
            for (int i = 0; i < CardSetBonusCatalog.Count; i++)
                Assert.That(inventory.GetArchetypeCount((CardArchetype)i), Is.Zero);
        }

        [Test]
        public void TierNeedsRoomForBothModifiersBeforeAcquisition()
        {
            var sheet = new StatSheet();
            var inventory = new CardInventory(sheet);
            Assert.That(inventory.TryAcquire(CreateCard("first")), Is.True);
            for (int i = 0; i < StatSheet.MaxModifiers - 1; i++)
                sheet.Add(100, new StatModifier(StatId.MoveSpeed, StatOp.AddFlat, 1f));
            Assert.That(inventory.TryAcquire(CreateCard("second")), Is.False);
            Assert.That(inventory.GetArchetypeCount(CardArchetype.Executioner), Is.EqualTo(1));
            Assert.That(sheet.Count, Is.EqualTo(StatSheet.MaxModifiers - 1));
        }

        [TestCase(CardRarity.Rare)]
        [TestCase(CardRarity.Relic)]
        public void ThirdOfferGuaranteesRareOrBetterThenResets(CardRarity rarity)
        {
            var cards = new CurseBlessingDefinition[10];
            for (int i = 0; i < 8; i++) cards[i] = CreateCard("common" + i);
            cards[8] = SetCard("highA", CardArchetype.Verdict, rarity);
            cards[9] = SetCard("highB", CardArchetype.Tempest, rarity);
            var catalog = CreateCatalog(cards);
            var roller = new CardOfferRoller(new RunRandom(42));
            roller.ConfigureVisit(4);
            var commonOnly = new CardRarityMultipliers(1f, 0f, 0f);
            for (int draw = 1; draw <= 4; draw++)
            {
                Assert.That(roller.TryRoll(catalog, null, in commonOnly, out var offer), Is.True);
                Assert.That(offer.Count, Is.EqualTo(2));
                Assert.That(offer.Get(0).Rarity, Is.EqualTo(draw == 3 ? rarity : CardRarity.Common));
                Assert.That(offer.Get(1).Rarity, Is.EqualTo(CardRarity.Common));
            }
        }

        [Test]
        public void SynergyIncreasesFirstPickFrequencyMostAtTwoOwned()
        {
            var catalog = CreateCatalog(SetCard("match", CardArchetype.Verdict),
                SetCard("other", CardArchetype.Tempest));
            var inventory = new CardInventory(new StatSheet());
            int baseline = CountMatches();
            Assert.That(inventory.TryAcquire(SetCard("one", CardArchetype.Verdict)), Is.True);
            int one = CountMatches();
            Assert.That(inventory.TryAcquire(SetCard("two", CardArchetype.Verdict)), Is.True);
            int two = CountMatches();
            Assert.That(inventory.TryAcquire(SetCard("three", CardArchetype.Verdict)), Is.True);
            int three = CountMatches();
            Assert.That(two, Is.GreaterThan(one));
            Assert.That(one, Is.GreaterThan(three));
            Assert.That(three, Is.GreaterThan(baseline));

            int CountMatches()
            {
                int matches = 0;
                for (ulong seed = 0; seed < 1024; seed++)
                {
                    var roller = new CardOfferRoller(new RunRandom(seed));
                    if (!roller.TryRoll(catalog, inventory, out var offer)) Assert.Fail("Expected an offer.");
                    if (offer.Get(0).Archetype == CardArchetype.Verdict) matches++;
                }
                return matches;
            }
        }

        [Test]
        public void EachRunHasOneRefusal()
        {
            var run = new RunState(42);
            Assert.That(run.RefusesRemaining, Is.EqualTo(1));
            Assert.That(run.CanRefuseCardOffer, Is.True);
            Assert.That(run.TryConsumeRefuse(), Is.True);
            Assert.That(run.CanRefuseCardOffer, Is.False);
            Assert.That(run.TryConsumeRefuse(), Is.False);
            Assert.That(run.RefusesRemaining, Is.Zero);
            Assert.That(new RunState(43).RefusesRemaining, Is.EqualTo(1));
        }

        [Test]
        public void EachRunHasOneBaseRerollAndRequiresRerollHandler()
        {
            var run = new RunState(42);
            Assert.That(run.RerollsRemaining, Is.EqualTo(RunState.DefaultRerollsPerRun));
            RunEvents.SetCurrentRun(run);
            var offer = new CardOffer(CreateCard("first"), CreateCard("second"));
            RunEvents.RaiseCardOfferOpened(offer);
            Assert.That(RunEvents.CanRerollCurrentOffer, Is.False);
            RunEvents.CancelCardOffer();

            var replacement = new CardOffer(CreateCard("third"), CreateCard("fourth"));
            RunEvents.RaiseCardOfferOpened(offer, (out CardOffer next) => { next = replacement; return true; });
            Assert.That(RunEvents.CanRerollCurrentOffer, Is.True);
            Assert.That(RunEvents.TryRerollCurrentOffer(), Is.True);
            Assert.That(run.RerollsRemaining, Is.Zero);
            Assert.That(RunEvents.CanRerollCurrentOffer, Is.False);
            Assert.That(RunEvents.TryRerollCurrentOffer(), Is.False);
            RunEvents.CancelCardOffer();
        }

        [Test]
        public void NullResolutionSpendsRefusalAndStillClosesWhenExhausted()
        {
            var run = new RunState(42);
            RunEvents.SetCurrentRun(run);
            RunEvents.ResolveCardOffer(null);
            Assert.That(run.RefusesRemaining, Is.EqualTo(1));
            var offer = new CardOffer(CreateCard("offered"), null);
            for (int i = 0; i < 2; i++)
            {
                RunEvents.RaiseCardOfferOpened(offer);
                RunEvents.ResolveCardOffer(null);
                Assert.That(run.RefusesRemaining, Is.Zero);
                Assert.That(RunEvents.IsCardOfferOpen, Is.False);
                Assert.That(run.Cards.Count, Is.Zero);
            }
        }
    }
}
