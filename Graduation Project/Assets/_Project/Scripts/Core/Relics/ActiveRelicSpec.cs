using UnityEngine;

namespace RetroFPS.Relics
{
    /// <summary>Immutable tuning and presentation data for one relic.</summary>
    public readonly struct ActiveRelicSpec
    {
        /// <summary>Stable catalog identifier.</summary>
        public ActiveRelicId Id { get; }
        /// <summary>Charge needed for one use.</summary>
        public int MaxCharge { get; }
        /// <summary>Localized title key.</summary>
        public string NameKey { get; }
        /// <summary>Localized description key.</summary>
        public string DescKey { get; }
        /// <summary>Display tint.</summary>
        public Color AccentColor { get; }

        internal ActiveRelicSpec(ActiveRelicId id, int max, string key, Color color)
        {
            Id = id;
            MaxCharge = max;
            NameKey = "hud.relic." + key + ".name";
            DescKey = "hud.relic." + key + ".desc";
            AccentColor = color;
        }
    }
}
