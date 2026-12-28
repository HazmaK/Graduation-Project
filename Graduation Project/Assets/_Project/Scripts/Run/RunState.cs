using RetroFPS.Relics;
using RetroFPS.Run.Cards;
using RetroFPS.Stats;

namespace RetroFPS.Run
{
    /// <summary>
    /// Bir koşunun (Run) çalışma zamanındaki ana evrelerini temsil eder.
    /// </summary>
    public enum RunPhase
    {
        Tower,
        FallingToAraf,
        InAraf,
        EscapingAraf,
        TrueDeath
    }

    /// <summary>
    /// Bir koşunun (Run) saf durum verilerini ve Araf hakkı kurallarını tutan POCO sınıfı.
    /// UnityEngine bağımlılığı içermez.
    /// </summary>
    public sealed class RunState
    {
        public const int DefaultRefusesPerRun = 1;
        public const int DefaultRerollsPerRun = 1;

        private readonly int _seed;
        private readonly RunRandom[] _streams = new RunRandom[11];

        /// <summary>Single active slot retained across floors.</summary>
        public ActiveRelicState ActiveRelic { get; } = new ActiveRelicState();
        /// <summary>Unspent keys in this run.</summary>
        public int BoneKeys { get; private set; }
        /// <summary>Reports the new balance after a key transaction.</summary>
        public event System.Action<int> OnBoneKeysChanged;

        /// <summary>Credits positive key awards.</summary>
        public void AddBoneKeys(int amount = 1)
        {
            if (amount <= 0 || BoneKeys == int.MaxValue) return;
            BoneKeys += System.Math.Min(amount, int.MaxValue - BoneKeys);
            OnBoneKeysChanged?.Invoke(BoneKeys);
        }

        /// <summary>Spends one key if available.</summary>
        public bool TryConsumeBoneKey()
        {
            if (BoneKeys == 0) return false;
            BoneKeys--;
            OnBoneKeysChanged?.Invoke(BoneKeys);
            return true;
        }
        private int _floorIndex;
        private int _rerollsRemaining = DefaultRerollsPerRun;
        private int _refusesRemaining = DefaultRefusesPerRun;
        private int _cardChoiceCount = 2;
        private bool _arafChargeUsed;
        private RunPhase _phase;
        private float _elapsedSeconds;

        /// <summary>Raised once when the run's Araf charge is consumed.</summary>
        public event System.Action<bool> OnArafChargeChanged;

        /// <summary>Unscaled run duration, frozen at true death.</summary>
        public float ElapsedSeconds => _elapsedSeconds;

        /// <summary>Statistics accumulated during this run.</summary>
        public RunRecord Record { get; }

        /// <summary>Replacements still available across all altars this run.</summary>
        public int RerollsRemaining => _rerollsRemaining;
        public int RefusesRemaining => _refusesRemaining;
        public bool CanRefuseCardOffer => _refusesRemaining > 0;
        /// <summary>Maximum cards per offer for this run.</summary>
        public int CardChoiceCount => _cardChoiceCount;

        /// <summary>Applies the profile's offer settings at run creation.</summary>
        public void ConfigureMeta(int rerolls, int choiceCount)
        {
            _rerollsRemaining = System.Math.Max(0, rerolls);
            _cardChoiceCount = System.Math.Clamp(choiceCount, 2, 3);
            CardOffers.ConfigureChoiceCount(_cardChoiceCount);
        }

        public bool TryConsumeRefuse()
        {
            if (_refusesRemaining <= 0) return false;
            _refusesRemaining--;
            return true;
        }

