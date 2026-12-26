using System;
using NUnit.Framework;
using UnityEngine;
using K = RetroFPS.Run.Tower.TowerModuleKind;
using D = RetroFPS.Run.Tower.TowerDir;
using R = RetroFPS.Run.Tower.TowerSocketRole;

namespace RetroFPS.Run.Tower.Tests
{
    /// <summary>Scene-free regression tests for Tower placement.</summary>
    [TestFixture]
    public sealed class TowerGeneratorTests
    {
        private static TowerModuleSpec Room(K kind, string id, float width, float depth,
            float rise = 0, int limit = 0, float weight = 1, bool turnBack = false)
        {
            float end = depth / 2;
            var entry = new TowerSocketSpec(Vector3.back * end, D.South, R.Entry);
            var exit = new TowerSocketSpec(new Vector3(0, rise, turnBack ? -end : end),
                turnBack ? D.South : D.North, R.MainExit);
            TowerSocketSpec[] sockets;
            if (kind == K.Entrance) sockets = new[] { exit };
            else if (kind == K.Arena)
                sockets = new[] { entry, exit,
                    new TowerSocketSpec(Vector3.right * (width / 2), D.East, R.SideBranch),
                    new TowerSocketSpec(Vector3.left * (width / 2), D.West, R.SideBranch) };
            else if (kind == K.TransitionClimb || kind == K.TransitionFlat || kind == K.BossTransition)
                sockets = new[] { entry, exit };
            else sockets = new[] { entry };
            float height = 3 + rise;
            return new TowerModuleSpec(id, kind, new Bounds(Vector3.up * (height / 2),
                new Vector3(width, height, depth)), weight, limit, sockets);
        }

        private static TowerModuleSet Catalog() => new TowerModuleSet(
            new[] { Room(K.Entrance, "start", 8, 8) },
            new[] { Room(K.TransitionFlat, "hall", 4, 6) },
            new[] { Room(K.TransitionClimb, "stairs", 4, 10, 4) },
            new[] { Room(K.Arena, "yard", 16, 16), Room(K.Arena, "pit", 20, 14, weight: 2),
                Room(K.Arena, "forge", 18, 22) },
            new[] { Room(K.SideShrine, "shrine", 6, 8, limit: 1, weight: 4) },
            new[] { Room(K.SideArmory, "armory", 4, 6) },
            new[] { Room(K.SideBonusArena, "bonus", 10, 12) },
            new[] { Room(K.BossTransition, "gate", 6, 8) },
            new[] { Room(K.BossArena, "boss", 26, 24) },
            new[] { Room(K.WallCap, "wall", 3, 0.2f) });

        private static TowerFloorLayout Generate(TowerModuleSet set, int seed, int floor = 0,
            TowerGeneratorSettings settings = null) =>
            TowerGenerator.Generate(settings ?? TowerGeneratorSettings.CreateDefault(), set,
                TowerGenerator.DeriveFloorRng(seed, floor), floor, seed);

        private static bool SameGeometry(TowerFloorLayout a, TowerFloorLayout b)
        {
            if (a.Modules.Length != b.Modules.Length || a.Connections.Length != b.Connections.Length)
                return false;
            for (int i = 0; i < a.Modules.Length; i++)
            {
                var x = a.GetModule(i);
                var y = b.GetModule(i);
                if (x.Spec.ModuleId != y.Spec.ModuleId || x.QuarterTurns != y.QuarterTurns ||
                    !x.WorldPosition.Equals(y.WorldPosition) || !x.WorldBounds.Equals(y.WorldBounds) ||
                    x.ParentIndex != y.ParentIndex || x.ArenaOrder != y.ArenaOrder ||
                    x.IsMainSpine != y.IsMainSpine || x.BranchDepth != y.BranchDepth ||
                    x.CompletedArenas != y.CompletedArenas) return false;
            }
            for (int i = 0; i < a.Connections.Length; i++)
                if (!a.Connections[i].Equals(b.Connections[i])) return false;
            return true;
        }

