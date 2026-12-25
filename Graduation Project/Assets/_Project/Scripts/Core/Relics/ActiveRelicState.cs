using System;

namespace RetroFPS.Relics
{
    /// <summary>Run-owned active slot and bounded charge.</summary>
    public sealed class ActiveRelicState
    {
        /// <summary>Current relic or None.</summary>
        public ActiveRelicId Equipped { get; private set; }
        /// <summary>Stored charge.</summary>
        public int Charge { get; private set; }
        /// <summary>Charge required to activate.</summary>
        public int MaxCharge => ActiveRelicCatalog.Get(Equipped).MaxCharge;
        /// <summary>Whether the slot is occupied.</summary>
        public bool HasRelic => Equipped != ActiveRelicId.None;
        /// <summary>Whether activation is available.</summary>
        public bool IsReady => HasRelic && Charge == MaxCharge;
        /// <summary>Charge fraction, zero for an empty slot.</summary>
        public float ChargeNormalized => HasRelic ? (float)Charge / MaxCharge : 0f;
        /// <summary>Reports identifier, charge and capacity after changes.</summary>
        public event Action<ActiveRelicId, int, int> OnChanged;

        /// <summary>Replaces the slot and returns its previous occupant.</summary>
        public ActiveRelicId Equip(ActiveRelicId id, bool startFull = true)
        {
            ActiveRelicId previous = Equipped;
            ActiveRelicSpec spec = ActiveRelicCatalog.Get(id);
            int next = startFull ? spec.MaxCharge : 0;
            if (previous == spec.Id && Charge == next) return previous;
            Equipped = spec.Id;
            SetCharge(next);
            return previous;
        }

        /// <summary>Adds positive charge up to capacity.</summary>
        public void AddCharge(int amount)
        {
            if (amount > 0 && Charge < MaxCharge) SetCharge(Charge + Math.Min(amount, MaxCharge - Charge));
        }

        /// <summary>Spends a full charge if ready.</summary>
        public bool TryConsumeCharge()
        {
            if (!IsReady) return false;
            SetCharge(0);
            return true;
        }

        /// <summary>Empties the slot.</summary>
        public void Clear() => Equip(ActiveRelicId.None);

        private void SetCharge(int value)
        {
            Charge = value;
            OnChanged?.Invoke(Equipped, Charge, MaxCharge);
        }
    }
}
