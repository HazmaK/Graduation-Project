using System;
using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Cardinal directions in module local space.</summary>
    public enum TowerDir
    {
        /// <summary>Positive Z.</summary>
        North = 0,
        /// <summary>Positive X.</summary>
        East = 1,
        /// <summary>Negative Z.</summary>
        South = 2,
        /// <summary>Negative X.</summary>
        West = 3
    }

    /// <summary>Allocation-free cardinal direction and quarter-turn geometry helpers.</summary>
    public static class TowerDirExtensions
    {
        /// <summary>Returns the opposing cardinal direction.</summary>
        public static TowerDir Opposite(this TowerDir dir) => dir.RotateCW(2);

        /// <summary>Rotates a direction clockwise, wrapping any signed turn count.</summary>
        public static TowerDir RotateCW(this TowerDir dir, int quarterTurns) =>
            (TowerDir)(((int)dir + (quarterTurns & 3)) & 3);

        /// <summary>Returns zero to three clockwise turns from one direction to another.</summary>
        public static int QuarterTurnsTo(this TowerDir from, TowerDir to) => ((int)to - (int)from) & 3;

        /// <summary>Returns the cardinal unit vector in the XZ plane.</summary>
        public static Vector3 ToVector3(this TowerDir dir)
        {
            switch (dir)
            {
                case TowerDir.East: return Vector3.right;
                case TowerDir.South: return Vector3.back;
                case TowerDir.West: return Vector3.left;
                default: return Vector3.forward;
            }
        }

        /// <summary>Snaps the dominant XZ axis; ties favor Z and a zero vector yields North.</summary>
        public static TowerDir FromHorizontalVector(Vector3 v)
        {
            if (Mathf.Abs(v.x) > Mathf.Abs(v.z))
                return v.x >= 0f ? TowerDir.East : TowerDir.West;
            return v.z >= 0f ? TowerDir.North : TowerDir.South;
        }

        /// <summary>Rotates around Y using exact signed coordinate swaps.</summary>
        public static Vector3 RotateVectorCW(Vector3 localPos, int quarterTurns)
        {
            switch (quarterTurns & 3)
            {
                case 1: return new Vector3(localPos.z, localPos.y, -localPos.x);
                case 2: return new Vector3(-localPos.x, localPos.y, -localPos.z);
                case 3: return new Vector3(-localPos.z, localPos.y, localPos.x);
                default: return localPos;
            }
        }

        /// <summary>Rotates a local AABB exactly, preserving its vertical extent.</summary>
        public static Bounds RotateBoundsCW(Bounds localBounds, int quarterTurns)
        {
            Vector3 size = localBounds.size;
            if ((quarterTurns & 1) != 0)
                size = new Vector3(size.z, size.y, size.x);
            return new Bounds(RotateVectorCW(localBounds.center, quarterTurns), size);
        }
    }

    /// <summary>Supported Tower module categories.</summary>
    public enum TowerModuleKind
    {
        /// <summary>Floor entrance.</summary>
        Entrance = 0,
        /// <summary>Level connecting passage.</summary>
        TransitionFlat = 1,
        /// <summary>Connecting passage with elevation change.</summary>
        TransitionClimb = 2,
        /// <summary>Main combat room.</summary>
        Arena = 3,
        /// <summary>Optional shrine room.</summary>
        SideShrine = 4,
        /// <summary>Optional armory room.</summary>
        SideArmory = 5,
        /// <summary>Optional combat room.</summary>
        SideBonusArena = 6,
        /// <summary>Passage to the boss.</summary>
        BossTransition = 7,
        /// <summary>Boss combat room.</summary>
        BossArena = 8,
        /// <summary>Closure for an unused doorway.</summary>
        WallCap = 9,
        /// <summary>Sealed treasure chamber, outside the ordinary branch budget.</summary>
        SideSecret = 10
    }

    /// <summary>Connection purpose of a Tower doorway.</summary>
    public enum TowerSocketRole
    {
        /// <summary>Incoming connection.</summary>
        Entry = 0,
        /// <summary>Outgoing main path connection.</summary>
        MainExit = 1,
        /// <summary>Optional side room connection.</summary>
        SideBranch = 2
    }

    /// <summary>Scene-independent doorway position, direction and role.</summary>
    public readonly struct TowerSocketSpec
    {
        /// <summary>Doorway floor position relative to its module root.</summary>
        public Vector3 LocalPosition { get; }
        /// <summary>Outward cardinal direction relative to its module root.</summary>
        public TowerDir LocalOutwardDir { get; }
        /// <summary>Connection purpose.</summary>
        public TowerSocketRole Role { get; }

        /// <summary>Creates a doorway specification.</summary>
        public TowerSocketSpec(Vector3 localPosition, TowerDir localOutwardDir, TowerSocketRole role)
        {
            LocalPosition = localPosition;
            LocalOutwardDir = localOutwardDir;
            Role = role;
        }
    }

    /// <summary>Scene-independent authored module data captured during setup.</summary>
    public sealed class TowerModuleSpec
    {
        /// <summary>Stable authored module identifier.</summary>
        public string ModuleId { get; }
        /// <summary>Module category.</summary>
        public TowerModuleKind Kind { get; }
        /// <summary>Occupied bounds relative to the module root.</summary>
        public Bounds LocalBounds { get; }
        /// <summary>Relative selection weight.</summary>
        public float Weight { get; }
        /// <summary>Per-floor usage limit; zero means unlimited.</summary>
        public int MaxPerFloor { get; }
        /// <summary>Doorways captured in authored order.</summary>
        public TowerSocketSpec[] Sockets { get; }
        /// <summary>Original prefab index within its catalog pool.</summary>
        public int CatalogIndex { get; }
        /// <summary>First entry socket index, or minus one.</summary>
        public int EntrySocketIndex { get; }
        /// <summary>First main exit socket index, or minus one.</summary>
        public int MainExitSocketIndex { get; }
        /// <summary>Main exit height minus entry height, or zero when either is missing.</summary>
        public float ElevationDelta => EntrySocketIndex >= 0 && MainExitSocketIndex >= 0
            ? Sockets[MainExitSocketIndex].LocalPosition.y - Sockets[EntrySocketIndex].LocalPosition.y : 0f;

        /// <summary>Copies doorway data and caches the first entry and main exit indices.</summary>
        public TowerModuleSpec(string moduleId, TowerModuleKind kind, Bounds localBounds,
            float weight, int maxPerFloor, TowerSocketSpec[] sockets, int catalogIndex = -1)
        {
            ModuleId = moduleId ?? string.Empty;
            Kind = kind;
            LocalBounds = localBounds;
            Weight = weight;
            MaxPerFloor = maxPerFloor;
            CatalogIndex = catalogIndex;
            Sockets = sockets == null || sockets.Length == 0
                ? Array.Empty<TowerSocketSpec>() : (TowerSocketSpec[])sockets.Clone();
            EntrySocketIndex = -1;
            MainExitSocketIndex = -1;
            for (int i = 0; i < Sockets.Length; i++)
            {
                if (EntrySocketIndex < 0 && Sockets[i].Role == TowerSocketRole.Entry)
                    EntrySocketIndex = i;
                if (MainExitSocketIndex < 0 && Sockets[i].Role == TowerSocketRole.MainExit)
                    MainExitSocketIndex = i;
            }
        }

        /// <summary>Returns whether any doorway has the requested role.</summary>
        public bool HasSocketRole(TowerSocketRole role)
        {
            for (int i = 0; i < Sockets.Length; i++)
            {
                if (Sockets[i].Role == role)
                    return true;
            }
            return false;
        }
    }

    /// <summary>Copied module pools with null entries omitted during setup.</summary>
    public sealed class TowerModuleSet
    {
        /// <summary>Entrance choices.</summary>
        public TowerModuleSpec[] Entrances { get; }
        /// <summary>Flat passage choices.</summary>
        public TowerModuleSpec[] FlatTransitions { get; }
        /// <summary>Climbing passage choices.</summary>
        public TowerModuleSpec[] ClimbTransitions { get; }
        /// <summary>Main arena choices.</summary>
        public TowerModuleSpec[] Arenas { get; }
        /// <summary>Side shrine choices.</summary>
        public TowerModuleSpec[] SideShrines { get; }
        /// <summary>Side armory choices.</summary>
        public TowerModuleSpec[] SideArmories { get; }
        /// <summary>Side arena choices.</summary>
        public TowerModuleSpec[] SideBonusArenas { get; }
        /// <summary>Boss passage choices.</summary>
        public TowerModuleSpec[] BossTransitions { get; }
        /// <summary>Boss arena choices.</summary>
        public TowerModuleSpec[] BossArenas { get; }
        /// <summary>Doorway closure choices.</summary>
        public TowerModuleSpec[] WallCaps { get; }
        public TowerModuleSpec[] SideSecrets { get; }

        /// <summary>Copies each pool in order and removes null entries.</summary>
        public TowerModuleSet(TowerModuleSpec[] entrances, TowerModuleSpec[] flatTransitions,
            TowerModuleSpec[] climbTransitions, TowerModuleSpec[] arenas, TowerModuleSpec[] sideShrines,
            TowerModuleSpec[] sideArmories, TowerModuleSpec[] sideBonusArenas,
            TowerModuleSpec[] bossTransitions, TowerModuleSpec[] bossArenas, TowerModuleSpec[] wallCaps,
            TowerModuleSpec[] sideSecrets = null)
        {
            Entrances = CopyPool(entrances);
            FlatTransitions = CopyPool(flatTransitions);
            ClimbTransitions = CopyPool(climbTransitions);
            Arenas = CopyPool(arenas);
            SideShrines = CopyPool(sideShrines);
            SideArmories = CopyPool(sideArmories);
            SideBonusArenas = CopyPool(sideBonusArenas);
            BossTransitions = CopyPool(bossTransitions);
            BossArenas = CopyPool(bossArenas);
            WallCaps = CopyPool(wallCaps);
            SideSecrets = CopyPool(sideSecrets);
        }

        /// <summary>Returns a side-room pool, or an empty array for other categories.</summary>
        public TowerModuleSpec[] GetSideRooms(TowerModuleKind kind)
        {
            switch (kind)
            {
                case TowerModuleKind.SideShrine: return SideShrines;
                case TowerModuleKind.SideArmory: return SideArmories;
                case TowerModuleKind.SideBonusArena: return SideBonusArenas;
                case TowerModuleKind.SideSecret: return SideSecrets;
                default: return Array.Empty<TowerModuleSpec>();
            }
        }

        private static TowerModuleSpec[] CopyPool(TowerModuleSpec[] source)
        {
            if (source == null || source.Length == 0)
                return Array.Empty<TowerModuleSpec>();
            int count = 0;
            for (int i = 0; i < source.Length; i++)
                if (source[i] != null) count++;
            if (count == 0)
                return Array.Empty<TowerModuleSpec>();
            TowerModuleSpec[] result = new TowerModuleSpec[count];
            int index = 0;
            for (int i = 0; i < source.Length; i++)
                if (source[i] != null) result[index++] = source[i];
            return result;
        }
    }
}
