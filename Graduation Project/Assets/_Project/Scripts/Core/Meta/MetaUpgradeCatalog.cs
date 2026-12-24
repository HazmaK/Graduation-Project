namespace RetroFPS.Meta
{
    /// <summary>Immutable prices and cached localization keys for permanent upgrades.</summary>
    public static class MetaUpgradeCatalog
    {
        public const int MaxUpgradeLevel = 3;

        private static readonly int[,] Costs =
        {
            { 55, 180, 360 },
            { 70, 200, 390 },
            { 75, 200, 380 },
            { 85, 220, 420 },
            { 60, 175, 350 }
        };

        private static readonly string[] NameKeys =
        {
            "meta.upgrade.fate_dice.name",
            "meta.upgrade.wind_step.name",
            "meta.upgrade.araf_resilience.name",
            "meta.upgrade.keen_verdict.name",
            "meta.upgrade.blood_vein.name"
        };

        private static readonly string[,] LevelDescKeys =
        {
            { "meta.upgrade.fate_dice.lv1", "meta.upgrade.fate_dice.lv2", "meta.upgrade.fate_dice.lv3" },
            { "meta.upgrade.wind_step.lv1", "meta.upgrade.wind_step.lv2", "meta.upgrade.wind_step.lv3" },
            { "meta.upgrade.araf_resilience.lv1", "meta.upgrade.araf_resilience.lv2", "meta.upgrade.araf_resilience.lv3" },
            { "meta.upgrade.keen_verdict.lv1", "meta.upgrade.keen_verdict.lv2", "meta.upgrade.keen_verdict.lv3" },
            { "meta.upgrade.blood_vein.lv1", "meta.upgrade.blood_vein.lv2", "meta.upgrade.blood_vein.lv3" }
        };

        /// <summary>Returns the level cap, or zero for an unknown identifier.</summary>
        public static int GetMaxLevel(MetaUpgradeId id) => IsValid(id) ? MaxUpgradeLevel : 0;

        /// <summary>Returns the next price, or -1 for an invalid identifier or current level.</summary>
        public static int GetNextCost(MetaUpgradeId id, int currentLevel)
        {
            if (!IsValid(id) || currentLevel < 0 || currentLevel >= MaxUpgradeLevel) return -1;
            return Costs[(int)id, currentLevel];
        }

        /// <summary>Returns the cached name key, or an empty string for an unknown identifier.</summary>
        public static string GetNameKey(MetaUpgradeId id) => IsValid(id) ? NameKeys[(int)id] : string.Empty;

        /// <summary>Returns the cached description key for levels 1..3, or an empty string for invalid input.</summary>
        public static string GetLevelDescKey(MetaUpgradeId id, int targetLevel)
        {
            if (!IsValid(id) || targetLevel < 1 || targetLevel > MaxUpgradeLevel) return string.Empty;
            return LevelDescKeys[(int)id, targetLevel - 1];
        }

        internal static bool IsValid(MetaUpgradeId id) => (uint)id < MetaUpgradeIds.Count;
    }
}
