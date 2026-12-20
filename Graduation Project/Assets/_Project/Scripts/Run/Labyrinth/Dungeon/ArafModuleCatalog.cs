using System;
using System.Collections.Generic;
using UnityEngine;

namespace RetroFPS.Run.Labyrinth
{
    /// <summary>Stores authored module prefabs and builds scene-independent generation data.</summary>
    [CreateAssetMenu(fileName = "ArafModuleCatalog_Default", menuName = "RetroFPS/Araf/Module Catalog", order = 32)]
    public sealed class ArafModuleCatalog : ScriptableObject
    {
        [SerializeField] private ArafDungeonModule hubModule;
        [SerializeField] private ArafDungeonModule[] corridors;
        [SerializeField] private ArafDungeonModule[] calmRooms;
        [SerializeField] private ArafDungeonModule[] optionalArenas;
        [SerializeField] private ArafDungeonModule[] sealArenas;
        [SerializeField] private GameObject capWallPrefab;
        [SerializeField] private GameObject doorBarrierPrefab;
        [SerializeField] private GameObject islandPlatformPrefab;
        [SerializeField] private GameObject corridorRoofShortPrefab;
        [SerializeField] private GameObject corridorRoofLongPrefab;
        [SerializeField] private GameObject smallUpperFloorPrefab;
        [SerializeField] private GameObject mediumUpperFloorPrefab;
        [SerializeField] private GameObject largeUpperFloorPrefab;
        [SerializeField] private GameObject cliffSmallPrefab;
        [SerializeField] private GameObject cliffMediumPrefab;
        [SerializeField] private GameObject cliffLargePrefab;
        [SerializeField] private GameObject islandMouthArchPrefab;

        /// <summary>The optional hub prefab component.</summary>
        public ArafDungeonModule HubModule => hubModule;
        /// <summary>The authored corridor prefab choices.</summary>
        public IReadOnlyList<ArafDungeonModule> Corridors => corridors ?? Array.Empty<ArafDungeonModule>();
        /// <summary>The authored calm-room prefab choices.</summary>
        public IReadOnlyList<ArafDungeonModule> CalmRooms => calmRooms ?? Array.Empty<ArafDungeonModule>();
        /// <summary>The authored optional-arena prefab choices.</summary>
        public IReadOnlyList<ArafDungeonModule> OptionalArenas => optionalArenas ?? Array.Empty<ArafDungeonModule>();
        /// <summary>The authored seal-arena prefab choices.</summary>
        public IReadOnlyList<ArafDungeonModule> SealArenas => sealArenas ?? Array.Empty<ArafDungeonModule>();
        /// <summary>The optional wall used to close an unused doorway.</summary>
        public GameObject CapWallPrefab => capWallPrefab;
        /// <summary>The optional barrier used to block a doorway.</summary>
        public GameObject DoorBarrierPrefab => doorBarrierPrefab;
        /// <summary>The optional floating island prefab.</summary>
        public GameObject IslandPlatformPrefab => islandPlatformPrefab;

        public GameObject CorridorRoofShortPrefab => corridorRoofShortPrefab;
        public GameObject CorridorRoofLongPrefab => corridorRoofLongPrefab;
        public GameObject SmallUpperFloorPrefab => smallUpperFloorPrefab;
        public GameObject MediumUpperFloorPrefab => mediumUpperFloorPrefab;
        public GameObject LargeUpperFloorPrefab => largeUpperFloorPrefab;
        public GameObject CliffSmallPrefab => cliffSmallPrefab;
        public GameObject CliffMediumPrefab => cliffMediumPrefab;
        public GameObject CliffLargePrefab => cliffLargePrefab;
        public GameObject IslandMouthArchPrefab => islandMouthArchPrefab;

        /// <summary>Allocates immutable generation snapshots, omitting unassigned module entries.</summary>
        /// <remarks>Call during setup, outside frame hot paths. An unassigned hub remains null.</remarks>
        public DungeonModuleSet BuildModuleSet()
        {
            return new DungeonModuleSet(hubModule == null ? null : hubModule.ToSpec(),
                BuildSpecs(corridors), BuildSpecs(calmRooms), BuildSpecs(optionalArenas), BuildSpecs(sealArenas));
        }

        private static ModuleSpec[] BuildSpecs(ArafDungeonModule[] modules)
        {
            if (modules == null || modules.Length == 0)
                return Array.Empty<ModuleSpec>();

            int count = 0;
            for (int i = 0; i < modules.Length; i++)
            {
                if (modules[i] != null)
                    count++;
            }

            if (count == 0)
                return Array.Empty<ModuleSpec>();

            ModuleSpec[] specs = new ModuleSpec[count];
            int index = 0;
            for (int i = 0; i < modules.Length; i++)
            {
                if (modules[i] != null)
                    specs[index++] = modules[i].ToSpec();
            }

            return specs;
        }
    }
}
