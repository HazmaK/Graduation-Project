namespace RetroFPS.Run.Tower
{
    /// <summary>Possible Tower encounter rules.</summary>
    public enum TowerRoomModifierKind
    {
        /// <summary>Standard encounter.</summary>
        None = 0,
        /// <summary>Higher enemy damage.</summary>
        BloodRite = 1,
        /// <summary>Higher enemy health.</summary>
        IronFlesh = 2,
        /// <summary>Faster enemies.</summary>
        Frenzy = 3
    }

    /// <summary>Immutable encounter tuning and reward information.</summary>
    public readonly struct TowerRoomModifierSpec
    {
        /// <summary>Rule identifier.</summary>
        public TowerRoomModifierKind Kind { get; }
        /// <summary>Banner heading.</summary>
        public string Title { get; }
        /// <summary>Banner description.</summary>
        public string Subtitle { get; }
        /// <summary>Enemy damage factor.</summary>
        public float DamageMultiplier { get; }
        /// <summary>Enemy movement factor.</summary>
        public float SpeedMultiplier { get; }
        /// <summary>Enemy health factor.</summary>
        public float HealthMultiplier { get; }
        /// <summary>Extra shards on completion.</summary>
        public int BonusSoulShards { get; }
        /// <summary>Additive rare card weight.</summary>
        public float RareWeightBoost { get; }

        internal TowerRoomModifierSpec(TowerRoomModifierKind kind, string title, string subtitle,
            float damageMultiplier, float speedMultiplier, float healthMultiplier,
            int bonusSoulShards, float rareWeightBoost)
        {
            Kind = kind;
            Title = title;
            Subtitle = subtitle;
            DamageMultiplier = damageMultiplier;
            SpeedMultiplier = speedMultiplier;
            HealthMultiplier = healthMultiplier;
            BonusSoulShards = bonusSoulShards;
            RareWeightBoost = rareWeightBoost;
        }
    }

    /// <summary>Shared encounter rules indexed by modifier kind.</summary>
    public static class TowerRoomModifierCatalog
    {
        private static readonly TowerRoomModifierSpec[] Specs =
        {
            new TowerRoomModifierSpec(TowerRoomModifierKind.None, "", "", 1f, 1f, 1f, 0, 0f),
            new TowerRoomModifierSpec(TowerRoomModifierKind.BloodRite, "KAN AYİNİ",
                "Düşmanlar %25 daha fazla hasar verir.", 1.25f, 1f, 1f, 3, 0f),
            new TowerRoomModifierSpec(TowerRoomModifierKind.IronFlesh, "DEMİR TEN",
                "Düşmanların canı %30 artar.", 1f, 1f, 1.3f, 2, 0.75f),
            new TowerRoomModifierSpec(TowerRoomModifierKind.Frenzy, "ÇILGINLIK",
                "Düşmanlar %20 daha hızlı hareket eder.", 1f, 1.2f, 1f, 3, 0f)
        };

        /// <summary>Returns the shared tuning or the neutral rule for unknown values.</summary>
        public static TowerRoomModifierSpec GetSpec(TowerRoomModifierKind kind) =>
            (uint)kind < Specs.Length ? Specs[(int)kind] : Specs[0];

        /// <summary>Chooses uniformly among active rules when the chance roll succeeds.</summary>
        public static TowerRoomModifierKind RollModifier(RunRandom rng, float chance) =>
            rng.Chance(chance) ? (TowerRoomModifierKind)rng.Range(1, Specs.Length) : TowerRoomModifierKind.None;
    }
}
