using System;
using RetroFPS.Stats;

namespace RetroFPS.Run.Araf
{
    /// <summary>Applies and removes the temporary Araf maximum-health penalty.</summary>
    public static class ArafWound
    {
        /// <summary>Reserved modifier source, separate from card sources 1 through 16.</summary>
        public const int SourceId = 1000;

        /// <summary>Replaces the wound with a percentage penalty capped at 50%; null sheets and invalid amounts do nothing.</summary>
        public static bool Apply(StatSheet sheet, float amount)
        {
            if (sheet == null || amount <= 0f || float.IsNaN(amount)) return false;
            float percent = Math.Min(0.50f, amount / 100f);
            sheet.BeginBatch();
            try
            {
                sheet.RemoveSource(SourceId);
                return sheet.Add(SourceId, new StatModifier(StatId.MaxHealth, StatOp.AddPercent, -percent));
            }
            finally
            {
                sheet.EndBatch();
            }
        }

        /// <summary>Removes the wound without affecting other modifier sources; null sheets are ignored.</summary>
        public static void Remove(StatSheet sheet) => sheet?.RemoveSource(SourceId);
    }
}
