using RetroFPS.Pause;
using RetroFPS.Presentation;
using RetroFPS.UI.Menu;
using RetroFPS.Weapons;
using RetroFPS.Settings;
using TMPro;
using UnityEngine;

namespace RetroFPS.UI.HUD
{
    /// <summary>Renders dynamic Will pips (2..6) and quantized Counter-Verdict readiness in reserved cells.</summary>
    public sealed class AbilityHudView : MonoBehaviour
    {
        private const int MaxWillPips = 6;

        [SerializeField] private HudConfig config;
        [SerializeField] private HudTheme theme;
        [SerializeField] private StringTable strings;
        [SerializeField] private RectTransform pipRoot;
        [SerializeField] private UnityEngine.UI.Image pipTemplate;
        [SerializeField] private TMP_Text dashCurrent, parryState, hookState;
        [SerializeField] private CanvasGroup parryCell, hookCell;
        [SerializeField] private UnityEngine.UI.Image parryFill, hookFill, activeChip;
        private PlayerMovement movement;
        private PlayerParryController parry;
        private UnityEngine.UI.Image[] pips;
        private RectTransform[] pipTransforms;
        private CooldownDisplayCache dashCache, parryCache;
        private readonly char[] digits = new char[256];
        private string ready, active, cooldown, success, dashFormat;
        private int charges = -1, maximum = -1, activePipCount;
        private float successUntil, dashFlashUntil;
        private bool reduceMotion, showingSuccess, dashTextDirty, stateTextDirty;

        /// <summary>Creates the initial Will pips and retires the legacy hook cooldown cell.</summary>
        public void Initialize(PlayerMovement source, PlayerParryController counter)
        {
            movement = source; parry = counter;
            if (config == null || theme == null || strings == null) return;
            if (pipRoot != null) pipRoot.gameObject.SetActive(movement != null);
            RetireHookCell();
            int count = movement != null ? Mathf.Clamp(movement.MaxDashCharges, 0, MaxWillPips) : 0;
            if (dashCache == null)
            {
                dashCache = new CooldownDisplayCache(config.CooldownFillSteps);
                parryCache = new CooldownDisplayCache(config.CooldownFillSteps);
                RefreshLanguage(GameSettings.Current.Language);
                HudText.Prewarm(dashCurrent);
                HudText.Prewarm(parryState, success);
                dashTextDirty = stateTextDirty = true;
            }
            if (pips == null || activePipCount != count)
            {
                EnsurePipCapacity(count);
            }
            if (pipTemplate != null) pipTemplate.gameObject.SetActive(false);
        }

        /// <summary>Redraws cached words and unchanged counts without restarting success or flash timers.</summary>
        public void RefreshLanguage(LanguageSetting language)
        {
            if (dashCache == null || strings == null) return;
            dashFormat = strings.Get("hud.dash.counter", language);
            ready = strings.Get("hud.parry.ready", language); active = strings.Get("hud.parry.active", language);
            cooldown = strings.Get("hud.parry.cooldown", language); success = strings.Get("hud.parry.success", language);
            dashTextDirty = stateTextDirty = true;
            if (charges >= 0) SetDash(charges, maximum);
            if (showingSuccess && parryState != null) parryState.text = success;
            Poll();
        }

        /// <summary>Retained for HudBindings weapon-change compatibility; Meat Hook now consumes Will pips.</summary>
        public void SetWeapon(WeaponBase weapon) { }

        /// <summary>Snapshots Will charges and dynamically grows/activates pips (2..6) only when max changes.</summary>
        public void SetDash(int current, int max)
        {
            int clampedMax = Mathf.Clamp(max, 0, MaxWillPips);
            if (!dashTextDirty && current == charges && clampedMax == maximum) return;
            dashTextDirty = false;
            if (charges >= 0 && current != charges && !reduceMotion) dashFlashUntil = GamePause.UnscaledTime + 0.12f;
            bool maxChanged = clampedMax != maximum;
            charges = current;
            maximum = clampedMax;
            if (maxChanged) EnsurePipCapacity(clampedMax);
            HudText.Template(dashCurrent, dashFormat, current, clampedMax, digits);
            RenderPips();
        }

        /// <summary>Coalesces the success word in the parry slot for 250 unscaled milliseconds.</summary>
        public void ParrySucceeded(bool projectile)
        {
            if (config == null) return;
            successUntil = GamePause.UnscaledTime + config.ParrySuccessMs * 0.001f;
            showingSuccess = true;
            if (parryState != null) { parryState.text = success; parryState.color = theme.MenuTheme.Text; }
            if (activeChip != null) activeChip.enabled = false;
            if (parryFill != null && !reduceMotion) parryFill.color = theme.MenuTheme.Focus;
        }

