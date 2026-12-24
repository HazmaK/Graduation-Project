using RetroFPS.Stats;
using UnityEngine;

namespace RetroFPS.Run.Cards
{
    public enum CardArchetype
    {
        Executioner = 0,
        Verdict = 1,
        Tempest = 2,
        BloodOath = 3
    }

    /// <summary>Presentation and cumulative two- and three-card bonuses for each archetype.</summary>
    public static class CardSetBonusCatalog
    {
        public const int Count = 4;
        public const int FirstSetSourceId = 101;

        public static string GetNameKey(CardArchetype archetype) => archetype switch
        {
            CardArchetype.Executioner => "hud.card.archetype.executioner",
            CardArchetype.Verdict => "hud.card.archetype.verdict",
            CardArchetype.Tempest => "hud.card.archetype.tempest",
            CardArchetype.BloodOath => "hud.card.archetype.blood_oath",
            _ => string.Empty
        };

        public static Color GetColor(CardArchetype archetype) => archetype switch
        {
            CardArchetype.Executioner => new Color(0.85f, 0.22f, 0.23f, 1f),
            CardArchetype.Verdict => new Color(0.30f, 0.79f, 0.94f, 1f),
            CardArchetype.Tempest => new Color(0.96f, 0.64f, 0.38f, 1f),
            CardArchetype.BloodOath => new Color(0.61f, 0.36f, 0.90f, 1f),
            _ => Color.white
        };

        /// <summary>Replaces set sources inside the inventory's current stat batch.</summary>
        public static void ApplySetBonuses(StatSheet sheet, int[] archetypeCounts)
        {
            for (int i = 0; i < Count; i++) sheet.RemoveSource(FirstSetSourceId + i);
            for (int i = 0; i < Count; i++)
            {
                int count = archetypeCounts[i];
                if (count < 2) continue;
                int source = FirstSetSourceId + i;
                switch ((CardArchetype)i)
                {
                    case CardArchetype.Executioner:
                        sheet.Add(source, new StatModifier(StatId.MeleeDamage, StatOp.AddPercent, 0.15f));
                        sheet.Add(source, new StatModifier(StatId.HarvestHeal, StatOp.Multiply, 1.10f));
                        if (count < 3) break;
                        sheet.Add(source, new StatModifier(StatId.MeleeDamage, StatOp.AddPercent, 0.20f));
                        sheet.Add(source, new StatModifier(StatId.OverhealCap, StatOp.AddFlat, 30f));
                        break;
                    case CardArchetype.Verdict:
                        sheet.Add(source, new StatModifier(StatId.DamageTaken, StatOp.AddPercent, -0.10f));
                        sheet.Add(source, new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.10f));
                        if (count < 3) break;
                        sheet.Add(source, new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.15f));
                        sheet.Add(source, new StatModifier(StatId.DashRechargeTime, StatOp.Multiply, 0.85f));
                        break;
                    case CardArchetype.Tempest:
                        sheet.Add(source, new StatModifier(StatId.FireRate, StatOp.AddPercent, 0.12f));
                        sheet.Add(source, new StatModifier(StatId.MoveSpeed, StatOp.AddPercent, 0.08f));
                        if (count < 3) break;
                        sheet.Add(source, new StatModifier(StatId.FireRate, StatOp.AddPercent, 0.15f));
                        sheet.Add(source, new StatModifier(StatId.AmmoPickupAmount, StatOp.AddPercent, 0.25f));
                        break;
                    case CardArchetype.BloodOath:
                        sheet.Add(source, new StatModifier(StatId.OverhealCap, StatOp.AddFlat, 25f));
                        sheet.Add(source, new StatModifier(StatId.HealReceived, StatOp.AddPercent, 0.15f));
                        if (count < 3) break;
                        sheet.Add(source, new StatModifier(StatId.DamageDealt, StatOp.AddPercent, 0.20f));
                        sheet.Add(source, new StatModifier(StatId.OrbDropChance, StatOp.Multiply, 1.30f));
                        break;
                }
            }
        }
    }
}