        /// <summary>Rebuilding a floor reproduces every placement and edge.</summary>
        [Test]
        public void SameSeedAndFloorReplayExactly()
        {
            var set = Catalog();
            Assert.IsTrue(SameGeometry(Generate(set, -92, 3), Generate(set, -92, 3)));
        }

        /// <summary>Floor streams change geometry independently of floor metadata.</summary>
        [Test]
        public void ThreeFloorsHaveDistinctLayouts()
        {
            var set = Catalog();
            var a = Generate(set, 123, 0);
            var b = Generate(set, 123, 1);
            var c = Generate(set, 123, 2);
            Assert.IsFalse(SameGeometry(a, b) || SameGeometry(b, c) || SameGeometry(a, c));
        }

        /// <summary>Checks every socket, room limit and bounds pair across a thousand runs.</summary>
        [Test]
        public void ThousandSeedsBuildCompleteFloors()
        {
            var set = Catalog();
            var settings = TowerGeneratorSettings.CreateDefault();
            var indices = new int[settings.ArenaCount];
            for (int seed = 0; seed < 1000; seed++)
            {
                var floor = Generate(set, seed, seed % 3, settings);
                Assert.IsTrue(floor != null && floor.IsValid, "Invalid seed " + seed);
                Assert.AreEqual(K.Entrance, floor.GetModule(floor.EntranceModuleIndex).Spec.Kind);
                Assert.AreEqual(K.BossArena, floor.GetModule(floor.BossModuleIndex).Spec.Kind);
                Assert.AreEqual(settings.ArenaCount, floor.ArenaCount);
                Assert.AreEqual(indices.Length, floor.CopyArenaIndices(indices));
                for (int i = 0; i < indices.Length; i++)
                {
                    var arena = floor.GetModule(indices[i]);
                    Assert.IsTrue(arena.IsMainSpine && arena.Spec.Kind == K.Arena && arena.ArenaOrder == i);
                    for (int j = 0; j < i; j++)
                        Assert.AreNotEqual(arena.Spec.ModuleId, floor.GetModule(indices[j]).Spec.ModuleId);
                }

                int climbs = 0, rooms = 0, shrines = 0, branches = 0, caps = 0;
                foreach (var m in floor.Modules)
                {
                    if (m.Spec.Kind == K.TransitionClimb && m.Spec.ElevationDelta > 0) climbs++;
                    if (m.Spec.Kind == K.SideShrine) shrines++;
                    if (m.Spec.Kind == K.WallCap) caps++;
                    else if (!m.IsMainSpine && m.Spec.Kind != K.TransitionFlat) rooms++;
                    for (int i = 0; i < m.Index; i++)
                    {
                        if (m.Spec.Kind == K.WallCap && m.ParentIndex == i) continue;
                        Bounds a = m.WorldBounds, b = floor.GetModule(i).WorldBounds;
                        Vector3 gap = a.center - b.center;
                        Vector3 span = a.extents + b.extents - Vector3.one * (2 * settings.OverlapTolerance);
                        Assert.IsTrue(Math.Abs(gap.x) >= span.x || Math.Abs(gap.y) >= span.y ||
                            Math.Abs(gap.z) >= span.z, "Overlap at seed " + seed);
                    }
                    for (int s = 0; s < m.Spec.Sockets.Length; s++)
                    {
                        if (m.Spec.Sockets[s].Role != R.SideBranch) continue;
                        branches++;
                        int matches = 0;
                        foreach (var edge in floor.Connections)
                        {
                            if (edge.FromModuleIndex != m.Index || edge.FromSocketIndex != s) continue;
                            K kind = floor.GetModule(edge.ToModuleIndex).Spec.Kind;
                            Assert.IsTrue(kind == K.WallCap || kind == K.TransitionFlat || kind == K.SideShrine ||
                                kind == K.SideArmory || kind == K.SideBonusArena);
                            matches++;
                        }
                        Assert.AreEqual(1, matches);
                    }
                }
                Assert.GreaterOrEqual(climbs, settings.MinClimbTransitions);
                Assert.AreEqual(climbs, floor.ClimbTransitionCount);
                Assert.LessOrEqual(shrines, 1);
                Assert.That(rooms, Is.InRange(Math.Min(branches, settings.MinSideRooms),
                    Math.Min(branches, settings.MaxSideRooms)));
                Assert.AreEqual(rooms, floor.SideRoomCount);
                Assert.AreEqual(branches - rooms, caps);
                Assert.AreEqual(caps, floor.WallCapCount);
                foreach (var edge in floor.Connections)
                {
                    var parent = floor.GetModule(edge.FromModuleIndex);
                    var child = floor.GetModule(edge.ToModuleIndex);
                    Assert.AreEqual(parent.Index, child.ParentIndex);
                    Assert.AreEqual(child.IsMainSpine ? 0 : parent.BranchDepth + 1, child.BranchDepth);
                    Assert.AreEqual(parent.CompletedArenas + (child.ArenaOrder >= 0 ? 1 : 0), child.CompletedArenas);
                    Assert.AreEqual(child.Spec.EntrySocketIndex, edge.ToSocketIndex);
                    Assert.AreEqual(parent.GetSocketWorldPosition(edge.FromSocketIndex), edge.WorldPosition);
                    Assert.AreEqual(parent.GetSocketWorldDir(edge.FromSocketIndex), edge.WorldDirection);
                    Assert.Less(Vector3.Distance(edge.WorldPosition,
                        child.GetSocketWorldPosition(edge.ToSocketIndex)), 0.001f);
                    Assert.AreEqual(edge.WorldDirection.Opposite(), child.GetSocketWorldDir(edge.ToSocketIndex));
                }
            }
        }