        /// <summary>Removes flashes immediately; the success word keeps its original expiry.</summary>
        public void SetReduceMotion(bool value)
        {
            reduceMotion = value; dashFlashUntil = 0f;
            if (parryFill != null && theme != null) parryFill.color = parry != null && parry.IsParrying ? theme.MenuTheme.Focus : theme.MenuTheme.Text;
            RenderPips();
        }

        private void Update() => Poll();
        private void Poll()
        {
            if (dashCache == null) return;
            if (movement != null && dashCache.Update(movement.DashRechargeNormalized)) RenderPips();
            if (dashFlashUntil > 0f && GamePause.UnscaledTime >= dashFlashUntil) { dashFlashUntil = 0f; RenderPips(); }
            bool expired = showingSuccess && GamePause.UnscaledTime >= successUntil;
            if (expired) showingSuccess = false;
            bool visible = parry != null && parry.CounterEnabled;
            bool changed = parryCache.Update(parry != null && parry.IsOnCooldown ? 1f - parry.CooldownNormalized : 1f,
                parry != null && parry.IsParrying, visible);
            if (stateTextDirty || changed || expired)
            {
                if (parryCell != null) parryCell.alpha = visible ? 1f : 0f;
                if (!showingSuccess)
                {
                    if (parryState != null)
                    {
                        parryState.text = parryCache.Active ? active : parryCache.Ready ? ready : cooldown;
                        parryState.color = parryCache.Active ? theme.MenuTheme.Background : theme.MenuTheme.Text;
                    }
                    if (activeChip != null) activeChip.enabled = parryCache.Active;
                    if (parryFill != null) parryFill.color = parryCache.Active ? theme.MenuTheme.Focus : theme.MenuTheme.Text;
                }
                if (parryFill != null) parryFill.fillAmount = parryCache.Active ? 1f : parryCache.Fill;
                RetireHookCell();
            }
            stateTextDirty = false;
        }

        private void RetireHookCell()
        {
            if (hookCell == null) return;
            hookCell.alpha = 0f;
            if (hookCell.gameObject.activeSelf) hookCell.gameObject.SetActive(false);
        }

        private void EnsurePipCapacity(int targetMax)
        {
            activePipCount = Mathf.Clamp(targetMax, 0, MaxWillPips);
            if (pipTemplate == null || pipRoot == null) return;
            int existing = pips != null ? pips.Length : 0;
            if (activePipCount > existing)
            {
                var nextPips = new UnityEngine.UI.Image[activePipCount];
                var nextTransforms = new RectTransform[activePipCount];
                for (int i = 0; i < existing; i++)
                {
                    nextPips[i] = pips[i];
                    nextTransforms[i] = pipTransforms[i];
                }
                for (int i = existing; i < activePipCount; i++)
                {
                    UnityEngine.UI.Image pip = Instantiate(pipTemplate, pipRoot);
                    nextTransforms[i] = pip.rectTransform;
                    Transform fill = pip.transform.Find("Fill");
                    nextPips[i] = fill != null ? fill.GetComponent<UnityEngine.UI.Image>() : pip;
                }
                pips = nextPips;
                pipTransforms = nextTransforms;
            }
            if (pips == null || theme == null) return;
            // Fit authored/dynamic N pips inside the reserved 128px Will cell without overlapping.
            float basePitch = theme.AbilityGlyphSize.x + theme.PipGap;
            float pitch = Mathf.Min(basePitch, 104f / Mathf.Max(1, activePipCount));
            float scale = basePitch > 0f ? Mathf.Clamp(pitch / basePitch, 0.52f, 1f) : 1f;
            Vector3 pipScale = new Vector3(scale, scale, 1f);
            for (int i = 0; i < pips.Length; i++)
            {
                RectTransform pipTransform = pipTransforms[i];
                if (pipTransform == null) continue;
                bool activePip = i < activePipCount;
                if (pipTransform.gameObject.activeSelf != activePip) pipTransform.gameObject.SetActive(activePip);
                if (activePip)
                {
                    Vector2 position = pipTransform.anchoredPosition;
                    position.x = i * pitch;
                    pipTransform.anchoredPosition = position;
                    pipTransform.localScale = pipScale;
                }
            }
        }

        private void RenderPips()
        {
            if (pips == null || theme == null) return;
            bool useSkinGem = theme.Skin != null && theme.Skin.GemDiamondRed != null;
            bool flashing = !reduceMotion && dashFlashUntil > GamePause.UnscaledTime;
            Color tint = flashing ? theme.MenuTheme.Focus : useSkinGem ? Color.white : theme.MenuTheme.Text;
            int count = Mathf.Min(activePipCount, pips.Length);
            for (int i = 0; i < count; i++)
            {
                if (pips[i] == null) continue;
                pips[i].fillAmount = i < charges ? 1f : i == charges && charges < maximum && dashCache != null ? dashCache.Fill : 0f;
                pips[i].color = tint;
            }
        }
    }
}
