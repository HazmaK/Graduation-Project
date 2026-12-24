using UnityEngine;

namespace RetroFPS.Combat
{
    /// <summary>A grapple target that receives no combat effects.</summary>
    public interface IHookAnchor
    {
        /// <summary>Moving or stationary latch point.</summary>
        Transform HookPoint { get; }
        /// <summary>Whether latching costs one Will.</summary>
        bool ConsumesWill { get; }
    }
}
