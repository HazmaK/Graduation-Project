using System;

namespace RetroFPS.Core.Energy
{
    /// <summary>Shared Will pips. Only the next missing pip accumulates recharge time.</summary>
    public sealed class EnergyPool
    {
        public const int MinMaxEnergy = 2;
        public const int DefaultMaxEnergy = 3;
        public const int AbsoluteMaxEnergy = 6;
        public const float DefaultRechargeTime = 1.7f;

        public int Current { get; private set; }
        public int Max { get; private set; }
        public float RechargeTimer { get; private set; }

        public EnergyPool(int max = DefaultMaxEnergy)
        {
            Current = Max = ClampMax(max);
        }

        public static int ClampMax(int max) => Math.Max(MinMaxEnergy, Math.Min(max, AbsoluteMaxEnergy));

        public bool HasEnergy(int cost = 1) => cost >= 0 && Current >= cost;

        public bool TryConsume(int cost = 1)
        {
            if (!HasEnergy(cost)) return false;
            Current -= cost;
            return true;
        }

        public void Restore(int amount = 1)
        {
            if (amount <= 0) return;
            Current += Math.Min(amount, Max - Current);
            if (Current == Max) RechargeTimer = 0f;
        }

        public void RestoreAll()
        {
            Current = Max;
            RechargeTimer = 0f;
        }

        public void SyncMax(int targetMax)
        {
            int next = ClampMax(targetMax);
            if (next == Max) return;
            Current = next > Max ? Current + (next - Max) : Math.Min(Current, next);
            Max = next;
            if (Current == Max) RechargeTimer = 0f;
        }

        public bool Tick(float dt, float rechargeDuration)
        {
            if (Current == Max || dt <= 0f) return false;
            if (rechargeDuration <= 0f)
            {
                RestoreAll();
                return true;
            }

            RechargeTimer += dt;
            int before = Current;
            // Carry frame overshoot into the next pip. At most six iterations.
            while (Current < Max && RechargeTimer >= rechargeDuration)
            {
                RechargeTimer -= rechargeDuration;
                Current++;
            }
            if (Current == Max) RechargeTimer = 0f;
            return Current != before;
        }

        public float GetRechargeNormalized(float rechargeDuration)
            => Current == Max || rechargeDuration <= 0f ? 1f : Math.Min(1f, RechargeTimer / rechargeDuration);
    }
}
