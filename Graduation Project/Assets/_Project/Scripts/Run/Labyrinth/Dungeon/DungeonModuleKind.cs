using System;
using System.Collections.Generic;
using UnityEngine;

namespace RetroFPS.Run.Labyrinth
{
    /// <summary>Identifies the gameplay purpose of a dungeon prefab.</summary>
    public enum DungeonModuleKind
    {
        /// <summary>The central dungeon module.</summary>
        Hub = 0,
        /// <summary>A passage connecting modules.</summary>
        Corridor = 1,
        /// <summary>A room without a required arena encounter.</summary>
        CalmRoom = 2,
        /// <summary>An optional combat encounter.</summary>
        OptionalArena = 3,
        /// <summary>A wing's required seal encounter.</summary>
        SealArena = 4,
        /// <summary>A closure for an unused doorway.</summary>
        Cap = 5,
        /// <summary>A floating island platform.</summary>
        IslandPlatform = 6
    }

    /// <summary>Determines whether a doorway connects modules or an island chain.</summary>
    public enum DungeonSocketRole
    {
        /// <summary>Connects modules within a section.</summary>
        Internal = 0,
        /// <summary>Connects a section to a floating island chain.</summary>
        IslandMouth = 1
    }

    /// <summary>Immutable doorway geometry in a module's local space.</summary>
    [Serializable]
    public readonly struct SocketSpec
    {
        /// <summary>The doorway's floor position relative to the module root.</summary>
        public Vector3 LocalPosition { get; }
        /// <summary>The nearest horizontal cardinal direction pointing outward.</summary>
        public LabyrinthDir OutwardDir { get; }
        /// <summary>The connection purpose of this doorway.</summary>
        public DungeonSocketRole Role { get; }

        /// <summary>Creates a doorway description in module local space.</summary>
        public SocketSpec(Vector3 localPosition, LabyrinthDir outwardDir,
            DungeonSocketRole role = DungeonSocketRole.Internal)
        {
            LocalPosition = localPosition;
            OutwardDir = outwardDir;
            Role = role;
        }
    }

    /// <summary>Immutable module geometry usable without a prefab or scene instance.</summary>
    public sealed class ModuleSpec
    {
        private readonly SocketSpec[] sockets;
        private readonly Vector3[] patrolPoints;

        /// <summary>The identifier of the authored module.</summary>
        public string Id { get; }
        /// <summary>The module's gameplay purpose.</summary>
        public DungeonModuleKind Kind { get; }
        /// <summary>The occupied bounds relative to the module root.</summary>
        public Bounds LocalBounds { get; }
        /// <summary>The finite positive selection weight.</summary>
        public float Weight { get; }
        /// <summary>The number of doorway descriptions.</summary>
        public int SocketCount => sockets.Length;
        /// <summary>The number of local patrol positions.</summary>
        public int PatrolPointCount => patrolPoints.Length;
        /// <summary>The optional prefab component; null is valid for synthetic data.</summary>
        public ArafDungeonModule Prefab { get; }

        /// <summary>Creates a snapshot, copying input arrays and replacing invalid weights with one.</summary>
        public ModuleSpec(string id, DungeonModuleKind kind, Bounds localBounds,
            SocketSpec[] sockets, float weight = 1f, Vector3[] patrolPoints = null,
            ArafDungeonModule prefab = null)
        {
            Id = id ?? string.Empty;
            Kind = kind;
            LocalBounds = localBounds;
            Weight = weight > 0f && !float.IsNaN(weight) && !float.IsInfinity(weight) ? weight : 1f;
            this.sockets = sockets == null || sockets.Length == 0
                ? Array.Empty<SocketSpec>() : (SocketSpec[])sockets.Clone();
            this.patrolPoints = patrolPoints == null || patrolPoints.Length == 0
                ? Array.Empty<Vector3>() : (Vector3[])patrolPoints.Clone();
            Prefab = prefab;
        }

        /// <summary>Returns the socket at the specified zero-based index.</summary>
        public SocketSpec GetSocket(int index) => sockets[index];

        /// <summary>Returns a patrol position in module local space.</summary>
        public Vector3 GetPatrolPoint(int index) => patrolPoints[index];
    }

    /// <summary>Immutable module choices shared by catalog assets and pure C# generation.</summary>
    public sealed class DungeonModuleSet
    {
        /// <summary>The hub description, or null when no hub is configured.</summary>
        public ModuleSpec Hub { get; }
        /// <summary>The available corridor descriptions.</summary>
        public IReadOnlyList<ModuleSpec> Corridors { get; }
        /// <summary>The available calm-room descriptions.</summary>
        public IReadOnlyList<ModuleSpec> CalmRooms { get; }
        /// <summary>The available optional-arena descriptions.</summary>
        public IReadOnlyList<ModuleSpec> OptionalArenas { get; }
        /// <summary>The available seal-arena descriptions.</summary>
        public IReadOnlyList<ModuleSpec> SealArenas { get; }

        /// <summary>Copies module choices into read-only collections; null arrays become empty.</summary>
        public DungeonModuleSet(ModuleSpec hub, ModuleSpec[] corridors, ModuleSpec[] calmRooms,
            ModuleSpec[] optionalArenas, ModuleSpec[] sealArenas)
        {
            Hub = hub;
            Corridors = CopyChoices(corridors);
            CalmRooms = CopyChoices(calmRooms);
            OptionalArenas = CopyChoices(optionalArenas);
            SealArenas = CopyChoices(sealArenas);
        }

        private static IReadOnlyList<ModuleSpec> CopyChoices(ModuleSpec[] source)
        {
            if (source == null || source.Length == 0)
                return Array.Empty<ModuleSpec>();

            int count = 0;
            for (int i = 0; i < source.Length; i++)
                if (source[i] != null) count++;

            if (count == 0)
                return Array.Empty<ModuleSpec>();

            var copy = new ModuleSpec[count];
            int write = 0;
            for (int i = 0; i < source.Length; i++)
                if (source[i] != null) copy[write++] = source[i];

            return Array.AsReadOnly(copy);
        }
    }
}