        /// <summary>Spends one available reroll after a replacement was found.</summary>
        public bool TryConsumeReroll()
        {
            if (_rerollsRemaining <= 0) return false;
            _rerollsRemaining--;
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Dev-only helper that adds card offer rerolls to the active run.</summary>
        public void DevAddRerolls(int amount)
        {
            if (amount <= 0) return;
            _rerollsRemaining += amount;
        }

        /// <summary>Dev-only helper that restores the one-time Araf charge.</summary>
        public void DevResetArafCharge()
        {
            if (!_arafChargeUsed) return;
            _arafChargeUsed = false;
            OnArafChargeChanged?.Invoke(false);
        }
#endif

        /// <summary>Stat modifiers owned by this run.</summary>
        public StatSheet Stats { get; }

        /// <summary>Acquired cards contributing to this run's statistics.</summary>
        public CardInventory Cards { get; }

        /// <summary>Deterministic offers for this run's Araf visit.</summary>
        public CardOfferRoller CardOffers { get; }

        /// <summary>
        /// Koşunun rastgelelik tohumu (Seed).
        /// </summary>
        public int Seed => _seed;
        public int TowerOath { get; private set; }

        /// <summary>
        /// Oyuncunun bulunduğu mevcut kule katı indeksi (0 tabanlı).
        /// </summary>
        public int FloorIndex => _floorIndex;

        /// <summary>
        /// Bu koşuda Araf (ikinci şans) hakkının kullanılıp kullanılmadığı.
        /// </summary>
        public bool ArafChargeUsed => _arafChargeUsed;

        /// <summary>
        /// Koşunun mevcut evresi.
        /// </summary>
        public RunPhase Phase => _phase;

        /// <summary>
        /// Oyuncunun öldüğünde Araf'a çekilip çekilemeyeceğini belirtir (hak kullanılmamış ve kule evresinde olmalı).
        /// </summary>
        public bool CanEnterAraf => !_arafChargeUsed && _phase == RunPhase.Tower;

        /// <summary>
        /// Belirtilen tohum değeriyle yeni bir koşu durumu oluşturur.
        /// </summary>
        /// <param name="seed">Koşu tohumu.</param>
        public RunState(int seed) : this(seed, 0) { }

        public RunState(int seed, int towerOath)
        {
            _seed = seed;
            TowerOath = towerOath;
            _floorIndex = 0;
            _arafChargeUsed = false;
            _phase = RunPhase.Tower;
            Record = new RunRecord();
            Stats = new StatSheet();
            Cards = new CardInventory(Stats);
            CardOffers = new CardOfferRoller(GetStream(RunStream.ArafCards));
        }

        /// <summary>
        /// Koşu başına tek seferlik olan Araf hakkını tüketir.
        /// </summary>
        public void ConsumeArafCharge()
        {
            if (_arafChargeUsed) return;
            _arafChargeUsed = true;
            OnArafChargeChanged?.Invoke(true);
        }

        /// <summary>Accumulates positive unscaled time in every phase except true death.</summary>
        public void AdvanceElapsedTime(float unscaledDeltaSeconds)
        {
            if (_phase != RunPhase.TrueDeath && unscaledDeltaSeconds > 0f &&
                !float.IsInfinity(unscaledDeltaSeconds))
            {
                _elapsedSeconds += unscaledDeltaSeconds;
                Record.AdvanceTime(unscaledDeltaSeconds, _phase);
            }
        }

        /// <summary>Captures cumulative statistics and card membership for the current floor.</summary>
        public RunSummary CreateSummary()
        {
            var cards = new CurseBlessingDefinition[Cards.Count];
            for (int i = 0; i < cards.Length; i++) cards[i] = Cards.Get(i);
            return new RunSummary(_floorIndex + 1, _elapsedSeconds, Record.ArafSeconds,
                Record.TotalKills, Record.TowerKills, Record.ArafKills, Record.CriticalKills,
                Record.GibKills, Record.DamageTaken, _arafChargeUsed, cards);
        }

        /// <summary>Akışın koşu tohumundan türetilen, önbelleğe alınmış üretecini döndürür.</summary>
        public RunRandom GetStream(RunStream stream)
        {
            int index = (int)stream;
            return _streams[index] ?? (_streams[index] = RunRandom.Derive(Seed, stream));
        }

        /// <summary>
        /// Koşunun mevcut evresini günceller.
        /// </summary>
        /// <param name="p">Yeni koşu evresi.</param>
        public void SetPhase(RunPhase p)
        {
            _phase = p;
        }

        /// <summary>
        /// Kule kat indeksini bir artırır.
        /// </summary>
        public void AdvanceFloor()
        {
            _floorIndex++;
        }

        private int[] _restoredBounties;

        // Publishing a new run resets the global tracker. Carry restored progress through that reset once.
        internal int[] TakeRestoredBounties()
        {
            int[] counts = _restoredBounties;
            _restoredBounties = null;
            return counts;
        }

        internal void Capture(Save.RunSaveData data)
        {
            data.Seed = Seed;
            data.TowerOath = TowerOath;
            data.FloorIndex = FloorIndex;
            data.Phase = (int)Phase;
            data.ArafChargeUsed = ArafChargeUsed;
            data.ElapsedSeconds = ElapsedSeconds;
            data.RerollsRemaining = RerollsRemaining;
            data.RefusesRemaining = RefusesRemaining;
            data.CardChoiceCount = CardChoiceCount;
            data.BoneKeys = BoneKeys;
            data.ActiveRelicId = (int)ActiveRelic.Equipped;
            data.ActiveRelicCharge = ActiveRelic.Charge;
            Cards.Capture(data);
            CardOffers.Capture(data);
            Record.Capture(data);
            data.BountyCounts = Meta.RunBountyTracker.Capture();
            uint[] words = data.StreamStates;
            for (int i = 0; i < _streams.Length; i++)
            {
                int j = i * 4;
                GetStream((RunStream)i).GetState(out words[j], out words[j + 1], out words[j + 2], out words[j + 3]);
            }
        }

        internal void Restore(Save.RunSaveData data, CardCatalog catalog)
        {
            _floorIndex = data.FloorIndex;
            TowerOath = data.TowerOath;
            _phase = (RunPhase)data.Phase;
            _arafChargeUsed = data.ArafChargeUsed;
            _elapsedSeconds = data.ElapsedSeconds;
            ConfigureMeta(data.RerollsRemaining, data.CardChoiceCount);
            _refusesRemaining = data.RefusesRemaining;
            BoneKeys = data.BoneKeys;
            ActiveRelic.Equip((ActiveRelicId)data.ActiveRelicId, false);
            ActiveRelic.AddCharge(data.ActiveRelicCharge);
            Cards.Restore(data, catalog);
            CardOffers.Restore(data);
            Record.Restore(data);
            _restoredBounties = (int[])data.BountyCounts.Clone();
            Meta.RunBountyTracker.Restore(_restoredBounties);
            RestoreStreams(data.StreamStates);
        }

        internal void RestoreStreams(uint[] words)
        {
            for (int i = 0; i < _streams.Length; i++)
            {
                int j = i * 4;
                GetStream((RunStream)i).RestoreState(words[j], words[j + 1], words[j + 2], words[j + 3]);
            }
        }
    }
}
