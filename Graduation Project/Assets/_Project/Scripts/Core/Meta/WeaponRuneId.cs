namespace RetroFPS.Meta
{
    /// <summary>Stable persisted rune identifiers; zero represents an empty slot.</summary>
    public enum WeaponRuneId
    {
        None = 0,
        ArbalestPiercing = 1,
        ArbalestEmberFan = 2,
        BladeWideSunder = 3,
        BladeAerialHarvest = 4,
        ShotgunSunderHook = 5,
        ShotgunRecoilBoost = 6
    }

    /// <summary>Rune prices, weapon slots and cached localization keys.</summary>
    public static class WeaponRuneCatalog
    {
        public const int WeaponSlotCount = 3;

        public static readonly WeaponRuneId[] AllUnlockableRunes =
        {
            WeaponRuneId.ArbalestPiercing, WeaponRuneId.ArbalestEmberFan,
            WeaponRuneId.BladeWideSunder, WeaponRuneId.BladeAerialHarvest,
            WeaponRuneId.ShotgunSunderHook, WeaponRuneId.ShotgunRecoilBoost
        };

        /// <summary>Returns 0 for Arbalest, 1 for Blade, 2 for Shotgun, or -1 for an invalid rune.</summary>
        public static int GetWeaponSlotIndex(WeaponRuneId id)
        {
            switch (id)
            {
                case WeaponRuneId.ArbalestPiercing:
                case WeaponRuneId.ArbalestEmberFan: return 0;
                case WeaponRuneId.BladeWideSunder:
                case WeaponRuneId.BladeAerialHarvest: return 1;
                case WeaponRuneId.ShotgunSunderHook:
                case WeaponRuneId.ShotgunRecoilBoost: return 2;
                default: return -1;
            }
        }

        /// <summary>Returns the unlock price, or -1 for an invalid rune.</summary>
        public static int GetCost(WeaponRuneId id)
        {
            switch (id)
            {
                case WeaponRuneId.ArbalestPiercing: return 120;
                case WeaponRuneId.ArbalestEmberFan: return 180;
                case WeaponRuneId.BladeWideSunder: return 120;
                case WeaponRuneId.BladeAerialHarvest: return 180;
                case WeaponRuneId.ShotgunSunderHook: return 130;
                case WeaponRuneId.ShotgunRecoilBoost: return 190;
                default: return -1;
            }
        }

        /// <summary>Returns a cached name key, or an empty string for an invalid rune.</summary>
        public static string GetNameKey(WeaponRuneId id)
        {
            switch (id)
            {
                case WeaponRuneId.ArbalestPiercing: return "meta.rune.arbalest_piercing.name";
                case WeaponRuneId.ArbalestEmberFan: return "meta.rune.arbalest_ember_fan.name";
                case WeaponRuneId.BladeWideSunder: return "meta.rune.blade_wide_sunder.name";
                case WeaponRuneId.BladeAerialHarvest: return "meta.rune.blade_aerial_harvest.name";
                case WeaponRuneId.ShotgunSunderHook: return "meta.rune.shotgun_sunder_hook.name";
                case WeaponRuneId.ShotgunRecoilBoost: return "meta.rune.shotgun_recoil_boost.name";
                default: return string.Empty;
            }
        }

        /// <summary>Returns a cached description key, or an empty string for an invalid rune.</summary>
        public static string GetDescKey(WeaponRuneId id)
        {
            switch (id)
            {
                case WeaponRuneId.ArbalestPiercing: return "meta.rune.arbalest_piercing.desc";
                case WeaponRuneId.ArbalestEmberFan: return "meta.rune.arbalest_ember_fan.desc";
                case WeaponRuneId.BladeWideSunder: return "meta.rune.blade_wide_sunder.desc";
                case WeaponRuneId.BladeAerialHarvest: return "meta.rune.blade_aerial_harvest.desc";
                case WeaponRuneId.ShotgunSunderHook: return "meta.rune.shotgun_sunder_hook.desc";
                case WeaponRuneId.ShotgunRecoilBoost: return "meta.rune.shotgun_recoil_boost.desc";
                default: return string.Empty;
            }
        }
    }
}
