using System;
using RetroFPS.Combat;
using RetroFPS.Run.Labyrinth;
using RetroFPS.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace RetroFPS.Editor
{
    /// <summary>Authors editable modular dungeon placeholders without replacing existing prefabs by default.</summary>
    public static class ArafDungeonPrefabBuilder
    {
        private const string PrefabRoot = "Assets/_Project/Prefabs/Araf/Dungeon";
        private const string MeshRoot = PrefabRoot + "/Meshes";
        private const string CatalogPath = "Assets/_Project/Data/Araf/ArafModuleCatalog_Default.asset";
        private const string MaterialRoot = "Assets/_Project/Art/Materials/Araf";
        private const string ScenePath = "Assets/Scenes/Araf.unity";
        private const float Height = 5f;
        private const float WallThickness = 0.6f;
        private const float DoorWidth = 6f;

        [MenuItem("RetroFPS/Araf/Build Dungeon Prefabs (Missing Only)", false, 22)]
        private static void BuildMissing() => BuildAll(false);

        [MenuItem("RetroFPS/Araf/Rebuild Dungeon Prefabs (Overwrite Placeholders)", false, 23)]
        private static void Rebuild()
        {
            if (EditorUtility.DisplayDialog("Rebuild Dungeon Prefabs",
                "Replace all dungeon prefabs at the contract paths? Custom models and prefab edits will be overwritten.",
                "Rebuild", "Cancel"))
                BuildAll(true);
        }

        [MenuItem("RetroFPS/Araf/Wire Modular Dungeon To Araf Scene", false, 24)]
        private static void WireScene()
        {
            ArafModuleCatalog catalog = AssetDatabase.LoadAssetAtPath<ArafModuleCatalog>(CatalogPath);
            if (catalog == null)
                throw new InvalidOperationException("Build the dungeon prefabs and catalog first.");
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                throw new InvalidOperationException("Araf scene is missing: " + ScenePath);

            // Additive loading preserves the user's scene setup, including unsaved scenes and edits.
            Scene previous = SceneManager.GetActiveScene();
            Scene target = SceneManager.GetSceneByPath(ScenePath);
            bool opened = !target.IsValid() || !target.isLoaded;
            try
            {
                if (opened) target = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                ArafLabyrinthDirector director = null;
                foreach (GameObject root in target.GetRootGameObjects())
                {
                    ArafLabyrinthDirector[] candidates = root.GetComponentsInChildren<ArafLabyrinthDirector>(true);
                    foreach (ArafLabyrinthDirector candidate in candidates)
                    {
                        if (director != null)
                            throw new InvalidOperationException("Araf scene contains multiple labyrinth directors.");
                        director = candidate;
                    }
                }
                if (director == null)
                    throw new InvalidOperationException("Araf scene has no ArafLabyrinthDirector.");
                SerializedObject settings = new SerializedObject(director);
                SerializedProperty property = settings.FindProperty("moduleCatalog");
                if (property == null)
                    throw new InvalidOperationException("ArafLabyrinthDirector.moduleCatalog requires Package 4.");
                Undo.RecordObject(director, "Wire Modular Dungeon");
                property.objectReferenceValue = catalog;
                settings.ApplyModifiedProperties();
                PrefabUtility.RecordPrefabInstancePropertyModifications(director);
                EditorSceneManager.MarkSceneDirty(target);
                if (!EditorSceneManager.SaveScene(target))
                    throw new InvalidOperationException("Could not save " + ScenePath);
            }
            finally
            {
                if (previous.IsValid() && previous.isLoaded) SceneManager.SetActiveScene(previous);
                if (opened && target.IsValid() && target.isLoaded) EditorSceneManager.CloseScene(target, true);
            }
        }

        /// <summary>Creates missing assets, or explicitly regenerates the placeholder prefabs.</summary>
        public static void BuildAll(bool overwriteExisting)
        {
            ArafPlaceholderTextures.ApplyAll();
            Material wall = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "/Mat_Araf_Wall.mat");
            Material floor = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "/Mat_Araf_Floor.mat");
            Material ceiling = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "/Mat_Araf_Ceiling.mat");
            Material pillar = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "/Mat_Araf_Pillar.mat");
            Material stone = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "/Mat_Araf_DoorStone.mat");
            Material rune = MaterialAsset("Rune", new Color(0.9f, 0.08f, 0.06f), true);
            Material portal = MaterialAsset("Portal", new Color(0.9f, 0.08f, 0.08f), true);
            Material telegraph = MaterialAsset("Telegraph", new Color(1f, 0.04f, 0.02f), true);
            Material iron = WindowMaterialAsset(false);
            Material glass = WindowMaterialAsset(true);
            Scene preview = EditorSceneManager.NewPreviewScene();
            try
            {
                GameObject hub = BuildPrefab("Hub", "Dungeon_Hub", DungeonModuleKind.Hub, 12f, 12f, 1f,
                    "NEWS", overwriteExisting, preview, wall, floor, ceiling, pillar, stone, portal, telegraph, iron);
                GameObject[] corridors =
                {
                    BuildPrefab("Corridors", "Dungeon_Corridor_Short", DungeonModuleKind.Corridor, 6f, 6f, 1.2f,
                        "NS", overwriteExisting, preview, wall, floor, ceiling, pillar, stone, portal, telegraph, iron),
                    BuildPrefab("Corridors", "Dungeon_Corridor_Long", DungeonModuleKind.Corridor, 6f, 12f, 1f,
                        "NS", overwriteExisting, preview, wall, floor, ceiling, pillar, stone, portal, telegraph, iron),
                    BuildPrefab("Corridors", "Dungeon_Corridor_Short_Windowed", DungeonModuleKind.Corridor, 6f, 6f, 1.1f,
                        "NS", overwriteExisting, preview, wall, floor, ceiling, pillar, stone, portal, telegraph, iron, glass),
                    BuildPrefab("Corridors", "Dungeon_Corridor_Long_Windowed", DungeonModuleKind.Corridor, 6f, 12f, 1.1f,
                        "NS", overwriteExisting, preview, wall, floor, ceiling, pillar, stone, portal, telegraph, iron, glass),
                    BuildPrefab("Corridors", "Dungeon_Corridor_TurnL", DungeonModuleKind.Corridor, 6f, 6f, 1f,
                        "SE", overwriteExisting, preview, wall, floor, ceiling, pillar, stone, portal, telegraph, iron),
                    BuildPrefab("Corridors", "Dungeon_Corridor_JunctionT", DungeonModuleKind.Corridor, 6f, 6f, 1.2f,
                        "SEW", overwriteExisting, preview, wall, floor, ceiling, pillar, stone, portal, telegraph, iron),
                    BuildPrefab("Corridors", "Dungeon_Corridor_Cross", DungeonModuleKind.Corridor, 6f, 6f, 0.8f,
                        "NESW", overwriteExisting, preview, wall, floor, ceiling, pillar, stone, portal, telegraph, iron)
                };
                GameObject shrine = BuildPrefab("Rooms", "Dungeon_Room_Shrine", DungeonModuleKind.CalmRoom, 12f, 12f, 1f,
                    "S", overwriteExisting, preview, wall, floor, ceiling, pillar, stone, portal, telegraph, iron);
                GameObject ossuary = BuildPrefab("Rooms", "Dungeon_Room_Ossuary", DungeonModuleKind.CalmRoom, 12f, 12f, 1.5f,
                    "S", overwriteExisting, preview, wall, floor, ceiling, pillar, stone, portal, telegraph, iron);
                GameObject optional = BuildPrefab("Rooms", "Dungeon_Arena_Optional", DungeonModuleKind.OptionalArena, 18f, 18f, 1f,
                    "S", overwriteExisting, preview, wall, floor, ceiling, pillar, stone, portal, telegraph, iron);
                GameObject seal = BuildPrefab("Rooms", "Dungeon_Arena_Seal", DungeonModuleKind.SealArena, 24f, 24f, 1f,
                    "S", overwriteExisting, preview, wall, floor, ceiling, pillar, stone, portal, telegraph, iron);
                GameObject cap = BuildKit("Dungeon_Cap_Wall", overwriteExisting, preview, wall, rune);
                GameObject barrier = BuildKit("Dungeon_DoorBarrier", overwriteExisting, preview, stone, rune);
                GameObject island = BuildKit("Dungeon_IslandPlatform", overwriteExisting, preview, stone, rune);

                EnsureFolder("Assets/_Project/Data/Araf");
                ArafModuleCatalog catalog = AssetDatabase.LoadAssetAtPath<ArafModuleCatalog>(CatalogPath);
                if (catalog == null)
                {
                    catalog = ScriptableObject.CreateInstance<ArafModuleCatalog>();
                    AssetDatabase.CreateAsset(catalog, CatalogPath);
                }
                SerializedObject settings = new SerializedObject(catalog);
                settings.FindProperty("hubModule").objectReferenceValue = Module(hub);
                SetReferences(settings.FindProperty("corridors"), Array.ConvertAll(corridors, Module));
                SetReferences(settings.FindProperty("calmRooms"), new Object[] { Module(shrine), Module(ossuary) });
                SetReferences(settings.FindProperty("optionalArenas"), new Object[] { Module(optional) });
                SetReferences(settings.FindProperty("sealArenas"), new Object[] { Module(seal) });
                settings.FindProperty("capWallPrefab").objectReferenceValue = cap;
                settings.FindProperty("doorBarrierPrefab").objectReferenceValue = barrier;
                settings.FindProperty("islandPlatformPrefab").objectReferenceValue = island;
                settings.ApplyModifiedPropertiesWithoutUndo();
                ArafDungeonExteriorBuilder.BuildAndWire(catalog, wall, pillar, stone, overwriteExisting);
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssetIfDirty(catalog);
            }
            finally { EditorSceneManager.ClosePreviewScene(preview); }
            Debug.Log("[ArafDungeonPrefabBuilder] Dungeon prefabs and catalog ready.");
        }

        private static ArafDungeonModule Module(GameObject prefab)
        {
            if (!prefab.TryGetComponent(out ArafDungeonModule module))
                throw new InvalidOperationException("Existing prefab requires ArafDungeonModule: " + AssetDatabase.GetAssetPath(prefab));
            return module;
        }

        private static GameObject BuildPrefab(string folder, string id, DungeonModuleKind kind,
            float width, float depth, float weight, string directions, bool overwrite, Scene preview,
            Material wall, Material floor, Material ceiling, Material pillar, Material stone, Material portal, Material telegraph,
            Material iron, Material windowGlass = null)
        {
            string path = PrefabRoot + "/" + folder + "/" + id + ".prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!overwrite && existing != null) return existing;
            GameObject root = new GameObject(id);
            SceneManager.MoveGameObjectToScene(root, preview);
            try
            {
                ArafDungeonModule module = root.AddComponent<ArafDungeonModule>();
                Transform visual = Child(root.transform, "Visual");
                Transform sockets = Child(root.transform, "Sockets");
                Transform anchors = Child(root.transform, "Anchors");
                Cube(visual, "Floor", new Vector3(0f, -0.3f, 0f), new Vector3(width, 0.6f, depth), floor, true, 4.5f);
                Cube(visual, "Ceiling", new Vector3(0f, 5.3f, 0f), new Vector3(width, 0.6f, depth), ceiling, true, 3f);
                BuildCornerPillars(visual, width, depth, pillar);
                foreach (char dir in "NESW")
                {
                    if (windowGlass != null && (dir == 'E' || dir == 'W'))
                        BuildWindowedWall(visual, dir, width, depth, wall, pillar, iron, windowGlass);
                    else
                        BuildWall(visual, dir, width, depth, directions, wall, pillar);
                }
                new Architecture(visual, pillar, stone, iron).Build(id, kind, width, depth, directions, windowGlass != null);
                BuildLighting(visual, id, width, depth, directions);
                ArafDoorSocket[] socketRefs = new ArafDoorSocket[directions.Length];
                for (int i = 0; i < directions.Length; i++)
                {
                    char dir = directions[i];
                    Transform socket = Child(sockets, "Socket_" + dir);
                    socket.localPosition = Direction(dir) * (dir == 'N' || dir == 'S' ? depth : width) * 0.5f;
                    socket.localRotation = Quaternion.LookRotation(Direction(dir));
                    socketRefs[i] = socket.gameObject.AddComponent<ArafDoorSocket>();
                    SerializedObject socketSettings = new SerializedObject(socketRefs[i]);
                    socketSettings.FindProperty("role").enumValueIndex = (int)(kind == DungeonModuleKind.Hub && dir != 'S'
                        ? DungeonSocketRole.IslandMouth : DungeonSocketRole.Internal);
                    socketSettings.ApplyModifiedPropertiesWithoutUndo();
                }
                Transform[] patrol = Array.Empty<Transform>();
                Transform portalAnchor = null;
                Transform altar = null;
                Transform lightPillar = null;
                if (kind == DungeonModuleKind.Hub) portalAnchor = Child(anchors, "PortalAnchor");
                if (kind == DungeonModuleKind.Corridor)
                {
                    patrol = new Transform[depth > 6f ? 2 : 1];
                    for (int i = 0; i < patrol.Length; i++)
                    {
                        patrol[i] = Child(anchors, "PatrolPoint_" + i);
                        patrol[i].localPosition = patrol.Length == 1 ? Vector3.zero : new Vector3(0f, 0f, i == 0 ? -3f : 3f);
                    }
                }
                if (kind == DungeonModuleKind.CalmRoom || kind == DungeonModuleKind.OptionalArena || kind == DungeonModuleKind.SealArena)
                {
                    ArafRoom room = root.AddComponent<ArafRoom>();
                    SerializedObject roomSettings = new SerializedObject(room);
                    SetReferences(roomSettings.FindProperty("enemies"), Array.Empty<Object>());
                    roomSettings.FindProperty("portal").objectReferenceValue = null;
                    roomSettings.FindProperty("activationTrigger").objectReferenceValue = null;
                    roomSettings.FindProperty("shrineHealAmount").floatValue = 0f;
                    if (id == "Dungeon_Room_Shrine")
                    {
                        Cube(visual, "AltarBase", new Vector3(0f, 0.4f, 0f), new Vector3(1.8f, 0.8f, 1.8f), stone, true, 2f);
                        Cube(visual, "AltarCore", new Vector3(0f, 1.35f, 0f), new Vector3(0.85f, 1.1f, 0.85f), portal);
                        BoxCollider trigger = Trigger(anchors, "ActivationTrigger", new Vector3(0f, 2f, 0f), new Vector3(4f, 4f, 4f));
                        trigger.gameObject.AddComponent<ArafRoomTriggerRelay>().Bind(room);
                        roomSettings.FindProperty("activationTrigger").objectReferenceValue = trigger;
                        roomSettings.FindProperty("shrineHealAmount").floatValue = 50f;
                    }
                    if (id == "Dungeon_Room_Ossuary") BuildOssuary(visual, anchors, stone);
                    roomSettings.ApplyModifiedPropertiesWithoutUndo();
                    if (kind == DungeonModuleKind.OptionalArena || kind == DungeonModuleKind.SealArena)
                    {
                        altar = Child(anchors, "AltarAnchor");
                        ArafArena arena = BuildArena(root, anchors, altar, depth, kind == DungeonModuleKind.SealArena ? 8 : 6, telegraph);
                        if (kind == DungeonModuleKind.SealArena)
                        {
                            lightPillar = Child(anchors, "LightPillarAnchor");
                            lightPillar.localPosition = new Vector3(0f, 5.05f, 0f);
                            BuildSeal(root, visual, room, arena, altar, pillar, stone, portal);
                        }
                    }
                }
                ConfigureModule(module, kind, new Bounds(new Vector3(0f, 2.5f, 0f), new Vector3(width, Height, depth)),
                    weight, socketRefs, patrol, altar, lightPillar, portalAnchor);
                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        // Editor-only kit. Each wall faces local +Z into the room, with its origin on the inner face.
        private sealed class Architecture
        {
            private readonly Transform root;
            private readonly Material pillar;
            private readonly Material stone;
            private readonly Material iron;
            private static readonly int[] Sides = { -1, 1 };

            internal Architecture(Transform visual, Material pillar, Material stone, Material iron)
            {
                root = Child(visual, "Architecture");
                this.pillar = pillar;
                this.stone = stone;
                this.iron = iron;
            }

            private static Transform Group(Transform parent, string name, float x, float z, float yaw = 0f)
            {
                Transform group = Child(parent, name);
                group.localPosition = new Vector3(x, 0f, z);
                group.localRotation = Quaternion.Euler(0f, yaw, 0f);
                return group;
            }

            private Transform Detail(Transform parent, string name, float x, float y, float z,
                float width, float height, float depth, Material material = null)
            {
                return Cube(parent, name, new Vector3(x, y, z), new Vector3(width, height, depth),
                    material ?? pillar, false, material == stone ? 2f : 1f).transform;
            }

            internal void Build(string id, DungeonModuleKind kind, float width, float depth, string openings, bool windowed)
            {
                float halfX = width * 0.5f - WallThickness;
                float halfZ = depth * 0.5f - WallThickness;
                foreach (char dir in "NESW")
                {
                    bool end = dir == 'N' || dir == 'S';
                    Transform face = Child(root, "Interior_" + dir);
                    face.localPosition = Direction(dir) * (end ? halfZ : halfX);
                    face.localRotation = Quaternion.LookRotation(-Direction(dir));
                    float half = end ? halfX : halfZ;
                    if (openings.IndexOf(dir) >= 0)
                    {
                        Door(face, half);
                        continue;
                    }
                    Trim(face, 0f, half * 2f);
                    if (kind == DungeonModuleKind.CalmRoom)
                    {
                        bool vault = id == "Dungeon_Room_Ossuary";
                        foreach (int side in Sides)
                            Niche(face, side * 2.65f, vault);
                    }
                    if (kind == DungeonModuleKind.SealArena)
                    {
                        float spacing = end ? 7.4f : 5.5f;
                        for (int i = -1; i <= 1; i++)
                            Pier(face, i * spacing, end ? 0.84f : 0.5f, 0.52f, 4.2f);
                    }
                }

                switch (kind)
                {
                    case DungeonModuleKind.Corridor:
                        Corridor(halfX, halfZ, openings, windowed);
                        break;
                    case DungeonModuleKind.Hub:
                        Court(3.7f, 0.75f, 1.12f, 5f, 0.6f, false);
                        Border(5.4f, 0.08f, 0.26f, stone);
                        Border(4.88f, 0.045f, 0.09f, pillar);
                        break;
                    case DungeonModuleKind.CalmRoom:
                        if (id == "Dungeon_Room_Shrine")
                        {
                            Detail(root, "AltarStep", 0, 0.06f, 0, 4.4f, 0.12f, 4.4f, stone);
                            Detail(root, "AltarDais", 0, 0.18f, 0, 3.2f, 0.12f, 3.2f);
                            Court(2f, 0.42f, 0.64f, 4.5f, 0.7f, false);
                        }
                        else
                        {
                            foreach (int side in Sides)
                                Arch(root, 0, side * 2.5f, halfX * 2f, 5f, 0.65f);
                            Border(5.6f, 0.035f, 0.18f, stone);
                        }
                        break;
                    case DungeonModuleKind.OptionalArena:
                        Court(6.2f, 0.95f, 1.35f, 5f, 0.6f, true);
                        Border(14.4f, 0.01f, 0.2f, pillar);
                        Cover("Cover_L", -2.6f, -1.8f, 1.2f, 0.9f, 1.6f);
                        Cover("Cover_R", 2.6f, 1.8f, 1.2f, 0.9f, 1.6f);
                        Cover("Cover_C", 0, -2.8f, 1.4f, 0.8f, 0.8f);
                        break;
                    case DungeonModuleKind.SealArena:
                        Cathedral(halfX, halfZ);
                        break;
                }
            }

            private void Trim(Transform face, float x, float length)
            {
                Detail(face, "Plinth", x, 0.12f, 0.05f, length, 0.24f, 0.1f);
                Detail(face, "CorniceBed", x, 4.79f, 0.04f, length, 0.1f, 0.08f);
                Detail(face, "CorniceCrown", x, 4.92f, 0.07f, length, 0.16f, 0.14f);
            }

            private void Door(Transform face, float half)
            {
                const float clear = DoorWidth * 0.5f - WallThickness;
                float length = half - clear;
                // A six-metre module has no return beside the opening. Keep its entire moulding on the lintel.
                foreach (int side in Sides)
                {
                    if (length > 0f)
                    {
                        Trim(face, side * (clear + length * 0.5f), length);
                        Detail(face, "JambCorbel", side * (clear + 0.12f), 4.075f, 0.09f, 0.24f, 0.55f, 0.18f, stone);
                        Detail(face, "JambCap", side * (clear + 0.2f), 4.5f, 0.15f, 0.4f, 0.3f, 0.3f);
                    }
                    Detail(face, "Springer", side * 2.18f, 4.73f, 0.1f, 0.44f, 0.14f, 0.2f, stone);
                }
                Arch(face, 0, 0.16f, clear * 2f, 5f, 0.34f);
            }

            // Stepped haunches support two pitched voussoirs. The ridge key conceals the joint.
            private void Arch(Transform parent, float x, float z, float span, float top, float rise, float yaw = 0f)
            {
                Transform bay = Group(parent, "PointedArch", x, z, yaw);
                float run = span * 0.5f;
                float slope = rise * 0.52f;
                float thickness = rise * 0.32f;
                float pitch = Mathf.Atan2(slope, run);
                float length = Mathf.Sqrt(run * run + slope * slope) - thickness * Mathf.Tan(pitch);
                foreach (int side in Sides)
                {
                    Detail(bay, "Haunch", side * run * 0.88f, top - rise * 0.72f, 0,
                        run * 0.24f, rise * 0.56f, 0.28f);
                    Detail(bay, "RakingRib", side * run * 0.5f, top - rise * 0.46f, 0,
                        length, thickness, 0.24f, stone).localRotation =
                        Quaternion.Euler(0, 0, -side * pitch * Mathf.Rad2Deg);
                }
                Detail(bay, "Keystone", 0, top - rise * 0.25f, 0, 0.32f, rise * 0.5f, 0.32f);
            }

            private void Pier(Transform face, float x, float width, float depth, float height)
            {
                Detail(face, "Pilaster", x, height * 0.5f, depth * 0.5f, width, height, depth);
                Detail(face, "Impost", x, height + 0.12f, depth * 0.55f, width + 0.12f, 0.24f, depth * 1.1f, stone);
            }

            private void Corridor(float halfX, float halfZ, string openings, bool windowed)
            {
                if (openings != "NS")
                {
                    foreach (int side in Sides)
                        Detail(root, "GroinRib", 0, 4.875f, 0, 6.5f, 0.25f, 0.22f).localRotation =
                            Quaternion.Euler(0, side * 45f, 0);
                    Boss();
                    return;
                }
                bool longBay = halfZ > 3f;
                if (longBay || !windowed) Transverse(0f);
                if (longBay || windowed)
                {
                    float spacing = windowed ? halfZ - 0.3f : 3f;
                    Transverse(-spacing);
                    Transverse(spacing);
                }
                if (longBay)
                    Detail(root, "Spine", 0, 4.91f, 0, 0.18f, 0.18f, halfZ * 2f);
                else if (windowed) Boss();

                void Transverse(float z)
                {
                    Arch(root, 0, z, halfX * 2f, 5f, 0.45f);
                    foreach (int side in Sides)
                    {
                        Transform support = Group(root, "RibSupport", side * halfX, z, -side * 90f);
                        Detail(support, "Pilaster", 0, 2.3f, 0.13f, 0.28f, 4.6f, 0.26f);
                        Detail(support, "Corbel", 0, 4.1f, 0.18f, 0.32f, 0.4f, 0.36f, stone);
                        Detail(support, "Abacus", 0, 4.425f, 0.26f, 0.38f, 0.25f, 0.52f);
                    }
                }
            }

            private void Boss()
            {
                Detail(root, "Boss", 0, 4.85f, 0, 0.9f, 0.3f, 0.9f, stone);
                Detail(root, "Diamond", 0, 4.66f, 0, 0.56f, 0.08f, 0.56f).localRotation = Quaternion.Euler(0, 45, 0);
            }

            private void Niche(Transform face, float x, bool vault)
            {
                Transform bay = Group(face, vault ? "OssuaryShelves" : "ChapelNiche", x, 0);
                float half = vault ? 1.8f : 1.15f;
                foreach (int side in Sides) Pier(bay, side * half, 0.24f, 0.36f, 3.25f);
                Arch(bay, 0, 0.22f, half * 2f, 4.5f, 1.1f);
                Detail(bay, "NicheSill", 0, 0.5f, 0.225f, half * 2f + 0.3f, 0.18f, 0.45f, stone);
                if (!vault) return;
                Detail(bay, "Divider", 0, 1.96f, 0.18f, 0.16f, 2.74f, 0.36f);
                for (int i = 1; i <= 3; i++)
                    Detail(bay, "Shelf", 0, 0.5f + i * 0.94f, 0.225f, half * 2f, 0.12f, 0.45f, stone);
                for (int i = -4; i <= 4; i++)
                    if (i != 0) Detail(bay, "Grate", i * 0.36f, 1.94f, 0.39f, 0.05f, 2.78f, 0.05f, iron);
                Detail(bay, "Rail", 0, 1.91f, 0.41f, half * 2f, 0.065f, 0.06f, iron);
            }

            private void Border(float size, float height, float width, Material material)
            {
                foreach (int side in Sides)
                {
                    float offset = side * (size - width) * 0.5f;
                    Detail(root, "Border", 0, height * 0.5f, offset, size, height, width, material);
                    Detail(root, "Border", offset, height * 0.5f, 0, width, height, size - 2f * width, material);
                }
            }

            private void Column(float x, float z, float shaft, float foot, float top, float tier, bool solid)
            {
                Transform col = Group(root, solid ? "StructuralColumn" : "DecorativeColumn", x, z);
                float neck = (foot + shaft) * 0.5f;
                Detail(col, "Base", 0, tier * 0.3f, 0, foot, tier * 0.6f, foot, stone);
                Detail(col, "Torus", 0, tier * 0.8f, 0, neck, tier * 0.4f, neck);
                Cube(col, "Shaft", Vector3.up * (top * 0.5f), new Vector3(shaft, top - 2f * tier, shaft),
                    pillar, solid, 1f);
                Detail(col, "Neck", 0, top - tier * 0.8f, 0, neck, tier * 0.4f, neck);
                Detail(col, "Capital", 0, top - tier * 0.3f, 0, foot, tier * 0.6f, foot, stone);
            }

            private void Court(float radius, float shaft, float foot, float top, float rise, bool arena)
            {
                foreach (int i in Sides)
                {
                    Arch(root, 0, i * radius, radius * 2f, top, rise);
                    Arch(root, i * radius, 0, radius * 2f, top, rise, 90);
                    foreach (int j in Sides)
                    {
                        Column(i * radius, j * radius, shaft, foot, top, arena ? 0.45f : shaft * 0.5f, arena);
                        if (!arena) continue;
                        const float wall = 9f - WallThickness;
                        float mid = (radius + wall) * 0.5f;
                        Arch(root, i * mid, j * radius, wall - radius, top, rise);
                        Arch(root, i * radius, j * mid, wall - radius, top, rise, 90);
                    }
                }
            }

            private void Cover(string name, float x, float z, float width, float height, float depth)
            {
                // Inset the body so even the projecting lid stays within the original collision envelope.
                Transform block = Cube(root, name, new Vector3(x, height * 0.5f, z),
                    new Vector3(width - 0.12f, height - 0.28f, depth - 0.12f), stone, true, 2f).transform;
                block.GetComponent<BoxCollider>().size = new Vector3(width, height, depth);
                float edge = height * 0.5f - 0.07f;
                Detail(block, "Foot", 0, -edge, 0, width, 0.14f, depth);
                Detail(block, "Capstone", 0, edge, 0, width, 0.14f, depth);
                foreach (int i in Sides)
                    foreach (int j in Sides)
                        Detail(block, "IronBand", i * (width * 0.5f - 0.09f), 0, j * (depth * 0.5f - 0.09f),
                            0.14f, height - 0.28f, 0.14f, iron);
            }

            private void Cathedral(float halfX, float halfZ)
            {
                const float aisle = 7.4f;
                const float bay = 5.5f;
                const float ring = 1.65f;
                foreach (int side in Sides)
                {
                    Arch(root, 0, side * bay, aisle * 2f, 5f, 0.8f);
                    Arch(root, side * (aisle + ring) * 0.5f, 0, aisle - ring, 5f, 0.8f);
                    for (int i = -1; i <= 1; i++)
                    {
                        Column(side * aisle, i * bay, 1.1f, 1.6f, 5f, 0.5f, true);
                        Arch(root, side * (halfX + aisle) * 0.5f, i * bay, halfX - aisle, 5f, 0.8f);
                    }
                    foreach (int end in Sides)
                    {
                        Arch(root, side * aisle, end * bay * 0.5f, bay, 5f, 0.8f, 90);
                        Arch(root, side * aisle, end * (halfZ + bay) * 0.5f, halfZ - bay, 5f, 0.8f, 90);
                    }
                }

                Detail(root, "ApseStep", 0, 0.055f, 1.6f, 4.2f, 0.11f, 3.2f, stone);
                Detail(root, "ApseDais", 0, 0.165f, 1.6f, 3.4f, 0.11f, 2.5f);
                foreach (int side in Sides)
                    Column(side * 2.1f, 3.6f, 0.52f, 0.8f, 4.05f, 0.36f, false);
                Arch(root, 0, 3.6f, 4.2f, 4.95f, 1.2f);

                Transform oculus = Child(root, "Oculus");
                const int segments = 16;
                float chord = 2f * (ring + 0.16f) * Mathf.Tan(Mathf.PI / segments);
                for (int i = 0; i < segments; i++)
                {
                    Quaternion turn = Quaternion.Euler(0, i * (360f / segments), 0);
                    Vector3 pos = turn * Vector3.forward * ring;
                    bool key = i % 4 == 0;
                    Detail(oculus, key ? "Key" : "Voussoir", pos.x, 4.75f, pos.z, chord,
                        key ? 0.5f : 0.38f, key ? 0.42f : 0.32f, key ? pillar : stone).localRotation = turn;
                }
            }
        }

        private static void BuildLighting(Transform visual, string id, float width, float depth, string openings)
        {
            Transform lighting = Child(visual, "Lighting");
            Color torchFire = new Color(1f, 0.56f, 0.20f);
            Color softFill = new Color(0.65f, 0.60f, 0.78f);
            Color crimson = new Color(0.95f, 0.16f, 0.10f);
            Material bracket = MaterialAsset("TorchBracket", new Color(0.09f, 0.07f, 0.12f));
            Material flame = MaterialAsset("TorchFlame", torchFire, true);
            switch (id)
            {
                case "Dungeon_Corridor_Short":
                    Torch('E', 0f, 11f, 3.2f);
                    break;
                case "Dungeon_Corridor_Long":
                    Torch('W', -3f, 11f, 3.2f);
                    Torch('E', 3f, 11f, 3.2f);
                    break;
                case "Dungeon_Corridor_Short_Windowed":
                    Brazier("HangingBrazier", new Vector3(0f, 4.3f, 0f), torchFire, 12f, 3.5f, true);
                    break;
                case "Dungeon_Corridor_Long_Windowed":
                    Torch('E', 0f, 11f, 3.2f);
                    Torch('W', 0f, 11f, 3.2f);
                    break;
                case "Dungeon_Corridor_TurnL":
                case "Dungeon_Corridor_JunctionT":
                    Torch('N', 0f, 11f, 3.2f);
                    break;
                case "Dungeon_Corridor_Cross":
                    Brazier("HangingBrazier", new Vector3(0f, 4.3f, 0f), torchFire, 12f, 3.5f, true);
                    break;
                case "Dungeon_Hub":
                    Torch('N', -4.8f, 14f, 3.6f);
                    Torch('N', 4.8f, 14f, 3.6f);
                    Torch('S', -4.8f, 14f, 3.6f);
                    Torch('S', 4.8f, 14f, 3.6f);
                    PointLight(lighting, "OverheadAccent", new Vector3(0f, 4.2f, 0f),
                        new Color(0.95f, 0.45f, 0.22f), 10f, 2.2f);
                    break;
                case "Dungeon_Room_Shrine":
                    Torch('E', 0f, 12f, 3.2f);
                    Torch('W', 0f, 12f, 3.2f);
                    PointLight(lighting, "AltarGlow", new Vector3(0f, 2.8f, 0f),
                        new Color(1f, 0.72f, 0.38f), 12f, 3.6f);
                    break;
                case "Dungeon_Room_Ossuary":
                    Torch('N', 0f, 12f, 3.2f);
                    Torch('E', 0f, 12f, 3.2f);
                    Torch('W', 0f, 12f, 3.2f);
                    break;
                case "Dungeon_Arena_Optional":
                    Torch('E', -4f, 16f, 4.2f);
                    Torch('E', 4f, 16f, 4.2f);
                    Torch('W', -4f, 16f, 4.2f);
                    Torch('W', 4f, 16f, 4.2f);
                    PointLight(lighting, "CeilingFill", new Vector3(0f, 4.5f, 0f), softFill, 18f, 2.2f);
                    break;
                case "Dungeon_Arena_Seal":
                    Torch('N', -6f, 18f, 4.8f);
                    Torch('N', 6f, 18f, 4.8f);
                    Torch('E', -6f, 18f, 4.8f);
                    Torch('E', 6f, 18f, 4.8f);
                    Torch('W', -6f, 18f, 4.8f);
                    Torch('W', 6f, 18f, 4.8f);
                    Brazier("SealBrazier_L", new Vector3(-2.6f, 4.35f, 1.5f), crimson, 12f, 3.5f, false);
                    Brazier("SealBrazier_R", new Vector3(2.6f, 4.35f, 1.5f), crimson, 12f, 3.5f, false);
                    PointLight(lighting, "CeilingFill", new Vector3(0f, 4.6f, 0f), softFill, 22f, 2.5f);
                    break;
                default:
                    throw new InvalidOperationException("Missing dungeon lighting layout: " + id);
            }

            void Torch(char side, float offset, float range, float intensity)
            {
                // Keep the entire fixture outside the socket's clear opening, even on the four-door hub.
                const float fixtureWidth = 0.44f;
                float clearDoorHalfWidth = DoorWidth * 0.5f - WallThickness;
                if (openings.IndexOf(side) >= 0 && Mathf.Abs(offset) - fixtureWidth * 0.5f <= clearDoorHalfWidth)
                    throw new InvalidOperationException("Torch overlaps doorway: " + id + " " + side);
                Vector3 outward = Direction(side);
                bool alongX = side == 'N' || side == 'S';
                Transform torch = Child(lighting, "WallTorch_" + side + "_" + lighting.childCount);
                torch.localPosition = outward * ((alongX ? depth : width) * 0.5f - WallThickness - 0.08f)
                    + (alongX ? Vector3.right : Vector3.forward) * offset + Vector3.up * 2.7f;
                torch.localRotation = Quaternion.LookRotation(-outward);
                Cube(torch, "StoneBackplate", Vector3.zero, new Vector3(0.24f, 0.64f, 0.12f), bracket, false);
                Cube(torch, "SconceBracket", new Vector3(0f, -0.22f, 0.2f), new Vector3(0.18f, 0.16f, 0.4f), bracket, false);
                Cube(torch, "StoneCup", new Vector3(0f, -0.15f, 0.36f), new Vector3(fixtureWidth, 0.16f, 0.4f), bracket, false);
                Vector3 flamePosition = new Vector3(0f, 0.13f, 0.36f);
                Cube(torch, "TorchFlame", flamePosition, new Vector3(0.22f, 0.4f, 0.22f), flame, false);
                PointLight(torch, "PointLight", flamePosition, torchFire, range, intensity);
            }

            void Brazier(string name, Vector3 position, Color color, float range, float intensity, bool hanging)
            {
                Transform brazier = Child(lighting, name);
                brazier.localPosition = position;
                Cube(brazier, "StoneBowl", new Vector3(0f, -0.23f, 0f), new Vector3(0.7f, 0.24f, 0.7f), bracket, false);
                if (hanging)
                {
                    float stemHeight = Height - position.y;
                    Cube(brazier, "CeilingHanger", Vector3.up * (stemHeight * 0.5f),
                        new Vector3(0.08f, stemHeight, 0.08f), bracket, false);
                }
                // Material assets preserve the crimson ember tint when the prefab is saved and reloaded.
                Material embers = hanging ? flame : MaterialAsset("TorchEmberCrimson", color, true);
                Cube(brazier, "Embers", Vector3.zero, new Vector3(0.42f, 0.32f, 0.42f), embers, false);
                PointLight(brazier, "PointLight", Vector3.zero, color, range, intensity);
            }
        }

        private static void PointLight(Transform parent, string name, Vector3 position, Color color, float range, float intensity)
        {
            Transform anchor = Child(parent, name);
            anchor.localPosition = position;
            Light light = anchor.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
        }

        private static void BuildCornerPillars(Transform visual, float width, float depth, Material material)
        {
            float x = width * 0.5f - WallThickness * 0.5f;
            float z = depth * 0.5f - WallThickness * 0.5f;
            Vector3 size = new Vector3(WallThickness, Height, WallThickness);
            Cube(visual, "Corner_NW", new Vector3(-x, 2.5f, z), size, material, true, 1f);
            Cube(visual, "Corner_NE", new Vector3(x, 2.5f, z), size, material, true, 1f);
            Cube(visual, "Corner_SW", new Vector3(-x, 2.5f, -z), size, material, true, 1f);
            Cube(visual, "Corner_SE", new Vector3(x, 2.5f, -z), size, material, true, 1f);
        }

        private static void BuildWindowedWall(Transform visual, char dir, float width, float depth,
            Material wall, Material pillar, Material iron, Material glass)
        {
            Transform side = Child(visual, "WindowWall_" + dir);
            Vector3 outward = Direction(dir);
            side.localPosition = outward * (width * 0.5f - WallThickness * 0.5f);
            side.localRotation = Quaternion.LookRotation(-outward);
            // Local X follows the wall; local Z points into the corridor. Keep one unrotated physics box per side.
            Transform collision = Child(visual, "WallCollider_" + dir);
            collision.localPosition = side.localPosition + Vector3.up * (Height * 0.5f);
            BoxCollider blocker = collision.gameObject.AddComponent<BoxCollider>();
            blocker.size = new Vector3(WallThickness, Height, depth - WallThickness * 2f);
            bool isLong = depth > 6f;
            int count = isLong ? 2 : 1;
            if (isLong)
                Cube(side, "CentralPier", new Vector3(0f, 2.5f, 0f), new Vector3(1.2f, Height, WallThickness), wall, false, 4.5f);
            for (int i = 0; i < count; i++)
            {
                Transform window = Child(side, "GothicWindow_" + i);
                window.localPosition = new Vector3(isLong ? (i == 0 ? -3f : 3f) : 0f, 0f, 0f);
                Cube(window, "LowerSillWall", new Vector3(0f, 0.65f, 0f), new Vector3(3.2f, 1.3f, WallThickness), wall, false, 4.5f);
                Cube(window, "UpperLintelWall", new Vector3(0f, 4.35f, 0f), new Vector3(3.2f, 1.3f, WallThickness), wall, false, 4.5f);
                Cube(window, "Jamb_L", new Vector3(-2f, 2.5f, 0f), new Vector3(0.8f, Height, WallThickness), wall, false, 4.5f);
                Cube(window, "Jamb_R", new Vector3(2f, 2.5f, 0f), new Vector3(0.8f, Height, WallThickness), wall, false, 4.5f);
                Cube(window, "StoneSillLedge", new Vector3(0f, 1.23f, 0.08f), new Vector3(3.4f, 0.14f, 0.8f), pillar, false, 1f);
                // Pointed stone hood sits in front of the lintel without cutting into the rectangular glazing.
                for (int wing = -1; wing <= 1; wing += 2)
                {
                    GameObject hood = Cube(window, wing < 0 ? "GothicHood_L" : "GothicHood_R",
                        new Vector3(wing * 0.8f, 4.1f, 0.32f), new Vector3(1.79f, 0.12f, 0.16f), pillar, false, 1f);
                    hood.transform.localRotation = Quaternion.Euler(0f, 0f, -wing * 26.565f);
                }
                for (int bar = 0; bar < 5; bar++)
                    Cube(window, "IronBar_V_" + bar, new Vector3(-1.6f + (bar + 1) * (3.2f / 6f), 2.5f, 0.05f),
                        new Vector3(0.06f, 2.4f, 0.06f), iron, false, 1f);
                for (int bar = 0; bar < 2; bar++)
                    Cube(window, "IronBar_H_" + bar, new Vector3(0f, 2.1f + bar * 0.8f, 0.05f),
                        new Vector3(3.2f, 0.06f, 0.06f), iron, false, 1f);
                GameObject pane = Cube(window, "GlassPane", new Vector3(0f, 2.5f, -0.13f),
                    new Vector3(3.2f, 2.4f, 0.02f), glass, false, 1f);
                pane.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private static void BuildWall(Transform visual, char dir, float width, float depth, string openings, Material material, Material frameMaterial)
        {
            bool alongX = dir == 'N' || dir == 'S';
            float length = alongX ? width : depth;
            float innerSpan = length - WallThickness * 2f;
            if (innerSpan <= 0f) return;

            bool opening = openings.IndexOf(dir) >= 0;
            Vector3 outward = Direction(dir);
            Vector3 center = outward * ((alongX ? depth : width) * 0.5f - WallThickness * 0.5f) + Vector3.up * 2.5f;
            Vector3 tangent = alongX ? Vector3.right : Vector3.forward;
            if (!opening)
            {
                Cube(visual, "Wall_" + dir, center, alongX ? new Vector3(innerSpan, Height, WallThickness) : new Vector3(WallThickness, Height, innerSpan), material, true, 4.5f);
                return;
            }

            float innerDoorWidth = DoorWidth - WallThickness * 2f;
            // Stone lintel beam + flush floor threshold frame every doorway so 90-degree turns never show raw UV cuts.
            Vector3 lintelPos = outward * ((alongX ? depth : width) * 0.5f - WallThickness * 0.5f) + Vector3.up * (Height - 0.175f);
            Vector3 lintelSize = alongX ? new Vector3(innerDoorWidth, 0.35f, WallThickness) : new Vector3(WallThickness, 0.35f, innerDoorWidth);
            Cube(visual, "DoorLintel_" + dir, lintelPos, lintelSize, frameMaterial, false, 1f);
            Vector3 sillPos = outward * ((alongX ? depth : width) * 0.5f - WallThickness * 0.5f) + Vector3.up * 0.004f;
            Vector3 sillSize = alongX ? new Vector3(innerDoorWidth, 0.008f, WallThickness) : new Vector3(WallThickness, 0.008f, innerDoorWidth);
            Cube(visual, "DoorSill_" + dir, sillPos, sillSize, frameMaterial, false, 1f);

            float segment = (innerSpan - innerDoorWidth) * 0.5f;
            if (segment <= 0f) return;
            Vector3 size = alongX ? new Vector3(segment, Height, WallThickness) : new Vector3(WallThickness, Height, segment);
            float offset = (innerDoorWidth + segment) * 0.5f;
            Cube(visual, "Wall_" + dir + "_L", center - tangent * offset, size, material, true, 4.5f);
            Cube(visual, "Wall_" + dir + "_R", center + tangent * offset, size, material, true, 4.5f);
        }

        private static ArafArena BuildArena(GameObject root, Transform anchors, Transform altar, float depth, int count, Material material)
        {
            ArafArena arena = root.AddComponent<ArafArena>();
            // The south face is two metres inside the doorway; no trigger extends into the corridor.
            BoxCollider trigger = Trigger(anchors, "StartTrigger", new Vector3(0f, 2f, 0f), new Vector3(depth - 4f, 4f, depth - 4f));
            trigger.gameObject.AddComponent<ArafArenaTriggerRelay>().Bind(arena);
            Vector3[] positions =
            {
                new Vector3(-4.5f, 0.05f, -4.5f), new Vector3(-4.5f, 0.05f, 4.5f),
                new Vector3(4.5f, 0.05f, -4.5f), new Vector3(4.5f, 0.05f, 4.5f),
                new Vector3(0f, 0.05f, -4.5f), new Vector3(0f, 0.05f, 4.5f),
                new Vector3(-4.5f, 0.05f, 0f), new Vector3(4.5f, 0.05f, 0f)
            };
            Transform[] points = new Transform[count];
            GameObject[] marks = new GameObject[count];
            for (int i = 0; i < count; i++)
            {
                points[i] = Child(anchors, "SpawnPoint_" + i);
                points[i].localPosition = positions[i];
                GameObject mark = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                mark.name = "Telegraph";
                mark.transform.SetParent(points[i], false);
                mark.transform.localScale = new Vector3(1.4f, 0.01f, 1.4f);
                Object.DestroyImmediate(mark.GetComponent<Collider>());
                mark.GetComponent<Renderer>().sharedMaterial = material;
                mark.SetActive(false);
                marks[i] = mark;
            }
            SerializedObject settings = new SerializedObject(arena);
            settings.FindProperty("startTrigger").objectReferenceValue = trigger;
            SetReferences(settings.FindProperty("spawnPoints"), points);
            SetReferences(settings.FindProperty("spawnTelegraphs"), marks);
            settings.FindProperty("altarAnchor").objectReferenceValue = altar;
            settings.ApplyModifiedPropertiesWithoutUndo();
            return arena;
        }

        private static void BuildOssuary(Transform visual, Transform anchors, Material material)
        {
            Child(anchors, "LootAnchor");
            Vector3[] positions = { new Vector3(-1.8f, 0f, 0f), new Vector3(1.8f, 0f, 0f), new Vector3(0f, 0f, 1.8f) };
            string[] names = { "AmmoPickup_Shells_1", "AmmoPickup_Bolts_1", "AmmoPickup_Shells_2" };
            int[] amounts = { 8, 10, 6 };
            for (int i = 0; i < positions.Length; i++)
            {
                Cube(visual, "OssuaryPlinth_" + i, positions[i] + Vector3.up * 0.35f, new Vector3(1.1f, 0.7f, 1.1f), material, true, 2f);
                bool bolts = i == 1;
                GameObject pickup = Cube(visual, names[i], positions[i] + Vector3.up * 0.85f,
                    bolts ? new Vector3(0.20f, 0.18f, 0.45f) : new Vector3(0.28f, 0.22f, 0.38f), material);
                pickup.layer = GameLayers.Pickup;
                pickup.GetComponent<BoxCollider>().isTrigger = true;
                SerializedObject settings = new SerializedObject(pickup.AddComponent<AmmoPickup>());
                settings.FindProperty("ammoType").enumValueIndex = (int)(bolts ? AmmoType.Bolts : AmmoType.Shells);
                settings.FindProperty("ammoAmount").intValue = amounts[i];
                settings.FindProperty("lifetime").floatValue = 600f;
                settings.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void BuildSeal(GameObject root, Transform visual, ArafRoom room, ArafArena arena,
            Transform altar, Material pillar, Material stone, Material portal)
        {
            Cube(visual, "SealPillar_L", new Vector3(-2.6f, 2f, 1.5f), new Vector3(0.8f, 4f, 0.8f), pillar, true, 1f);
            Cube(visual, "SealPillar_R", new Vector3(2.6f, 2f, 1.5f), new Vector3(0.8f, 4f, 0.8f), pillar, true, 1f);
            Cube(visual, "SealPedestal", new Vector3(0f, 0.4f, 1.6f), new Vector3(1.4f, 0.8f, 1.4f), stone, true, 2f);
            GameObject seal = Cube(visual, "SealVisual", new Vector3(0f, 1.35f, 1.6f), new Vector3(0.7f, 1f, 0.7f), portal, false);
            Transform lightTransform = Child(seal.transform, "Seal_PointLight");
            lightTransform.localPosition = new Vector3(0f, 0.4f, 0f);
            Light light = lightTransform.gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.shadows = LightShadows.None;
            light.color = new Color(0.9f, 0.08f, 0.08f);
            light.range = 8f;
            light.intensity = 2.5f;
            SerializedObject settings = new SerializedObject(root.AddComponent<ArafSealRoom>());
            settings.FindProperty("room").objectReferenceValue = room;
            settings.FindProperty("arena").objectReferenceValue = arena;
            settings.FindProperty("sealVisual").objectReferenceValue = seal;
            settings.FindProperty("altarAnchor").objectReferenceValue = altar;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject BuildKit(string id, bool overwrite, Scene preview, Material material, Material rune)
        {
            string path = PrefabRoot + "/Kit/" + id + ".prefab";
            GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!overwrite && existing != null) return existing;
            GameObject root = new GameObject(id);
            SceneManager.MoveGameObjectToScene(root, preview);
            try
            {
                ArafDungeonModule module = root.AddComponent<ArafDungeonModule>();
                Transform visual = Child(root.transform, "Visual");
                Child(root.transform, "Sockets");
                Child(root.transform, "Anchors");
                bool island = id == "Dungeon_IslandPlatform";
                bool door = id == "Dungeon_DoorBarrier";
                float innerDoorWidth = DoorWidth - WallThickness * 2f;
                Vector3 center = island
                    ? new Vector3(0f, -0.6f, 0f)
                    : (door ? new Vector3(0f, 2.5f, 0f) : new Vector3(0f, 2.5f, -WallThickness * 0.5f));
                Vector3 size = island ? new Vector3(5f, 1.2f, 5f) : new Vector3(innerDoorWidth, Height, WallThickness);
                Cube(visual, island ? "Platform" : "Stone", center, size, material, !door, (door || island) ? 2f : 4.5f);
                if (door)
                {
                    // ArafArenaDoor writes visual.localPosition.y = 0 when closed, so keep its container at the floor.
                    BoxCollider blocker = Child(root.transform, "Collider").gameObject.AddComponent<BoxCollider>();
                    blocker.center = center;
                    blocker.size = size;
                    for (int side = -1; side <= 1; side += 2)
                        Cube(visual, side < 0 ? "Rune_Back" : "Rune_Front", new Vector3(0f, 2.5f, side * 0.306f),
                            new Vector3(0.72f, 2f, 0.015f), rune, false);
                    SerializedObject settings = new SerializedObject(root.AddComponent<ArafArenaDoor>());
                    settings.FindProperty("visual").objectReferenceValue = visual;
                    settings.FindProperty("blocker").objectReferenceValue = blocker;
                    settings.FindProperty("raisedHeight").floatValue = 5.2f;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                }
                ConfigureModule(module, island ? DungeonModuleKind.IslandPlatform : DungeonModuleKind.Cap,
                    new Bounds(center, size), 1f, Array.Empty<ArafDoorSocket>(), Array.Empty<Transform>(), null, null, null);
                return SavePrefab(root, path);
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static void ConfigureModule(ArafDungeonModule module, DungeonModuleKind kind, Bounds bounds, float weight,
            ArafDoorSocket[] sockets, Transform[] patrol, Transform altar, Transform pillar, Transform portal)
        {
            SerializedObject settings = new SerializedObject(module);
            settings.FindProperty("moduleId").stringValue = module.gameObject.name;
            settings.FindProperty("kind").enumValueIndex = (int)kind;
            settings.FindProperty("localBounds").boundsValue = bounds;
            settings.FindProperty("weight").floatValue = weight;
            SetReferences(settings.FindProperty("sockets"), sockets);
            SetReferences(settings.FindProperty("patrolPoints"), patrol);
            settings.FindProperty("altarAnchor").objectReferenceValue = altar;
            settings.FindProperty("lightPillarAnchor").objectReferenceValue = pillar;
            settings.FindProperty("portalAnchor").objectReferenceValue = portal;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Vector3 Direction(char direction)
        {
            switch (direction)
            {
                case 'N': return Vector3.forward;
                case 'E': return Vector3.right;
                case 'S': return Vector3.back;
                case 'W': return Vector3.left;
                default: throw new ArgumentOutOfRangeException(nameof(direction));
            }
        }

        private static Transform Child(Transform parent, string name)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        private static GameObject Cube(Transform parent, string name, Vector3 position, Vector3 size, Material material,
            bool collider = true, float tileMeters = 4f)
        {
            GameObject cube = new GameObject(name);
            cube.layer = 0; // Default is included by GroundMask and navigation/raycast geometry.
            cube.transform.SetParent(parent, false);
            cube.transform.localPosition = position;
            cube.transform.localScale = Vector3.one;
            cube.AddComponent<MeshFilter>().sharedMesh = BoxMesh(size, tileMeters);
            cube.AddComponent<MeshRenderer>().sharedMaterial = material;
            if (collider) cube.AddComponent<BoxCollider>().size = size;
            return cube;
        }

        /// <summary>Reuses a dimension-specific box asset with square metric UVs and independent face normals.</summary>
        private static Mesh BoxMesh(Vector3 size, float tileMeters)
        {
            string meshName = FormattableString.Invariant($"Box_{size.x:R}_{size.y:R}_{size.z:R}_Tile_{tileMeters:R}_C");
            string path = MeshRoot + "/" + meshName + ".asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;

            Vector3[] vertices = new Vector3[24];
            Vector3[] normals = new Vector3[24];
            Vector2[] uv = new Vector2[24];
            int[] triangles = new int[36];
            Vector3 half = size * 0.5f;
            Face(0, Vector3.forward * half.z, Vector3.right * size.x, Vector3.up * size.y);
            Face(1, Vector3.back * half.z, Vector3.left * size.x, Vector3.up * size.y);
            Face(2, Vector3.right * half.x, Vector3.back * size.z, Vector3.up * size.y);
            Face(3, Vector3.left * half.x, Vector3.forward * size.z, Vector3.up * size.y);
            Face(4, Vector3.up * half.y, Vector3.right * size.x, Vector3.back * size.z);
            Face(5, Vector3.down * half.y, Vector3.right * size.x, Vector3.forward * size.z);

            Mesh mesh = new Mesh { name = meshName, vertices = vertices, normals = normals, uv = uv, triangles = triangles };
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            EnsureFolder(MeshRoot);
            AssetDatabase.CreateAsset(mesh, path);
            AssetDatabase.SaveAssetIfDirty(mesh);
            return mesh;

            void Face(int face, Vector3 center, Vector3 horizontal, Vector3 vertical)
            {
                int v = face * 4;
                vertices[v] = center - horizontal * 0.5f - vertical * 0.5f;
                vertices[v + 1] = center + horizontal * 0.5f - vertical * 0.5f;
                vertices[v + 2] = center + horizontal * 0.5f + vertical * 0.5f;
                vertices[v + 3] = center - horizontal * 0.5f + vertical * 0.5f;
                Vector3 normal = Vector3.Cross(horizontal, vertical).normalized;
                for (int i = 0; i < 4; i++) normals[v + i] = normal;
                float halfU = (horizontal.magnitude / tileMeters) * 0.5f;
                float halfW = (vertical.magnitude / tileMeters) * 0.5f;
                uv[v] = new Vector2(-halfU, -halfW);
                uv[v + 1] = new Vector2(halfU, -halfW);
                uv[v + 2] = new Vector2(halfU, halfW);
                uv[v + 3] = new Vector2(-halfU, halfW);
                int t = face * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;
                triangles[t + 3] = v;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }
        }

        private static BoxCollider Trigger(Transform parent, string name, Vector3 position, Vector3 size)
        {
            Transform child = Child(parent, name);
            child.localPosition = position;
            BoxCollider trigger = child.gameObject.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = size;
            return trigger;
        }

        private static void SetReferences(SerializedProperty property, Object[] references)
        {
            property.arraySize = references.Length;
            for (int i = 0; i < references.Length; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = references[i];
        }

        private static Material WindowMaterialAsset(bool glass)
        {
            string name = glass ? "WindowGlass" : "Iron";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(MaterialRoot + "/Mat_Araf_" + name + ".mat");
            if (existing != null) return existing;
            Material material = MaterialAsset(name, glass
                ? new Color(0.85f, 0.88f, 0.95f, 0.05f) : new Color(0.14f, 0.13f, 0.17f));
            material.SetFloat("_Metallic", glass ? 0f : 0.85f);
            material.SetFloat("_Smoothness", glass ? 0.90f : 0.45f);
            if (glass)
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_BlendModePreserveSpecular", 0f);
                material.SetFloat("_ZWrite", 0f);
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.renderQueue = 3000;
                material.SetShaderPassEnabled("ShadowCaster", false);
            }
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        private static Material MaterialAsset(string name, Color color, bool emissive = false)
        {
            string path = MaterialRoot + "/Mat_Araf_" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader is required.");
            EnsureFolder(MaterialRoot);
            material = new Material(shader) { name = "Mat_Araf_" + name };
            material.SetColor("_BaseColor", color);
            if (emissive)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 4f);
            }
            AssetDatabase.CreateAsset(material, path);
            AssetDatabase.SaveAssetIfDirty(material);
            return material;
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            EnsureFolder(path.Substring(0, path.LastIndexOf('/')));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
            if (!success || prefab == null) throw new InvalidOperationException("Could not save prefab: " + path);
            return prefab;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/');
            if (slash < 0) throw new InvalidOperationException("Asset root is missing: " + path);
            EnsureFolder(path.Substring(0, slash));
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1))))
                throw new InvalidOperationException("Could not create folder: " + path);
        }
    }
}
