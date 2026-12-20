using System;
using NUnit.Framework;
using RetroFPS.Run;
using RetroFPS.Run.Araf;
using RetroFPS.Run.Labyrinth;
using UnityEngine;
using static RetroFPS.Run.Labyrinth.LabyrinthDir;

namespace RetroFPS.Tests.EditMode
{
    public sealed class ArafDungeonThreatPlannerTests
    {
        private ArafDungeonWorldLayout _world;

        [SetUp]
        public void GenerateWorld()
        {
            var hub = new ModuleSpec("hub", DungeonModuleKind.Hub, BoundsFor(12), new[]
            {
                new SocketSpec(Vector3.forward * 6, North, DungeonSocketRole.IslandMouth),
                new SocketSpec(Vector3.right * 6, East, DungeonSocketRole.IslandMouth),
                new SocketSpec(Vector3.left * 6, West, DungeonSocketRole.IslandMouth),
                new SocketSpec(Vector3.back * 6, South)
            });
            var cross = new ModuleSpec("cross", DungeonModuleKind.Corridor, BoundsFor(6), new[]
            {
                new SocketSpec(Vector3.forward * 3, North), new SocketSpec(Vector3.right * 3, East),
                new SocketSpec(Vector3.back * 3, South), new SocketSpec(Vector3.left * 3, West)
            });
            var catalog = new DungeonModuleSet(hub, new[] { cross }, Room(DungeonModuleKind.CalmRoom, 12),
                Room(DungeonModuleKind.OptionalArena, 18), Room(DungeonModuleKind.SealArena, 24));
            _world = ArafDungeonGenerator.Generate(new ArafDungeonSettings(), catalog, new RunRandom(128));
        }

        private static Bounds BoundsFor(int size) => new Bounds(Vector3.up * 2.5f, new Vector3(size, 5, size));

        private static ModuleSpec[] Room(DungeonModuleKind kind, int size) =>
            new[] { new ModuleSpec(kind.ToString(), kind, BoundsFor(size),
                new[] { new SocketSpec(Vector3.back * (size / 2f), South) }) };

        [Test]
        public void PatrolsReplayAndSpreadAcrossDistinctEligibleCorridors()
        {
            DungeonSectionLayout wing = _world.GetSection(1);
            Vector3 avoid = wing.GetModule(1).LocalPosition;
            var left = new int[wing.ModuleCount];
            var right = new int[left.Length];
            int count = ArafThreatPlanner.PickDungeonPatrolModules(wing, avoid, 1, new RunRandom(42), left, left.Length);
            Assert.AreEqual(wing.ModuleCount - wing.RoomCount - 2, count);
            Assert.Greater(count, 1);
            Assert.AreEqual(count, ArafThreatPlanner.PickDungeonPatrolModules(wing, avoid, 1, new RunRandom(42), right, right.Length));
            CollectionAssert.AreEqual(left, right);
            for (int i = 0; i < count; i++)
            {
                PlacedModule module = wing.GetModule(left[i]);
                Assert.AreEqual(DungeonModuleKind.Corridor, module.Spec.Kind);
                Assert.AreNotEqual(0, module.Index);
                Assert.GreaterOrEqual((module.LocalPosition - avoid).sqrMagnitude, 1f);
                for (int j = 0; j < i; j++) Assert.AreNotEqual(left[i], left[j]);
                Vector3 first = wing.GetModule(left[0]).LocalPosition;
                Assert.LessOrEqual((module.LocalPosition - first).sqrMagnitude,
                    (wing.GetModule(left[1]).LocalPosition - first).sqrMagnitude);
            }
        }

        [Test]
        public void WavesExhaustPreferredWindowThenWidenAndRespectDistance()
        {
            DungeonSectionLayout wing = _world.GetSection(1);
            var path = new int[wing.ModuleCount];
            int length = wing.BuildReturnPath(wing.SealRoomModuleIndex, path);
            int begin = Mathf.CeilToInt((length - 1) * 0.3f);
            int end = Mathf.FloorToInt((length - 1) * 0.85f);
            Assert.Greater(begin, 1);
            var results = new int[path.Length];
            int count = ArafThreatPlanner.PickDungeonWaveModules(wing, path, length, Vector3.zero, 0,
                new RunRandom(23), results, results.Length);
            Assert.AreEqual(length - 2, count);
            for (int i = 0; i < count; i++)
            {
                int p = Array.IndexOf(path, results[i], 0, length);
                Assert.That(p, Is.InRange(1, length - 2));
                Assert.AreEqual(DungeonModuleKind.Corridor, wing.GetModule(results[i]).Spec.Kind);
                Assert.AreEqual(i <= end - begin, p >= begin && p <= end);
                for (int j = 0; j < i; j++) Assert.AreNotEqual(results[i], results[j]);
            }
            Vector3 avoid = wing.GetModule(path[begin]).LocalPosition;
            count = ArafThreatPlanner.PickDungeonWaveModules(wing, path, length, avoid, 1,
                new RunRandom(23), results, results.Length);
            Assert.AreEqual(length - 3, count);
            Assert.AreEqual(-1, Array.IndexOf(results, path[begin], 0, count));
        }

        [Test]
        public void IslandsReplayRoundRobinAndExcludeEndpointsAndNearbyPlatforms()
        {
            int n = _world.ChainCount;
            var chains = new int[n];
            var platforms = new int[n];
            var replayChains = new int[n];
            var replayPlatforms = new int[n];
            Vector3 avoid = _world.GetChain(0).GetPlatform(1).Center;
            Assert.AreEqual(n, ArafIslandThreatPlanner.PickPlatforms(_world, n, avoid, 1, new RunRandom(7), chains, platforms));
            Assert.AreEqual(n, ArafIslandThreatPlanner.PickPlatforms(_world, n, avoid, 1, new RunRandom(7), replayChains, replayPlatforms));
            CollectionAssert.AreEqual(chains, replayChains);
            CollectionAssert.AreEqual(platforms, replayPlatforms);
            for (int i = 0; i < n; i++)
            {
                Assert.AreEqual((chains[0] + i) % n, chains[i]);
                ArafIslandChain chain = _world.GetChain(chains[i]);
                Assert.That(platforms[i], Is.InRange(1, chain.PlatformCount - 2));
                Assert.GreaterOrEqual((chain.GetPlatform(platforms[i]).Center - avoid).sqrMagnitude, 1f);
            }
        }

        [Test]
        public void WarmPlannersUseOnlyCallerStorage()
        {
            DungeonSectionLayout wing = _world.GetSection(1);
            var path = new int[wing.ModuleCount];
            var results = new int[path.Length];
            var chains = new int[path.Length];
            int length = wing.BuildReturnPath(wing.SealRoomModuleIndex, path);
            var rng = new RunRandom(42);
            long before = 0;
            for (int i = 0; i <= 100; i++)
            {
                if (i == 1) before = GC.GetAllocatedBytesForCurrentThread();
                ArafThreatPlanner.PickDungeonPatrolModules(wing, Vector3.zero, 0, rng, results, 3);
                ArafThreatPlanner.PickDungeonWaveModules(wing, path, length, Vector3.zero, 0, rng, results, 5);
                ArafIslandThreatPlanner.PickPlatforms(_world, 4, Vector3.zero, 0, rng, chains, results);
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0L, allocated);
        }
    }
}
