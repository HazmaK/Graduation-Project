using RetroFPS.Run.Cards;
using RetroFPS.Settings;
using RetroFPS.UI.Menu;
using RetroFPS.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RetroFPS.UI.HUD
{
    /// <summary>Zero-GC HUD indicator pill showing Brief Ember's hot (+40%) or cold (-15%) weapon swap state.</summary>
    public sealed class WeaponBuffHudView : MonoBehaviour
    {
        private const int StateHidden = 0;
        private const int StateHot = 1;
        private const int StateCold = 2;

        private static readonly Color HotBorder = new Color(1f, 0.78f, 0.25f, 1f);
        private static readonly Color HotText = new Color(1f, 0.86f, 0.42f, 1f);
        private static readonly Color HotBg = new Color(0.18f, 0.12f, 0.04f, 0.88f);

        private static readonly Color ColdBorder = new Color(0.85f, 0.18f, 0.22f, 1f);
        private static readonly Color ColdText = new Color(0.98f, 0.48f, 0.48f, 1f);
        private static readonly Color ColdBg = new Color(0.18f, 0.04f, 0.05f, 0.88f);

        [SerializeField] private GameObject pillRoot;
        [SerializeField] private Image backgroundImage;
        [SerializeField] private Image borderImage;
        [SerializeField] private TMP_Text labelText;
        [SerializeField] private StringTable strings;

        private int _lastState = -1;
        private LanguageSetting _cachedLanguage;
        private bool _hasLanguage;

        /// <summary>Hides the pill until Brief Ember is active in a run.</summary>
        public void Initialize()
        {
            _lastState = StateHidden;
            if (pillRoot != null) pillRoot.SetActive(false);
        }

        private void OnEnable()
        {
            _lastState = -1;
            _hasLanguage = false;
            RefreshState();
        }

        private void Update()
        {
            RefreshState();
        }

        private void RefreshState()
        {
            int state = StateHidden;
            if (MechanicalCardEffects.HasBriefEmber)
            {
                float mult = WeaponController.GetBriefEmberMultiplier();
                if (mult > 1.01f) state = StateHot;
                else if (mult < 0.99f) state = StateCold;
            }

            LanguageSetting language = GameSettings.Current.Language;
            if (state == _lastState && _hasLanguage && _cachedLanguage == language) return;

            _lastState = state;
            _cachedLanguage = language;
            _hasLanguage = true;

            if (pillRoot != null) pillRoot.SetActive(state != StateHidden);
            if (state == StateHidden) return;

            bool hot = state == StateHot;
            if (backgroundImage != null) backgroundImage.color = hot ? HotBg : ColdBg;
            if (borderImage != null) borderImage.color = hot ? HotBorder : ColdBorder;
            if (labelText != null)
            {
                labelText.color = hot ? HotText : ColdText;
                if (strings != null)
                    labelText.text = strings.Get(hot ? "hud.buff.ember.hot" : "hud.buff.ember.cold", language);
            }
        }
    }
}