        [Test]
        public void ForksOfferCombatAndServiceWithoutSpendingTheSecretBudget()
        {
            var set = Catalog();
            var junction = new TowerModuleSpec("junction", K.TransitionFlat,
                new Bounds(Vector3.up * 1.5f, new Vector3(8, 3, 18)), 1, 0,
                new[]
                {
                    new TowerSocketSpec(Vector3.back * 9, D.South, R.Entry),
                    new TowerSocketSpec(Vector3.forward * 9, D.North, R.MainExit),
                    new TowerSocketSpec(Vector3.right * 4, D.East, R.SideBranch)
                });
            var catalog = new TowerModuleSet(set.Entrances, new[] { junction }, null, set.Arenas,
                set.SideShrines, set.SideArmories, set.SideBonusArenas, set.BossTransitions, set.BossArenas,
                set.WallCaps, new[] { Room(K.SideSecret, "vault", 6, 6) });
            var settings = new TowerGeneratorSettings();
            settings.Configure(arenaCount: 5, minSideRooms: 2, maxSideRooms: 2);
            int forks = 0;
            for (int seed = 0; seed < 64; seed++)
            {
                var layout = Generate(catalog, seed, 2, settings);
                Assert.IsNotNull(layout);
                Assert.AreEqual(2, layout.SideRoomCount);
                Assert.AreEqual(1, layout.SecretRoomCount);
                string last = null;
                foreach (var m in layout.Modules)
                {
                    if (m.ArenaOrder >= 0)
                    {
                        Assert.AreNotEqual(last, m.Spec.ModuleId);
                        last = m.Spec.ModuleId;
                    }
                    if (!m.IsMainSpine && m.Spec.Kind != K.WallCap)
                        Assert.Greater(m.CompletedArenas, 0, "Early reward at seed " + seed);
                    if (m.Spec.Kind == K.SideSecret)
                        Assert.AreEqual(K.Arena, layout.GetModule(m.ParentIndex).Spec.Kind);
                    if (m.IsMainSpine || m.Spec.Kind != K.TransitionFlat) continue;
                    forks++;
                    Assert.GreaterOrEqual(m.CompletedArenas, 2);
                    bool fight = false, service = false;
                    foreach (var child in layout.Modules)
                    {
                        if (child.ParentIndex != m.Index) continue;
                        Assert.AreEqual(2, child.BranchDepth);
                        fight |= child.Spec.Kind == K.SideBonusArena;
                        service |= child.Spec.Kind == K.SideShrine || child.Spec.Kind == K.SideArmory;
                    }
                    Assert.IsTrue(fight && service);
                }
            }
            Assert.That(forks, Is.InRange(1, 63), "Expected both forked and distributed branches");
        }

