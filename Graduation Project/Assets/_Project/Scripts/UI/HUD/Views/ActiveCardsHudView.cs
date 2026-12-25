using System.Text;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Settings;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEngine;

namespace RetroFPS.UI.HUD
{
    /// <summary>Six pre-created, event-driven acquired card rows.</summary>
    public sealed class ActiveCardsHudView : MonoBehaviour
    {
        [SerializeField] private StringTable strings;
        [SerializeField] private HudTheme theme;
        [SerializeField] private GameObject list;
        [SerializeField] private TMP_Text[] rows;
        [SerializeField] private UnityEngine.UI.Image[] markers;
        [SerializeField] private RectTransform plate;
        [SerializeField] private TMP_Text setBonusText;
        [SerializeField] private float headerHeight = 32f, rowHeight = 28f, padding = 8f, setBonusHeight = 26f;
        [SerializeField] private Color bodyColor = new Color(0.9098039f, 0.8627451f, 0.7529412f, 1f);
        [SerializeField] private CardAcquiredBannerView banner;
        private readonly StringBuilder setBonusBuilder = new StringBuilder(64);
        private LanguageSetting language;
        private CardInventory _boundInventory;
        private void OnEnable()
        {
            language = GameSettings.Current.Language;
            RunEvents.OnCardAcquired += Acquired;
            RunEvents.OnRunChanged += RunChanged;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            RunEvents.OnDevCardsReset += RefreshSnapshot;
#endif
            GameSettings.Changed += SettingsChanged;
            BindInventory(RunEvents.CurrentRun?.Cards);
            RefreshSnapshot();
        }
        private void OnDisable()
        {
            BindInventory(null);
            RunEvents.OnCardAcquired -= Acquired;
            RunEvents.OnRunChanged -= RunChanged;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            RunEvents.OnDevCardsReset -= RefreshSnapshot;
#endif
            GameSettings.Changed -= SettingsChanged;
        }
        private void BindInventory(CardInventory inventory)
        {
            if (ReferenceEquals(_boundInventory, inventory)) return;
            if (_boundInventory != null) _boundInventory.OnInventoryChanged -= RefreshSnapshot;
            _boundInventory = inventory;
            if (_boundInventory != null) _boundInventory.OnInventoryChanged += RefreshSnapshot;
        }
        private void Acquired(CurseBlessingDefinition card) { RefreshSnapshot(); if (banner != null) banner.Enqueue(card); }
        private void RunChanged(RunState run) { BindInventory(run?.Cards); RefreshSnapshot(); if (banner != null) banner.Clear(); }
        private void SettingsChanged(GameSettingsData data)
        {
            if (language == data.Language) return;
            language = data.Language; RefreshSnapshot();
        }
        /// <summary>Rebuilds only in response to initialization, acquisition, run or language events.</summary>
        public void RefreshSnapshot()
        {
            CardInventory cards = RunEvents.CurrentRun?.Cards;
            int count = cards != null ? cards.Count : 0;
            int visible = rows != null ? Mathf.Min(count, rows.Length) : 0;
            if (list != null) list.SetActive(count > 0);
            bool hasActiveSet = UpdateSetBonusText(cards, visible);
            if (plate != null)
                plate.sizeDelta = new Vector2(plate.sizeDelta.x, padding * 2f + headerHeight + visible * rowHeight + (hasActiveSet ? setBonusHeight : 0f));
            if (rows == null) return;
            for (int i = 0; i < rows.Length; i++)
            {
                TMP_Text row = rows[i];
                if (row == null) continue;
                row.gameObject.SetActive(i < count);
                UnityEngine.UI.Image marker = markers != null && i < markers.Length ? markers[i] : null;
                if (marker != null) marker.gameObject.SetActive(i < count);
                if (i >= count) continue;
                CurseBlessingDefinition card = cards.Get(i);
                row.color = bodyColor;
                if (marker != null)
                {
                    Sprite gem = theme != null && theme.Skin != null ? theme.Skin.GetArchetypeGem((int)card.Archetype) : null;
                    if (gem != null)
                    {
                        marker.sprite = gem;
                        marker.color = Color.white;
                    }
                    else
                    {
                        marker.color = card.AccentColor;
                    }
                }
                row.text = strings != null ? strings.Get(card.NameKey, GameSettings.Current.Language) : string.Empty;
            }
        }
        private bool UpdateSetBonusText(CardInventory cards, int visibleRows)
        {
            if (setBonusText == null) return false;
            if (cards == null || strings == null)
            {
                setBonusText.gameObject.SetActive(false);
                return false;
            }
            setBonusBuilder.Clear();
            LanguageSetting currentLang = GameSettings.Current.Language;
            bool hasActiveSet = false;
            for (int i = 0; i < CardSetBonusCatalog.Count; i++)
            {
                CardArchetype archetype = (CardArchetype)i;
                int tier = cards.GetActiveSetTier(archetype);
                if (tier <= 0) continue;
                if (hasActiveSet) setBonusBuilder.Append("  \u2022  ");
                setBonusBuilder.Append(strings.Get(CardSetBonusCatalog.GetNameKey(archetype), currentLang));
                setBonusBuilder.Append(' ');
                setBonusBuilder.Append(tier);
                setBonusBuilder.Append("/3");
                hasActiveSet = true;
            }
            setBonusText.gameObject.SetActive(hasActiveSet);
            if (hasActiveSet)
            {
                setBonusText.SetText(setBonusBuilder);
                RectTransform rect = setBonusText.rectTransform;
                if (rect != null)
                {
                    float y = padding + headerHeight + visibleRows * rowHeight;
                    rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -y);
                }
            }
            return hasActiveSet;
        }
    }
}
