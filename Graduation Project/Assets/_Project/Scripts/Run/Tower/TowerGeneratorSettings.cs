using System;
using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Authoring and search limits for one Tower floor.</summary>
    [Serializable]
    public sealed class TowerGeneratorSettings
    {
        [SerializeField] private int arenaCount = 3;
        [SerializeField] private int minSideRooms = 1;
        [SerializeField] private int maxSideRooms = 2;
        [SerializeField] private float sideBranchChance = 0.65f;
        [SerializeField] private float climbTransitionChance = 0.45f;
        [SerializeField] private int minClimbTransitions = 1;
        [SerializeField] private bool allowRepeatArenas = false;
        [SerializeField] private float overlapTolerance = 0.05f;
        [SerializeField] private int maxBacktrackRetries = 32;
        [SerializeField] private int maxLayoutAttempts = 24;

        /// <summary>Main combat rooms.</summary>
        public int ArenaCount => Math.Max(1, arenaCount);
        /// <summary>Minimum requested side rooms.</summary>
        public int MinSideRooms => Math.Max(0, minSideRooms);
        /// <summary>Inclusive side room limit.</summary>
        public int MaxSideRooms => Math.Max(MinSideRooms, maxSideRooms);
        /// <summary>Branch probability after the minimum is met.</summary>
        public float SideBranchChance => Mathf.Clamp01(sideBranchChance);
        /// <summary>Chance to prefer an ascending passage.</summary>
        public float ClimbTransitionChance => Mathf.Clamp01(climbTransitionChance);
        /// <summary>Required ascents, capped by passage count.</summary>
        public int MinClimbTransitions => Math.Min(ArenaCount, Math.Max(0, minClimbTransitions));
        /// <summary>Allows reuse before exhausting distinct arenas.</summary>
        public bool AllowRepeatArenas => allowRepeatArenas;
        /// <summary>Inset on each face in metres.</summary>
        public float OverlapTolerance => Math.Max(0f, overlapTolerance);
        /// <summary>Alternative spine placements per attempt.</summary>
        public int MaxBacktrackRetries => Math.Max(0, maxBacktrackRetries);
        /// <summary>Total attempts per floor.</summary>
        public int MaxLayoutAttempts => Math.Max(1, maxLayoutAttempts);

        /// <summary>Creates a fresh set of authoring defaults.</summary>
        public static TowerGeneratorSettings CreateDefault() => new TowerGeneratorSettings();

        /// <summary>Sets all generation parameters for a scripted floor or test.</summary>
        public void Configure(
            int arenaCount = 3,
            int minSideRooms = 1,
            int maxSideRooms = 2,
            float sideBranchChance = 0.65f,
            float climbTransitionChance = 0.45f,
            int minClimbTransitions = 1,
            bool allowRepeatArenas = false,
            float overlapTolerance = 0.05f,
            int maxBacktrackRetries = 32,
            int maxLayoutAttempts = 24)
        {
            this.arenaCount = arenaCount;
            this.minSideRooms = minSideRooms;
            this.maxSideRooms = maxSideRooms;
            this.sideBranchChance = sideBranchChance;
            this.climbTransitionChance = climbTransitionChance;
            this.minClimbTransitions = minClimbTransitions;
            this.allowRepeatArenas = allowRepeatArenas;
            this.overlapTolerance = overlapTolerance;
            this.maxBacktrackRetries = maxBacktrackRetries;
            this.maxLayoutAttempts = maxLayoutAttempts;
        }
    }
}
