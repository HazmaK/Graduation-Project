using System;

namespace RetroFPS.Stats
{
    /// <summary>Fixed-capacity modifier storage with allocation-free evaluation.</summary>
    public sealed class StatSheet
    {
        /// <summary>Maximum number of simultaneous modifiers.</summary>
        public const int MaxModifiers = 64;

        private readonly StatModifier[] _modifiers = new StatModifier[MaxModifiers];
        private readonly int[] _sources = new int[MaxModifiers];
        private IStatContext _context;
        private int _count;
        private int _version;
        private int _batchDepth;
        private bool _batchDirty;

        /// <summary>Live condition context, or null when unset.</summary>
        public IStatContext Context => _context;
        /// <summary>Number of stored modifiers.</summary>
        public int Count => _count;
        /// <summary>Revision incremented when storage or the context reference changes.</summary>
        public int Version => _version;
        /// <summary>Raised after a storage or context reference change.</summary>
        public event Action OnChanged;

        /// <summary>Defers <see cref="OnChanged"/> until the matching <see cref="EndBatch"/>; supports nesting.</summary>
        public void BeginBatch() => _batchDepth++;

        /// <summary>Closes the current batch and raises <see cref="OnChanged"/> once if any mutation occurred.</summary>
        public void EndBatch()
        {
            if (_batchDepth == 0) return;
            _batchDepth--;
            if (_batchDepth == 0 && _batchDirty)
            {
                _batchDirty = false;
                OnChanged?.Invoke();
            }
        }

        /// <summary>Assigns the live condition context; null disables conditional modifiers.</summary>
        public void SetContext(IStatContext context)
        {
            if (ReferenceEquals(_context, context)) return;
            _context = context;
            Changed();
        }

        /// <summary>
        /// Adds a finite modifier, returning false when capacity is exhausted, the value is non-finite,
        /// or a <see cref="StatId.MaxHealth"/> modifier uses a non-<see cref="StatCondition.Always"/> condition
        /// (health-based conditions depend on max health and would be circular).
        /// </summary>
        public bool Add(int sourceId, in StatModifier modifier)
        {
            if (_count == MaxModifiers || float.IsNaN(modifier.Value) || float.IsInfinity(modifier.Value))
                return false;
            if (modifier.Stat == StatId.MaxHealth && modifier.Condition != StatCondition.Always)
                return false;
            _sources[_count] = sourceId;
            _modifiers[_count++] = modifier;
            Changed();
            return true;
        }

        /// <summary>Removes all modifiers from a source and returns the number removed.</summary>
        public int RemoveSource(int sourceId)
        {
            int kept = 0;
            for (int i = 0; i < _count; i++)
            {
                if (_sources[i] == sourceId) continue;
                _sources[kept] = _sources[i];
                _modifiers[kept++] = _modifiers[i];
            }
            int removed = _count - kept;
            if (removed == 0) return 0;
            Array.Clear(_sources, kept, removed);
            Array.Clear(_modifiers, kept, removed);
            _count = kept;
            Changed();
            return removed;
        }

        /// <summary>Removes all modifiers while preserving the live context.</summary>
        public void Clear()
        {
            if (_count == 0) return;
            Array.Clear(_sources, 0, _count);
            Array.Clear(_modifiers, 0, _count);
            _count = 0;
            Changed();
        }

        /// <summary>Copies all active modifiers and live context into <paramref name="target"/> without allocations.</summary>
        public void CopyTo(StatSheet target)
        {
            if (target == null || ReferenceEquals(this, target)) return;
            int prevCount = target._count;
            target._count = _count;
            target._context = _context;
            if (_count > 0)
            {
                Array.Copy(_sources, target._sources, _count);
                Array.Copy(_modifiers, target._modifiers, _count);
            }
            if (prevCount > _count)
            {
                Array.Clear(target._sources, _count, prevCount - _count);
                Array.Clear(target._modifiers, _count, prevCount - _count);
            }
            target.Changed();
        }

        /// <summary>Applies flat, percentage and multiplicative adjustments, then ratio bounds for positive bases.</summary>
        public float Evaluate(StatId stat, float baseValue)
        {
            if (float.IsNaN(baseValue) || float.IsInfinity(baseValue)) return 0f;
            float flat = 0f;
            float percent = 0f;
            float multiply = 1f;
            for (int i = 0; i < _count; i++)
            {
                ref readonly StatModifier modifier = ref _modifiers[i];
                if (modifier.Stat != stat || !Matches(modifier.Condition)) continue;
                switch (modifier.Op)
                {
                    case StatOp.AddFlat: flat += modifier.Value; break;
                    case StatOp.AddPercent: percent += modifier.Value; break;
                    case StatOp.Multiply: multiply *= modifier.Value; break;
                }
            }
            float raw = (baseValue + flat) * Math.Max(0f, 1f + percent) * multiply;
            if (float.IsNaN(raw) || raw <= 0f) raw = 0f;
            if (baseValue <= 0f) return float.IsInfinity(raw) ? 0f : raw;
            GetRatioBounds(stat, out float minRatio, out float maxRatio);
            return Math.Max(baseValue * minRatio, Math.Min(baseValue * maxRatio, raw));
        }

        /// <summary>Returns the base-relative safety bounds; unknown identifiers retain the nonnegative raw value.</summary>
        public static void GetRatioBounds(StatId stat, out float minRatio, out float maxRatio)
        {
            switch (stat)
            {
                case StatId.DamageDealt: minRatio = 0.60f; maxRatio = 2.00f; return;
                case StatId.MeleeDamage: minRatio = 0.60f; maxRatio = 2.25f; return;
                case StatId.FireRate: minRatio = 0.65f; maxRatio = 1.75f; return;
                case StatId.MoveSpeed: minRatio = 0.80f; maxRatio = 1.45f; return;
                case StatId.DashRechargeTime: minRatio = 0.45f; maxRatio = 1.60f; return;
                case StatId.MaxHealth: minRatio = 0.55f; maxRatio = 1.80f; return;
                case StatId.DamageTaken: minRatio = 0.55f; maxRatio = 1.85f; return;
                case StatId.HealReceived:
                case StatId.HarvestHeal: minRatio = 0.35f; maxRatio = 2.25f; return;
                case StatId.OrbDropChance: minRatio = 0.00f; maxRatio = 2.00f; return;
                case StatId.AmmoPickupAmount: minRatio = 0.50f; maxRatio = 2.00f; return;
                case StatId.OverhealCap: minRatio = 1.00f; maxRatio = 2.00f; return;
                case StatId.MaxEnergy: minRatio = 0.66f; maxRatio = 2.0f; return;
                default: minRatio = 0f; maxRatio = float.PositiveInfinity; return;
            }
        }

        private bool Matches(StatCondition condition)
        {
            switch (condition)
            {
                case StatCondition.Always: return true;
                case StatCondition.HealthBelowHalf: return _context != null && _context.HealthFraction < 0.5f;
                case StatCondition.Overhealed: return _context != null && _context.IsOverhealed;
                default: return false;
            }
        }

        private void Changed()
        {
            unchecked { _version++; }
            if (_batchDepth > 0)
            {
                _batchDirty = true;
                return;
            }
            OnChanged?.Invoke();
        }
    }
}
