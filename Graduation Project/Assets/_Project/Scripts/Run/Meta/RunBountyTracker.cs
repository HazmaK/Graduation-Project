using System;
using RetroFPS.Meta;
using UnityEngine;

namespace RetroFPS.Run.Meta
{
    /// <summary>Counts feats for one run. The profile owns permanent completion and shard payouts.</summary>
    public static class RunBountyTracker
    {
        private static readonly int[] Counts = new int[MetaBountyCatalog.Count];

        static RunBountyTracker() => Subscribe();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => ResetCounts(null);

        // RunEvents clears its delegates during subsystem registration, even without domain reload.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Subscribe()
        {
            RunEvents.OnRunChanged -= ResetCounts;
            RunEvents.OnRunChanged += ResetCounts;
            MetaRuntime.SetBountyProgressProvider(GetProgress);
        }

        /// <summary>Returns the current run's progress toward a bounty, or zero for invalid identifiers.</summary>
        public static int GetProgress(MetaBountyId id)
        {
            return (uint)id < (uint)Counts.Length ? Counts[(int)id] : 0;
        }

        internal static int[] Capture() => (int[])Counts.Clone();

        internal static void Restore(int[] counts)
        {
            Array.Clear(Counts, 0, Counts.Length);
            if (counts != null) Array.Copy(counts, Counts, Math.Min(counts.Length, Counts.Length));
        }

        private static void ResetCounts(RunState run) => Restore(run?.TakeRestoredBounties());

        private static void Advance(MetaBountyId id)
        {
            if (RunEvents.CurrentRun == null) return;
            int target = MetaBountyCatalog.GetTargetCount(id);
            ref int count = ref Counts[(int)id];
            if (count < target && ++count == target)
                MetaRuntime.TryCompleteBounty(id, out _);
        }

        /// <summary>Counts one kill and credits any applicable specialties.</summary>
        public static void RecordKill(bool isCrit, bool isMelee)
        {
            Advance(MetaBountyId.FirstBlood);
            if (isCrit) Advance(MetaBountyId.CriticalEye);
            if (isMelee) Advance(MetaBountyId.BladeReaper);
        }

        /// <summary>Credits both parry milestones.</summary>
        public static void RecordParry()
        {
            Advance(MetaBountyId.ParryInitiate);
            Advance(MetaBountyId.ParryMaster);
        }

        /// <summary>Credits a kill against a marked enemy.</summary>
        public static void RecordSunderKill() => Advance(MetaBountyId.SunderExecutioner);

        /// <summary>Credits a guard broken by Meteor Slam.</summary>
        public static void RecordSlamGuardBreak() => Advance(MetaBountyId.SlamBreaker);

        /// <summary>Credits a lethal deflection.</summary>
        public static void RecordReflectKill() => Advance(MetaBountyId.ReflectKiller);

        /// <summary>Credits a completed tower encounter.</summary>
        public static void RecordRoomCleared() => Advance(MetaBountyId.RoomSweeper);

        /// <summary>Credits a broken Araf seal.</summary>
        public static void RecordSealBroken() => Advance(MetaBountyId.SealBreaker);

        /// <summary>Credits a successful return from Araf.</summary>
        public static void RecordArafEscaped() => Advance(MetaBountyId.ArafSurvivor);

        /// <summary>Credits the Judge’s defeat.</summary>
        public static void RecordBossDefeated() => Advance(MetaBountyId.JudgeVanquisher);
    }
}
