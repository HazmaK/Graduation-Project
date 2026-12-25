using System;
using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Authors a Tower prefab's generation metadata, doorways and content anchors.</summary>
    public sealed class TowerModule : MonoBehaviour
    {
        [SerializeField] private string moduleId = string.Empty;
        [SerializeField] private TowerModuleKind kind = TowerModuleKind.Arena;
        [SerializeField] private Bounds localBounds = new Bounds(new Vector3(0f, 3f, 0f), new Vector3(12f, 6f, 12f));
        [SerializeField] private float weight = 1f;
        [SerializeField] private int maxPerFloor = 0;
        [SerializeField] private TowerDoorSocket[] sockets;
        [SerializeField] private Transform playerSpawnAnchor;
        [SerializeField] private Transform kefaretAltarAnchor;
        [SerializeField] private Transform purificationShrineAnchor;
        [SerializeField] private Transform cardAltarAnchor;
        [SerializeField] private Transform relicPedestalAnchor;
        [SerializeField] private Transform lockedReliquaryAnchor;
        [SerializeField] private Transform[] secretCacheAnchors;

        /// <summary>Armory relic placement.</summary>
        public Transform RelicPedestalAnchor => relicPedestalAnchor;
        /// <summary>Armory chest placement.</summary>
        public Transform LockedReliquaryAnchor => lockedReliquaryAnchor;
        /// <summary>Optional hidden loot positions.</summary>
        public Transform[] SecretCacheAnchors => secretCacheAnchors ?? Array.Empty<Transform>();

        /// <summary>Assigns armory and hidden reward placements.</summary>
        public void ConfigureRelicAnchors(Transform relicPedestal, Transform lockedReliquary, Transform[] secretCaches)
        {
            relicPedestalAnchor = relicPedestal;
            lockedReliquaryAnchor = lockedReliquary;
            secretCacheAnchors = secretCaches;
        }

        /// <summary>Authored module identifier.</summary>
        public string ModuleId => moduleId;
        /// <summary>Module category.</summary>
        public TowerModuleKind Kind => kind;
        /// <summary>Occupied bounds relative to this root.</summary>
        public Bounds LocalBounds => localBounds;
        /// <summary>Relative selection weight.</summary>
        public float Weight => weight;
        /// <summary>Per-floor usage limit; zero means unlimited.</summary>
        public int MaxPerFloor => maxPerFloor;
        /// <summary>Cached authored doorway components.</summary>
        public TowerDoorSocket[] Sockets => sockets ?? Array.Empty<TowerDoorSocket>();
        /// <summary>Optional player spawn anchor.</summary>
        public Transform PlayerSpawnAnchor => playerSpawnAnchor;
        /// <summary>Optional kefaret altar anchor.</summary>
        public Transform KefaretAltarAnchor => kefaretAltarAnchor;
        /// <summary>Optional purification shrine anchor.</summary>
        public Transform PurificationShrineAnchor => purificationShrineAnchor;
        /// <summary>Optional card altar anchor.</summary>
        public Transform CardAltarAnchor => cardAltarAnchor;

        /// <summary>Sets generation metadata for prefab builders.</summary>
        public void ConfigureMetadata(string id, TowerModuleKind moduleKind, Bounds bounds,
            float selectionWeight = 1f, int floorLimit = 0)
        {
            moduleId = id ?? string.Empty;
            kind = moduleKind;
            localBounds = bounds;
            weight = selectionWeight;
            maxPerFloor = floorLimit;
        }

        /// <summary>Sets optional content anchors for prefab builders.</summary>
        public void ConfigureAnchors(Transform playerSpawn, Transform kefaretAltar,
            Transform purificationShrine, Transform cardAltar)
        {
            playerSpawnAnchor = playerSpawn;
            kefaretAltarAnchor = kefaretAltar;
            purificationShrineAnchor = purificationShrine;
            cardAltarAnchor = cardAltar;
        }

        /// <summary>Collects all child doorways, including inactive objects, during setup.</summary>
        public void RefreshSocketsFromChildren() => sockets = GetComponentsInChildren<TowerDoorSocket>(true);

        /// <summary>Allocates a scene-independent snapshot during setup, omitting missing doorways.</summary>
        public TowerModuleSpec ToSpec(int catalogIndex = -1)
        {
            TowerDoorSocket[] source = sockets != null && sockets.Length > 0
                ? sockets : GetComponentsInChildren<TowerDoorSocket>(true);
            int count = 0;
            for (int i = 0; i < source.Length; i++)
                if (source[i] != null) count++;
            TowerSocketSpec[] specs = count == 0 ? Array.Empty<TowerSocketSpec>() : new TowerSocketSpec[count];
            Transform moduleRoot = transform;
            int index = 0;
            for (int i = 0; i < source.Length; i++)
                if (source[i] != null) specs[index++] = source[i].ToSpec(moduleRoot);
            return new TowerModuleSpec(moduleId, kind, localBounds, weight, maxPerFloor, specs, catalogIndex);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Color previousColor = Gizmos.color;
            Matrix4x4 previousMatrix = Gizmos.matrix;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(localBounds.center, localBounds.size);
            Gizmos.color = previousColor;
            Gizmos.matrix = previousMatrix;
        }
#endif
    }
}
