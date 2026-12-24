using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Selects one authored interior before navigation is baked.</summary>
    [DisallowMultipleComponent]
    public sealed class TowerInteriorVariant : MonoBehaviour
    {
        [SerializeField] private GameObject[] variantRoots;
        private int _activeIndex = -1;

        /// <summary>Number of authored slots.</summary>
        public int VariantCount => variantRoots != null ? variantRoots.Length : 0;
        /// <summary>Selected slot or -1 before selection.</summary>
        public int ActiveVariantIndex => _activeIndex;

        /// <summary>Assigns mutually exclusive interior roots.</summary>
        public void Configure(GameObject[] roots)
        {
            variantRoots = roots;
            _activeIndex = -1;
        }

        /// <summary>Wraps the index, skips missing roots and returns the selected slot.</summary>
        public int SelectVariant(int index)
        {
            int count = VariantCount;
            if (count == 0) return _activeIndex = -1;
            int selected = index % count;
            if (selected < 0) selected += count;
            for (int i = 0; i < count && variantRoots[selected] == null; i++)
                selected = (selected + 1) % count;
            GameObject chosen = variantRoots[selected];
            if (chosen == null) return _activeIndex = -1;
            foreach (GameObject root in variantRoots)
                if (root != null && root != chosen) root.SetActive(false);
            _activeIndex = selected;
            chosen.SetActive(true);
            return selected;
        }
    }
}
