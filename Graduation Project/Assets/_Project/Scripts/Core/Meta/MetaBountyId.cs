namespace RetroFPS.Meta
{
    /// <summary>Stable persisted identifiers for once-per-profile mini bounties.</summary>
    public enum MetaBountyId
    {
        FirstBlood = 0,
        ParryInitiate = 1,
        ParryMaster = 2,
        SunderExecutioner = 3,
        SlamBreaker = 4,
        BladeReaper = 5,
        CriticalEye = 6,
        RoomSweeper = 7,
        ArafSurvivor = 8,
        SealBreaker = 9,
        JudgeVanquisher = 10,
        ReflectKiller = 11
    }

    /// <summary>Completion targets and soul shard rewards for the twelve mini bounties.</summary>
    public static class MetaBountyCatalog
    {
        public const int Count = 12;

        /// <summary>Returns a bounty's shard reward, or -1 for an invalid identifier.</summary>
        public static int GetReward(MetaBountyId id)
        {
            switch (id)
            {
                case MetaBountyId.FirstBlood: return 15;
                case MetaBountyId.ParryInitiate: return 20;
                case MetaBountyId.ParryMaster: return 35;
                case MetaBountyId.SunderExecutioner: return 25;
                case MetaBountyId.SlamBreaker: return 25;
                case MetaBountyId.BladeReaper: return 20;
                case MetaBountyId.CriticalEye: return 20;
                case MetaBountyId.RoomSweeper: return 20;
                case MetaBountyId.ArafSurvivor: return 25;
                case MetaBountyId.SealBreaker: return 20;
                case MetaBountyId.JudgeVanquisher: return 40;
                case MetaBountyId.ReflectKiller: return 30;
                default: return -1;
            }
        }

        /// <summary>Returns the required event count, or -1 for an invalid identifier.</summary>
        public static int GetTargetCount(MetaBountyId id)
        {
            switch (id)
            {
                case MetaBountyId.FirstBlood: return 50;
                case MetaBountyId.ParryInitiate: return 8;
                case MetaBountyId.ParryMaster: return 25;
                case MetaBountyId.SunderExecutioner: return 12;
                case MetaBountyId.SlamBreaker: return 5;
                case MetaBountyId.BladeReaper: return 35;
                case MetaBountyId.CriticalEye: return 30;
                case MetaBountyId.RoomSweeper: return 6;
                case MetaBountyId.ArafSurvivor: return 1;
                case MetaBountyId.SealBreaker: return 3;
                case MetaBountyId.JudgeVanquisher: return 1;
                case MetaBountyId.ReflectKiller: return 5;
                default: return -1;
            }
        }

        /// <summary>Returns the localization key for a bounty's display name.</summary>
        public static string GetNameKey(MetaBountyId id)
        {
            switch (id)
            {
                case MetaBountyId.FirstBlood: return "meta.bounty.first_blood.name";
                case MetaBountyId.ParryInitiate: return "meta.bounty.parry_initiate.name";
                case MetaBountyId.ParryMaster: return "meta.bounty.parry_master.name";
                case MetaBountyId.SunderExecutioner: return "meta.bounty.sunder_executioner.name";
                case MetaBountyId.SlamBreaker: return "meta.bounty.slam_breaker.name";
                case MetaBountyId.BladeReaper: return "meta.bounty.blade_reaper.name";
                case MetaBountyId.CriticalEye: return "meta.bounty.critical_eye.name";
                case MetaBountyId.RoomSweeper: return "meta.bounty.room_sweeper.name";
                case MetaBountyId.ArafSurvivor: return "meta.bounty.araf_survivor.name";
                case MetaBountyId.SealBreaker: return "meta.bounty.seal_breaker.name";
                case MetaBountyId.JudgeVanquisher: return "meta.bounty.judge_vanquisher.name";
                case MetaBountyId.ReflectKiller: return "meta.bounty.reflect_killer.name";
                default: return string.Empty;
            }
        }

        /// <summary>Returns the localization key for a bounty's requirement description.</summary>
        public static string GetDescKey(MetaBountyId id)
        {
            switch (id)
            {
                case MetaBountyId.FirstBlood: return "meta.bounty.first_blood.desc";
                case MetaBountyId.ParryInitiate: return "meta.bounty.parry_initiate.desc";
                case MetaBountyId.ParryMaster: return "meta.bounty.parry_master.desc";
                case MetaBountyId.SunderExecutioner: return "meta.bounty.sunder_executioner.desc";
                case MetaBountyId.SlamBreaker: return "meta.bounty.slam_breaker.desc";
                case MetaBountyId.BladeReaper: return "meta.bounty.blade_reaper.desc";
                case MetaBountyId.CriticalEye: return "meta.bounty.critical_eye.desc";
                case MetaBountyId.RoomSweeper: return "meta.bounty.room_sweeper.desc";
                case MetaBountyId.ArafSurvivor: return "meta.bounty.araf_survivor.desc";
                case MetaBountyId.SealBreaker: return "meta.bounty.seal_breaker.desc";
                case MetaBountyId.JudgeVanquisher: return "meta.bounty.judge_vanquisher.desc";
                case MetaBountyId.ReflectKiller: return "meta.bounty.reflect_killer.desc";
                default: return string.Empty;
            }
        }

        internal static bool IsValid(MetaBountyId id) => (uint)id < Count;
    }
}
