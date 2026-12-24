using NUnit.Framework;
using RetroFPS.Combat;
using UnityEngine;
using K = RetroFPS.Run.Tower.TowerModuleKind;
using R = RetroFPS.Run.Tower.TowerSocketRole;

namespace RetroFPS.Run.Tower.Tests
{
    /// <summary>Checks seeded Tower progression and traversal authoring.</summary>
    [TestFixture]
    public sealed class TowerGameplayUpgradesTests
    {
        /// <summary>Checks floor growth, lighting transitions and late-game caps.</summary>
        [Test]
        public void FloorsEscalateWithinCaps()
        {
            var previous = TowerFloorEscalation.GetProfile(0);
            Assert.AreEqual(3, previous.ArenaCount);
            Assert.AreEqual(0.35f, previous.ModifierChance);
            foreach (int index in new[] { 1, 2, 5 })
            {
                var current = TowerFloorEscalation.GetProfile(index);
                Assert.AreEqual(index == 1 ? 4 : 5, current.ArenaCount);
                Assert.AreEqual(index == 1 ? 0.65f : 0.85f, current.ModifierChance);
                Assert.That(current.EnemyDamageMultiplier, Is.InRange(previous.EnemyDamageMultiplier, 1.6f));
                Assert.That(current.EnemySpeedMultiplier, Is.InRange(previous.EnemySpeedMultiplier, 1.25f));
                Assert.That(current.EnemyHealthMultiplier, Is.InRange(previous.EnemyHealthMultiplier, 1.85f));
                if (index <= 2)
                {
                    Assert.AreNotEqual(previous.FogColor, current.FogColor);
                    Assert.AreNotEqual(previous.AmbientColor, current.AmbientColor);
                }
                previous = current;
            }
            Assert.AreEqual(1.6f, previous.EnemyDamageMultiplier, 0.0001f);
            Assert.AreEqual(1.25f, previous.EnemySpeedMultiplier);
            Assert.AreEqual(1.85f, previous.EnemyHealthMultiplier);
        }

        /// <summary>Every rule has display text and valid stats, with exact probability endpoints.</summary>
        [Test]
        public void ModifierRulesAndProbabilityEndpoints()
        {
            var rng = new RunRandom(42);
            for (int i = 1; i <= 3; i++)
            {
                var spec = TowerRoomModifierCatalog.GetSpec((TowerRoomModifierKind)i);
                Assert.AreEqual(i, (int)spec.Kind);
                Assert.IsNotEmpty(spec.Title);
                Assert.IsNotEmpty(spec.Subtitle);
                Assert.Greater(spec.DamageMultiplier, 0f);
                Assert.Greater(spec.SpeedMultiplier, 0f);
                Assert.Greater(spec.HealthMultiplier, 0f);
            }
            for (int i = 0; i < 64; i++)
            {
                Assert.AreEqual(TowerRoomModifierKind.None, TowerRoomModifierCatalog.RollModifier(rng, 0f));
                Assert.That((int)TowerRoomModifierCatalog.RollModifier(rng, 1f), Is.InRange(1, 3));
            }
        }

        private static GameObject Child(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child;
        }

        /// <summary>Reselection disables all competing geometry, including after wrapping.</summary>
        [Test]
        public void OnlyOneInteriorIsActive()
        {
            var room = new GameObject("Room");
            try
            {
                var variant = room.AddComponent<TowerInteriorVariant>();
                var roots = new[] { Child(room.transform, "A"), Child(room.transform, "B"), Child(room.transform, "C") };
                variant.Configure(roots);
                foreach (int index in new[] { 1, 3, -1 })
                {
                    int selected = variant.SelectVariant(index);
                    Assert.AreEqual((index + 3) % 3, selected);
                    for (int i = 0; i < roots.Length; i++)
                        Assert.AreEqual(i == selected, roots[i].activeSelf);
                }
            }
            finally { Object.DestroyImmediate(room); }
        }

        /// <summary>Anchors default to their own transform and require no Will.</summary>
        [Test]
        public void AnchorIsFreeByDefault()
        {
            var ring = new GameObject("Ring");
            try
            {
                IHookAnchor anchor = ring.AddComponent<TowerHookAnchor>();
                Assert.IsFalse(anchor.ConsumesWill);
                Assert.AreSame(ring.transform, anchor.HookPoint);
            }
            finally { Object.DestroyImmediate(ring); }
        }

        private static TowerModule Room(Transform root, K kind)
        {
            var room = Child(root, kind.ToString()).AddComponent<TowerModule>();
            room.ConfigureMetadata(kind.ToString(), kind, new Bounds(Vector3.up * 2f, new Vector3(8, 4, 8)));
            if (kind != K.Entrance) Socket(R.Entry, Vector3.back);
            if (kind != K.BossArena) Socket(R.MainExit, Vector3.forward);
            room.RefreshSocketsFromChildren();
            room.gameObject.AddComponent<TowerInteriorVariant>().Configure(new[]
                { Child(room.transform, "A"), Child(room.transform, "B") });
            return room;

            void Socket(R role, Vector3 direction)
            {
                var socket = Child(room.transform, role.ToString());
                socket.transform.localPosition = direction * 4f;
                socket.transform.localRotation = Quaternion.LookRotation(direction);
                socket.AddComponent<TowerDoorSocket>().Configure(role);
            }
        }

        /// <summary>Rebuilding the second floor preserves choices and the original settings.</summary>
        [Test]
        public void DirectorSelectsSeededInteriorsAndWiresEscalatedArenas()
        {
            var root = new GameObject("Tower");
            var catalog = ScriptableObject.CreateInstance<TowerModuleCatalog>();
            Color fog = RenderSettings.fogColor, ambient = RenderSettings.ambientLight;
            float start = RenderSettings.fogStartDistance, end = RenderSettings.fogEndDistance;
            try
            {
                var arena = Room(root.transform, K.Arena);
                arena.gameObject.AddComponent<WaveSpawnDirector>();
                catalog.ConfigurePools(new[] { Room(root.transform, K.Entrance) }, null, null,
                    new[] { arena }, null, null, null, null, new[] { Room(root.transform, K.BossArena) }, null);
                var settings = TowerGeneratorSettings.CreateDefault();
                settings.Configure(arenaCount: 1, minSideRooms: 0, maxSideRooms: 0, minClimbTransitions: 0);
                var director = root.AddComponent<TowerDirector>();
                director.Configure(catalog, settings, buildOnStart: false, logGeneration: false);
                var first = Build();
                CollectionAssert.AreEqual(first, Build());
                Assert.AreEqual(1, settings.ArenaCount);

                int[] Build()
                {
                    Assert.IsTrue(director.BuildFloor(42, 1));
                    var rooms = director.GeneratedRoot.GetComponentsInChildren<TowerModule>();
                    Assert.AreEqual(4, rooms.Length);
                    var choices = new int[rooms.Length];
                    int arenas = 0;
                    for (int i = 0; i < rooms.Length; i++)
                    {
                        choices[i] = rooms[i].GetComponent<TowerInteriorVariant>().ActiveVariantIndex;
                        Assert.That(choices[i], Is.InRange(0, 1));
                        if (rooms[i].Kind != K.Arena) continue;
                        arenas++;
                        Assert.IsNotNull(rooms[i].GetComponent<TowerRoomModifierController>());
                    }
                    Assert.AreEqual(2, arenas);
                    return choices;
                }
            }
            finally
            {
                RenderSettings.fogColor = fog;
                RenderSettings.ambientLight = ambient;
                RenderSettings.fogStartDistance = start;
                RenderSettings.fogEndDistance = end;
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(catalog);
            }
        }
    }
}
