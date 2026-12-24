using NUnit.Framework;
using RetroFPS.Combat;
using RetroFPS.Run.Cards;
using UnityEngine;
using K = RetroFPS.Run.Tower.TowerModuleKind;
using R = RetroFPS.Run.Tower.TowerSocketRole;

namespace RetroFPS.Run.Tower.Tests
{
    /// <summary>Exercises generated Tower hierarchies using in-memory module templates.</summary>
    [TestFixture]
    public sealed class TowerDirectorTests
    {
        private GameObject _root;
        private TowerDirector _director;
        private TowerModuleCatalog _catalog;
        private CardCatalog _cards;

        /// <summary>Creates a straight spine with one mandatory east-facing branch.</summary>
        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Tower test");
            _director = _root.AddComponent<TowerDirector>();
            _catalog = ScriptableObject.CreateInstance<TowerModuleCatalog>();
            _cards = ScriptableObject.CreateInstance<CardCatalog>();

            TowerModule entrance = Room(K.Entrance);
            entrance.ConfigureAnchors(Child(entrance.transform, "Spawn"), Child(entrance.transform, "Kefaret"), null, null);
            TowerModule arena = Room(K.Arena);
            Socket(arena, R.SideBranch, Vector3.right);
            Child(arena.transform, "Encounter").gameObject.AddComponent<WaveSpawnDirector>();
            arena.ConfigureAnchors(null, null, null, Child(arena.transform, "Cards"));
            TowerModule shrine = Room(K.SideShrine);
            shrine.ConfigureAnchors(null, null, Child(shrine.transform, "Purification"), null);
            _catalog.ConfigurePools(new[] { entrance }, null, null, new[] { arena }, new[] { shrine },
                null, null, null, new[] { Room(K.BossArena) }, null);

            var settings = TowerGeneratorSettings.CreateDefault();
            settings.Configure(arenaCount: 1, minSideRooms: 1, maxSideRooms: 1, minClimbTransitions: 0);
            _director.Configure(_catalog, settings, cardCatalog: _cards,
                cardAltarPrefab: Child(_root.transform, "CardAltar").gameObject.AddComponent<ArafCardAltar>(),
                kefaretAltarPrefab: Child(_root.transform, "KefaretAltar").gameObject,
                purificationShrinePrefab: Child(_root.transform, "PurificationShrine").gameObject,
                spawnKefaretAltarEveryFloor: false, buildOnStart: false, logGeneration: false);
        }

