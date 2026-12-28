using UnityEngine;

namespace RetroFPS.Run.Tower
{
    /// <summary>Shows the approach warning or commits the lane crossed by the player.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(BoxCollider))]
    public sealed class TowerOathTrigger : MonoBehaviour
    {
        [SerializeField] private TowerOathFork fork;
        [SerializeField] private bool risk;
        [SerializeField] private bool preview;

        public void Configure(TowerOathFork fork, bool risk)
        {
            this.fork = fork;
            this.risk = risk;
            preview = false;
            GetComponent<BoxCollider>().isTrigger = true;
        }

        public void ConfigurePreview(TowerOathFork fork)
        {
            Configure(fork, false);
            preview = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (fork == null || fork.HasChosen) return;
            PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
            if (player == null || player.IsDead) return;
            if (preview) fork.Preview(player);
            else fork.TryChoose(risk);
        }

        private void OnTriggerExit(Collider other)
        {
            if (!preview || fork == null || fork.HasChosen) return;
            var player = other.GetComponentInParent<PlayerHealth>();
            if (player != null && Vector3.Dot(player.transform.position - transform.position, transform.forward) < 0f)
                fork.HidePreview();
        }
    }
}
