using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Warn before the optional combat trigger can seal the trial room.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class TowerBranchSignal : MonoBehaviour
    {
        private bool _shown;

        private void OnTriggerEnter(Collider other)
        {
            if (_shown || other.GetComponentInParent<PlayerHealth>() == null) return;
            _shown = true;
            RunEvents.RaiseTowerBanner("YAN SINAV • KEMİK ANAHTAR",
                "Kızıl kapının ardındaki dalgaları yen. Bir anahtar, iki kilit. Girmek zorunda değilsin.");
        }
    }
}
