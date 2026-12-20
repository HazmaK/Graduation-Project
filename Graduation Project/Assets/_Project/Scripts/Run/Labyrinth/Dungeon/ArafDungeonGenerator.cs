using System;
using System.Collections.Generic;
using UnityEngine;

namespace RetroFPS.Run.Labyrinth
{
    /// <summary>Builds seeded, socket-connected trees without instantiating scene objects.</summary>
    public static class ArafDungeonGenerator
    {
        /// <summary>Generates a complete world or throws if the catalog cannot satisfy the wing budgets.</summary>
        public static ArafDungeonWorldLayout Generate(ArafDungeonSettings settings, DungeonModuleSet modules, RunRandom rng)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (modules == null) throw new ArgumentNullException(nameof(modules));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            Validate(settings);
            if (modules.Hub == null || modules.Hub.Kind != DungeonModuleKind.Hub)
                throw new ArgumentException("A hub module is required.", nameof(modules));

            var sections = new DungeonSectionLayout[settings.WingCount + 1];
            var chains = new ArafIslandChain[settings.WingCount];
            var occupied = new List<Bounds> { modules.Hub.LocalBounds };
            int mouth = 0;
            // Reserve every island before any branch can grow across a jump.
            for (int i = 0; i < chains.Length; i++)
            {
                while (mouth < modules.Hub.SocketCount && modules.Hub.GetSocket(mouth).Role != DungeonSocketRole.IslandMouth)
                    mouth++;
                if (mouth == modules.Hub.SocketCount)
                    throw new ArgumentException("Too few hub island mouths.", nameof(modules));
                chains[i] = BuildChain(settings, rng, modules.Hub.GetSocket(mouth), mouth, i);
                for (int p = 0; p < chains[i].PlatformCount; p++)
                {
                    Bounds bounds = ArafDungeonWorldLayout.PlatformBounds(chains[i].GetPlatform(p));
                    if (!Fits(bounds, occupied, occupied.Count, 0f))
                        throw new InvalidOperationException("Island chain intersects the hub or another island.");
                    occupied.Add(bounds);
                }
                mouth++;
            }

            var builder = new SectionBuilder(settings, modules, rng, occupied);
            sections[0] = builder.Build(0, Vector3.zero, LabyrinthDir.North);
            for (int i = 0; i < chains.Length; i++)
                sections[i + 1] = builder.Build(i + 1, chains[i].End, modules.Hub.GetSocket(chains[i].HubMouth).OutwardDir);
            return new ArafDungeonWorldLayout(sections, chains);
        }

        internal static Vector3 RotateOffset(Vector3 v, int steps)
        {
            switch (steps & 3)
            {
                case 1: return new Vector3(v.z, v.y, -v.x);
                case 2: return new Vector3(-v.x, v.y, -v.z);
                case 3: return new Vector3(-v.z, v.y, v.x);
                default: return v;
            }
        }

        private static bool Fits(Bounds candidate, List<Bounds> occupied, int sectionStart, float margin)
        {
            Vector3 min = candidate.min;
            Vector3 max = candidate.max;
            for (int i = 0; i < occupied.Count; i++)
            {
                Bounds b = occupied[i];
                // Only sockets in this tree share a seam. Islands and other trees need full clearance.
                float tolerance = i < sectionStart ? 0f : margin;
                if (min.x + tolerance < b.max.x && max.x - tolerance > b.min.x &&
                    min.z + tolerance < b.max.z && max.z - tolerance > b.min.z) return false;
            }
            return true;
        }

