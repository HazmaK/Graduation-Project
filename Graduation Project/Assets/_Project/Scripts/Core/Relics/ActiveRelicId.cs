namespace RetroFPS.Relics
{
    /// <summary>Stable identifiers for the single active slot.</summary>
    public enum ActiveRelicId : byte
    {
        /// <summary>Empty slot.</summary>
        None = 0,
        /// <summary>Stuns nearby enemies.</summary>
        BellOfPenance = 1,
        /// <summary>Trades health for unlimited Will.</summary>
        BloodChalice = 2,
        /// <summary>Throws a shootable explosive.</summary>
        CinderFlask = 3,
        /// <summary>Reflects one hit.</summary>
        PurgatoryMirror = 4,
        /// <summary>Attracts health and ammunition.</summary>
        BoneMagnet = 5
    }
}
