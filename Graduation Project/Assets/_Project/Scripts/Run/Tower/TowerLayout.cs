using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Directed doorway from a parent to its attached child.</summary>
    public readonly struct TowerSocketConnection
    {
        /// <summary>Parent module.</summary>
        public int FromModuleIndex { get; }
        /// <summary>Parent doorway.</summary>
        public int FromSocketIndex { get; }
        /// <summary>Child module.</summary>
        public int ToModuleIndex { get; }
        /// <summary>Child entry.</summary>
        public int ToSocketIndex { get; }
        /// <summary>Shared doorway position.</summary>
        public Vector3 WorldPosition { get; }
        /// <summary>Outward direction from the parent.</summary>
        public TowerDir WorldDirection { get; }

        internal TowerSocketConnection(TowerPlacedModule parent, int socket, TowerPlacedModule child)
        {
            FromModuleIndex = parent.Index;
            FromSocketIndex = socket;
            ToModuleIndex = child.Index;
            ToSocketIndex = child.Spec.EntrySocketIndex;
            WorldPosition = parent.GetSocketWorldPosition(socket);
            WorldDirection = parent.GetSocketWorldDir(socket);
        }
    }

    /// <summary>One module transformed into floor space.</summary>
    public sealed class TowerPlacedModule
    {
        /// <summary>Placement index.</summary>
        public int Index { get; }
        /// <summary>Authored module.</summary>
        public TowerModuleSpec Spec { get; }
        /// <summary>Root position.</summary>
        public Vector3 WorldPosition { get; }
        /// <summary>Clockwise turns about Y.</summary>
        public int QuarterTurns { get; }
        /// <summary>Occupied world bounds.</summary>
        public Bounds WorldBounds { get; }
        /// <summary>Parent placement or -1 at the entrance.</summary>
        public int ParentIndex { get; }
        /// <summary>Whether this belongs to the boss path.</summary>
        public bool IsMainSpine { get; }
        /// <summary>Zero-based main arena order or -1.</summary>
        public int ArenaOrder { get; }
        /// <summary>Number of main arena clears on the route through this module, including itself.</summary>
        public int CompletedArenas { get; }
        /// <summary>Distance in connections from the main path, zero for main path modules.</summary>
        public int BranchDepth { get; }

        internal TowerPlacedModule(int index, TowerModuleSpec spec, Vector3 position, int turns,
            TowerPlacedModule parent, bool spine, int arenaOrder)
        {
            Index = index;
            Spec = spec;
            WorldPosition = position;
            QuarterTurns = turns;
            Bounds rotated = TowerDirExtensions.RotateBoundsCW(spec.LocalBounds, turns);
            WorldBounds = new Bounds(position + rotated.center, rotated.size);
            ParentIndex = parent?.Index ?? -1;
            IsMainSpine = spine;
            ArenaOrder = arenaOrder;
            CompletedArenas = arenaOrder >= 0 ? arenaOrder + 1 : parent?.CompletedArenas ?? 0;
            BranchDepth = spine ? 0 : parent.BranchDepth + 1;
        }

        /// <summary>Transforms a doorway including its authored height.</summary>
        public Vector3 GetSocketWorldPosition(int socketIndex) => WorldPosition +
            TowerDirExtensions.RotateVectorCW(Spec.Sockets[socketIndex].LocalPosition, QuarterTurns);

        /// <summary>Returns the rotated outward direction.</summary>
        public TowerDir GetSocketWorldDir(int socketIndex) =>
            Spec.Sockets[socketIndex].LocalOutwardDir.RotateCW(QuarterTurns);
    }

    /// <summary>Completed Tower floor in placement order. Treat its arrays as read-only.</summary>
    public sealed class TowerFloorLayout
    {
        /// <summary>Floor in the run.</summary>
        public int FloorIndex { get; }
        /// <summary>Supplied run seed.</summary>
        public int Seed { get; }
        /// <summary>Placements in parent-first order.</summary>
        public TowerPlacedModule[] Modules { get; }
        /// <summary>Joined doorways.</summary>
        public TowerSocketConnection[] Connections { get; }
        /// <summary>Combined occupied bounds.</summary>
        public Bounds WorldBounds { get; }
        /// <summary>End of the spine.</summary>
        public int BossModuleIndex { get; }
        /// <summary>Main arena count.</summary>
        public int ArenaCount { get; }
        /// <summary>Optional encounters and services, excluding connectors and secrets.</summary>
        public int SideRoomCount { get; }
        /// <summary>Hidden chambers outside the service and encounter budget.</summary>
        public int SecretRoomCount { get; }
        /// <summary>Ascending passages.</summary>
        public int ClimbTransitionCount { get; }
        /// <summary>Sealed branches.</summary>
        public int WallCapCount { get; }
        /// <summary>Index of the spine root.</summary>
        public int EntranceModuleIndex => 0;
        /// <summary>Checks the completed tree and its endpoints.</summary>
        public bool IsValid => ArenaCount > 0 && Connections.Length == Modules.Length - 1 &&
            Modules[0].Spec.Kind == TowerModuleKind.Entrance &&
            Modules[BossModuleIndex].Spec.Kind == TowerModuleKind.BossArena;

        internal TowerFloorLayout(int floor, int seed, TowerPlacedModule[] modules,
            TowerSocketConnection[] connections)
        {
            FloorIndex = floor;
            Seed = seed;
            Modules = modules;
            Connections = connections;
            Bounds bounds = modules[0].WorldBounds;
            for (int i = 1; i < modules.Length; i++)
            {
                TowerPlacedModule module = modules[i];
                bounds.Encapsulate(module.WorldBounds);
                if (module.ArenaOrder >= 0) ArenaCount++;
                else if (module.Spec.Kind == TowerModuleKind.BossArena) BossModuleIndex = i;
                else if (module.Spec.Kind == TowerModuleKind.WallCap) WallCapCount++;
                else if (module.Spec.Kind == TowerModuleKind.SideSecret) SecretRoomCount++;
                else if (module.Spec.Kind == TowerModuleKind.SideArmory ||
                         module.Spec.Kind == TowerModuleKind.SideShrine ||
                         module.Spec.Kind == TowerModuleKind.SideBonusArena) SideRoomCount++;
                else if (module.Spec.Kind == TowerModuleKind.TransitionClimb &&
                         module.Spec.ElevationDelta > 0f) ClimbTransitionCount++;
            }
            WorldBounds = bounds;
        }

        /// <summary>Returns the placement or null for an invalid index.</summary>
        public TowerPlacedModule GetModule(int index) =>
            (uint)index < (uint)Modules.Length ? Modules[index] : null;

        /// <summary>Copies arena indices in spine order and returns the number written.</summary>
        public int CopyArenaIndices(int[] buffer)
        {
            if (buffer == null) return 0;
            int count = 0;
            for (int i = 0; i < BossModuleIndex && count < buffer.Length; i++)
                if (Modules[i].ArenaOrder >= 0) buffer[count++] = i;
            return count;
        }
    }
}
