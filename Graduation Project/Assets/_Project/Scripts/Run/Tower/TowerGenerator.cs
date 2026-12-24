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
            private readonly List<float[]> weightsByDepth = new List<float[]>();
            private int retries;
            private bool retryPending;

            internal Search(TowerGeneratorSettings settings, TowerModuleSet set, RunRandom rng)
            {
                this.settings = settings;
                this.set = set;
                this.rng = rng;
                var rooms = new List<TowerModuleSpec>(set.SideShrines);
                rooms.AddRange(set.SideArmories);
                rooms.AddRange(set.SideBonusArenas);
                sides = rooms.ToArray();
            }

            internal TowerFloorLayout Build(int floor, int seed)
            {
                for (int attempt = 0; attempt < settings.MaxLayoutAttempts; attempt++)
                {
                    modules.Clear();
                    edges.Clear();
                    retries = settings.MaxBacktrackRetries;
                    retryPending = false;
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
                        modules.Add(new TowerPlacedModule(0, spec, Vector3.zero, 0, -1, true, -1));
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
                bool hasNew = false;
                for (int i = 0; i < pool.Length; i++)
                {
                    TowerModuleSpec spec = pool[i];
                    int uses = 0;
                    if (preferNew || spec.MaxPerFloor > 0)
                        for (int j = 0; j < modules.Count; j++)
                            if (modules[j].Spec.ModuleId == spec.ModuleId) uses++;

                    bool exhausted = spec.MaxPerFloor > 0 && uses >= spec.MaxPerFloor;
                    bool invalidClimb = spec.Kind == TowerModuleKind.TransitionClimb && spec.ElevationDelta <= 0f;
                    float weight = exhausted || invalidClimb || !(spec.Weight > 0f) ? 0f : spec.Weight;
                    // Mark repeats until we know whether the pool still has fresh choices.
                    weights[i] = preferNew && uses > 0 ? -weight : weight;
                    if (weights[i] > 0f) hasNew = true;
                }
                if (preferNew && !hasNew)
                    for (int i = 0; i < pool.Length; i++) weights[i] = -weights[i];
                return weights;
            }

            private bool TryAttach(TowerModuleSpec spec, int parentIndex, int socket, bool spine, int order)
            {
                if (spec.EntrySocketIndex < 0) return false;
                TowerPlacedModule parent = modules[parentIndex];
                TowerSocketSpec entry = spec.Sockets[spec.EntrySocketIndex];
                int turns = entry.LocalOutwardDir.QuarterTurnsTo(parent.GetSocketWorldDir(socket).Opposite());
                Vector3 position = parent.GetSocketWorldPosition(socket) -
                    TowerDirExtensions.RotateVectorCW(entry.LocalPosition, turns);
                var child = new TowerPlacedModule(modules.Count, spec, position, turns, parentIndex, spine, order);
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
                int minimum = Math.Min(settings.MinSideRooms, branches.Length);
                int target = rng.Range(minimum, Math.Min(settings.MaxSideRooms, branches.Length) + 1);
                int placed = 0;
                foreach (var branch in branches)
                {
                    if (placed < target && sides.Length > 0 &&
                        (placed < minimum || rng.Chance(settings.SideBranchChance)) &&
                        TryBranch(sides, branch.parent, branch.socket))
                    {
                        placed++;
                        continue;
                    }
                    if (set.WallCaps.Length > 0 && !TryBranch(set.WallCaps, branch.parent, branch.socket))
                        return false;
                }
                return sides.Length == 0 || placed >= minimum;
            }

            private bool TryBranch(TowerModuleSpec[] pool, int parent, int socket)
            {
                float[] weights = PrepareWeights(pool, 0);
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
