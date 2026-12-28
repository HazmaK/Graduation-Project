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
        Frenzy = 3,
        GlassFangs = 4,
        StoneGuard = 5,
        Rush = 6,
        HeavyBlow = 7,
        HollowArmor = 8,
        Swarm = 9,
        BladeTithe = 10,
        Focus = 11,
        Crossfeed = 12,
        Relay = 13,
        Aftershock = 14,
        LastStand = 15
    }

    /// <summary>Immutable encounter tuning and reward information.</summary>
    public readonly struct TowerRoomModifierSpec
    {
        /// <summary>Rule identifier.</summary>
        public TowerRoomModifierKind Kind { get; }
        public bool IsPlayerPact => (int)Kind >= (int)TowerRoomModifierKind.BladeTithe;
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
                "Düşman hasarı +%25. Zaferde 5 ek ruh parçası ve daha yüksek nadir kart şansı.", 1.25f, 1f, 1f, 5, .85f),
            new TowerRoomModifierSpec(TowerRoomModifierKind.IronFlesh, "DEMİR TEN",
                "Düşmanların canı %30 artar.", 1f, 1f, 1.3f, 2, 0.75f),
            new TowerRoomModifierSpec(TowerRoomModifierKind.Frenzy, "ÇILGINLIK",
                "Düşmanlar %20 daha hızlı hareket eder.", 1f, 1.2f, 1f, 3, 0f),
            // Fork-only trades. Each improves one enemy stat at the expense of another.
            new TowerRoomModifierSpec(TowerRoomModifierKind.GlassFangs, "CAM DİŞLER",
                "Hasar +%20 / Can -%15", 1.20f, 1f, .85f, 4, 0f),
            new TowerRoomModifierSpec(TowerRoomModifierKind.StoneGuard, "TAŞ MUHAFIZLAR",
                "Can +%20 / Hız -%15", 1f, .85f, 1.20f, 2, .60f),
            new TowerRoomModifierSpec(TowerRoomModifierKind.Rush, "HÜCUM",
                "Hız +%15 / Can -%10", 1f, 1.15f, .90f, 4, 0f),
            new TowerRoomModifierSpec(TowerRoomModifierKind.HeavyBlow, "AĞIR DARBE",
                "Hasar +%15 / Hız -%10", 1.15f, .90f, 1f, 2, .60f),
            new TowerRoomModifierSpec(TowerRoomModifierKind.HollowArmor, "BOŞ ZIRH",
                "Can +%20 / Hasar -%15", .85f, 1f, 1.20f, 4, 0f),
            new TowerRoomModifierSpec(TowerRoomModifierKind.Swarm, "SÜRÜ",
                "Hız +%15 / Hasar -%10", .90f, 1.15f, 1f, 2, .60f),
            new TowerRoomModifierSpec(TowerRoomModifierKind.BladeTithe, "KAN VERGİSİ",
                "3 kılıç isabeti +5 can / Alınan hasar +%12", 1, 1, 1, 4, 0),
            new TowerRoomModifierSpec(TowerRoomModifierKind.Focus, "KESKİN GÖZ",
                "2 kritik +1 irade / Dolum süresi +%25", 1, 1, 1, 2, .60f),
            new TowerRoomModifierSpec(TowerRoomModifierKind.Crossfeed, "ÇAPRAZ İKMAL",
                "Pompalı +2 ok, 5 ok +1 fişek / İkmal -%30", 1, 1, 1, 4, 0),
            new TowerRoomModifierSpec(TowerRoomModifierKind.Relay, "KAN BAĞI",
                "2 silah geçişinde isabet +5 can / Küre şansı -%30", 1, 1, 1, 2, .60f),
            new TowerRoomModifierSpec(TowerRoomModifierKind.Aftershock, "ARTÇI DARBE",
                "Atılma sonrası ilk isabet +%30 / Dolum süresi +%20", 1, 1, 1, 4, 0),
            new TowerRoomModifierSpec(TowerRoomModifierKind.LastStand, "SON NEFES",
                "Yarı can altında hasar +%25 / İyileşme -%15", 1, 1, 1, 2, .60f)
        };

        /// <summary>Returns the shared tuning or the neutral rule for unknown values.</summary>
        public static TowerRoomModifierSpec GetSpec(TowerRoomModifierKind kind) =>
            (uint)kind < Specs.Length ? Specs[(int)kind] : Specs[0];

        /// <summary>Chooses uniformly among active rules when the chance roll succeeds.</summary>
        public static TowerRoomModifierKind RollModifier(RunRandom rng, float chance) =>
            rng.Chance(chance) ? (TowerRoomModifierKind)rng.Range(1, (int)TowerRoomModifierKind.Frenzy + 1) : TowerRoomModifierKind.None;
    }
}
