using System;
using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Stores Tower prefab pools and builds scene-independent generation data.</summary>
    [CreateAssetMenu(fileName = "TowerModuleCatalog_Default", menuName = "RetroFPS/Tower/Module Catalog")]
    public sealed class TowerModuleCatalog : ScriptableObject
    {
        [SerializeField] private TowerModule[] entrances;
        [SerializeField] private TowerModule[] flatTransitions;
        [SerializeField] private TowerModule[] climbTransitions;
        [SerializeField] private TowerModule[] arenas;
        [SerializeField] private TowerModule[] sideShrines;
        [SerializeField] private TowerModule[] sideArmories;
        [SerializeField] private TowerModule[] sideBonusArenas;
        [SerializeField] private TowerModule[] bossTransitions;
        [SerializeField] private TowerModule[] bossArenas;
        [SerializeField] private TowerModule[] wallCaps;
        [SerializeField] private TowerModule[] sideSecrets;

        /// <summary>Authored entrance prefab pool.</summary>
        public TowerModule[] Entrances => entrances ?? Array.Empty<TowerModule>();
        /// <summary>Authored flat passage prefab pool.</summary>
        public TowerModule[] FlatTransitions => flatTransitions ?? Array.Empty<TowerModule>();
        /// <summary>Authored climbing passage prefab pool.</summary>
        public TowerModule[] ClimbTransitions => climbTransitions ?? Array.Empty<TowerModule>();
        /// <summary>Authored main arena prefab pool.</summary>
        public TowerModule[] Arenas => arenas ?? Array.Empty<TowerModule>();
        /// <summary>Authored side shrine prefab pool.</summary>
        public TowerModule[] SideShrines => sideShrines ?? Array.Empty<TowerModule>();
        /// <summary>Authored side armory prefab pool.</summary>
        public TowerModule[] SideArmories => sideArmories ?? Array.Empty<TowerModule>();
        /// <summary>Authored side arena prefab pool.</summary>
        public TowerModule[] SideBonusArenas => sideBonusArenas ?? Array.Empty<TowerModule>();
        /// <summary>Authored boss passage prefab pool.</summary>
        public TowerModule[] BossTransitions => bossTransitions ?? Array.Empty<TowerModule>();
        /// <summary>Authored boss arena prefab pool.</summary>
        public TowerModule[] BossArenas => bossArenas ?? Array.Empty<TowerModule>();
        /// <summary>Authored doorway closure prefab pool.</summary>
        public TowerModule[] WallCaps => wallCaps ?? Array.Empty<TowerModule>();
        public TowerModule[] SideSecrets => sideSecrets ?? Array.Empty<TowerModule>();

        /// <summary>Resolves an original pool index without allocations; invalid indices or kinds yield null.</summary>
        public TowerModule ResolvePrefab(TowerModuleKind kind, int catalogIndex)
        {
            TowerModule[] pool;
            switch (kind)
            {
                case TowerModuleKind.Entrance: pool = entrances; break;
                case TowerModuleKind.TransitionFlat: pool = flatTransitions; break;
                case TowerModuleKind.TransitionClimb: pool = climbTransitions; break;
                case TowerModuleKind.Arena: pool = arenas; break;
                case TowerModuleKind.SideShrine: pool = sideShrines; break;
                case TowerModuleKind.SideArmory: pool = sideArmories; break;
                case TowerModuleKind.SideBonusArena: pool = sideBonusArenas; break;
                case TowerModuleKind.BossTransition: pool = bossTransitions; break;
                case TowerModuleKind.BossArena: pool = bossArenas; break;
                case TowerModuleKind.WallCap: pool = wallCaps; break;
                case TowerModuleKind.SideSecret: pool = sideSecrets; break;
                default: return null;
            }
            return pool != null && catalogIndex >= 0 && catalogIndex < pool.Length ? pool[catalogIndex] : null;
        }

        /// <summary>Allocates filtered module snapshots during setup, preserving original pool indices.</summary>
        public TowerModuleSet BuildModuleSet()
        {
            return new TowerModuleSet(BuildSpecs(entrances), BuildSpecs(flatTransitions),
                BuildSpecs(climbTransitions), BuildSpecs(arenas), BuildSpecs(sideShrines),
                BuildSpecs(sideArmories), BuildSpecs(sideBonusArenas), BuildSpecs(bossTransitions),
                BuildSpecs(bossArenas), BuildSpecs(wallCaps), BuildSpecs(sideSecrets));
        }

        /// <summary>Assigns prefab pools for Editor builders.</summary>
        public void ConfigurePools(TowerModule[] entrances, TowerModule[] flatTransitions,
            TowerModule[] climbTransitions, TowerModule[] arenas, TowerModule[] sideShrines,
            TowerModule[] sideArmories, TowerModule[] sideBonusArenas,
            TowerModule[] bossTransitions, TowerModule[] bossArenas, TowerModule[] wallCaps,
            TowerModule[] sideSecrets = null)
        {
            this.entrances = entrances;
            this.flatTransitions = flatTransitions;
            this.climbTransitions = climbTransitions;
            this.arenas = arenas;
            this.sideShrines = sideShrines;
            this.sideArmories = sideArmories;
            this.sideBonusArenas = sideBonusArenas;
            this.bossTransitions = bossTransitions;
            this.bossArenas = bossArenas;
            this.wallCaps = wallCaps;
            this.sideSecrets = sideSecrets;
        }

        private static TowerModuleSpec[] BuildSpecs(TowerModule[] pool)
        {
            if (pool == null || pool.Length == 0)
                return Array.Empty<TowerModuleSpec>();
            int count = 0;
            for (int i = 0; i < pool.Length; i++)
                if (pool[i] != null) count++;
            if (count == 0)
                return Array.Empty<TowerModuleSpec>();
            TowerModuleSpec[] specs = new TowerModuleSpec[count];
            int index = 0;
            for (int i = 0; i < pool.Length; i++)
                if (pool[i] != null) specs[index++] = pool[i].ToSpec(i);
            return specs;
        }
    }
}
