using System;
using UnityEngine;

namespace RetroFPS.Run.Labyrinth
{
    /// <summary>One end of a section-local edge, or an unused socket.</summary>
    public readonly struct SocketConnection
    {
        /// <summary>Socket on the owning module.</summary>
        public int SocketIndex { get; }
        /// <summary>Adjacent module, or -1 for an open socket.</summary>
        public int TargetModuleIndex { get; }
        /// <summary>Reciprocal socket, or -1 for an open socket.</summary>
        public int TargetSocketIndex { get; }
        /// <summary>Whether this socket leads to another module.</summary>
        public bool IsConnected => TargetModuleIndex >= 0;

        internal SocketConnection(int socket, int target = -1, int other = -1)
        {
            SocketIndex = socket;
            TargetModuleIndex = target;
            TargetSocketIndex = other;
        }
    }

    /// <summary>A cardinally oriented module in a rooted section tree.</summary>
    public sealed class PlacedModule
    {
        private readonly SocketConnection[] connections;

        /// <summary>Section-local index.</summary>
        public int Index { get; }
        /// <summary>Preceding module toward the root, or -1 at the root.</summary>
        public int ParentIndex { get; }
        /// <summary>Hop distance from the root.</summary>
        public int Depth { get; }
        /// <summary>Authored module geometry.</summary>
        public ModuleSpec Spec { get; }
        /// <summary>Pivot relative to the section origin.</summary>
        public Vector3 LocalPosition { get; }
        /// <summary>Clockwise quarter turns about Y.</summary>
        public int RotationSteps { get; }
        /// <summary>Rotation for prefab instantiation.</summary>
        public Quaternion LocalRotation => Quaternion.Euler(0f, RotationSteps * 90f, 0f);
        /// <summary>Axis-aligned bounds relative to the section.</summary>
        public Bounds SectionBounds { get; }
        /// <summary>Number of authored sockets.</summary>
        public int SocketCount => connections.Length;

        internal PlacedModule(int index, PlacedModule parent, ModuleSpec spec, Vector3 position, int steps)
        {
            Index = index;
            ParentIndex = parent?.Index ?? -1;
            Depth = parent == null ? 0 : parent.Depth + 1;
            Spec = spec;
            LocalPosition = position;
            RotationSteps = steps;
            Bounds bounds = spec.LocalBounds;
            Vector3 size = bounds.size;
            if ((steps & 1) != 0) size = new Vector3(size.z, size.y, size.x);
            SectionBounds = new Bounds(position + ArafDungeonGenerator.RotateOffset(bounds.center, steps), size);
            connections = new SocketConnection[spec.SocketCount];
            for (int i = 0; i < connections.Length; i++) connections[i] = new SocketConnection(i);
        }

        internal void Connect(int socket, PlacedModule child, int other)
        {
            connections[socket] = new SocketConnection(socket, child.Index, other);
            child.connections[other] = new SocketConnection(other, Index, socket);
        }

        /// <summary>Returns the endpoint record for a socket.</summary>
        public SocketConnection GetConnection(int socketIndex) => connections[socketIndex];
        /// <summary>Checks for a section-local edge.</summary>
        public bool IsSocketConnected(int socketIndex) => connections[socketIndex].IsConnected;
        /// <summary>Returns the socket floor point relative to the section.</summary>
        public Vector3 GetSocketLocalPosition(int socketIndex) => LocalPosition +
            ArafDungeonGenerator.RotateOffset(Spec.GetSocket(socketIndex).LocalPosition, RotationSteps);
        /// <summary>Returns the outward direction after rotation.</summary>
        public LabyrinthDir GetSocketWorldDir(int socketIndex) =>
            (LabyrinthDir)(((int)Spec.GetSocket(socketIndex).OutwardDir + RotationSteps) & 3);
    }

    /// <summary>One hub or wing tree with a dense room lookup.</summary>
    public sealed class DungeonSectionLayout
    {
        private readonly PlacedModule[] modules;
        private readonly int[] rooms;

