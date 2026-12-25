using RetroFPS.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RetroFPS.UI.Menu
{
    /// <summary>One selection drives hover, bone seal, underline, row band and pressed feedback.</summary>
    public sealed class MenuFocusVisual : MonoBehaviour, ISelectHandler, IDeselectHandler,
        IPointerEnterHandler, IPointerDownHandler, ISubmitHandler
    {
        [SerializeField] private MenuTheme theme;
        [SerializeField] private UnityEngine.UI.Selectable selectable;
        [SerializeField] private TMP_Text label;
        [SerializeField] private UnityEngine.UI.Image sigil;
        [SerializeField] private UnityEngine.UI.Image underline;
        [SerializeField] private UnityEngine.UI.Image rowBand;
        [SerializeField] private UnityEngine.UI.Image sliderFill;
        [SerializeField] private Sprite pressedSigil;
        [SerializeField] private UnityEngine.UI.Shadow pressShadow;
        [SerializeField] private UnityEngine.UI.Image buttonFrame;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite hoverSprite;
        [SerializeField] private Sprite pressedSprite;
        [SerializeField] private bool hideSigilWhenFramed = true;
        private IMenuInputContext controller;
        private readonly MenuTween tween = new MenuTween();
        private Vector2 labelPosition;
        private Vector3 scale;
        private float fromScale = 1f;
        private float toScale = 1f;
        private float pressRemaining;
        private bool focused;
        private Sprite normalSigil;
        private Sprite normalUnderline;

        private void Awake()
        {
            if (label == null) return;
            if (buttonFrame == null && (sigil == null || underline == null)) return;
            labelPosition = label.rectTransform.anchoredPosition;
            scale = Vector3.one;
            normalSigil = sigil != null ? sigil.sprite : null;
            normalUnderline = underline != null ? underline.sprite : null;
            Paint(false);
        }

        private void OnDisable()
        {
            if (label == null) return;
            Paint(false);
            scale = Vector3.one;
            label.rectTransform.localScale = scale;
        }

        /// <summary>Injects the active menu's input gate once at startup.</summary>
        public void Bind(IMenuInputContext owner) => controller = owner;

        /// <summary>Assigns framed button state sprites and refreshes the current visual state.</summary>
        public void SetButtonSprites(Sprite idle, Sprite hover, Sprite pressed)
        {
            idleSprite = idle;
            hoverSprite = hover;
            pressedSprite = pressed;
            if (label != null && theme != null)
            {
                Paint(focused);
            }
            else if (buttonFrame != null)
            {
                Sprite target = focused
                    ? (hoverSprite != null ? hoverSprite : idleSprite)
                    : idleSprite;
                if (target != null) buttonFrame.sprite = target;
                buttonFrame.color = Color.white;
            }
        }

        /// <inheritdoc/>
        public void OnSelect(BaseEventData eventData)
        {
            Paint(true);
            MenuEvents.RaiseUiAudio(UiAudioEventType.Focus);
        }
        /// <inheritdoc/>
        public void OnDeselect(BaseEventData eventData) => Paint(false);
        /// <inheritdoc/>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (controller != null && !controller.InputLocked && selectable.IsInteractable())
                eventData.selectedObject = gameObject;
        }
        /// <inheritdoc/>
        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left && selectable.IsInteractable()
                && controller != null && !controller.InputLocked) Press();
        }
        /// <inheritdoc/>
        public void OnSubmit(BaseEventData eventData)
        {
            if (selectable.IsInteractable() && controller != null && !controller.InputLocked) Press();
        }

        /// <summary>Shows the fixed 80 ms confirmation feedback without a scale pulse.</summary>
        public void Press()
        {
            if (theme == null) return;
            pressRemaining = theme.PressSeconds;
            Vector2 position = labelPosition;
            if (!GameSettings.Current.ReduceMotion) position.y -= theme.PressedOffset;
            if (label != null) label.rectTransform.anchoredPosition = position;
            if (buttonFrame != null)
            {
                Sprite target = pressedSprite != null ? pressedSprite : (hoverSprite != null ? hoverSprite : idleSprite);
                if (target != null) buttonFrame.sprite = target;
                buttonFrame.color = Color.white;
            }
            bool updateSigil = buttonFrame == null || !hideSigilWhenFramed;
            if (updateSigil && sigil != null)
            {
                sigil.sprite = pressedSigil;
                sigil.color = Color.white;
            }
            if (updateSigil && underline != null)
            {
                underline.sprite = null;
                underline.color = theme.Accent;
            }
            if (pressShadow != null) pressShadow.enabled = true;
        }

        private void Paint(bool selected)
        {
            focused = selected;
            if (buttonFrame != null)
            {
                Sprite target = selected
                    ? (hoverSprite != null ? hoverSprite : idleSprite)
                    : idleSprite;
                if (target != null) buttonFrame.sprite = target;
                buttonFrame.color = Color.white;
                bool showSigil = !hideSigilWhenFramed && selected;
                if (sigil != null) sigil.enabled = showSigil;
                if (underline != null) underline.enabled = showSigil;
            }
            else
            {
                if (sigil != null) sigil.enabled = selected;
                if (underline != null) underline.enabled = selected;
            }
            if (rowBand != null) rowBand.enabled = selected;
            if (label != null && theme != null)
            {
                label.color = selected ? theme.Focus : theme.Text;
                label.fontStyle = selected ? FontStyles.Bold : FontStyles.Normal;
                fromScale = label.rectTransform.localScale.x;
                toScale = selected && !GameSettings.Current.ReduceMotion ? theme.FocusScale : 1f;
                tween.Start(MenuTween.ResolveDuration(theme.FocusSeconds, GameSettings.Current.ReduceMotion, false));
            }
            if (sliderFill != null && theme != null) sliderFill.color = selected ? theme.Accent : theme.TextDim;
            if (!selected) ResetPress();
        }

        private void ResetPress()
        {
            pressRemaining = 0f;
            if (label != null) label.rectTransform.anchoredPosition = labelPosition;
            if (buttonFrame != null)
            {
                Sprite target = focused
                    ? (hoverSprite != null ? hoverSprite : idleSprite)
                    : idleSprite;
                if (target != null) buttonFrame.sprite = target;
                buttonFrame.color = Color.white;
            }
            if (sigil != null)
            {
                sigil.color = Color.white; // The generated seal already carries its bone outline and crimson core.
                sigil.sprite = normalSigil;
            }
            if (underline != null)
            {
                underline.color = Color.white;
                underline.sprite = normalUnderline;
            }
            if (pressShadow != null) pressShadow.enabled = false;
        }

        private void Update()
        {
            if (label == null) return;
            if (GameSettings.Current.ReduceMotion)
            {
                label.rectTransform.anchoredPosition = labelPosition;
                scale.x = scale.y = scale.z = 1f;
                label.rectTransform.localScale = scale;
            }
            else if (!tween.Complete)
            {
                tween.Tick(Time.unscaledDeltaTime);
                scale.x = scale.y = scale.z = Mathf.LerpUnclamped(fromScale, toScale, tween.Value);
                label.rectTransform.localScale = scale;
            }
            if (focused && underline != null && underline.enabled)
                underline.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, label.preferredWidth);
            if (pressRemaining <= 0f) return;
            pressRemaining -= Time.unscaledDeltaTime;
            if (pressRemaining <= 0f) ResetPress();
        }
    }
}
