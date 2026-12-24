using System;

namespace RetroFPS.Meta
{
    /// <summary>Shard rewards contributed by each run activity.</summary>
    public readonly struct SoulShardBreakdown
    {
        /// <summary>Shard reward from rooms cleared.</summary>
        public int RoomsCleared { get; }
        /// <summary>Shard reward from seals broken.</summary>
        public int SealsBroken { get; }
        /// <summary>Shard reward from bosses cleared.</summary>
        public int BossClears { get; }
        /// <summary>Shard reward from complete groups of five kills.</summary>
        public int KillBonus { get; }
        /// <summary>Combined shard reward.</summary>
        public int Total { get; }

        /// <summary>Creates a reward breakdown from calculated shard contributions.</summary>
        public SoulShardBreakdown(int roomsCleared, int sealsBroken, int bossClears, int killBonus)
        {
            RoomsCleared = roomsCleared;
            SealsBroken = sealsBroken;
            BossClears = bossClears;
            KillBonus = killBonus;
            Total = (int)Math.Min(int.MaxValue, (long)roomsCleared + sealsBroken + bossClears + killBonus);
        }
    }

    /// <summary>Pure, allocation-free run reward calculation.</summary>
    public static class SoulShardCalculator
    {
        /// <summary>Clamps negative inputs to zero and rewards rooms, seals, bosses and groups of fifteen kills.</summary>
        public static SoulShardBreakdown Calculate(int roomsCleared, int sealsBroken, int bossClears, int totalKills)
        {
            int rooms = (int)Math.Min(int.MaxValue, (long)Math.Max(0, roomsCleared) * 6);
            int seals = (int)Math.Min(int.MaxValue, (long)Math.Max(0, sealsBroken) * 8);
            int bosses = (int)Math.Min(int.MaxValue, (long)Math.Max(0, bossClears) * 45);
            int kills = Math.Max(0, totalKills) / 15;
            return new SoulShardBreakdown(rooms, seals, bosses, kills);
        }
    }
}
