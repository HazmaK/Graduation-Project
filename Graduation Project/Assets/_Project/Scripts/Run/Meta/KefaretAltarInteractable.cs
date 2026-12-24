using RetroFPS.Pause;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RetroFPS.Run.Meta
{
    /// <summary>In-world Kefaret Altar interactable that opens the meta-progression modal when the player presses E nearby.</summary>
    [RequireComponent(typeof(SphereCollider))]
    [DisallowMultipleComponent]
    public sealed class KefaretAltarInteractable : MonoBehaviour
    {
        [SerializeField] private Transform floatingCrystal;
        [SerializeField] private float interactionRadius = 3.2f;
        [SerializeField] private float hoverAmplitude = 0.08f;
        [SerializeField] private float hoverSpeed = 2.0f;
        [SerializeField] private float spinSpeed = 36f;

        private SphereCollider _trigger;
        private PlayerHealth _cachedPlayer;
        private PlayerHealth _playerInRange;
        private Vector3 _crystalBaseLocalPos;
        private bool _promptShown;

        /// <summary>Whether the player is currently inside the altar interaction radius.</summary>
        public bool IsPlayerInRange => _playerInRange != null;

        private void Awake()
        {
            _trigger = GetComponent<SphereCollider>();
            if (_trigger != null) _trigger.isTrigger = true;
            if (floatingCrystal != null) _crystalBaseLocalPos = floatingCrystal.localPosition;
        }

        private void Start()
        {
            _cachedPlayer = FindAnyObjectByType<PlayerHealth>();
        }

        private void OnDisable()
        {
            _playerInRange = null;
            SetPrompt(false);
        }

        private void Update()
        {
            if (floatingCrystal != null && !GamePause.IsPaused)
            {
                float offset = Mathf.Sin(Time.time * hoverSpeed) * hoverAmplitude;
                floatingCrystal.localPosition = _crystalBaseLocalPos + Vector3.up * offset;
                floatingCrystal.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.Self);
            }

            UpdatePlayerProximity();

            bool canInteract = CanInteract();
            SetPrompt(canInteract);
            if (!canInteract) return;

            Keyboard keyboard = Keyboard.current;
            Gamepad gamepad = Gamepad.current;
            bool pressed = (keyboard != null && keyboard.eKey.wasPressedThisFrame)
                || (gamepad != null && gamepad.buttonWest.wasPressedThisFrame);
            if (!pressed) return;

            SetPrompt(false);
            RunEvents.RaiseAltarModalOpened();
        }

        private void UpdatePlayerProximity()
        {
            if (_cachedPlayer == null) _cachedPlayer = FindAnyObjectByType<PlayerHealth>();
            if (_cachedPlayer == null) return;

            float radius = Mathf.Max(interactionRadius, _trigger != null ? _trigger.radius : 0f);
            Vector3 delta = _cachedPlayer.transform.position - transform.position;
            bool withinHeight = Mathf.Abs(delta.y) <= 3.5f;
            delta.y = 0f;
            if (withinHeight && delta.sqrMagnitude <= radius * radius)
                _playerInRange = _cachedPlayer;
            else if (_playerInRange == _cachedPlayer)
                _playerInRange = null;
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerHealth health = ResolvePlayer(other);
            if (health != null)
            {
                _cachedPlayer = health;
                _playerInRange = health;
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (_playerInRange != null) return;
            PlayerHealth health = ResolvePlayer(other);
            if (health != null)
            {
                _cachedPlayer = health;
                _playerInRange = health;
            }
        }

        private void OnTriggerExit(Collider other)
        {
            if (_playerInRange == null) return;
            PlayerHealth health = ResolvePlayer(other);
            if (health == _playerInRange)
            {
                _playerInRange = null;
                SetPrompt(false);
            }
        }

        private bool CanInteract()
        {
            if (_playerInRange == null || _playerInRange.IsDead) return false;
            if (GamePause.IsPaused) return false;
            if (RunEvents.IsCardOfferOpen || RunEvents.IsFloorSummaryOpen || RunEvents.IsAltarModalOpen || RunEvents.IsPurifyShrineOpen) return false;
            RunState run = RunEvents.CurrentRun;
            if (run != null && run.Phase != RunPhase.Tower) return false;
            return true;
        }

        private void SetPrompt(bool visible)
        {
            if (_promptShown == visible) return;
            _promptShown = visible;
            RunEvents.RaiseAltarPromptChanged(visible);
        }

        private static PlayerHealth ResolvePlayer(Collider other)
        {
            if (other == null) return null;
            if (other.TryGetComponent(out PlayerHealth direct)) return direct;
            return other.GetComponentInParent<PlayerHealth>();
        }
    }
}
