using System;
using RetroFPS.Meta;
using UnityEngine;

[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("RetroFPS.Gameplay")]

namespace RetroFPS.Save
{
    /// <summary>Checkpoint details displayed before entering the tower.</summary>
    public readonly struct RunSaveSummary
    {
        /// <summary>Has save.</summary>
        public readonly bool HasSave;
        /// <summary>Floor number.</summary>
        public readonly int FloorNumber;
        /// <summary>Card count.</summary>
        public readonly int CardCount;
        /// <summary>Elapsed seconds.</summary>
        public readonly float ElapsedSeconds;
        /// <summary>Scene name.</summary>
        public readonly string SceneName;
        /// <summary>Whether the checkpoint resumes at the Araf entrance.</summary>
        public readonly bool IsInAraf;
        /// <summary>UTC timestamp in DateTime ticks.</summary>
        public readonly long SavedAtUtcTicks;

        /// <summary>Creates the menu preview for a validated checkpoint.</summary>
        public RunSaveSummary(bool hasSave, int floorNumber, int cardCount, float elapsedSeconds,
            string sceneName, bool isInAraf, long savedAtUtcTicks)
        {
            HasSave = hasSave;
            FloorNumber = floorNumber;
            CardCount = cardCount;
            ElapsedSeconds = elapsedSeconds;
            SceneName = sceneName;
            IsInAraf = isInAraf;
            SavedAtUtcTicks = savedAtUtcTicks;
        }
    }

    /// <summary>Versioned, scene-independent snapshot. Gameplay populates it only at checkpoints.</summary>
    [Serializable]
    public sealed class RunSaveData : ISerializationCallbackReceiver
    {
        /// <summary>Newest readable checkpoint format.</summary>
        public const int CurrentSchemaVersion = 1;

        [SerializeField] private int schemaVersion = CurrentSchemaVersion;
        [SerializeField] private int seed;
        [SerializeField] private int towerOath;
        [SerializeField] private int floorIndex;
        [SerializeField] private int phase;
        [SerializeField] private int rerollsRemaining;
        [SerializeField] private int refusesRemaining;
        [SerializeField] private int cardChoiceCount = 2;
        [SerializeField] private int boneKeys;
        [SerializeField] private int activeRelicId;
        [SerializeField] private int activeRelicCharge;
        [SerializeField] private int offersMade;
        [SerializeField] private int consecutiveCommonOnlyOffers;
        [SerializeField] private int maxOffers = 2;
        [SerializeField] private int towerKills;
        [SerializeField] private int arafKills;
        [SerializeField] private int roomsCleared;
        [SerializeField] private int sealsBroken;
        [SerializeField] private int bossesDefeated;
        [SerializeField] private int criticalKills;
        [SerializeField] private int gibKills;
        [SerializeField] private int lastShardsAwarded;
        [SerializeField] private int bolts;
        [SerializeField] private int shells;
        [SerializeField] private int energyCharges;
        [SerializeField] private int equippedWeaponSlot;
        [SerializeField] private long savedAtUtcTicks;
        [SerializeField] private string sceneName = string.Empty;
        [SerializeField] private bool arafChargeUsed;
        [SerializeField] private bool hasPlayerSnapshot;
        [SerializeField] private float elapsedSeconds;
        [SerializeField] private float damageTaken;
        [SerializeField] private float arafSeconds;
        [SerializeField] private float playerHealth;
        [SerializeField] private float playerOverheal;
        [SerializeField] private string[] cardIds = Array.Empty<string>();
        [SerializeField] private string[] seenCardIds = Array.Empty<string>();
        [SerializeField] private bool[] cardPurified = Array.Empty<bool>();
        [SerializeField] private bool[] cardEmpowered = Array.Empty<bool>();
        [SerializeField] private uint[] streamStates = new uint[44];
        [SerializeField] private int[] bountyCounts = Array.Empty<int>();