        [Test]
        public void OathRoute_ReservesOneMidFloorPassageAndAnEarlyTrialAcrossFloors()
        {
            var set = Catalog();
            var split = Room(K.TransitionFlat, "Trans_OathFork", 20, 30);
            var catalog = new TowerModuleSet(set.Entrances, new[] { split, set.FlatTransitions[0] },
                set.ClimbTransitions, set.Arenas, set.SideShrines, set.SideArmories, set.SideBonusArenas,
                set.BossTransitions, set.BossArenas, set.WallCaps, new[] { Room(K.SideSecret, "vault", 9, 9) });
            var settings = new TowerGeneratorSettings();
            for (int seed = 0; seed < 512; seed++)
            {
                int floor = seed % 3;
                int arenas = 3 + floor;
                int climbs = 1 + seed % (arenas - 1);
                settings.Configure(arenaCount: arenas, minSideRooms: 2, maxSideRooms: 3,
                    climbTransitionChance: 0, minClimbTransitions: climbs);
                var layout = Generate(catalog, seed, floor, settings);
                Assert.IsNotNull(layout, "Seed " + seed);
                Assert.AreEqual(climbs, layout.ClimbTransitionCount);
                Assert.AreEqual(1, layout.SecretRoomCount);
                Assert.That(layout.SideRoomCount, Is.InRange(2, 3));
                int trials = 0, splits = 0;
                foreach (var m in layout.Modules)
                {
                    if (m.Spec == split)
                    {
                        splits++;
                        Assert.IsTrue(m.IsMainSpine);
                        Assert.That(m.CompletedArenas, Is.InRange(1, arenas - 1));
                    }
                    if (m.Spec.Kind == K.SideBonusArena)
                    {
                        trials++;
                        Assert.IsFalse(m.IsMainSpine);
                        Assert.AreEqual(1, m.CompletedArenas);
                    }
                    if (m.Spec.Kind == K.SideArmory) Assert.GreaterOrEqual(m.CompletedArenas, 2);
                }
                Assert.AreEqual(1, trials);
                Assert.AreEqual(1, splits);
            }
        }

        /// <summary>A switchback places an arena directly above the entrance.</summary>
        [Test]
        public void StackedRoomsDoNotCollide()
        {
            var set = Catalog();
            var stairs = Room(K.TransitionClimb, "return", 4, 8, 4, turnBack: true);
            var stacked = new TowerModuleSet(set.Entrances, null, new[] { stairs },
                new[] { Room(K.Arena, "upper", 8, 8) }, null, null, null, null, set.BossArenas, null);
            var settings = new TowerGeneratorSettings();
            settings.Configure(arenaCount: 1, climbTransitionChance: 0);
            var floor = Generate(stacked, 8, settings: settings);
            Assert.IsNotNull(floor);
            Assert.AreEqual(new Vector3(0, 4, 0), floor.Modules[2].WorldPosition);
            Assert.Greater(floor.Modules[2].WorldBounds.min.y, floor.Modules[0].WorldBounds.max.y);
            Assert.Greater(floor.Modules[floor.BossModuleIndex].WorldPosition.y, 0f);
        }

