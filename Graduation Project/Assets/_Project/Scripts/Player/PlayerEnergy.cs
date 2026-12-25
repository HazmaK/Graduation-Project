using System;
using RetroFPS.Core.Energy;
using RetroFPS.Stats;
using UnityEngine;

namespace RetroFPS.Player
{
    /// <summary>One shared Will pool for movement, weapon specials and combat refunds.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerEnergy : MonoBehaviour
    {
        [SerializeField] private int baseMaxEnergy = EnergyPool.DefaultMaxEnergy;
        [SerializeField] private float baseRechargeTime = EnergyPool.DefaultRechargeTime;

        private readonly EnergyPool _pool = new EnergyPool();
        private float RechargeTime => PlayerStats.Get(StatId.DashRechargeTime, baseRechargeTime);

        public int Current => _pool.Current;
        public int Max => _pool.Max;
        public int BaseMaxEnergy => baseMaxEnergy;
        public float BaseRechargeTime => baseRechargeTime;
        public float RechargeNormalized => _pool.GetRechargeNormalized(RechargeTime);
        public event Action<int, int> OnEnergyChanged;

        private float _infiniteRemaining;

        /// <summary>Whether Will costs are currently waived.</summary>
        public bool IsInfiniteEnergyActive => _infiniteRemaining > 0f;

        /// <summary>Extends unlimited Will without shortening a longer grant.</summary>
        public void GrantInfiniteEnergy(float duration)
        {
            if (duration > _infiniteRemaining) _infiniteRemaining = duration;
        }

        private void Awake() => ConfigureBase(baseMaxEnergy, baseRechargeTime);

        public void ConfigureBase(int max, float recharge)
        {
            baseMaxEnergy = EnergyPool.ClampMax(max);
            baseRechargeTime = Mathf.Max(0f, recharge);
            SyncStats();
        }

        public void SyncStats()
        {
            int previous = Max;
            float rawMax = PlayerStats.Get(StatId.MaxEnergy, baseMaxEnergy);
            _pool.SyncMax(Mathf.FloorToInt(rawMax + 0.5f));
            if (Max != previous) OnEnergyChanged?.Invoke(Current, Max);
        }

        public bool HasEnergy(int cost = 1)
        {
            if (IsInfiniteEnergyActive) return true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Dev.DevCheatsState.InstantDash) return true;
#endif
            return _pool.HasEnergy(cost);
        }

        public bool TryConsume(int cost = 1)
        {
            if (IsInfiniteEnergyActive) return true;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Dev.DevCheatsState.InstantDash) return true;
#endif
            if (!_pool.TryConsume(cost)) return false;
            if (cost > 0) OnEnergyChanged?.Invoke(Current, Max);
            return true;
        }

        public void Restore(int amount = 1)
        {
            if (amount <= 0 || Current == Max) return;
            _pool.Restore(amount);
            OnEnergyChanged?.Invoke(Current, Max);
        }

        public void RestoreAll()
        {
            if (Current == Max) return;
            _pool.RestoreAll();
            OnEnergyChanged?.Invoke(Current, Max);
        }

        private void Update()
        {
            if (IsInfiniteEnergyActive && !Pause.GamePause.IsSimulationBlocked && !Pause.GamePause.IsGameplayInputBlocked)
                _infiniteRemaining = Mathf.Max(0f, _infiniteRemaining - Time.deltaTime);
            SyncStats();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Dev.DevCheatsState.InstantDash)
            {
                RestoreAll();
                return;
            }
#endif
            if (Current < Max && !Pause.GamePause.IsGameplayInputBlocked && _pool.Tick(Time.deltaTime, RechargeTime))
                OnEnergyChanged?.Invoke(Current, Max);
        }

        /// <summary>Restores Will against the rebuilt capacity, clearing partial recharge.</summary>
        public void ApplySavedSnapshot(int charges)
        {
            SyncStats();
            _pool.RestoreAll();
            _pool.TryConsume(Max - Mathf.Clamp(charges, 0, Max));
            OnEnergyChanged?.Invoke(Current, Max);
        }
    }
}
