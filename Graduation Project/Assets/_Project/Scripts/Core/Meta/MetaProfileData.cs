using System;
using RetroFPS.Stats;
using UnityEngine;

namespace RetroFPS.Meta
{
    /// <summary>Serializable permanent progression with allocation-free gameplay queries.</summary>
    [Serializable]
    public sealed class MetaProfileData : ISerializationCallbackReceiver
    {
        public const int CurrentSchemaVersion = 2;
        public const int MetaSourceId = 2000;
        public const int BaseRerollsPerRun = 1;

        [SerializeField] private int schemaVersion = CurrentSchemaVersion;
        [SerializeField] private bool hasProfileSave;
        [SerializeField] private bool tutorialPrompted;
        [SerializeField] private bool tutorialCompleted;
        [SerializeField] private int seenTutorialHintsMask;
        [SerializeField] private int soulShards;
        [SerializeField] private int totalSoulShardsEarned;
        [SerializeField] private int totalRuns;
        [SerializeField] private int nextTowerOath;

        /// <summary>Advance on a fresh Tower start, including restarts that do not finish a run.</summary>
        public int TakeTowerOath(int count)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            int current = Math.Max(0, nextTowerOath) % count;
            nextTowerOath = (current + 1) % count;
            return current;
        }
        [SerializeField] private int totalVictories;
        [SerializeField] private int[] upgradeLevels = new int[MetaUpgradeIds.Count];
        [SerializeField] private string[] unlockedCardIds = Array.Empty<string>();
        [SerializeField] private string[] discoveredCardIds = Array.Empty<string>();
        [SerializeField] private int[] unlockedRunes = Array.Empty<int>();
        [SerializeField] private int[] equippedRunes = new int[WeaponRuneCatalog.WeaponSlotCount];
        [SerializeField] private int[] completedBounties = Array.Empty<int>();

        // Defer array growth until validation/serialization so purchases and completions allocate nothing.
        [NonSerialized] private int pendingCardUnlocks;
        [NonSerialized] private int pendingRuneUnlocks;
        [NonSerialized] private int pendingBounties;

        /// <summary>Currency available for purchases.</summary>
        public int SoulShards => soulShards;
        /// <summary>Lifetime currency earned, unaffected by purchases.</summary>
        public int TotalSoulShardsEarned => totalSoulShardsEarned;
        /// <summary>Number of completed runs.</summary>
        public int TotalRuns => totalRuns;
        /// <summary>Number of victorious runs.</summary>
        public int TotalVictories => totalVictories;

        /// <summary>Card rerolls granted at the start of each run.</summary>
        public int RerollsPerRun => BaseRerollsPerRun + (GetLevel(MetaUpgradeId.FateDice) >= 3 ? 2 : GetLevel(MetaUpgradeId.FateDice) >= 1 ? 1 : 0);
        /// <summary>Number of cards presented in each offer.</summary>
        public int CardChoiceCount => GetLevel(MetaUpgradeId.FateDice) >= 2 ? 3 : 2;
        /// <summary>Additive percentage adjustment to dash recharge time.</summary>
        public float DashRechargePercentModifier => GetLevel(MetaUpgradeId.WindStep) >= 1 ? -0.12f : 0f;
        /// <summary>Whether a successful parry refunds a dash.</summary>
        public bool ParryRefundsDash => GetLevel(MetaUpgradeId.WindStep) >= 2;
        /// <summary>Extra Will capacity from Wind Step mastery.</summary>
        public int MaxEnergyBonus => GetLevel(MetaUpgradeId.WindStep) >= 3 ? 1 : 0;
        /// <summary>Flat reduction to the Araf wound penalty.</summary>
        public float ArafWoundReduction => GetLevel(MetaUpgradeId.ArafResilience) >= 3 ? 10f : GetLevel(MetaUpgradeId.ArafResilience) >= 1 ? 5f : 0f;
        /// <summary>Health restored by breaking an Araf seal.</summary>
        public float ArafSealHealAmount => GetLevel(MetaUpgradeId.ArafResilience) >= 2 ? 15f : 0f;
        /// <summary>Extra overheal awarded by a successful parry.</summary>
        public float ParryOverhealBonus => GetLevel(MetaUpgradeId.KeenVerdict) >= 1 ? 4f : 0f;
        /// <summary>Additional seconds in the active parry window.</summary>
        public float ParryActiveWindowBonus => GetLevel(MetaUpgradeId.KeenVerdict) >= 2 ? 0.02f : 0f;
        /// <summary>Additive reflected damage bonus as a fraction.</summary>
        public float ReflectedDamageBonus => GetLevel(MetaUpgradeId.KeenVerdict) >= 3 ? 0.50f : 0f;
        /// <summary>Flat bonus to maximum health.</summary>
        public float MaxHealthFlatBonus => GetLevel(MetaUpgradeId.BloodVein) >= 3 ? 20f : GetLevel(MetaUpgradeId.BloodVein) >= 1 ? 10f : 0f;
        /// <summary>Multiplier applied to overheal decay.</summary>
        public float OverhealDecayMultiplier => GetLevel(MetaUpgradeId.BloodVein) >= 2 ? 0.75f : 1f;

