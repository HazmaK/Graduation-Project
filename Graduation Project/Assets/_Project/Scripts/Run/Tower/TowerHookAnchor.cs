using RetroFPS.Combat;
using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Provides a traversal target for the shotgun hook.</summary>
    [DisallowMultipleComponent]
    public sealed class TowerHookAnchor : MonoBehaviour, IHookAnchor
    {
        [SerializeField] private Transform hookPoint;
        [SerializeField] private bool consumesWill = false;

        /// <summary>Latch point, defaulting to this transform.</summary>
        public Transform HookPoint => hookPoint != null ? hookPoint : transform;
        /// <summary>Whether the hook spends one Will.</summary>
        public bool ConsumesWill => consumesWill;

        /// <summary>Sets the optional latch point and Will cost.</summary>
        public void Configure(Transform point = null, bool requireWill = false)
        {
            hookPoint = point;
            consumesWill = requireWill;
        }
    }
}
