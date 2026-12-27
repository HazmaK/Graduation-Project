using RetroFPS.Pause;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RetroFPS.Run.Tutorial
{
    /// <summary>Offers passage to the Tower from the Sanctum.</summary>
    public sealed class TutorialPortalInteractable : MonoBehaviour
    {
        [SerializeField] private TutorialDirector director;
        [SerializeField] private float interactRadius = 3.2f;
        [SerializeField] private string promptKey = "hud.tutorial.portal.prompt";
        private Transform _player;
        private bool _visible;

        /// <summary>Assigns the portal owner, interaction range and localized prompt.</summary>
        public void Configure(TutorialDirector owner, float radius = 3.2f,
            string worldPromptKey = "hud.tutorial.portal.prompt")
        {
            director = owner;
            interactRadius = radius;
            promptKey = worldPromptKey;
            if (isActiveAndEnabled) CachePlayer();
        }

        private void OnEnable() => CachePlayer();
        private void OnDisable() => ShowPrompt(false);

        private void CachePlayer()
        {
            _player = director != null ? director.PlayerTransform : null;
            if (_player != null) return;
            var movement = FindAnyObjectByType<PlayerMovement>();
            if (movement != null) _player = movement.transform;
        }

        private void ShowPrompt(bool visible)
        {
            if (_visible == visible) return;
            _visible = visible;
            RunEvents.RaiseWorldPromptChanged(visible, visible ? promptKey : null, visible ? string.Empty : null);
        }

        private void Update()
        {
            if (_player == null || director == null || !director.isActiveAndEnabled || director.IsLoadingNextScene)
            {
                ShowPrompt(false);
                return;
            }

            Vector3 delta = _player.position - transform.position;
            ShowPrompt(delta.sqrMagnitude <= interactRadius * interactRadius && Mathf.Abs(delta.y) <= 3.5f);
            if (!_visible || GamePause.IsGameplayInputBlocked) return;
            var keyboard = Keyboard.current;
            var gamepad = Gamepad.current;
            if ((keyboard != null && keyboard.eKey.wasPressedThisFrame) ||
                (gamepad != null && gamepad.buttonWest.wasPressedThisFrame))
                director.CompleteTutorialAndEnterTower();
        }
    }
}
