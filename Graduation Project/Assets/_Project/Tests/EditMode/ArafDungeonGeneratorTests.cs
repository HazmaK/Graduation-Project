using System;
using System.Collections.Generic;
using NUnit.Framework;
using RetroFPS.Run;
using RetroFPS.Run.Labyrinth;
using UnityEngine;
using static RetroFPS.Run.Labyrinth.LabyrinthDir;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Scene-independent checks for the modular dungeon and its island links.</summary>
    public sealed class ArafDungeonGeneratorTests
    {
        private static ModuleSpec Module(string id, DungeonModuleKind kind, int width, int length,
            params LabyrinthDir[] dirs)
        {
            var sockets = new SocketSpec[dirs.Length];
            for (int i = 0; i < dirs.Length; i++)
            {
                LabyrinthDir dir = dirs[i];
                Vector3 point = dir == North ? Vector3.forward * (length / 2f) :
                    dir == South ? Vector3.back * (length / 2f) :
                    dir == East ? Vector3.right * (width / 2f) : Vector3.left * (width / 2f);
                sockets[i] = new SocketSpec(point, dir, kind == DungeonModuleKind.Hub && dir != South
                    ? DungeonSocketRole.IslandMouth : DungeonSocketRole.Internal);
            }
            return new ModuleSpec(id, kind, new Bounds(Vector3.up * 2.5f, new Vector3(width, 5, length)), sockets);
        }

        private static DungeonModuleSet Catalog()
        {
            const DungeonModuleKind corridor = DungeonModuleKind.Corridor;
            return new DungeonModuleSet(
                Module("hub", DungeonModuleKind.Hub, 12, 12, South, North, East, West),
                new[]
                {
                    Module("short", corridor, 6, 6, North, South),
                    Module("long", corridor, 6, 12, North, South),
                    Module("short_windowed", corridor, 6, 6, North, South),
                    Module("long_windowed", corridor, 6, 12, North, South),
                    Module("turn", corridor, 6, 6, North, East),
                    Module("tee", corridor, 6, 6, North, East, West),
                    Module("cross", corridor, 6, 6, North, East, South, West)
                },
                new[] { Module("calm", DungeonModuleKind.CalmRoom, 12, 12, South) },
                new[] { Module("optional", DungeonModuleKind.OptionalArena, 18, 18, South) },
                new[] { Module("seal", DungeonModuleKind.SealArena, 24, 24, South) });
        }

        private static ArafDungeonWorldLayout Generate(int seed) =>
            ArafDungeonGenerator.Generate(new ArafDungeonSettings(), Catalog(), RunRandom.Derive(seed, RunStream.ArafLayout));

        private static void Identical(Vector3 a, Vector3 b)
        {
            for (int i = 0; i < 3; i++)
                Assert.AreEqual(BitConverter.SingleToInt32Bits(a[i]), BitConverter.SingleToInt32Bits(b[i]));
        }

        /// <summary>Checks exact replay using independent catalogs and streams.</summary>
        [Test]
        public void SameSeedReplaysGeometry()
        {
            ArafDungeonWorldLayout a = Generate(1729);
            ArafDungeonWorldLayout b = Generate(1729);
            Assert.AreEqual(a.SectionCount, b.SectionCount);
            Assert.AreEqual(a.ChainCount, b.ChainCount);
            for (int i = 0; i < a.SectionCount; i++)
            {
                DungeonSectionLayout x = a.GetSection(i), y = b.GetSection(i);
                Identical(x.Origin, y.Origin);
                Assert.AreEqual(x.ModuleCount, y.ModuleCount);
                for (int j = 0; j < x.ModuleCount; j++)
                {
                    PlacedModule m = x.GetModule(j), n = y.GetModule(j);
                    Assert.AreEqual(m.Spec.Id, n.Spec.Id);
                    Assert.AreEqual(m.RotationSteps, n.RotationSteps);
                    Assert.AreEqual(m.ParentIndex, n.ParentIndex);
                    Identical(m.LocalPosition, n.LocalPosition);
                }
            }
            for (int i = 0; i < a.ChainCount; i++)
            {
                ArafIslandChain x = a.GetChain(i), y = b.GetChain(i);
                Identical(x.Start, y.Start);
                Identical(x.End, y.End);
                Assert.AreEqual(x.PlatformCount, y.PlatformCount);
                for (int p = 0; p < x.PlatformCount; p++)
                {
                    Identical(x.GetPlatform(p).Center, y.GetPlatform(p).Center);
                    Assert.AreEqual(x.GetPlatform(p).Size, y.GetPlatform(p).Size);
                }
            }
        }

        /// <summary>Checks every module, edge, jump and pair of footprints across fifty seeds.</summary>
        [Test]
        public void FiftySeedsProduceValidWorlds()
        {
            var settings = new ArafDungeonSettings();
            for (int seed = 0; seed < 50; seed++)
            {
                ArafDungeonWorldLayout world = Generate(seed);
                Assert.AreEqual(4, world.SectionCount);
                Assert.AreEqual(3, world.ChainCount);
                var footprints = new List<Bounds>();
                for (int i = 0; i < world.SectionCount; i++)
                    CheckSection(world.GetSection(i), settings, footprints, seed);
                for (int i = 0; i < world.ChainCount; i++)
                    CheckChain(world, i, settings, footprints);
                for (int i = 0; i < footprints.Count; i++)
                for (int j = 0; j < i; j++)
                {
                    Bounds a = footprints[i], b = footprints[j];
                    float x = Math.Min(a.max.x, b.max.x) - Math.Max(a.min.x, b.min.x);
                    float z = Math.Min(a.max.z, b.max.z) - Math.Max(a.min.z, b.min.z);
                    if (Math.Min(x, z) > 0.0001f) Assert.Fail($"Seed {seed}, footprints {i} and {j} overlap.");
                }
            }
        }

        private static void CheckSection(DungeonSectionLayout section, ArafDungeonSettings s,
            List<Bounds> footprints, int seed)
        {
            int directed = 0, seals = 0, calm = 0, optional = 0, rooms = 0;
            for (int i = 0; i < section.ModuleCount; i++)
            {
                PlacedModule m = section.GetModule(i);
                Bounds bounds = m.SectionBounds;
                bounds.center += section.Origin;
                footprints.Add(bounds);
                Assert.AreEqual(i, m.Index);
                if (i == 0)
                {
                    Assert.AreEqual(-1, m.ParentIndex);
                    Assert.AreEqual(0, m.Depth);
                }
                else
                {
                    Assert.That(m.ParentIndex, Is.InRange(0, i - 1));
                    Assert.AreEqual(section.GetModule(m.ParentIndex).Depth + 1, m.Depth);
                }
                int parents = 0;
                for (int j = 0; j < m.SocketCount; j++)
                {
                    SocketConnection edge = m.GetConnection(j);
                    Assert.AreEqual(j, edge.SocketIndex);
                    if (!edge.IsConnected) continue;
                    directed++;
                    if (edge.TargetModuleIndex == m.ParentIndex) parents++;
                    PlacedModule n = section.GetModule(edge.TargetModuleIndex);
                    int k = edge.TargetSocketIndex;
                    Assert.AreEqual(i, n.GetConnection(k).TargetModuleIndex);
                    Assert.AreEqual(j, n.GetConnection(k).TargetSocketIndex);
                    Assert.AreEqual(DungeonSocketRole.Internal, m.Spec.GetSocket(j).Role);
                    Assert.AreEqual(((int)m.GetSocketWorldDir(j) + 2) & 3, (int)n.GetSocketWorldDir(k));
                    Identical(m.GetSocketLocalPosition(j), n.GetSocketLocalPosition(k));
                }
                Assert.AreEqual(i == 0 ? 0 : 1, parents);
                switch (m.Spec.Kind)
                {
                    case DungeonModuleKind.CalmRoom: calm++; break;
                    case DungeonModuleKind.OptionalArena: optional++; break;
                    case DungeonModuleKind.SealArena:
                        seals++;
                        Assert.AreEqual(i, section.SealRoomModuleIndex);
                        Assert.GreaterOrEqual(m.Depth, s.MinSealDepth, $"Seed {seed}");
                        break;
                    default: continue;
                }
                Assert.AreEqual(i, section.GetRoomModuleIndex(rooms++));
            }
            Assert.AreEqual(2 * (section.ModuleCount - 1), directed);
            Assert.AreEqual(rooms, section.RoomCount);
            Assert.AreEqual(section.IsHub ? 0 : 1, seals);
            Assert.AreEqual(section.IsHub ? s.HubCalmRooms : s.WingCalmRooms, calm, $"Seed {seed}");
            Assert.AreEqual(section.IsHub ? 0 : s.WingOptionalArenas, optional);
            if (section.IsHub)
            {
                Assert.AreEqual(-1, section.SealRoomModuleIndex);
                for (int m = 1; m < section.ModuleCount; m++)
                    Assert.LessOrEqual(section.GetModule(m).SectionBounds.max.z, -6f + s.OverlapTolerance + 0.0001f);
            }
        }

        private static void CheckChain(ArafDungeonWorldLayout world, int i, ArafDungeonSettings s,
            List<Bounds> footprints)
        {
            ArafIslandChain chain = world.GetChain(i);
            Assert.AreEqual(i + 1, chain.WingSection);
            DungeonSectionLayout wing = world.GetSection(i + 1);
            PlacedModule hub = world.Hub.GetModule(0), root = wing.GetModule(0);
            int mouth = wing.EntranceMouthSocketIndex;
            Assert.IsFalse(root.IsSocketConnected(mouth));
            Assert.AreEqual(DungeonSocketRole.IslandMouth, hub.Spec.GetSocket(chain.HubMouth).Role);
            Identical(chain.Start, hub.GetSocketLocalPosition(chain.HubMouth));
            Identical(chain.End, wing.Origin + root.GetSocketLocalPosition(mouth));
            Assert.AreEqual(s.GetWingHeightOffset(i), chain.End.y);
            LabyrinthDir dir = hub.GetSocketWorldDir(chain.HubMouth);
            Assert.AreEqual(((int)dir + 2) & 3, (int)root.GetSocketWorldDir(mouth));
            Vector3 axis = dir == North ? Vector3.forward : dir == East ? Vector3.right : Vector3.left;
            Vector3 previous = chain.Start;
            float radius = 0f;
            Assert.That(chain.PlatformCount, Is.InRange(s.PlatformsMin, s.PlatformsMax));
            for (int p = 0; p <= chain.PlatformCount; p++)
            {
                bool end = p == chain.PlatformCount;
                Vector3 point = end ? chain.End : chain.GetPlatform(p).Center;
                float size = end ? 0f : chain.GetPlatform(p).Size;
                if (!end) footprints.Add(new Bounds(point, new Vector3(size, 0f, size)));
                float gap = Vector3.Dot(point - previous, axis) - radius - size * 0.5f;
                Assert.That(gap, Is.InRange(s.GapMin - 0.0001f, s.GapMax + 0.0001f));
                Assert.LessOrEqual(Math.Abs(point.y - previous.y), s.MaxRisePerHop + 0.0001f);
                previous = point;
                radius = size * 0.5f;
            }
            for (int m = 0; m < wing.ModuleCount; m++)
            {
                Bounds b = wing.GetModule(m).SectionBounds;
                float minAlongAxis = Mathf.Min(Vector3.Dot(b.min, axis), Vector3.Dot(b.max, axis));
                Assert.GreaterOrEqual(minAlongAxis, -s.OverlapTolerance - 0.0001f);
            }
        }

        /// <summary>Checks inclusive parent paths and measures only warmed-up traversal.</summary>
        [Test]
        public void ReturnPathUsesOnlyCallerStorage()
        {
            ArafDungeonWorldLayout world = Generate(42);
            for (int i = 1; i < world.SectionCount; i++)
            {
                DungeonSectionLayout wing = world.GetSection(i);
                int seal = wing.SealRoomModuleIndex;
                var buffer = new int[wing.ModuleCount];
                int length = wing.BuildReturnPath(seal, buffer);
                Assert.AreEqual(wing.GetModule(seal).Depth + 1, length);
                Assert.AreEqual(seal, buffer[0]);
                Assert.AreEqual(0, buffer[length - 1]);
                for (int j = 1; j < length; j++)
                {
                    Assert.AreEqual(wing.GetModule(buffer[j - 1]).ParentIndex, buffer[j]);
                    Assert.AreEqual(length - j - 1, wing.GetModule(buffer[j]).Depth);
                }
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int j = 0; j < 1000; j++) wing.BuildReturnPath(seal, buffer);
                long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                Assert.AreEqual(0L, allocated);
            }
        }
    }
}