        /// <summary>Repairs deserialized storage, retaining known upgrades and clamping invalid values.</summary>
        public void EnsureValid()
        {
            seenTutorialHintsMask &= Tutorial.TutorialHintCatalog.AllValidMask;
            if (tutorialCompleted) tutorialPrompted = true;
            if (schemaVersion != CurrentSchemaVersion) schemaVersion = CurrentSchemaVersion;
            soulShards = Math.Max(0, soulShards);
            totalSoulShardsEarned = Math.Max(0, totalSoulShardsEarned);
            totalRuns = Math.Max(0, totalRuns);
            totalVictories = Math.Max(0, totalVictories);
            if (upgradeLevels == null || upgradeLevels.Length != MetaUpgradeIds.Count)
            {
                int[] repaired = new int[MetaUpgradeIds.Count];
                if (upgradeLevels != null)
                    Array.Copy(upgradeLevels, repaired, Math.Min(upgradeLevels.Length, repaired.Length));
                upgradeLevels = repaired;
            }
            for (int i = 0; i < upgradeLevels.Length; i++)
                upgradeLevels[i] = Mathf.Clamp(upgradeLevels[i], 0, MetaUpgradeCatalog.MaxUpgradeLevel);

            RepairCardUnlocks();
            RepairDiscoveredCards();
            RepairIds(ref unlockedRunes, ref pendingRuneUnlocks, true);
            RepairIds(ref completedBounties, ref pendingBounties, false);
            if (equippedRunes == null || equippedRunes.Length != WeaponRuneCatalog.WeaponSlotCount)
                Array.Resize(ref equippedRunes, WeaponRuneCatalog.WeaponSlotCount);
            for (int i = 0; i < equippedRunes.Length; i++)
            {
                WeaponRuneId rune = (WeaponRuneId)equippedRunes[i];
                if (WeaponRuneCatalog.GetWeaponSlotIndex(rune) != i || !IsRuneUnlocked(rune))
                    equippedRunes[i] = (int)WeaponRuneId.None;
            }
        }

        /// <summary>Whether this profile represents an existing player save.</summary>
        public bool HasProfileSave => hasProfileSave || totalRuns > 0 || totalSoulShardsEarned > 0
            || DiscoveredCardCount > 0 || tutorialPrompted || tutorialCompleted;
        /// <summary>Whether the tutorial invitation has been shown.</summary>
        public bool TutorialPrompted => tutorialPrompted;
        /// <summary>Whether the player finished training.</summary>
        public bool TutorialCompleted => tutorialCompleted;
        /// <summary>Discovery hints already shown on this profile.</summary>
        public int SeenTutorialHintsMask => seenTutorialHintsMask;

        /// <summary>Marks this profile as an active save slot.</summary>
        public bool MarkSaveStarted()
        {
            if (hasProfileSave) return false;
            hasProfileSave = true;
            return true;
        }

        /// <summary>Records the first invitation.</summary>
        public bool MarkTutorialPrompted()
        {
            if (tutorialPrompted) return false;
            tutorialPrompted = true;
            return true;
        }

        /// <summary>Records completion and suppresses future invitations.</summary>
        public bool MarkTutorialCompleted()
        {
            if (tutorialCompleted && tutorialPrompted) return false;
            tutorialCompleted = tutorialPrompted = true;
            return true;
        }

        /// <summary>Checks whether a known hint has already appeared.</summary>
        public bool HasSeenTutorialHint(Tutorial.TutorialHintId id) =>
            (seenTutorialHintsMask & Tutorial.TutorialHintCatalog.GetBit(id)) != 0;

        /// <summary>Records a valid hint once per profile.</summary>
        public bool TryMarkTutorialHintSeen(Tutorial.TutorialHintId id)
        {
            int bit = Tutorial.TutorialHintCatalog.GetBit(id);
            if (bit == 0 || (seenTutorialHintsMask & bit) != 0) return false;
            seenTutorialHintsMask |= bit;
            return true;
        }

