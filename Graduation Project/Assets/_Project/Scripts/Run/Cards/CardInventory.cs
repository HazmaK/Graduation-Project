using System;
using RetroFPS.Stats;

namespace RetroFPS.Run.Cards
{
    /// <summary>Run-owned cards and their contributions to a stat sheet.</summary>
    public sealed class CardInventory
    {
        /// <summary>Maximum number of cards held in a run.</summary>
        public const int MaxCards = 16;

        private readonly StatSheet _sheet;
        private readonly CurseBlessingDefinition[] _cards = new CurseBlessingDefinition[MaxCards];
        private readonly bool[] _purified = new bool[MaxCards];
        private readonly bool[] _empowered = new bool[MaxCards];
        private readonly int[] _archetypeCounts = new int[CardSetBonusCatalog.Count];
        private int _count;

        /// <summary>Creates an inventory backed by the supplied stat sheet.</summary>
        public CardInventory(StatSheet sheet)
        {
            _sheet = sheet ?? throw new ArgumentNullException(nameof(sheet));
        }

        /// <summary>Number of acquired cards.</summary>
        public int Count => _count;
        /// <summary>Raised after a card and all its modifiers have been acquired.</summary>
        public event Action<CurseBlessingDefinition> OnCardAcquired;
        /// <summary>Raised whenever cards are added, purified, empowered, or removed.</summary>
        public event Action OnInventoryChanged;

        /// <summary>Returns the number of acquired cards belonging to the supplied archetype.</summary>
        public int GetArchetypeCount(CardArchetype archetype)
            => (uint)archetype < (uint)_archetypeCounts.Length ? _archetypeCounts[(int)archetype] : 0;

        public int GetActiveSetTier(CardArchetype archetype)
        {
            int count = GetArchetypeCount(archetype);
            return count >= 3 ? 3 : count == 2 ? 2 : 0;
        }

        /// <summary>Returns the acquired card at a zero-based slot.</summary>
        public CurseBlessingDefinition Get(int index)
        {
            if ((uint)index >= (uint)_count) throw new ArgumentOutOfRangeException(nameof(index));
            return _cards[index];
        }

        /// <summary>Returns true if the card at the given index has had its curse purified.</summary>
        public bool IsPurified(int index) => (uint)index < (uint)_count && _purified[index];

        /// <summary>Returns true if the card at the given index has had its boon empowered.</summary>
        public bool IsEmpowered(int index) => (uint)index < (uint)_count && _empowered[index];

        /// <summary>Returns true if the held card with the given ordinal ID has had its curse purified.</summary>
        public bool IsCursePurified(string id)
        {
            for (int i = 0; i < _count; i++)
            {
                if (string.Equals(_cards[i].Id, id, StringComparison.Ordinal)) return _purified[i];
            }
            return false;
        }

        /// <summary>Checks ownership by ordinal card identity.</summary>
        public bool Has(CurseBlessingDefinition card) => card != null && HasId(card.Id);

