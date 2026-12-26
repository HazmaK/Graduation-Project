using System;
using System.Collections.Generic;
using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Builds scene-independent Tower floors by joining authored sockets.</summary>
    public static class TowerGenerator
    {
        /// <summary>Derives a reproducible floor stream without advancing any other stream.</summary>
        public static RunRandom DeriveFloorRng(int runSeed, int floorIndex)
        {
            RunRandom tower = RunRandom.Derive(runSeed, RunStream.TowerLayout);
            ulong seed = ((ulong)tower.NextUInt() << 32) | tower.NextUInt();
            return new RunRandom(seed ^ unchecked((uint)floorIndex));
        }

        /// <summary>Generates a floor or returns null when the search budget is exhausted.</summary>
        public static TowerFloorLayout Generate(TowerGeneratorSettings settings, TowerModuleSet moduleSet,
            RunRandom rng, int floorIndex = 0, int seed = 0)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (moduleSet == null) throw new ArgumentNullException(nameof(moduleSet));
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            if (moduleSet.Entrances.Length == 0 || moduleSet.Arenas.Length == 0 ||
                moduleSet.BossArenas.Length == 0)
                throw new ArgumentException("Entrance, Arena and BossArena pools are required.", nameof(moduleSet));

            return new Search(settings, moduleSet, rng).Build(floorIndex, seed);
        }

        private sealed class Search
        {
            private readonly TowerGeneratorSettings settings;
            private readonly TowerModuleSet set;
            private readonly RunRandom rng;
            private readonly List<TowerPlacedModule> modules = new List<TowerPlacedModule>();
            private readonly List<TowerSocketConnection> edges = new List<TowerSocketConnection>();
            private readonly TowerModuleSpec[] sides;
            private readonly TowerModuleSpec[] services;
            private readonly TowerModuleSpec[] oathFork;
            private int oathAfter;
            private readonly List<float[]> weightsByDepth = new List<float[]>();
            private int retries;
            private int floorIndex;
            private bool retryPending;

            internal Search(TowerGeneratorSettings settings, TowerModuleSet set, RunRandom rng)
            {
                this.settings = settings;
                this.set = set;
                this.rng = rng;
                var rooms = new List<TowerModuleSpec>(set.SideShrines);
                rooms.AddRange(set.SideArmories);
                services = rooms.ToArray();
                rooms.AddRange(set.SideBonusArenas);
                sides = rooms.ToArray();
                // This authored, split-and-rejoin passage opts the demo catalog into its route contract.
                // Leave synthetic and legacy catalogs (and floors with no spare flat slot) independent.
                if (settings.ArenaCount < 2 || settings.MinClimbTransitions >= settings.ArenaCount) return;
                foreach (var spec in set.FlatTransitions)
                {
                    if (spec.ModuleId != "Trans_OathFork" || !(spec.Weight > 0f)) continue;
                    oathFork = new[] { spec };
                    break;
                }
            }

            internal TowerFloorLayout Build(int floor, int seed)
            {
                floorIndex = floor;
                for (int attempt = 0; attempt < settings.MaxLayoutAttempts; attempt++)
                {
                    modules.Clear();
                    edges.Clear();
                    retries = settings.MaxBacktrackRetries;
                    retryPending = false;
                    oathAfter = oathFork != null ? rng.Range(1, settings.ArenaCount) : -1;
                    if (TrySpine(set.Entrances, 0, 0) && AttachBranches())
                        return new TowerFloorLayout(floor, seed, modules.ToArray(), edges.ToArray());
                }
                return null;
            }

            private bool ContinueSpine(TowerModuleKind kind, int arenas, int climbs)
            {
                switch (kind)
                {
                    case TowerModuleKind.BossArena:
                        return true;
                    case TowerModuleKind.BossTransition:
                        return TrySpine(set.BossArenas, arenas, climbs);
                    case TowerModuleKind.TransitionClimb:
                        return TrySpine(set.Arenas, arenas, climbs + 1);
                    case TowerModuleKind.TransitionFlat:
                        return TrySpine(set.Arenas, arenas, climbs);
                    case TowerModuleKind.Arena:
                        arenas++;
                        break;
                }

                int remaining = settings.ArenaCount - arenas;
                if (remaining == 0)
                    return TrySpine(set.BossTransitions.Length > 0 ? set.BossTransitions : set.BossArenas,
                        arenas, climbs);

                var flat = set.FlatTransitions;
                var up = set.ClimbTransitions;
                if (arenas == oathAfter) return TrySpine(oathFork, arenas, climbs);
                // Do not spend the last available climb slot on an optional flat connector.
                if (arenas < oathAfter) remaining--;
                if (up.Length == 0 && flat.Length == 0) return TrySpine(set.Arenas, arenas, climbs);
                if (up.Length == 0) return TrySpine(flat, arenas, climbs);
                if (flat.Length == 0 || remaining <= settings.MinClimbTransitions - climbs)
                    return TrySpine(up, arenas, climbs);

                bool ascend = rng.Chance(settings.ClimbTransitionChance);
                if (TrySpine(ascend ? up : flat, arenas, climbs)) return true;
                return TrySpine(ascend ? flat : up, arenas, climbs);
            }

            private bool TrySpine(TowerModuleSpec[] pool, int arenas, int climbs)
            {
                int index = modules.Count;
                int socket = index == 0 ? -1 : modules[index - 1].Spec.MainExitSocketIndex;
                if (index > 0 && socket < 0) return false;
                float[] weights = PrepareWeights(pool, index);
                while (!retryPending || retries > 0)
                {
                    int pick = rng.WeightedIndex(weights, pool.Length);
                    if (pick < 0) break;
                    // Charge once for an alternative, even when several frames unwound.
                    if (retryPending) retries--;
                    retryPending = false;
                    weights[pick] = 0f;
                    TowerModuleSpec spec = pool[pick];
                    if (index == 0)
                        modules.Add(new TowerPlacedModule(0, spec, Vector3.zero, 0, null, true, -1));
                    else if (!TryAttach(spec, index - 1, socket, true,
                                 spec.Kind == TowerModuleKind.Arena ? arenas : -1))
                    {
                        retryPending = true;
                        continue;
                    }

                    if (ContinueSpine(spec.Kind, arenas, climbs)) return true;
                    modules.RemoveAt(index);
                    if (index > 0) edges.RemoveAt(index - 1);
                    retryPending = true;
                }
                return false;
            }

            // Each active search frame retains its untried choices across recursive calls.
            private float[] PrepareWeights(TowerModuleSpec[] pool, int depth)
            {
                if (depth == weightsByDepth.Count) weightsByDepth.Add(null);
                float[] weights = weightsByDepth[depth];
                if (weights == null || weights.Length < pool.Length)
                    weightsByDepth[depth] = weights = new float[pool.Length];

                bool preferNew = pool == set.Arenas && !settings.AllowRepeatArenas;
                var previous = preferNew ? LastArena() : null;
                int fewestUses = int.MaxValue;
                for (int i = 0; i < pool.Length; i++)
                {
                    TowerModuleSpec spec = pool[i];
                    if (pool != oathFork && spec.ModuleId == "Trans_OathFork")
                    {
                        weights[i] = 0f;
                        continue;
                    }
                    int uses = 0;
                    if (preferNew || spec.MaxPerFloor > 0)
                        for (int j = 0; j < modules.Count; j++)
                            if (modules[j].Spec.ModuleId == spec.ModuleId) uses++;

                    bool exhausted = spec.MaxPerFloor > 0 && uses >= spec.MaxPerFloor;
                    bool invalidClimb = spec.Kind == TowerModuleKind.TransitionClimb && spec.ElevationDelta <= 0f;
                    float weight = exhausted || invalidClimb || !(spec.Weight > 0f) ? 0f : spec.Weight;
                    if (preferNew && weight > 0f)
                    {
                        // Balance later floors in rounds. Break ties in favour of a different room.
                        int priority = uses * 2 + (previous?.ModuleId == spec.ModuleId ? 1 : 0);
                        if (priority < fewestUses)
                        {
                            Array.Clear(weights, 0, i);
                            fewestUses = priority;
                        }
                        if (priority > fewestUses) weight = 0f;
                    }
                    if (pool == set.Arenas && floorIndex == 0)
                    {
                        // Introduce the open pit before favouring the more vertical layouts.
                        int cleared = modules[modules.Count - 1].CompletedArenas;
                        if (spec.ModuleId == "Arena_Pit" && cleared == 0) weight *= 4f;
                        if (spec.ModuleId == "Arena_Bridge" && cleared < 2) weight *= cleared == 0 ? .25f : .65f;
                    }
                    weights[i] = weight;
                }
                return weights;
            }

            private TowerModuleSpec LastArena()
            {
                for (int i = modules.Count - 1; i >= 0; i--)
                    if (modules[i].ArenaOrder >= 0) return modules[i].Spec;
                return null;
            }

            private bool TryAttach(TowerModuleSpec spec, int parentIndex, int socket, bool spine, int order)
            {
                if (spec.EntrySocketIndex < 0) return false;
                TowerPlacedModule parent = modules[parentIndex];
                TowerSocketSpec entry = spec.Sockets[spec.EntrySocketIndex];
                int turns = entry.LocalOutwardDir.QuarterTurnsTo(parent.GetSocketWorldDir(socket).Opposite());
                Vector3 position = parent.GetSocketWorldPosition(socket) -
                    TowerDirExtensions.RotateVectorCW(entry.LocalPosition, turns);
                var child = new TowerPlacedModule(modules.Count, spec, position, turns, parent, spine, order);
                for (int i = 0; i < modules.Count; i++)
                {
                    if (i == parentIndex && spec.Kind == TowerModuleKind.WallCap) continue;
                    if (Overlaps(child.WorldBounds, modules[i].WorldBounds, settings.OverlapTolerance))
                        return false;
                }
                modules.Add(child);
                edges.Add(new TowerSocketConnection(parent, socket, child));
                return true;
            }

            private static bool Overlaps(Bounds a, Bounds b, float t)
            {
                Vector3 low = a.min, high = a.max, otherLow = b.min, otherHigh = b.max;
                return low.x + t < otherHigh.x - t && high.x - t > otherLow.x + t &&
                       low.y + t < otherHigh.y - t && high.y - t > otherLow.y + t &&
                       low.z + t < otherHigh.z - t && high.z - t > otherLow.z + t;
            }

            private bool AttachBranches()
            {
                var openings = new List<(int parent, int socket)>();
                for (int i = 0; i < modules.Count; i++)
                {
                    var sockets = modules[i].Spec.Sockets;
                    for (int j = 0; j < sockets.Length; j++)
                        if (sockets[j].Role == TowerSocketRole.SideBranch) openings.Add((i, j));
                }
                var branches = openings.ToArray();
                rng.Shuffle(branches, branches.Length);
                int eligible = 0;
                foreach (var door in branches)
                    if (modules[door.parent].CompletedArenas > 0) eligible++;

                // A fork can serve two destinations from one main-path socket.
                int minimum = Math.Min(settings.MinSideRooms, eligible);
                int target = minimum;
                while (target < settings.MaxSideRooms && target < eligible + 1 &&
                       rng.Chance(settings.SideBranchChance)) target++;

                // In the demo the optional trial is the single source of keys. Never move it
                // past the next fight just because another socket was geometrically convenient.
                bool trial = oathFork != null && set.SideBonusArenas.Length > 0 && settings.MaxSideRooms > 0;
                bool fork = target >= (trial ? 3 : 2) && rng.Chance(floorIndex == 0 ? .5f : .75f);
                int placed = 0;
                if (trial)
                {
                    if (fork && rng.Chance(.5f) &&
                        TryDestination(branches, 1, set.SideBonusArenas, set.SideShrines, exact: true))
                        placed = 2;
                    else if (TryDestination(branches, 1, set.SideBonusArenas, exact: true))
                        placed = 1;
                    else return false;
                }

                var pool = trial ? services : sides;
                bool lateFork = fork && target - placed >= 2 && TryDestination(branches,
                    settings.ArenaCount - 1, trial ? services : set.SideBonusArenas, services, earliest: 2);
                if (lateFork) placed += 2;
                while (placed < target && pool.Length > 0)
                {
                    // Space independent discoveries along the route, not around the entrance.
                    int stage = placed == 0 || (lateFork && placed == 2) ? 1 :
                        Mathf.CeilToInt(settings.ArenaCount * (placed + 1f) / target);
                    if (!TryDestination(branches, stage, pool, earliest: trial ? 2 : 1)) break;
                    placed++;
                }
                if (sides.Length > 0 && placed < minimum) return false;

                // Only unoccupied sockets can host secrets. Arena walls take precedence.
                if (set.SideSecrets.Length > 0 && !TrySecret(branches, true)) TrySecret(branches, false);

                foreach (var door in branches)
                    if (door.parent >= 0 && !Cap(door.parent, door.socket)) return false;
                return true;
            }

            private bool TryDestination((int parent, int socket)[] doors, int stage, TowerModuleSpec[] pool,
                TowerModuleSpec[] second = null, int earliest = 1, bool exact = false)
            {
                stage = Mathf.Clamp(stage, earliest, Math.Max(earliest, settings.ArenaCount));
                int searchRange = exact ? 1 : settings.ArenaCount;
                for (int distance = 0; distance < searchRange; distance++)
                {
                    for (int i = 0; i < doors.Length; i++)
                    {
                        var (parent, socket) = doors[i];
                        if (parent < 0) continue;
                        int cleared = modules[parent].CompletedArenas;
                        if (cleared < earliest || Math.Abs(cleared - stage) != distance) continue;

                        bool usePassage = second != null || rng.Chance(.55f);
                        bool attached = usePassage && TryPassage(parent, socket, pool, second);
                        if (!attached && (second != null || !TryBranch(pool, parent, socket))) continue;
                        doors[i] = (-1, -1);
                        return true;
                    }
                }
                return false;
            }

            private bool TryPassage(int parent, int socket, TowerModuleSpec[] destination,
                TowerModuleSpec[] second)
            {
                // Keep this frame's weights separate from leaf and cap choices.
                var pool = set.FlatTransitions;
                float[] weights = PrepareWeights(pool, 1);
                int junction = modules.Count;
                while (true)
                {
                    int pick = rng.WeightedIndex(weights, pool.Length);
                    if (pick < 0) return false;
                    weights[pick] = 0f;
                    var spec = pool[pick];
                    if (spec.MainExitSocketIndex < 0 ||
                        spec.HasSocketRole(TowerSocketRole.SideBranch) != (second != null) ||
                        !TryAttach(spec, parent, socket, false, -1)) continue;

                    bool complete = TryBranch(destination, junction, spec.MainExitSocketIndex);
                    bool servicePlaced = false;
                    for (int i = 0; complete && i < spec.Sockets.Length; i++)
                    {
                        if (spec.Sockets[i].Role != TowerSocketRole.SideBranch) continue;
                        complete = servicePlaced ? Cap(junction, i) : TryBranch(second, junction, i);
                        servicePlaced = true;
                    }
                    if (complete) return true;
                    // Do not leak a dead-end passage, a reward, or an edge from a rejected fork.
                    modules.RemoveRange(junction, modules.Count - junction);
                    edges.RemoveRange(junction - 1, edges.Count - junction + 1);
                }
            }

            private bool TrySecret((int parent, int socket)[] doors, bool arena)
            {
                for (int i = 0; i < doors.Length; i++)
                {
                    var (parent, socket) = doors[i];
                    if (parent < 0 || modules[parent].CompletedArenas == 0 ||
                        (modules[parent].Spec.Kind == TowerModuleKind.Arena) != arena) continue;
                    if (!TryBranch(set.SideSecrets, parent, socket)) continue;
                    doors[i] = (-1, -1);
                    return true;
                }
                return false;
            }

            private bool Cap(int parent, int socket) =>
                set.WallCaps.Length == 0 || TryBranch(set.WallCaps, parent, socket);

            private bool TryBranch(TowerModuleSpec[] pool, int parent, int socket)
            {
                float[] weights = PrepareWeights(pool, 0);
                if (pool == sides || pool == services)
                {
                    int cleared = modules[parent].CompletedArenas;
                    for (int i = 0; i < pool.Length; i++)
                    {
                        TowerModuleKind kind = pool[i].Kind;
                        if (kind == TowerModuleKind.SideBonusArena)
                            weights[i] *= cleared < 2 ? .15f : floorIndex == 0 ? 1.25f : 2f;
                        else if (kind == TowerModuleKind.SideArmory)
                            weights[i] *= cleared < 2 ? .3f : 2f;
                        for (int j = modules.Count - 1; j >= 0 && !modules[j].IsMainSpine; j--)
                            if (modules[j].Spec.Kind == kind) weights[i] *= .05f;
                    }
                }
                while (true)
                {
                    int pick = rng.WeightedIndex(weights, pool.Length);
                    if (pick < 0) return false;
                    if (TryAttach(pool[pick], parent, socket, false, -1)) return true;
                    weights[pick] = 0f;
                }
            }
        }
    }
}
