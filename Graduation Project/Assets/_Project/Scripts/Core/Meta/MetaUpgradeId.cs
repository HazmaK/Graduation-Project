namespace RetroFPS.Meta
{
    /// <summary>Stable identifiers serialized in the meta profile.</summary>
    public enum MetaUpgradeId
    {
        FateDice = 0,
        WindStep = 1,
        ArafResilience = 2,
        KeenVerdict = 3,
        BloodVein = 4
    }

    /// <summary>Size of the persistent upgrade table.</summary>
    public static class MetaUpgradeIds
    {
        public const int Count = 5;
    }
}