        /// <summary>Schema version.</summary>
        public int SchemaVersion { get => schemaVersion; internal set => schemaVersion = value; }
        /// <summary>Seed.</summary>
        public int Seed { get => seed; internal set => seed = value; }
        public int TowerOath { get => towerOath; internal set => towerOath = value; }
        /// <summary>Floor index.</summary>
        public int FloorIndex { get => floorIndex; internal set => floorIndex = value; }
        /// <summary>Phase.</summary>
        public int Phase { get => phase; internal set => phase = value; }
        /// <summary>Rerolls remaining.</summary>
        public int RerollsRemaining { get => rerollsRemaining; internal set => rerollsRemaining = value; }
        /// <summary>Refuses remaining.</summary>
        public int RefusesRemaining { get => refusesRemaining; internal set => refusesRemaining = value; }
        /// <summary>Card choice count.</summary>
        public int CardChoiceCount { get => cardChoiceCount; internal set => cardChoiceCount = value; }
        /// <summary>Bone keys.</summary>
        public int BoneKeys { get => boneKeys; internal set => boneKeys = value; }
        /// <summary>Active relic id.</summary>
        public int ActiveRelicId { get => activeRelicId; internal set => activeRelicId = value; }
        /// <summary>Active relic charge.</summary>
        public int ActiveRelicCharge { get => activeRelicCharge; internal set => activeRelicCharge = value; }
        /// <summary>Offers made.</summary>
        public int OffersMade { get => offersMade; internal set => offersMade = value; }
        /// <summary>Consecutive common only offers.</summary>
        public int ConsecutiveCommonOnlyOffers { get => consecutiveCommonOnlyOffers; internal set => consecutiveCommonOnlyOffers = value; }
        /// <summary>Max offers.</summary>
        public int MaxOffers { get => maxOffers; internal set => maxOffers = value; }
        /// <summary>Tower kills.</summary>
        public int TowerKills { get => towerKills; internal set => towerKills = value; }
        /// <summary>Araf kills.</summary>
        public int ArafKills { get => arafKills; internal set => arafKills = value; }
        /// <summary>Rooms cleared.</summary>
        public int RoomsCleared { get => roomsCleared; internal set => roomsCleared = value; }
        /// <summary>Seals broken.</summary>
        public int SealsBroken { get => sealsBroken; internal set => sealsBroken = value; }
        /// <summary>Bosses defeated.</summary>
        public int BossesDefeated { get => bossesDefeated; internal set => bossesDefeated = value; }
        /// <summary>Critical kills.</summary>
        public int CriticalKills { get => criticalKills; internal set => criticalKills = value; }
        /// <summary>Gib kills.</summary>
        public int GibKills { get => gibKills; internal set => gibKills = value; }
        /// <summary>Last shards awarded.</summary>
        public int LastShardsAwarded { get => lastShardsAwarded; internal set => lastShardsAwarded = value; }
        /// <summary>Bolts.</summary>
        public int Bolts { get => bolts; internal set => bolts = value; }
        /// <summary>Shells.</summary>
        public int Shells { get => shells; internal set => shells = value; }
        /// <summary>Energy charges.</summary>
        public int EnergyCharges { get => energyCharges; internal set => energyCharges = value; }
        /// <summary>Equipped weapon slot.</summary>
        public int EquippedWeaponSlot { get => equippedWeaponSlot; internal set => equippedWeaponSlot = value; }
        /// <summary>Saved at utc ticks.</summary>
        public long SavedAtUtcTicks { get => savedAtUtcTicks; internal set => savedAtUtcTicks = value; }
        /// <summary>Scene name.</summary>
        public string SceneName { get => sceneName; internal set => sceneName = value; }
        /// <summary>Araf charge used.</summary>
        public bool ArafChargeUsed { get => arafChargeUsed; internal set => arafChargeUsed = value; }
        /// <summary>Has player snapshot.</summary>
        public bool HasPlayerSnapshot { get => hasPlayerSnapshot; internal set => hasPlayerSnapshot = value; }
        /// <summary>Elapsed seconds.</summary>
        public float ElapsedSeconds { get => elapsedSeconds; internal set => elapsedSeconds = value; }
        /// <summary>Damage taken.</summary>
        public float DamageTaken { get => damageTaken; internal set => damageTaken = value; }
        /// <summary>Araf seconds.</summary>
        public float ArafSeconds { get => arafSeconds; internal set => arafSeconds = value; }
        /// <summary>Health up to the maximum, excluding overheal.</summary>
        public float PlayerHealth { get => playerHealth; internal set => playerHealth = value; }
        /// <summary>Player overheal.</summary>
        public float PlayerOverheal { get => playerOverheal; internal set => playerOverheal = value; }
        /// <summary>Card ids.</summary>
        public string[] CardIds { get => cardIds; internal set => cardIds = value; }
        /// <summary>Seen card ids.</summary>
        public string[] SeenCardIds { get => seenCardIds; internal set => seenCardIds = value; }
        /// <summary>Card purified.</summary>
        public bool[] CardPurified { get => cardPurified; internal set => cardPurified = value; }
        /// <summary>Card empowered.</summary>
        public bool[] CardEmpowered { get => cardEmpowered; internal set => cardEmpowered = value; }
        /// <summary>Four words per stream, including reserved index zero.</summary>
        public uint[] StreamStates { get => streamStates; internal set => streamStates = value; }
        /// <summary>Bounty counts.</summary>
        public int[] BountyCounts { get => bountyCounts; internal set => bountyCounts = value; }

