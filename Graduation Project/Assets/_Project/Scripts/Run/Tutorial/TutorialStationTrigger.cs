using RetroFPS.Tutorial;
using UnityEngine;

namespace RetroFPS.Run.Tutorial
{
    /// <summary>Forwards player crossings to the Proving Grounds director.</summary>
    [RequireComponent(typeof(BoxCollider))]
    public sealed class TutorialStationTrigger : MonoBehaviour
    {
        [SerializeField] private TutorialDirector director;
        [SerializeField] private TutorialRoom room;
        [SerializeField] private bool marksStepOnEnter;
        [SerializeField] private TutorialStep enterStep;
        [SerializeField] private string titleKey;
        [SerializeField] private string bodyKey;
        [SerializeField] private bool clearsOnExit = true;

        /// <summary>Owner of this station.</summary>
        public TutorialDirector Director => director;
        /// <summary>Room occupied on entry.</summary>
        public TutorialRoom Room => room;
        /// <summary>Whether entry alone completes the objective.</summary>
        public bool MarksStepOnEnter => marksStepOnEnter;
        /// <summary>Objective credited on entry when enabled.</summary>
        public TutorialStep EnterStep => enterStep;
        /// <summary>Localized station title key.</summary>
        public string TitleKey => titleKey;
        /// <summary>Localized instruction key.</summary>
        public string BodyKey => bodyKey;
        /// <summary>Whether leaving hides this prompt.</summary>
        public bool ClearsOnExit => clearsOnExit;

        /// <summary>Assigns station text and optional traversal credit.</summary>
        public void Configure(TutorialDirector owner, TutorialRoom targetRoom, string stationTitleKey,
            string stationBodyKey, bool markStepOnEnter = false, TutorialStep stepOnEnter = TutorialStep.Slide,
            bool clearOnExit = true)
        {
            director = owner;
            room = targetRoom;
            titleKey = stationTitleKey;
            bodyKey = stationBodyKey;
            marksStepOnEnter = markStepOnEnter;
            enterStep = stepOnEnter;
            clearsOnExit = clearOnExit;
        }

        private void Awake() => GetComponent<BoxCollider>().isTrigger = true;

        private static bool IsPlayer(Collider other) =>
            other != null && (other.gameObject.layer == GameLayers.Player || other.CompareTag("Player"));

        private void OnTriggerEnter(Collider other)
        {
            if (director != null && IsPlayer(other)) director.HandleStationEntered(this);
        }

        private void OnTriggerExit(Collider other)
        {
            if (director != null && IsPlayer(other)) director.HandleStationExited(this);
        }
    }
}
