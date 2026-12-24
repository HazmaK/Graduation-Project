using RetroFPS.Run.Cards;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace RetroFPS.UI.HUD
{
    /// <summary>Pointer-only choice surface; all confirmation goes through the offer gate.</summary>
    public sealed class CardOfferChoiceView : MonoBehaviour, IPointerEnterHandler
    {
        [SerializeField] private TMP_Text nameText, boonText, curseText, flavorText, rarityText, archetypeText, setPreviewText;
        [SerializeField] private UnityEngine.UI.Image frame, rarityBorder;
        [SerializeField] private UnityEngine.UI.Button button;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Color commonColor = new Color(0.63f, 0.59f, 0.52f, 1f);
        [SerializeField] private Color rareColor = new Color(0.58f, 0.30f, 0.78f, 1f);
        [SerializeField] private Color relicColor = new Color(1.00f, 0.80f, 0.32f, 1f);
        private CardOfferView owner;
        private int index;
        private bool bound;
        private RectTransform cachedRect;
        private bool hasBaseY;
        private float baseAnchoredY;
        private bool isSelected;
        private bool entranceActive;
        private bool entranceCompleted = true;
        private bool revealStarted;
        private bool confirming;
        private float entranceDelay;
        private float entranceElapsed;
        private float entranceDuration;
        private float entranceSlideOffsetY;

        private void Awake() => EnsureCanvasGroup();

        private CanvasGroup EnsureCanvasGroup()
        {
            if (canvasGroup == null && !TryGetComponent(out canvasGroup))
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            return canvasGroup;
        }
        /// <summary>Localized name cell.</summary>
        public TMP_Text NameText => nameText;
        /// <summary>Localized boon cell.</summary>
        public TMP_Text BoonText => boonText;
        /// <summary>Localized curse cell.</summary>
        public TMP_Text CurseText => curseText;
        /// <summary>Localized flavor cell.</summary>
        public TMP_Text FlavorText => flavorText;
        /// <summary>Localized rarity tier cell.</summary>
        public TMP_Text RarityText => rarityText;
        /// <summary>Localized archetype badge cell.</summary>
        public TMP_Text ArchetypeText => archetypeText;
        /// <summary>Localized set bonus preview badge cell.</summary>
        public TMP_Text SetPreviewText => setPreviewText;
        /// <summary>Always-visible tier-colored border.</summary>
        public UnityEngine.UI.Image RarityBorder => rarityBorder;
        /// <summary>Border and label tint for common cards.</summary>
        public Color CommonColor => commonColor;
        /// <summary>Border and label tint for rare cards.</summary>
        public Color RareColor => rareColor;
        /// <summary>Border and label tint for relic cards.</summary>
        public Color RelicColor => relicColor;
        /// <summary>Binds a pre-created card or refusal surface.</summary>
        public void Bind(CardOfferView view, int selection)
        {
            owner = view; index = selection;
            if (!bound && button != null) { button.onClick.AddListener(Click); bound = true; }
        }
        private void OnDestroy() { if (bound && button != null) button.onClick.RemoveListener(Click); }
        /// <summary>Keeps UGUI submit inactive until the same arm guard permits direct input.</summary>
        public void SetInputReady(bool ready) { if (button != null) button.interactable = ready; }
        /// <summary>Applies the tier label and always-visible tier border color.</summary>
        public void SetRarity(CardRarity rarity, string label)
        {
            Color tint = rarity switch
            {
                CardRarity.Rare => rareColor,
                CardRarity.Relic => relicColor,
                _ => commonColor,
            };
            if (rarityText != null) { rarityText.text = label; rarityText.color = tint; rarityText.enabled = true; }
            if (rarityBorder != null) { rarityBorder.color = tint; rarityBorder.enabled = true; }
        }
        /// <summary>Hides the rarity label and border for surfaces without a tier, such as refusal.</summary>
        public void ClearRarity()
        {
            if (rarityText != null) { rarityText.text = string.Empty; rarityText.enabled = false; }
            if (rarityBorder != null) rarityBorder.enabled = false;
        }
        /// <summary>Applies the archetype badge and optional set-bonus completion preview.</summary>
        public void SetArchetype(string label, Color color, string setPreview)
        {
            if (archetypeText != null)
            {
                bool showLabel = !string.IsNullOrEmpty(label);
                archetypeText.text = showLabel ? label : string.Empty;
                archetypeText.color = color;
                archetypeText.enabled = showLabel;
            }
            if (setPreviewText != null)
            {
                bool showPreview = !string.IsNullOrEmpty(setPreview);
                setPreviewText.text = showPreview ? setPreview : string.Empty;
                setPreviewText.enabled = showPreview;
            }
        }
        /// <summary>Hides archetype and set-bonus preview badges for non-card surfaces.</summary>
        public void ClearArchetype()
        {
            if (archetypeText != null) { archetypeText.text = string.Empty; archetypeText.enabled = false; }
            if (setPreviewText != null) { setPreviewText.text = string.Empty; setPreviewText.enabled = false; }
        }
        /// <summary>Uses both a frame and scale to indicate focus.</summary>
        public void SetSelected(bool selected)
        {
            isSelected = selected;
            if (frame != null) frame.enabled = selected;
            if (!Application.isPlaying)
                transform.localScale = selected ? Vector3.one * 1.025f : Vector3.one;
        }

        /// <summary>Prepares staggered entrance motion and initial opacity before reveal.</summary>
        public void PrepareEntrance(float delaySeconds, float slideOffsetY, bool reduceMotion)
        {
            if (cachedRect == null) cachedRect = transform as RectTransform;
            if (cachedRect != null && !hasBaseY)
            {
                baseAnchoredY = cachedRect.anchoredPosition.y;
                hasBaseY = true;
            }
            confirming = false;
            revealStarted = false;
            entranceDelay = Mathf.Max(0f, delaySeconds);
            entranceElapsed = 0f;
            entranceDuration = reduceMotion ? 0.08f : 0.24f;
            entranceSlideOffsetY = reduceMotion ? 0f : slideOffsetY;
            entranceActive = true;
            entranceCompleted = false;

            CanvasGroup cg = EnsureCanvasGroup();
            if (cg != null) cg.alpha = 0f;

            if (reduceMotion)
            {
                transform.localScale = Vector3.one;
                if (cachedRect != null && hasBaseY)
                {
                    Vector2 pos = cachedRect.anchoredPosition;
                    pos.y = baseAnchoredY;
                    cachedRect.anchoredPosition = pos;
                }
            }
            else
            {
                transform.localScale = Vector3.one * 0.84f;
                if (cachedRect != null && hasBaseY)
                {
                    Vector2 pos = cachedRect.anchoredPosition;
                    pos.y = baseAnchoredY - entranceSlideOffsetY;
                    cachedRect.anchoredPosition = pos;
                }
            }
        }

        /// <summary>Whether the authored resting Y position has been captured.</summary>
        public bool HasBaseY => hasBaseY;
        /// <summary>Authored resting anchored Y position, unaffected by entrance slide offsets.</summary>
        public float BaseAnchoredY => baseAnchoredY;

        /// <summary>Advances the staggered entrance animation and signals the exact frame reveal begins.</summary>
        public void TickEntrance(float unscaledDt, bool reduceMotion, out bool justStartedReveal)
        {
            justStartedReveal = false;
            if (!entranceActive || entranceCompleted || unscaledDt <= 0f) return;

            float dt = unscaledDt;
            if (entranceDelay > 0f)
            {
                entranceDelay -= dt;
                if (entranceDelay > 0f) return;
                dt = -entranceDelay;
                entranceDelay = 0f;
            }

            if (!revealStarted)
            {
                revealStarted = true;
                justStartedReveal = true;
            }

            entranceElapsed += dt;
            float duration = entranceDuration > 0.001f ? entranceDuration : 0.01f;
            float t = Mathf.Clamp01(entranceElapsed / duration);
            CanvasGroup cg = canvasGroup;

            if (reduceMotion)
            {
                if (cg != null) cg.alpha = t;
                transform.localScale = Vector3.one;
            }
            else
            {
                if (cg != null) cg.alpha = Mathf.Clamp01(t * 1.4f);

                float inv = 1f - t;
                float slideEase = 1f - inv * inv * inv;
                if (cachedRect != null && hasBaseY)
                {
                    Vector2 pos = cachedRect.anchoredPosition;
                    pos.y = baseAnchoredY - entranceSlideOffsetY * (1f - slideEase);
                    cachedRect.anchoredPosition = pos;
                }

                // c1 = 3.0 gives EaseOutBack ~1.25 peak, mapping 0.84 -> 1.04 -> 1.00.
                const float c1 = 3.0f;
                const float c3 = c1 + 1f;
                float tm1 = t - 1f;
                float back = 1f + c3 * tm1 * tm1 * tm1 + c1 * tm1 * tm1;
                float scale = 0.84f + 0.16f * back;
                transform.localScale = new Vector3(scale, scale, 1f);
            }

            if (t >= 1f)
            {
                entranceActive = false;
                entranceCompleted = true;
                if (cg != null) cg.alpha = 1f;
                transform.localScale = Vector3.one;
                if (cachedRect != null && hasBaseY)
                {
                    Vector2 pos = cachedRect.anchoredPosition;
                    pos.y = baseAnchoredY;
                    cachedRect.anchoredPosition = pos;
                }
            }
        }

        /// <summary>Smoothly eases hover focus scale once entrance has finished.</summary>
        public void TickHoverScale(float unscaledDt, bool reduceMotion)
        {
            if (!entranceCompleted || confirming || unscaledDt <= 0f) return;
            float target = isSelected ? 1.05f : 1.00f;
            if (reduceMotion)
            {
                transform.localScale = new Vector3(target, target, 1f);
                return;
            }
            float current = transform.localScale.x;
            float next = Mathf.Lerp(current, target, 1f - Mathf.Exp(-18f * unscaledDt));
            transform.localScale = new Vector3(next, next, 1f);
        }

        /// <summary>Applies the confirm beat punch for the chosen card and fade-out for unselected choices.</summary>
        public void ApplyConfirmVisual(float progress01, bool isChosen, bool reduceMotion)
        {
            confirming = true;
            float t = Mathf.Clamp01(progress01);
            CanvasGroup cg = canvasGroup;

            if (isChosen)
            {
                if (cg != null) cg.alpha = 1f;
                if (!reduceMotion)
                {
                    float scale = Mathf.Lerp(1.03f, 1.08f, Mathf.Sin(Mathf.Min(1f, t * 1.25f) * Mathf.PI * 0.5f));
                    transform.localScale = new Vector3(scale, scale, 1f);
                }
            }
            else
            {
                if (cg != null) cg.alpha = 1f - t;
                if (!reduceMotion)
                {
                    float scale = Mathf.Lerp(1f, 0.94f, t);
                    transform.localScale = new Vector3(scale, scale, 1f);
                }
            }
        }

        /// <summary>Restores authored position, scale, and opacity immediately.</summary>
        public void ResetVisualInstant()
        {
            entranceActive = false;
            entranceCompleted = true;
            revealStarted = false;
            confirming = false;
            entranceDelay = 0f;
            entranceElapsed = 0f;

            if (canvasGroup != null) canvasGroup.alpha = 1f;
            transform.localScale = Vector3.one;

            if (cachedRect == null) cachedRect = transform as RectTransform;
            if (cachedRect != null && hasBaseY)
            {
                Vector2 pos = cachedRect.anchoredPosition;
                pos.y = baseAnchoredY;
                cachedRect.anchoredPosition = pos;
            }
        }
        /// <inheritdoc/>
        public void OnPointerEnter(PointerEventData data)
        {
            if (owner != null) owner.Select(index);
        }
        private void Click()
        {
            if (owner == null) return;
            owner.Select(index); owner.Confirm();
        }
    }
}
