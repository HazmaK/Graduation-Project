using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RetroFPS.UI.HUD
{
    /// <summary>Interactive Tarot card slot on the left page of <see cref="CardCodexView"/>.</summary>
    public sealed class CardCodexSlotView : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
    {
        [SerializeField] private Image cardBody;
        [SerializeField] private Image cardArt;
        [SerializeField] private Image selectionFrame;
        private CardCodexView owner;
        private int slotIndex;

        /// <summary>Binds this slot to its owning codex view and 0..8 page index.</summary>
        public void Bind(CardCodexView codex, int index)
        {
            owner = codex;
            slotIndex = index;
        }

        /// <summary>Updates the slot artwork for a discovered or face-down undiscovered card.</summary>
        public void Render(bool hasCard, bool discovered, Sprite faceSprite, Sprite backSprite, Sprite artSprite)
        {
            gameObject.SetActive(hasCard);
            if (!hasCard) return;

            if (cardBody != null)
            {
                cardBody.sprite = discovered ? faceSprite : backSprite;
                cardBody.color = discovered ? Color.white : new Color(0.76f, 0.72f, 0.70f, 1f);
                cardBody.enabled = cardBody.sprite != null;
            }
            if (cardArt != null)
            {
                bool showArt = discovered && artSprite != null;
                cardArt.sprite = showArt ? artSprite : null;
                cardArt.color = Color.white;
                cardArt.enabled = showArt;
            }
        }

        /// <summary>Toggles the highlight border around the currently inspected slot.</summary>
        public void SetSelected(bool selected)
        {
            if (selectionFrame != null) selectionFrame.enabled = selected;
        }

        /// <inheritdoc/>
        public void OnPointerEnter(PointerEventData eventData) => owner?.SelectSlot(slotIndex);

        /// <inheritdoc/>
        public void OnPointerClick(PointerEventData eventData) => owner?.SelectSlot(slotIndex);
    }
}
