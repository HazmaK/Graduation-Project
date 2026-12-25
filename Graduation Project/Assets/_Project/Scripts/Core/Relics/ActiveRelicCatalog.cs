using RetroFPS.Run;
using UnityEngine;

namespace RetroFPS.Relics
{
    /// <summary>Indexed relic definitions and unbiased loot selection.</summary>
    public static class ActiveRelicCatalog
    {
        /// <summary>Number of equippable relics.</summary>
        public const int Count = 5;
        private static readonly ActiveRelicSpec[] Specs =
        {
            default,
            new ActiveRelicSpec(ActiveRelicId.BellOfPenance, 6, "bell_of_penance", new Color(0.92f, 0.74f, 0.28f)),
            new ActiveRelicSpec(ActiveRelicId.BloodChalice, 7, "blood_chalice", new Color(0.86f, 0.16f, 0.22f)),
            new ActiveRelicSpec(ActiveRelicId.CinderFlask, 5, "cinder_flask", new Color(0.98f, 0.48f, 0.14f)),
            new ActiveRelicSpec(ActiveRelicId.PurgatoryMirror, 6, "purgatory_mirror", new Color(0.68f, 0.42f, 0.96f)),
            new ActiveRelicSpec(ActiveRelicId.BoneMagnet, 5, "bone_magnet", new Color(0.82f, 0.86f, 0.78f))
        };

        /// <summary>Returns the empty spec for unknown identifiers.</summary>
        public static ActiveRelicSpec Get(ActiveRelicId id) => (int)id <= Count ? Specs[(int)id] : default;

        /// <summary>Samples uniformly, skipping the excluded identifier.</summary>
        public static ActiveRelicId RollRandom(RunRandom rng, ActiveRelicId exclude = ActiveRelicId.None)
        {
            int skip = (int)Get(exclude).Id;
            int roll = rng.Range(1, skip == 0 ? Count + 1 : Count);
            return (ActiveRelicId)(skip > 0 && roll >= skip ? roll + 1 : roll);
        }
    }
}