        /// <summary>Checks an ordinal ID without enumerators or temporary collections.</summary>
        public bool HasId(string id)
        {
            for (int i = 0; i < _count; i++)
            {
                if (string.Equals(_cards[i].Id, id, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>Acquires a unique card if both the inventory and sheet can hold all its modifiers.</summary>
        public bool TryAcquire(CurseBlessingDefinition card)
        {
            if (card == null || _count == MaxCards || Has(card)) return false;
            int modifierCount = card.ModifierCount;
            int archetype = (int)card.Archetype;
            if ((uint)archetype >= CardSetBonusCatalog.Count) return false;
            // Each newly reached tier needs two additional slots in the same batch.
            int owned = _archetypeCounts[archetype];
            int bonusSlots = owned == 1 || owned == 2 ? 2 : 0;
            if (modifierCount + bonusSlots > StatSheet.MaxModifiers - _sheet.Count) return false;
            for (int i = 0; i < modifierCount; i++)
            {
                StatModifier modifier = card.GetModifier(i);
                if (float.IsNaN(modifier.Value) || float.IsInfinity(modifier.Value)) return false;
                if (modifier.Stat == StatId.MaxHealth && modifier.Condition != StatCondition.Always) return false;
            }

            int sourceId = _count + 1;
            _purified[_count] = false;
            _empowered[_count] = false;
            _cards[_count++] = card;
            _archetypeCounts[archetype]++;
            _sheet.BeginBatch();
            try
            {
                for (int i = 0; i < modifierCount; i++)
                {
                    StatModifier modifier = card.GetModifier(i);
                    _sheet.Add(sourceId, in modifier);
                }
                CardSetBonusCatalog.ApplySetBonuses(_sheet, _archetypeCounts);
            }
            finally
            {
                _sheet.EndBatch();
            }
            OnCardAcquired?.Invoke(card);
            OnInventoryChanged?.Invoke();
            return true;
        }

        /// <summary>Strips all curse modifiers from the held card at <paramref name="index"/> and marks its curse purified.</summary>
        public bool TryPurifyCurse(int index)
        {
            if ((uint)index >= (uint)_count || _purified[index]) return false;
            _purified[index] = true;
            RebuildCardModifiers();
            OnInventoryChanged?.Invoke();
            return true;
        }

        /// <summary>Returns true if the held card at <paramref name="index"/> has at least one boon modifier and is not yet empowered.</summary>
        public bool CanEmpower(int index)
        {
            if ((uint)index >= (uint)_count || _empowered[index]) return false;
            CurseBlessingDefinition card = _cards[index];
            if (card == null) return false;
            int modCount = card.ModifierCount;
            for (int m = 0; m < modCount; m++)
            {
                StatModifier modifier = card.GetModifier(m);
                if (!IsCurseModifier(in modifier)) return true;
            }
            return false;
        }

        /// <summary>Amplifies all non-curse boon modifiers on the held card at <paramref name="index"/> by 50%.</summary>
        public bool TryEmpowerCard(int index)
        {
            if (!CanEmpower(index)) return false;
            _empowered[index] = true;
            RebuildCardModifiers();
            OnInventoryChanged?.Invoke();
            return true;
        }

        /// <summary>Removes the held card at <paramref name="index"/> and rebuilds card modifiers.</summary>
        public bool TrySacrificeCard(int index, out CurseBlessingDefinition removed)
        {
            if ((uint)index >= (uint)_count)
            {
                removed = null;
                return false;
            }
            removed = _cards[index];
            _archetypeCounts[(int)removed.Archetype]--;
            int remaining = _count - 1;
            for (int i = index; i < remaining; i++)
            {
                _cards[i] = _cards[i + 1];
                _purified[i] = _purified[i + 1];
                _empowered[i] = _empowered[i + 1];
            }
            _cards[remaining] = null;
            _purified[remaining] = false;
            _empowered[remaining] = false;
            _count = remaining;
            RebuildCardModifiers();
            OnInventoryChanged?.Invoke();
            return true;
        }

        private static bool IsCurseModifier(in StatModifier mod)
        {
            float neutral = mod.Op == StatOp.Multiply ? 1f : 0f;
            switch (mod.Stat)
            {
                case StatId.DashRechargeTime:
                case StatId.DamageTaken:
                    return mod.Value > neutral;
                case StatId.MaxEnergy:
                default:
                    return mod.Value < neutral;
            }
        }

        private static StatModifier EmpowerModifier(in StatModifier mod)
        {
            float value = mod.Value;
            if (mod.Op == StatOp.Multiply)
            {
                value = value >= 1f
                    ? 1f + (value - 1f) * 1.5f
                    : 1f - (1f - value) * 1.5f;
            }
            else
            {
                value *= 1.5f;
            }
            return new StatModifier(mod.Stat, mod.Op, value, mod.Condition);
        }

        private void RebuildCardModifiers()
        {
            _sheet.BeginBatch();
            try
            {
                for (int sourceId = 1; sourceId <= MaxCards; sourceId++)
                {
                    _sheet.RemoveSource(sourceId);
                }
                for (int c = 0; c < _count; c++)
                {
                    CurseBlessingDefinition card = _cards[c];
                    if (card == null) continue;
                    int sourceId = c + 1;
                    bool purified = _purified[c];
                    bool empowered = _empowered[c];
                    int modCount = card.ModifierCount;
                    for (int m = 0; m < modCount; m++)
                    {
                        StatModifier modifier = card.GetModifier(m);
                        bool isCurse = IsCurseModifier(in modifier);
                        if (purified && isCurse) continue;
                        if (empowered && !isCurse) modifier = EmpowerModifier(in modifier);
                        _sheet.Add(sourceId, in modifier);
                    }
                }
                CardSetBonusCatalog.ApplySetBonuses(_sheet, _archetypeCounts);
            }
            finally
            {
                _sheet.EndBatch();
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Dev-only helper that removes a single card and rebuilds card stat sources cleanly.</summary>
        public bool DevRemoveAt(int index) => TrySacrificeCard(index, out _);

        /// <summary>Dev-only helper that removes all acquired cards and their stat modifiers.</summary>
        public void DevClearAll()
        {
            if (_count == 0) return;
            for (int i = 0; i < _count; i++)
            {
                _cards[i] = null;
                _purified[i] = false;
                _empowered[i] = false;
            }
            _count = 0;
            Array.Clear(_archetypeCounts, 0, _archetypeCounts.Length);
            RebuildCardModifiers();
            OnInventoryChanged?.Invoke();
        }
#endif

        internal void Capture(Save.RunSaveData data)
        {
            data.CardIds = new string[_count];
            data.CardPurified = new bool[_count];
            data.CardEmpowered = new bool[_count];
            for (int i = 0; i < _count; i++)
            {
                data.CardIds[i] = _cards[i].Id;
                data.CardPurified[i] = _purified[i];
                data.CardEmpowered[i] = _empowered[i];
            }
        }

        internal void Restore(Save.RunSaveData data, CardCatalog catalog)
        {
            if (catalog == null) return;
            for (int i = 0; i < data.CardIds.Length; i++)
            {
                for (int j = 0; j < catalog.Count; j++)
                {
                    var card = catalog.Get(j);
                    if (card == null || card.Id != data.CardIds[i]) continue;
                    if (!TryAcquire(card)) break;
                    if (data.CardPurified[i]) TryPurifyCurse(_count - 1);
                    if (data.CardEmpowered[i]) TryEmpowerCard(_count - 1);
                    break;
                }
            }
        }
    }
}