        /// <summary>Releases all templates, instances and temporary assets.</summary>
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_cards);
        }

        private static Transform Child(Transform parent, string name)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = new Vector3(1f, 0f, 2f);
            child.localRotation = Quaternion.Euler(0f, 30f, 0f);
            return child;
        }

        private TowerModule Room(K kind)
        {
            var room = Child(_root.transform, kind.ToString()).gameObject.AddComponent<TowerModule>();
            room.ConfigureMetadata(kind.ToString(), kind, new Bounds(Vector3.up * 2f, new Vector3(8, 4, 8)));
            if (kind != K.Entrance) Socket(room, R.Entry, Vector3.back);
            if (kind == K.Entrance || kind == K.Arena) Socket(room, R.MainExit, Vector3.forward);
            return room;
        }

        private static void Socket(TowerModule room, R role, Vector3 direction)
        {
            Transform socket = Child(room.transform, role.ToString());
            socket.localPosition = direction * 4f;
            socket.localRotation = Quaternion.LookRotation(direction);
            socket.gameObject.AddComponent<TowerDoorSocket>().Configure(role);
            room.RefreshSocketsFromChildren();
        }

        private TowerModule Instance(K kind)
        {
            foreach (TowerModule room in _director.GeneratedRoot.GetComponentsInChildren<TowerModule>(true))
                if (room.Kind == kind) return room;
            Assert.Fail($"Missing generated {kind}");
            return null;
        }

        /// <summary>Every module matches its layout slot, including the rotated branch.</summary>
        [Test]
        public void BuildsLayoutAtWorldPoses()
        {
            TowerFloorLayout observed = null;
            _director.OnFloorBuilt += layout => observed = layout;
            Assert.IsTrue(_director.BuildFloor(42, 0));
            Assert.AreSame(_director.CurrentLayout, observed);
            Assert.AreEqual(observed.Modules.Length, _director.GeneratedRoot.childCount);
            foreach (TowerPlacedModule placed in observed.Modules)
            {
                Transform instance = _director.GeneratedRoot.GetChild(placed.Index);
                Assert.AreEqual(placed.Spec.Kind, instance.GetComponent<TowerModule>().Kind);
                Assert.Less(Vector3.Distance(placed.WorldPosition, instance.position), 0.001f);
                Assert.Less(Quaternion.Angle(Quaternion.Euler(0, placed.QuarterTurns * 90, 0), instance.rotation), 0.05f);
            }
        }

        /// <summary>Arrival uses the cloned entrance anchor.</summary>
        [Test]
        public void ResolvesEntranceSpawn()
        {
            Assert.IsTrue(_director.BuildFloor(42, 0));
            Assert.AreSame(Instance(K.Entrance).PlayerSpawnAnchor, _director.CurrentPlayerSpawn);
            Assert.AreNotSame(_catalog.Entrances[0].PlayerSpawnAnchor, _director.CurrentPlayerSpawn);
        }

        private static void AssertSpawnedAt(Transform anchor, string name)
        {
            Assert.AreEqual(1, anchor.childCount);
            Transform instance = anchor.GetChild(0);
            Assert.AreEqual(name + "(Clone)", instance.name);
            Assert.Less(Vector3.Distance(anchor.position, instance.position), 0.001f);
            Assert.Less(Quaternion.Angle(anchor.rotation, instance.rotation), 0.05f);
        }

        /// <summary>Kefaret appears only on the first floor by default.</summary>
        [Test]
        public void RestrictsKefaretToFirstFloor()
        {
            Assert.IsTrue(_director.BuildFloor(42, 0));
            AssertSpawnedAt(Instance(K.Entrance).KefaretAltarAnchor, "KefaretAltar");
            Assert.IsTrue(_director.BuildFloor(42, 1));
            Assert.AreEqual(0, Instance(K.Entrance).KefaretAltarAnchor.childCount);
        }

        /// <summary>The required side room hosts the purification shrine.</summary>
        [Test]
        public void PlacesPurificationShrine()
        {
            Assert.IsTrue(_director.BuildFloor(42, 0));
            AssertSpawnedAt(Instance(K.SideShrine).PurificationShrineAnchor, "PurificationShrine");
        }

        /// <summary>Rebuilding destroys all previous descendants while retaining the root.</summary>
        [Test]
        public void ReplacesPreviousFloor()
        {
            Assert.IsTrue(_director.BuildFloor(42, 0));
            Transform root = _director.GeneratedRoot;
            Transform[] old = root.GetComponentsInChildren<Transform>(true);
            Assert.IsTrue(_director.BuildFloor(42, 1));
            Assert.AreSame(root, _director.GeneratedRoot);
            foreach (Transform child in old)
                if (!ReferenceEquals(child, root)) Assert.IsTrue(child == null);
            Assert.AreEqual(1, _director.CurrentFloorIndex);
            Assert.AreEqual(_director.CurrentLayout.Modules.Length, root.childCount);
        }

        /// <summary>The generated arena owns one reward spawner bound to its card anchor.</summary>
        [Test]
        public void ConfiguresArenaCardSpawner()
        {
            Assert.IsTrue(_director.BuildFloor(42, 0));
            TowerModule arena = Instance(K.Arena);
            var spawners = arena.GetComponentsInChildren<TowerRoomCardAltarSpawner>(true);
            Assert.AreEqual(1, spawners.Length);
            Assert.AreSame(arena.CardAltarAnchor, spawners[0].SpawnAnchor);
        }
    }
}
