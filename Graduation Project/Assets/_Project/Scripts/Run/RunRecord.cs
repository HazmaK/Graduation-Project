namespace RetroFPS.Run
{
    /// <summary>Mutable statistics accumulated over a single run.</summary>
    public sealed class RunRecord
    {
        /// <summary>Enemies killed in the tower.</summary>
        public int TowerKills { get; private set; }
        /// <summary>Enemies killed during an Araf phase.</summary>
        public int ArafKills { get; private set; }
        /// <summary>Enemies killed across all phases.</summary>
        public int TotalKills => TowerKills + ArafKills;
        /// <summary>Tower encounters completed during this run.</summary>
        public int RoomsCleared { get; private set; }
        /// <summary>Araf seals collected during this run.</summary>
        public int SealsBroken { get; private set; }
        /// <summary>Boss victories during this run.</summary>
        public int BossesDefeated { get; private set; }
        /// <summary>Shards credited when this run was settled.</summary>
        public int LastShardsAwarded { get; private set; }
        /// <summary>Kills caused by critical hits.</summary>
        public int CriticalKills { get; private set; }
        /// <summary>Kills that gibbed the enemy.</summary>
        public int GibKills { get; private set; }
        /// <summary>Total positive, finite damage received.</summary>
        public float DamageTaken { get; private set; }
        /// <summary>Unscaled seconds spent falling into, inside, or escaping Araf.</summary>
        public float ArafSeconds { get; private set; }

        /// <summary>Counts a completed tower encounter.</summary>
        public void RecordRoomCleared()
        {
            RoomsCleared++;
            if (ReferenceEquals(this, RunEvents.CurrentRun?.Record)) Meta.RunBountyTracker.RecordRoomCleared();
        }
        /// <summary>Counts a newly collected seal.</summary>
        public void RecordSealBroken()
        {
            SealsBroken++;
            if (ReferenceEquals(this, RunEvents.CurrentRun?.Record)) Meta.RunBountyTracker.RecordSealBroken();
        }
        /// <summary>Counts a defeated boss before the floor summary opens.</summary>
        public void RecordBossDefeated()
        {
            BossesDefeated++;
            if (ReferenceEquals(this, RunEvents.CurrentRun?.Record)) Meta.RunBountyTracker.RecordBossDefeated();
        }
        /// <summary>Stores the payout for the results view.</summary>
        public void SetLastShardsAwarded(int shards) => LastShardsAwarded = shards;

        /// <summary>Records one kill and its critical and gib flags.</summary>
        public void RecordKill(bool inAraf, bool critical, bool gibbed)
        {
            if (inAraf) ArafKills++;
            else TowerKills++;
            if (critical) CriticalKills++;
            if (gibbed) GibKills++;
        }

        /// <summary>Accumulates damage when the amount is positive and finite.</summary>
        public void RecordDamage(float amount)
        {
            if (amount > 0f && !float.IsInfinity(amount)) DamageTaken += amount;
        }

        /// <summary>Accumulates positive, finite time only during the three Araf phases.</summary>
        public void AdvanceTime(float unscaledDeltaSeconds, RunPhase phase)
        {
            if (unscaledDeltaSeconds > 0f && !float.IsInfinity(unscaledDeltaSeconds) &&
                (phase == RunPhase.FallingToAraf || phase == RunPhase.InAraf || phase == RunPhase.EscapingAraf))
                ArafSeconds += unscaledDeltaSeconds;
        }

        internal void Capture(Save.RunSaveData data)
        {
            data.TowerKills = TowerKills;
            data.ArafKills = ArafKills;
            data.RoomsCleared = RoomsCleared;
            data.SealsBroken = SealsBroken;
            data.BossesDefeated = BossesDefeated;
            data.CriticalKills = CriticalKills;
            data.GibKills = GibKills;
            data.DamageTaken = DamageTaken;
            data.ArafSeconds = ArafSeconds;
            data.LastShardsAwarded = LastShardsAwarded;
        }

        internal void Restore(Save.RunSaveData data)
        {
            TowerKills = data.TowerKills;
            ArafKills = data.ArafKills;
            RoomsCleared = data.RoomsCleared;
            SealsBroken = data.SealsBroken;
            BossesDefeated = data.BossesDefeated;
            CriticalKills = data.CriticalKills;
            GibKills = data.GibKills;
            DamageTaken = data.DamageTaken;
            ArafSeconds = data.ArafSeconds;
            LastShardsAwarded = data.LastShardsAwarded;
        }
    }
}
