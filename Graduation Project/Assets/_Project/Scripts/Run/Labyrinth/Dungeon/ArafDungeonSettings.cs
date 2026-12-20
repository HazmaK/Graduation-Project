using System;
using System.Collections.Generic;
using UnityEngine;

namespace RetroFPS.Run.Labyrinth
{
    /// <summary>Module budgets, placement limits and island geometry for one dungeon.</summary>
    [Serializable]
    public sealed class ArafDungeonSettings
    {
        [SerializeField] private int wingCount = 3;
        [SerializeField] private float[] wingHeightOffsets = { 2.4f, -3.2f, 4f };
        [SerializeField] private int hubCalmRooms = 2;
        [SerializeField] private int hubCorridorBudget = 4;
        [SerializeField] private int wingCalmRooms = 1;
        [SerializeField] private int wingOptionalArenas = 1;
        [SerializeField] private int wingCorridorBudget = 6;
        [SerializeField] private int minSealDepth = 3;
        [SerializeField] private int maxRetries = 24;
        [SerializeField] private float overlapTolerance = 0.05f;
        [SerializeField] private int platformsMin = 4;
        [SerializeField] private int platformsMax = 6;
        [SerializeField] private float platformSize = 5f;
        [SerializeField] private float gapMin = 2f;
        [SerializeField] private float gapMax = 3.5f;
        [SerializeField] private float maxRisePerHop = 0.8f;
        [SerializeField] private float lateralJitter = 1.5f;

        /// <summary>Number of island-linked wings.</summary>
        public int WingCount => wingCount;
        /// <summary>Vertical offsets in wing order.</summary>
        public IReadOnlyList<float> WingHeightOffsets => Array.AsReadOnly(wingHeightOffsets ?? Array.Empty<float>());
        /// <summary>Target calm rooms in the hub.</summary>
        public int HubCalmRooms => hubCalmRooms;
        /// <summary>Maximum hub corridors.</summary>
        public int HubCorridorBudget => hubCorridorBudget;
        /// <summary>Required calm rooms per wing.</summary>
        public int WingCalmRooms => wingCalmRooms;
        /// <summary>Required optional arenas per wing.</summary>
        public int WingOptionalArenas => wingOptionalArenas;
        /// <summary>Maximum wing corridors including the entrance.</summary>
        public int WingCorridorBudget => wingCorridorBudget;
        /// <summary>Preferred minimum number of hops to the seal.</summary>
        public int MinSealDepth => minSealDepth;
        /// <summary>Additional placement attempts per section.</summary>
        public int MaxRetries => maxRetries;
        /// <summary>Allowed footprint penetration in metres.</summary>
        public float OverlapTolerance => overlapTolerance;
        /// <summary>Minimum platforms per chain.</summary>
        public int PlatformsMin => platformsMin;
        /// <summary>Maximum sampled count before rise correction.</summary>
        public int PlatformsMax => platformsMax;
        /// <summary>Square platform side in metres.</summary>
        public float PlatformSize => platformSize;
        /// <summary>Minimum edge gap in metres.</summary>
        public float GapMin => gapMin;
        /// <summary>Maximum edge gap in metres.</summary>
        public float GapMax => gapMax;
        /// <summary>Maximum upward step in metres.</summary>
        public float MaxRisePerHop => maxRisePerHop;
        /// <summary>Maximum sideways displacement in metres.</summary>
        public float LateralJitter => lateralJitter;
        /// <summary>Number of configured offsets before wrapping.</summary>
        public int WingHeightOffsetCount => wingHeightOffsets?.Length ?? 0;

        /// <summary>Creates the default three-wing configuration.</summary>
        public ArafDungeonSettings() { }

        /// <summary>Creates a configuration with a private copy of the height offsets.</summary>
        public ArafDungeonSettings(
            int wingCount = 3,
            float[] wingHeightOffsets = null,
            int hubCalmRooms = 2,
            int hubCorridorBudget = 4,
            int wingCalmRooms = 1,
            int wingOptionalArenas = 1,
            int wingCorridorBudget = 6,
            int minSealDepth = 3,
            int maxRetries = 24,
            float overlapTolerance = 0.05f,
            int platformsMin = 4,
            int platformsMax = 6,
            float platformSize = 5f,
            float gapMin = 2f,
            float gapMax = 3.5f,
            float maxRisePerHop = 0.8f,
            float lateralJitter = 1.5f)
        {
            this.wingCount = wingCount;
            if (wingHeightOffsets != null) this.wingHeightOffsets = (float[])wingHeightOffsets.Clone();
            this.hubCalmRooms = hubCalmRooms;
            this.hubCorridorBudget = hubCorridorBudget;
            this.wingCalmRooms = wingCalmRooms;
            this.wingOptionalArenas = wingOptionalArenas;
            this.wingCorridorBudget = wingCorridorBudget;
            this.minSealDepth = minSealDepth;
            this.maxRetries = maxRetries;
            this.overlapTolerance = overlapTolerance;
            this.platformsMin = platformsMin;
            this.platformsMax = platformsMax;
            this.platformSize = platformSize;
            this.gapMin = gapMin;
            this.gapMax = gapMax;
            this.maxRisePerHop = maxRisePerHop;
            this.lateralJitter = lateralJitter;
        }

        /// <summary>Wraps short offset lists and treats an empty list as level ground.</summary>
        public float GetWingHeightOffset(int i)
        {
            if (i < 0) throw new ArgumentOutOfRangeException(nameof(i));
            return WingHeightOffsetCount == 0 ? 0f : wingHeightOffsets[i % WingHeightOffsetCount];
        }
    }
}
