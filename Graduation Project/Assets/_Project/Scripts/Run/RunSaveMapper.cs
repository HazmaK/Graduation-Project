using System;
using RetroFPS.Meta;
using RetroFPS.Player;
using RetroFPS.Run.Cards;
using RetroFPS.Run.Tower;
using RetroFPS.Save;
using RetroFPS.Weapons;
using UnityEngine;

namespace RetroFPS.Run
{
    /// <summary>Maps live gameplay objects to the Core checkpoint format.</summary>
    public static class RunSaveMapper
    {
        /// <summary>Captures a floor boundary or an in-progress run without advancing any stream.</summary>
        public static RunSaveData Capture(RunState state, string sceneName, PlayerHealth health,
            PlayerAmmoInventory ammo, PlayerEnergy energy, WeaponController weapons, int floorIndexOverride = -1)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            var data = new RunSaveData
            {
                SceneName = sceneName,
                SavedAtUtcTicks = DateTime.UtcNow.Ticks,
                HasPlayerSnapshot = health != null || ammo != null || energy != null || weapons != null,
                PlayerHealth = health != null ? Mathf.Min(health.CurrentHealth, health.MaxHealth) : 0f,
                PlayerOverheal = health != null ? Mathf.Max(0f, health.CurrentHealth - health.MaxHealth) : 0f,
                Bolts = ammo != null ? ammo.CurrentBolts : 0,
                Shells = ammo != null ? ammo.CurrentShells : 0,
                EnergyCharges = energy != null ? energy.Current : 0,
                EquippedWeaponSlot = weapons != null ? (int)weapons.CurrentSlot : 0
            };
            state.Capture(data);
            if (floorIndexOverride >= 0) data.FloorIndex = floorIndexOverride;
            return data;
        }

        /// <summary>Rebuilds permanent modifiers before replaying card acquisitions and upgrades.</summary>
        public static RunState RestoreRunState(RunSaveData data, CardCatalog catalog, MetaProfileData profile)
        {
            if (data == null || !data.IsStructurallyValid()) return null;
            data.EnsureValid();
            var state = new RunState(data.Seed);
            profile?.ApplyStatModifiers(state.Stats);
            state.Restore(data, catalog);
            return state;
        }

        /// <summary>Applies saved resources after initialization and any Araf revival.</summary>
        public static void ApplyPlayerSnapshot(RunSaveData data, PlayerHealth health,
            PlayerAmmoInventory ammo, PlayerEnergy energy, WeaponController weapons)
        {
            if (data == null || !data.HasPlayerSnapshot) return;
            if (health != null && data.PlayerHealth > 0) health.ApplySavedSnapshot(data.PlayerHealth, data.PlayerOverheal);
            if (ammo != null) ammo.ApplySavedSnapshot(data.Bolts, data.Shells);
            if (energy != null) energy.ApplySavedSnapshot(data.EnergyCharges);
            if (weapons != null) weapons.ApplySavedSnapshot((WeaponSlot)data.EquippedWeaponSlot);
        }

        /// <summary>Prefers the tower's configured catalog over a loaded fallback.</summary>
        public static CardCatalog ResolveCardCatalog(TowerDirector towerDirector)
        {
            if (towerDirector != null && towerDirector.CardCatalog != null) return towerDirector.CardCatalog;
            var catalogs = Resources.FindObjectsOfTypeAll<CardCatalog>();
            return catalogs.Length > 0 ? catalogs[0] : null;
        }
    }
}