        private static ArafIslandChain BuildChain(ArafDungeonSettings s, RunRandom rng, SocketSpec socket,
            int mouth, int wing)
        {
            Vector3 start = socket.LocalPosition;
            Vector3 forward = RotateOffset(Vector3.forward, (int)socket.OutwardDir);
            Vector3 lateral = RotateOffset(forward, 1);
            float height = s.GetWingHeightOffset(wing);
            double required = Math.Ceiling(Math.Max(0d, height) / s.MaxRisePerHop) - 1d;
            if (required > int.MaxValue - 1) throw new ArgumentOutOfRangeException(nameof(s));
            int count = Math.Max(rng.Range(s.PlatformsMin, s.PlatformsMax + 1), (int)required);
            var platforms = new ArafPlatform[count];
            float limit = Math.Min(s.PlatformSize * 0.5f, s.LateralJitter);
            float distance = 0f;
            for (int p = 0; p < count; p++)
            {
                distance += rng.Range(s.GapMin, s.GapMax) + s.PlatformSize * (p == 0 ? 0.5f : 1f);
                Vector3 center = start + forward * distance + lateral * rng.Range(-limit, limit);
                center.y += (float)((double)height * (p + 1) / (count + 1));
                platforms[p] = new ArafPlatform(center, s.PlatformSize);
            }
            distance += s.PlatformSize * 0.5f + rng.Range(s.GapMin, s.GapMax);
            Vector3 end = start + forward * distance + Vector3.up * height;
            return new ArafIslandChain(wing + 1, mouth, start, end, platforms);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static void Validate(ArafDungeonSettings s)
        {
            if (s.WingCount < 0 || s.WingCount > 3 || s.HubCalmRooms < 0 || s.HubCorridorBudget < 0 ||
                s.WingCalmRooms < 0 || s.WingOptionalArenas < 0 || (s.WingCount > 0 && s.WingCorridorBudget < 1) ||
                s.MinSealDepth < 0 || s.MaxRetries < 0 || s.MaxRetries == int.MaxValue ||
                !Finite(s.OverlapTolerance) || s.OverlapTolerance < 0 || s.PlatformsMin < 1 ||
                s.PlatformsMax < s.PlatformsMin || s.PlatformsMax == int.MaxValue ||
                !Finite(s.PlatformSize) || s.PlatformSize <= 0 || !Finite(s.GapMin) || s.GapMin <= 0 ||
                !Finite(s.GapMax) || s.GapMax < s.GapMin || !Finite(s.MaxRisePerHop) || s.MaxRisePerHop <= 0 ||
                !Finite(s.LateralJitter) || s.LateralJitter < 0) throw new ArgumentOutOfRangeException(nameof(s));
            for (int i = 0; i < s.WingCount; i++)
                if (!Finite(s.GetWingHeightOffset(i))) throw new ArgumentOutOfRangeException(nameof(s));
        }

        private sealed class SectionBuilder
        {
            private readonly ArafDungeonSettings settings;
            private readonly DungeonModuleSet catalog;
            private readonly List<ModuleSpec> branchingCorridors = new List<ModuleSpec>();
            private readonly RunRandom rng;
            private readonly List<Bounds> occupied;
            private readonly List<PlacedModule> placed = new List<PlacedModule>();
            private Vector3 origin;
            private bool hasOutwardPlane;
            private LabyrinthDir outwardDir;
            private float outwardPlane;
            private int entrance;
            private int sectionStart;

            internal SectionBuilder(ArafDungeonSettings settings, DungeonModuleSet catalog, RunRandom rng,
                List<Bounds> occupied)
            {
                this.settings = settings;
                this.catalog = catalog;
                this.rng = rng;
                this.occupied = occupied;
                for (int i = 0; i < catalog.Corridors.Count; i++)
                {
                    if (catalog.Corridors[i].SocketCount >= 3)
                        branchingCorridors.Add(catalog.Corridors[i]);
                }
            }

            internal DungeonSectionLayout Build(int index, Vector3 anchor, LabyrinthDir direction)
            {
                origin = anchor;
                bool hub = index == 0;
                ConfigureOutwardPlane(hub, direction);
                int checkpoint = occupied.Count;
                sectionStart = checkpoint;
                DungeonSectionLayout best = null;
                int bestScore = -1;
                for (int attempt = 0; attempt <= settings.MaxRetries; attempt++)
                {
                    occupied.RemoveRange(checkpoint, occupied.Count - checkpoint);
                    placed.Clear();
                    entrance = -1;
                    if (hub) placed.Add(new PlacedModule(0, null, catalog.Hub, Vector3.zero, 0));
                    else if (!Snap(catalog.Corridors, null, -1, Vector3.zero, direction)) continue;

                    int budget = hub ? settings.HubCorridorBudget : settings.WingCorridorBudget - 1;
                    int requiredRooms = hub ? settings.HubCalmRooms : (1 + settings.WingOptionalArenas + settings.WingCalmRooms);
                    for (int i = 0; i < budget; i++)
                    {
                        bool needBranch = branchingCorridors.Count > 0 && CountOpenSockets() < requiredRooms && i >= budget - 2;
                        if (needBranch && Attach(branchingCorridors, i < 2)) continue;
                        if (!Attach(catalog.Corridors, i < 2)) break;
                    }

                    int score = 0;
                    if (!hub)
                    {
                        if (!Attach(catalog.SealArenas, true)) continue;
                        score = placed[placed.Count - 1].Depth;
                        if (AddRooms(catalog.OptionalArenas, settings.WingOptionalArenas) != settings.WingOptionalArenas ||
                            AddRooms(catalog.CalmRooms, settings.WingCalmRooms) != settings.WingCalmRooms) continue;
                    }
                    else score = AddRooms(catalog.CalmRooms, settings.HubCalmRooms);

                    if (score <= bestScore) continue;
                    bestScore = score;
                    best = new DungeonSectionLayout(index, origin, placed.ToArray(), entrance);
                    if (score >= (hub ? settings.HubCalmRooms : settings.MinSealDepth)) return best;
                }

                // Preserve a complete shallower wing or the best partial hub when the preference is infeasible.
                if (best == null) throw new InvalidOperationException($"Unable to fit all required rooms in wing {index}.");
                occupied.RemoveRange(checkpoint, occupied.Count - checkpoint);
                for (int i = hub ? 1 : 0; i < best.ModuleCount; i++)
                    occupied.Add(ToWorld(best.GetModule(i)));
                return best;
            }

            private int AddRooms(IReadOnlyList<ModuleSpec> pool, int count)
            {
                int added = 0;
                while (added < count)
                {
                    if (Attach(pool)) { added++; continue; }
                    // Extend with one corridor if open sockets are exhausted or cramped by a neighbouring room.
                    bool extended = (branchingCorridors.Count > 0 && Attach(branchingCorridors)) || Attach(catalog.Corridors);
                    if (!extended || !Attach(pool)) break;
                    added++;
                }
                return added;
            }

            private int CountOpenSockets()
            {
                int open = 0;
                for (int i = 0; i < placed.Count; i++)
                {
                    PlacedModule m = placed[i];
                    if (m.Spec.Kind != DungeonModuleKind.Corridor && m.Spec.Kind != DungeonModuleKind.Hub) continue;
                    for (int s = 0; s < m.SocketCount; s++)
                    {
                        if ((i == 0 && s == entrance) || m.IsSocketConnected(s)) continue;
                        if (m.Spec.GetSocket(s).Role == DungeonSocketRole.Internal) open++;
                    }
                }
                return open;
            }

            private bool Attach(IReadOnlyList<ModuleSpec> pool, bool preferOutward = false)
            {
                int passes = (hasOutwardPlane && preferOutward) ? 2 : 1;
                for (int pass = 0; pass < passes; pass++)
                // A failed deep socket may still leave a viable branch closer to the entrance.
                for (int depth = placed.Count - 1; depth >= 0; depth--)
                for (int i = placed.Count - 1; i >= 0; i--)
                {
                    PlacedModule parent = placed[i];
                    if (parent.Depth != depth || (parent.Spec.Kind != DungeonModuleKind.Corridor &&
                        parent.Spec.Kind != DungeonModuleKind.Hub)) continue;
                    int first = rng.Range(0, parent.SocketCount);
                    for (int j = 0; j < parent.SocketCount; j++)
                    {
                        int socket = (first + j) % parent.SocketCount;
                        if ((i == 0 && socket == entrance) || parent.IsSocketConnected(socket) ||
                            parent.Spec.GetSocket(socket).Role != DungeonSocketRole.Internal) continue;
                        LabyrinthDir socketDir = parent.GetSocketWorldDir(socket);
                        if (passes == 2 && (pass == 0) != (socketDir == outwardDir)) continue;
                        if (Snap(pool, parent, socket, parent.GetSocketLocalPosition(socket),
                            socketDir)) return true;
                    }
                }
                return false;
            }

            private void ConfigureOutwardPlane(bool hub, LabyrinthDir direction)
            {
                if (!hub)
                {
                    hasOutwardPlane = true;
                    outwardDir = direction;
                    outwardPlane = 0f;
                    return;
                }

                hasOutwardPlane = false;
                for (int i = 0; i < catalog.Hub.SocketCount; i++)
                {
                    SocketSpec socket = catalog.Hub.GetSocket(i);
                    if (socket.Role != DungeonSocketRole.Internal) continue;
                    hasOutwardPlane = true;
                    outwardDir = socket.OutwardDir;
                    outwardPlane = outwardDir == LabyrinthDir.North || outwardDir == LabyrinthDir.South
                        ? socket.LocalPosition.z : socket.LocalPosition.x;
                    return;
                }
            }

            private bool IsOutward(Bounds sectionBounds)
            {
                if (!hasOutwardPlane) return true;
                float tol = settings.OverlapTolerance;
                switch (outwardDir)
                {
                    case LabyrinthDir.North: return sectionBounds.min.z >= outwardPlane - tol;
                    case LabyrinthDir.East: return sectionBounds.min.x >= outwardPlane - tol;
                    case LabyrinthDir.South: return sectionBounds.max.z <= outwardPlane + tol;
                    default: return sectionBounds.max.x <= outwardPlane + tol;
                }
            }

            private Bounds ToWorld(PlacedModule module)
            {
                Bounds bounds = module.SectionBounds;
                bounds.center += origin;
                return bounds;
            }

            private bool Snap(IReadOnlyList<ModuleSpec> pool, PlacedModule parent, int socket,
                Vector3 target, LabyrinthDir direction)
            {
                var weights = new float[pool.Count];
                for (int i = 0; i < pool.Count; i++) weights[i] = pool[i].Weight;
                int choice;
                while ((choice = rng.WeightedIndex(weights, weights.Length)) >= 0)
                {
                    weights[choice] = 0f;
                    ModuleSpec spec = pool[choice];
                    int first = rng.Range(0, spec.SocketCount);
                    for (int j = 0; j < spec.SocketCount; j++)
                    {
                        int other = (first + j) % spec.SocketCount;
                        SocketSpec incoming = spec.GetSocket(other);
                        if (incoming.Role != DungeonSocketRole.Internal) continue;
                        int steps = ((int)direction + 2 - (int)incoming.OutwardDir) & 3;
                        Vector3 pivot = target - RotateOffset(incoming.LocalPosition, steps);
                        var child = new PlacedModule(placed.Count, parent, spec, pivot, steps);
                        if (!IsOutward(child.SectionBounds)) continue;
                        Bounds bounds = ToWorld(child);
                        if (!Fits(bounds, occupied, sectionStart, settings.OverlapTolerance)) continue;
                        if (parent == null) entrance = other;
                        else parent.Connect(socket, child, other);
                        placed.Add(child);
                        occupied.Add(bounds);
                        return true;
                    }
                }
                return false;
            }
        }
    }
}
