using UnityEngine;

namespace RetroFPS.Run.Tutorial
{
    /// <summary>Walk-in exit enabled only after the arena offer resolves.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class TutorialPortalInteractable : MonoBehaviour
    {
        [SerializeField] private TutorialDirector director;

        /// <summary>Fits the trigger to the opening between the portal pillars.</summary>
        public void Configure(TutorialDirector owner)
        {
            director = owner;
            var box = GetComponent<BoxCollider>();
            box.isTrigger = true;
            box.center = new Vector3(0f, 2.3f, 0f);
            box.size = new Vector3(3.5f, 4.6f, 2f);
        }

        private void OnEnable() => RunEvents.RaiseWorldPromptChanged(false, null, null);

        private static bool IsPlayer(Collider other) => other != null &&
            (other.gameObject.layer == GameLayers.Player || other.CompareTag("Player"));

        private void OnTriggerEnter(Collider other)
        {
            if (director != null && IsPlayer(other)) director.CompleteTutorialAndEnterTower();
        }
    }
}