        /// <summary>Zero for the hub, otherwise the one-based wing number.</summary>
        public int Index { get; }
        /// <summary>Whether this section is the hub.</summary>
        public bool IsHub => Index == 0;
        /// <summary>Section origin relative to the director.</summary>
        public Vector3 Origin { get; }
        /// <summary>Combined module bounds in section space.</summary>
        public Bounds SectionBoundsLocal { get; }
        /// <summary>Combined module bounds in director space.</summary>
        public Bounds WorldBoundsLocal { get; }
        /// <summary>Number of modules including the root.</summary>
        public int ModuleCount => modules.Length;
        /// <summary>Number of calm rooms and arenas.</summary>
        public int RoomCount { get; }
        /// <summary>Seal module index, or -1 in the hub.</summary>
        public int SealRoomModuleIndex { get; }
        /// <summary>Root socket facing the incoming chain, or -1 in the hub.</summary>
        public int EntranceMouthSocketIndex { get; }

        internal DungeonSectionLayout(int index, Vector3 origin, PlacedModule[] modules, int entrance)
        {
            Index = index;
            Origin = origin;
            this.modules = modules;
            EntranceMouthSocketIndex = entrance;
            SealRoomModuleIndex = -1;
            rooms = new int[modules.Length];
            Bounds bounds = modules[0].SectionBounds;
            for (int i = 1; i < modules.Length; i++)
            {
                bounds.Encapsulate(modules[i].SectionBounds);
                DungeonModuleKind kind = modules[i].Spec.Kind;
                if (kind == DungeonModuleKind.SealArena) SealRoomModuleIndex = i;
                if (kind == DungeonModuleKind.CalmRoom || kind == DungeonModuleKind.OptionalArena ||
                    kind == DungeonModuleKind.SealArena) rooms[RoomCount++] = i;
            }
            SectionBoundsLocal = bounds;
            bounds.center += origin;
            WorldBoundsLocal = bounds;
        }

        /// <summary>Returns a module by section-local index.</summary>
        public PlacedModule GetModule(int index) => modules[index];
        /// <summary>Maps a dense room index to its module.</summary>
        public int GetRoomModuleIndex(int roomIndex) => (uint)roomIndex < (uint)RoomCount
            ? rooms[roomIndex] : throw new ArgumentOutOfRangeException(nameof(roomIndex));

        /// <summary>Writes the inclusive path to the root without allocation. Returns zero if it cannot fit.</summary>
        public int BuildReturnPath(int fromModuleIndex, int[] buffer)
        {
            if (buffer == null || (uint)fromModuleIndex >= (uint)modules.Length ||
                buffer.Length <= modules[fromModuleIndex].Depth) return 0;
            int count = 0;
            for (int i = fromModuleIndex; i >= 0; i = modules[i].ParentIndex) buffer[count++] = i;
            return count;
        }
    }

    /// <summary>Complete dungeon in director-local coordinates.</summary>
    public sealed class ArafDungeonWorldLayout
    {
        private readonly DungeonSectionLayout[] sections;
        private readonly ArafIslandChain[] chains;

        /// <summary>Number of sections including the hub.</summary>
        public int SectionCount => sections.Length;
        /// <summary>Number of island chains.</summary>
        public int ChainCount => chains.Length;
        /// <summary>Central section.</summary>
        public DungeonSectionLayout Hub => sections[0];
        /// <summary>Bounds enclosing all modules and platform surfaces.</summary>
        public Bounds WorldBoundsLocal { get; }

        internal ArafDungeonWorldLayout(DungeonSectionLayout[] sections, ArafIslandChain[] chains)
        {
            this.sections = sections;
            this.chains = chains;
            Bounds bounds = Hub.WorldBoundsLocal;
            foreach (DungeonSectionLayout section in sections) bounds.Encapsulate(section.WorldBoundsLocal);
            foreach (ArafIslandChain chain in chains)
                for (int i = 0; i < chain.PlatformCount; i++)
                    bounds.Encapsulate(PlatformBounds(chain.GetPlatform(i)));
            WorldBoundsLocal = bounds;
        }

        internal static Bounds PlatformBounds(ArafPlatform p) =>
            new Bounds(p.Center, new Vector3(p.Size, 0f, p.Size));

        /// <summary>Returns the hub or a wing.</summary>
        public DungeonSectionLayout GetSection(int index) => sections[index];
        /// <summary>Returns a chain in hub mouth order.</summary>
        public ArafIslandChain GetChain(int index) => chains[index];
    }
}