        /// <summary>Checks the header before repairing any gameplay values.</summary>
        public bool IsStructurallyValid() => schemaVersion >= 1 && schemaVersion <= CurrentSchemaVersion &&
            !string.IsNullOrEmpty(sceneName) && floorIndex >= 0;

        /// <summary>Returns a one-based floor preview.</summary>
        public RunSaveSummary ToSummary() => new RunSaveSummary(IsStructurallyValid(), floorIndex + 1,
            cardIds?.Length ?? 0, elapsedSeconds, sceneName, phase == 2, savedAtUtcTicks);

        /// <summary>Repairs damaged counters and aligns parallel arrays without changing the seed.</summary>
        public void EnsureValid()
        {
            sceneName ??= string.Empty;
            savedAtUtcTicks = Math.Clamp(savedAtUtcTicks, 0L, DateTime.MaxValue.Ticks);
            floorIndex = Math.Clamp(floorIndex, 0, int.MaxValue - 1);
            phase = Math.Clamp(phase, 0, 4);
            cardChoiceCount = Math.Clamp(cardChoiceCount, 2, 3);
            equippedWeaponSlot = Math.Clamp(equippedWeaponSlot, 0, 2);
            maxOffers = Math.Clamp(maxOffers, 0, 12);
            rerollsRemaining = Math.Max(0, rerollsRemaining);
            refusesRemaining = Math.Max(0, refusesRemaining);
            boneKeys = Math.Max(0, boneKeys);
            activeRelicId = Math.Max(0, activeRelicId);
            activeRelicCharge = Math.Max(0, activeRelicCharge);
            offersMade = Math.Max(0, offersMade);
            consecutiveCommonOnlyOffers = Math.Max(0, consecutiveCommonOnlyOffers);
            towerKills = Math.Max(0, towerKills);
            arafKills = Math.Max(0, arafKills);
            roomsCleared = Math.Max(0, roomsCleared);
            sealsBroken = Math.Max(0, sealsBroken);
            bossesDefeated = Math.Max(0, bossesDefeated);
            criticalKills = Math.Max(0, criticalKills);
            gibKills = Math.Max(0, gibKills);
            lastShardsAwarded = Math.Max(0, lastShardsAwarded);
            bolts = Math.Max(0, bolts);
            shells = Math.Max(0, shells);
            energyCharges = Math.Max(0, energyCharges);
            elapsedSeconds = Sanitize(elapsedSeconds);
            damageTaken = Sanitize(damageTaken);
            arafSeconds = Sanitize(arafSeconds);
            playerHealth = Sanitize(playerHealth);
            playerOverheal = Sanitize(playerOverheal);
            RepairIds(ref cardIds, 16);
            RepairIds(ref seenCardIds, 36);
            Array.Resize(ref cardPurified, cardIds.Length);
            Array.Resize(ref cardEmpowered, cardIds.Length);
            Array.Resize(ref streamStates, 44);
            Array.Resize(ref bountyCounts, MetaBountyCatalog.Count);
            for (int i = 0; i < bountyCounts.Length; i++) bountyCounts[i] = Math.Max(0, bountyCounts[i]);
        }

        private static float Sanitize(float value) => value > 0 && !float.IsInfinity(value) ? value : 0f;

        private static void RepairIds(ref string[] ids, int capacity)
        {
            ids ??= Array.Empty<string>();
            if (ids.Length > capacity) Array.Resize(ref ids, capacity);
            for (int i = 0; i < ids.Length; i++) ids[i] ??= string.Empty;
        }

        void ISerializationCallbackReceiver.OnBeforeSerialize() { }
        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            // Invalid headers must still trigger backup recovery.
            if (IsStructurallyValid()) EnsureValid();
        }
    }
}