        /// <summary>Clears discovery history while preserving tutorial completion.</summary>
        public bool ResetTutorialHints()
        {
            if (seenTutorialHintsMask == 0) return false;
            seenTutorialHintsMask = 0;
            return true;
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize() => EnsureValid();

        void ISerializationCallbackReceiver.OnAfterDeserialize() => EnsureValid();

        /// <summary>Number of unique cards permanently recorded in the player's codex.</summary>
        public int DiscoveredCardCount => discoveredCardIds != null ? discoveredCardIds.Length : 0;

        /// <summary>Returns true if the player has ever acquired and recorded the given card ID.</summary>
        public bool IsCardDiscovered(string cardId)
        {
            if (string.IsNullOrEmpty(cardId) || discoveredCardIds == null) return false;
            for (int i = 0; i < discoveredCardIds.Length; i++)
                if (string.Equals(discoveredCardIds[i], cardId, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Records a newly acquired card in the codex; returns true only on first discovery.</summary>
        public bool TryDiscoverCard(string cardId)
        {
            if (string.IsNullOrEmpty(cardId) || IsCardDiscovered(cardId)) return false;
            int oldLen = discoveredCardIds != null ? discoveredCardIds.Length : 0;
            string[] next = new string[oldLen + 1];
            if (oldLen > 0) Array.Copy(discoveredCardIds, next, oldLen);
            next[oldLen] = cardId;
            discoveredCardIds = next;
            return true;
        }

        private void RepairDiscoveredCards()
        {
            if (discoveredCardIds == null || discoveredCardIds.Length == 0)
            {
                discoveredCardIds = Array.Empty<string>();
                return;
            }
            int valid = 0;
            for (int i = 0; i < discoveredCardIds.Length; i++)
            {
                string id = discoveredCardIds[i];
                if (string.IsNullOrEmpty(id)) continue;
                bool dup = false;
                for (int j = 0; j < valid; j++)
                    if (string.Equals(discoveredCardIds[j], id, StringComparison.Ordinal)) { dup = true; break; }
                if (!dup) discoveredCardIds[valid++] = id;
            }
            if (valid == discoveredCardIds.Length) return;
            if (valid == 0) { discoveredCardIds = Array.Empty<string>(); return; }
            string[] trimmed = new string[valid];
            Array.Copy(discoveredCardIds, trimmed, valid);
            discoveredCardIds = trimmed;
        }

        private void RepairCardUnlocks()
        {
            int mask = pendingCardUnlocks;
            if (unlockedCardIds != null)
            {
                for (int i = 0; i < unlockedCardIds.Length; i++)
                {
                    int index = UnlockableCardCatalog.GetIndex(unlockedCardIds[i]);
                    if (index >= 0) mask |= 1 << index;
                }
            }
            int count = CountBits(mask);
            if (count == 0) unlockedCardIds = Array.Empty<string>();
            else if (unlockedCardIds == null || unlockedCardIds.Length != count)
                unlockedCardIds = new string[count];
            int destination = 0;
            for (int i = 0; i < UnlockableCardCatalog.AllUnlockableCardIds.Length; i++)
                if ((mask & (1 << i)) != 0)
                    unlockedCardIds[destination++] = UnlockableCardCatalog.AllUnlockableCardIds[i];
            pendingCardUnlocks = 0;
        }

        private static void RepairIds(ref int[] ids, ref int pending, bool runes)
        {
            int mask = pending;
            if (ids != null)
            {
                for (int i = 0; i < ids.Length; i++)
                {
                    int id = ids[i];
                    bool valid = runes ? WeaponRuneCatalog.GetWeaponSlotIndex((WeaponRuneId)id) >= 0
                        : MetaBountyCatalog.IsValid((MetaBountyId)id);
                    if (valid) mask |= 1 << id;
                }
            }
            int count = CountBits(mask);
            if (count == 0) ids = Array.Empty<int>();
            else if (ids == null || ids.Length != count) ids = new int[count];
            int destination = 0;
            int limit = runes ? (int)WeaponRuneId.ShotgunRecoilBoost + 1 : MetaBountyCatalog.Count;
            for (int i = runes ? 1 : 0; i < limit; i++)
                if ((mask & (1 << i)) != 0) ids[destination++] = i;
            pending = 0;
        }

        private static int CountBits(int mask)
        {
            int count = 0;
            while (mask != 0)
            {
                mask &= mask - 1;
                count++;
            }
            return count;
        }

        /// <summary>Checks permanent card ownership; cards outside the unlock catalog are available by default.</summary>
        public bool IsCardUnlocked(string cardId)
        {
            int index = UnlockableCardCatalog.GetIndex(cardId);
            if (index < 0) return true;
            if ((pendingCardUnlocks & (1 << index)) != 0) return true;
            if (unlockedCardIds != null)
                for (int i = 0; i < unlockedCardIds.Length; i++)
                    if (string.Equals(unlockedCardIds[i], cardId, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>Checks whether a locked catalog card is affordable without changing the profile.</summary>
        public bool CanPurchaseCardUnlock(string cardId)
        {
            int cost = UnlockableCardCatalog.GetUnlockCost(cardId);
            return cost >= 0 && soulShards >= cost && !IsCardUnlocked(cardId);
        }

        /// <summary>Unlocks one affordable card; repeat and invalid purchases have no effect.</summary>
        public bool TryPurchaseCardUnlock(string cardId)
        {
            if (!CanPurchaseCardUnlock(cardId)) return false;
            pendingCardUnlocks |= 1 << UnlockableCardCatalog.GetIndex(cardId);
            soulShards -= UnlockableCardCatalog.GetUnlockCost(cardId);
            return true;
        }

        /// <summary>Checks ownership of a valid rune; None is not an unlock.</summary>
        public bool IsRuneUnlocked(WeaponRuneId rune)
        {
            if (WeaponRuneCatalog.GetWeaponSlotIndex(rune) < 0) return false;
            if ((pendingRuneUnlocks & (1 << (int)rune)) != 0) return true;
            if (unlockedRunes != null)
                for (int i = 0; i < unlockedRunes.Length; i++)
                    if (unlockedRunes[i] == (int)rune) return true;
            return false;
        }

        /// <summary>Checks whether a locked rune is affordable without changing the profile.</summary>
        public bool CanPurchaseRune(WeaponRuneId rune)
        {
            int cost = WeaponRuneCatalog.GetCost(rune);
            return cost >= 0 && soulShards >= cost && !IsRuneUnlocked(rune);
        }

        /// <summary>Unlocks one affordable rune without equipping it.</summary>
        public bool TryPurchaseRune(WeaponRuneId rune)
        {
            if (!CanPurchaseRune(rune)) return false;
            pendingRuneUnlocks |= 1 << (int)rune;
            soulShards -= WeaponRuneCatalog.GetCost(rune);
            return true;
        }

        /// <summary>Returns a slot's rune, or None for an invalid or empty slot.</summary>
        public WeaponRuneId GetEquippedRune(int weaponSlotIndex)
        {
            if ((uint)weaponSlotIndex >= WeaponRuneCatalog.WeaponSlotCount || equippedRunes == null ||
                weaponSlotIndex >= equippedRunes.Length) return WeaponRuneId.None;
            WeaponRuneId rune = (WeaponRuneId)equippedRunes[weaponSlotIndex];
            return WeaponRuneCatalog.GetWeaponSlotIndex(rune) == weaponSlotIndex ? rune : WeaponRuneId.None;
        }

        /// <summary>Checks the rune's weapon slot directly without scanning the equipment array.</summary>
        public bool IsRuneEquipped(WeaponRuneId rune)
        {
            int slot = WeaponRuneCatalog.GetWeaponSlotIndex(rune);
            return slot >= 0 && GetEquippedRune(slot) == rune;
        }

        /// <summary>Equips an owned matching rune or clears a valid slot with None.</summary>
        public bool TryEquipRune(int weaponSlotIndex, WeaponRuneId rune)
        {
            if ((uint)weaponSlotIndex >= WeaponRuneCatalog.WeaponSlotCount || equippedRunes == null ||
                weaponSlotIndex >= equippedRunes.Length) return false;
            if (rune != WeaponRuneId.None &&
                (WeaponRuneCatalog.GetWeaponSlotIndex(rune) != weaponSlotIndex || !IsRuneUnlocked(rune))) return false;
            equippedRunes[weaponSlotIndex] = (int)rune;
            return true;
        }

        /// <summary>Checks permanent completion of a valid bounty.</summary>
        public bool IsBountyCompleted(MetaBountyId id)
        {
            if (!MetaBountyCatalog.IsValid(id)) return false;
            if ((pendingBounties & (1 << (int)id)) != 0) return true;
            if (completedBounties != null)
                for (int i = 0; i < completedBounties.Length; i++)
                    if (completedBounties[i] == (int)id) return true;
            return false;
        }

        /// <summary>Completes a valid bounty once and credits its shards; failures return a zero reward.</summary>
        public bool TryCompleteBounty(MetaBountyId id, out int reward)
        {
            reward = 0;
            if (!MetaBountyCatalog.IsValid(id) || IsBountyCompleted(id)) return false;
            pendingBounties |= 1 << (int)id;
            reward = MetaBountyCatalog.GetReward(id);
            AddSoulShards(reward);
            return true;
        }

        /// <summary>Returns the owned level, or zero for unknown or missing entries.</summary>
        public int GetLevel(MetaUpgradeId id)
        {
            int index = (int)id;
            if (!MetaUpgradeCatalog.IsValid(id) || upgradeLevels == null || index >= upgradeLevels.Length) return 0;
            return Mathf.Clamp(upgradeLevels[index], 0, MetaUpgradeCatalog.MaxUpgradeLevel);
        }

        /// <summary>Checks currency and cap without changing the profile.</summary>
        public bool CanPurchase(MetaUpgradeId id)
        {
            int cost = MetaUpgradeCatalog.GetNextCost(id, GetLevel(id));
            return cost >= 0 && soulShards >= cost;
        }

        /// <summary>Buys exactly one level when affordable; failed purchases have no effect.</summary>
        public bool TryPurchase(MetaUpgradeId id)
        {
            if (!CanPurchase(id)) return false;
            EnsureValid();
            soulShards -= MetaUpgradeCatalog.GetNextCost(id, upgradeLevels[(int)id]);
            upgradeLevels[(int)id]++;
            return true;
        }

        /// <summary>Credits positive rewards; counters saturate instead of overflowing.</summary>
        public void AddSoulShards(int amount)
        {
            if (amount <= 0) return;
            soulShards = (int)Math.Min(int.MaxValue, (long)soulShards + amount);
            totalSoulShardsEarned = (int)Math.Min(int.MaxValue, (long)totalSoulShardsEarned + amount);
        }

        /// <summary>Records one completed run and, optionally, one victory.</summary>
        public void RecordRunFinished(bool victory)
        {
            if (totalRuns < int.MaxValue) totalRuns++;
            if (victory && totalVictories < int.MaxValue) totalVictories++;
        }

        /// <summary>Replaces this profile's stat modifiers and notifies listeners once.</summary>
        public void ApplyStatModifiers(StatSheet sheet)
        {
            if (sheet == null) return;
            sheet.BeginBatch();
            try
            {
                sheet.RemoveSource(MetaSourceId);
                float healthBonus = MaxHealthFlatBonus;
                float rechargeModifier = DashRechargePercentModifier;
                if (healthBonus > 0f)
                    sheet.Add(MetaSourceId, new StatModifier(StatId.MaxHealth, StatOp.AddFlat, healthBonus));
                if (rechargeModifier < 0f)
                    sheet.Add(MetaSourceId, new StatModifier(StatId.DashRechargeTime, StatOp.AddPercent, rechargeModifier));
                int energyBonus = MaxEnergyBonus;
                if (energyBonus > 0)
                    sheet.Add(MetaSourceId, new StatModifier(StatId.MaxEnergy, StatOp.AddFlat, energyBonus));
            }
            finally
            {
                sheet.EndBatch();
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Dev-only helper that maxes every meta upgrade without spending shards.</summary>
        public void DevMaxAllUpgrades()
        {
            EnsureValid();
            for (int i = 0; i < upgradeLevels.Length; i++)
            {
                upgradeLevels[i] = MetaUpgradeCatalog.MaxUpgradeLevel;
            }
        }

        /// <summary>Dev-only helper that unlocks all unlockable relic/mechanical cards without spending shards.</summary>
        public void DevUnlockAllCards()
        {
            EnsureValid();
            for (int i = 0; i < UnlockableCardCatalog.AllUnlockableCardIds.Length; i++)
            {
                pendingCardUnlocks |= 1 << i;
            }
            EnsureValid();
        }

        /// <summary>Dev-only helper that unlocks all weapon runes without spending shards.</summary>
        public void DevUnlockAllRunes()
        {
            EnsureValid();
            for (int r = 1; r <= (int)WeaponRuneId.ShotgunRecoilBoost; r++)
            {
                if (WeaponRuneCatalog.GetWeaponSlotIndex((WeaponRuneId)r) >= 0)
                {
                    pendingRuneUnlocks |= 1 << r;
                }
            }
            EnsureValid();
        }
#endif
    }
}
