using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RetroFPS.UI.HUD
{
    /// <summary>Smoothly scales an action button on pointer hover without allocating.</summary>
    public sealed class UiButtonHoverScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private float hoverScale = 1.04f;
        [SerializeField] private float speed = 16f;
        private Selectable selectable;
        private bool hovered;

        private void Awake() => selectable = GetComponent<Selectable>();

        private void OnDisable()
        {
            hovered = false;
            transform.localScale = Vector3.one;
        }

        /// <inheritdoc/>
        public void OnPointerEnter(PointerEventData eventData) => hovered = true;

        /// <inheritdoc/>
        public void OnPointerExit(PointerEventData eventData) => hovered = false;

        private void Update()
        {
            bool active = hovered && (selectable == null || selectable.IsInteractable());
            float target = active ? hoverScale : 1f;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float current = transform.localScale.x;
            if (Mathf.Abs(current - target) < 0.0005f) return;
            float next = Mathf.Lerp(current, target, 1f - Mathf.Exp(-speed * dt));
            transform.localScale = new Vector3(next, next, 1f);
        }
    }
}
