using System;

namespace RetroFPS.Meta
{
    /// <summary>Mechanical card identifiers and their permanent unlock prices.</summary>
    public static class UnlockableCardCatalog
    {
        public static readonly string[] AllUnlockableCardIds =
        {
            "verdict_echo", "broken_seal", "ash_wake", "blood_tempest", "brief_ember", "death_sentence"
        };

        /// <summary>Checks whether a card requires a permanent unlock using ordinal comparison.</summary>
        public static bool IsUnlockableCard(string cardId) => GetIndex(cardId) >= 0;

        /// <summary>Returns the unlock price, or -1 for a card without an unlock.</summary>
        public static int GetUnlockCost(string cardId)
        {
            switch (cardId)
            {
                case "verdict_echo": return 110;
                case "broken_seal": return 130;
                case "ash_wake": return 130;
                case "blood_tempest": return 190;
                case "brief_ember": return 210;
                case "death_sentence": return 240;
                default: return -1;
            }
        }

        internal static int GetIndex(string cardId)
        {
            for (int i = 0; i < AllUnlockableCardIds.Length; i++)
                if (string.Equals(cardId, AllUnlockableCardIds[i], StringComparison.Ordinal)) return i;
            return -1;
        }
    }
}
