using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Generation, encounter and lighting parameters for a Tower floor.</summary>
    public readonly struct TowerFloorProfile
    {
        /// <summary>Zero-based floor.</summary>
        public int FloorIndex { get; }
        /// <summary>Banner heading.</summary>
        public string FloorTitle { get; }
        /// <summary>Banner description.</summary>
        public string FloorSubtitle { get; }
        /// <summary>Main path arenas.</summary>
        public int ArenaCount { get; }
        /// <summary>Standard arena modifier probability.</summary>
        public float ModifierChance { get; }
        /// <summary>Enemy damage factor.</summary>
        public float EnemyDamageMultiplier { get; }
        /// <summary>Enemy speed factor.</summary>
        public float EnemySpeedMultiplier { get; }
        /// <summary>Enemy health factor.</summary>
        public float EnemyHealthMultiplier { get; }
        /// <summary>Floor fog tint.</summary>
        public Color FogColor { get; }
        /// <summary>Ambient light tint.</summary>
        public Color AmbientColor { get; }
        /// <summary>Linear fog start distance.</summary>
        public float FogStart { get; }
        /// <summary>Linear fog end distance.</summary>
        public float FogEnd { get; }

        internal TowerFloorProfile(int floorIndex, string floorTitle, string floorSubtitle,
            int arenaCount, float modifierChance, float enemyDamageMultiplier,
            float enemySpeedMultiplier, float enemyHealthMultiplier, Color fogColor,
            Color ambientColor, float fogStart, float fogEnd)
        {
            FloorIndex = floorIndex;
            FloorTitle = floorTitle;
            FloorSubtitle = floorSubtitle;
            ArenaCount = arenaCount;
            ModifierChance = modifierChance;
            EnemyDamageMultiplier = enemyDamageMultiplier;
            EnemySpeedMultiplier = enemySpeedMultiplier;
            EnemyHealthMultiplier = enemyHealthMultiplier;
            FogColor = fogColor;
            AmbientColor = ambientColor;
            FogStart = fogStart;
            FogEnd = fogEnd;
        }
    }

    /// <summary>Resolves floor progression independently of scene state.</summary>
    public static class TowerFloorEscalation
    {
        /// <summary>Returns a floor profile with capped late-game enemy growth.</summary>
        public static TowerFloorProfile GetProfile(int floorIndex, int baseArenaCount = 3)
        {
            int arenas = Mathf.Max(1, baseArenaCount);
            if (floorIndex <= 0)
                return new TowerFloorProfile(0, "KAT I — TAŞ MAHZEN", "Mahzenin derinliklerinden yüksel.",
                    arenas, 0.35f, 1f, 1f, 1f, new Color(0.035f, 0.03f, 0.045f),
                    new Color(0.16f, 0.16f, 0.21f), 14f, 60f);
            if (floorIndex == 1)
                return new TowerFloorProfile(1, "KAT II — KOR KULESİ", "Közlerin arasında düşmanların güçleniyor.",
                    arenas + 1, 0.65f, 1.12f, 1.08f, 1.18f, new Color(0.065f, 0.025f, 0.03f),
                    new Color(0.20f, 0.14f, 0.14f), 14f, 56f);

            return new TowerFloorProfile(floorIndex, "KAT " + ((long)floorIndex + 1) + " — SİYAH ZİRVE",
                "Küllerin arasından zirveye tırman.", Mathf.Min(arenas + 2, 5), 0.85f,
                Mathf.Min(1.6f, 1f + 0.12f * floorIndex), Mathf.Min(1.25f, 1f + 0.08f * floorIndex),
                Mathf.Min(1.85f, 1f + 0.18f * floorIndex), new Color(0.05f, 0.025f, 0.075f),
                new Color(0.17f, 0.13f, 0.22f), 12f, 54f);
        }
    }
}