        /// <summary>A flat switchback collides and must be replaced within one attempt.</summary>
        [Test]
        public void BacktracksFromBlockedPassage()
        {
            var set = Catalog();
            var blocked = Room(K.TransitionFlat, "blocked", 4, 8, weight: float.PositiveInfinity, turnBack: true);
            var mixed = new TowerModuleSet(set.Entrances, new[] { blocked, set.FlatTransitions[0] },
                null, set.Arenas, null, null, null, null, set.BossArenas, null);
            var settings = new TowerGeneratorSettings();
            // All three arena choices collide before the passage itself is replaced.
            settings.Configure(arenaCount: 1, maxLayoutAttempts: 1, maxBacktrackRetries: 2);
            Assert.IsNull(Generate(mixed, 42, settings: settings));
            settings.Configure(arenaCount: 1, maxLayoutAttempts: 1, maxBacktrackRetries: 3);
            var floor = Generate(mixed, 42, settings: settings);
            Assert.IsNotNull(floor);
            Assert.AreEqual("hall", floor.Modules[1].Spec.ModuleId);
        }

        /// <summary>Empty optional pools permit direct joins while arena limits still apply.</summary>
        [Test]
        public void MinimalPoolsRespectFloorLimit()
        {
            var set = Catalog();
            var minimal = new TowerModuleSet(set.Entrances, null, null,
                new[] { Room(K.Arena, "only", 10, 10, limit: 2) }, null, null, null, null, set.BossArenas, null);
            var settings = new TowerGeneratorSettings();
            settings.Configure(arenaCount: 2);
            Assert.AreEqual(4, Generate(minimal, 1, settings: settings).Modules.Length);
            Assert.IsNull(Generate(minimal, 1));
        }

        /// <summary>Zero climb probability still reserves the last two passages for ascents.</summary>
        [Test]
        public void RequiredClimbsOverrideChance()
        {
            var settings = new TowerGeneratorSettings();
            settings.Configure(climbTransitionChance: 0, minClimbTransitions: 2, sideBranchChance: 0);
            var floor = Generate(Catalog(), 72, settings: settings);
            Assert.AreEqual(K.TransitionFlat, floor.Modules[1].Spec.Kind);
            Assert.AreEqual(2, floor.ClimbTransitionCount);
            Assert.AreEqual(8f, floor.Modules[floor.BossModuleIndex].WorldPosition.y);
            Assert.AreEqual(1, floor.SideRoomCount);
        }

        /// <summary>Rotated, off-centre entries preserve the doorway height and bounds centre.</summary>
        [Test]
        public void OffsetBossEntrySnapsInThreeDimensions()
        {
            var set = Catalog();
            var boss = new TowerModuleSpec("offset", K.BossArena,
                new Bounds(new Vector3(3, 3, 1), new Vector3(10, 4, 8)), 1, 0,
                new[] { new TowerSocketSpec(new Vector3(-2, 1, 1), D.West, R.Entry) });
            var catalog = new TowerModuleSet(set.Entrances, null, null, set.Arenas,
                null, null, null, null, new[] { boss }, null);
            var floor = Generate(catalog, 12);
            var placed = floor.Modules[floor.BossModuleIndex];
            var door = floor.Connections[floor.Connections.Length - 1].WorldPosition;
            Assert.AreEqual(3, placed.QuarterTurns);
            Assert.AreEqual(door + new Vector3(1, -1, 2), placed.WorldPosition);
            Assert.AreEqual(door + new Vector3(0, 2, 5), placed.WorldBounds.center);
            Assert.AreEqual(new Vector3(8, 4, 10), placed.WorldBounds.size);
        }

        /// <summary>Missing required pools fail before search.</summary>
        [Test]
        public void RejectsIncompleteCatalog()
        {
            var empty = new TowerModuleSet(null, null, null, null, null, null, null, null, null, null);
            Assert.Throws<ArgumentException>(() => Generate(empty, 0));
        }
    }
}
