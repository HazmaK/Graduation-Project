using RetroFPS.Pause;
using RetroFPS.Presentation;
using TMPro;
using UnityEngine;

namespace RetroFPS.UI.HUD
{
    /// <summary>Displays base health and source-dependent overheal as a separate numeric piece.</summary>
    public sealed class HealthHudView : MonoBehaviour
    {
        [SerializeField] private HudConfig config;
        [SerializeField] private HudTheme theme;
        [SerializeField] private TMP_Text currentText, overflowText;
        [SerializeField] private GameObject overflowGroup, warningChip;
        [SerializeField] private UnityEngine.UI.Image fill, leadingTick, lowBorder, damageEdge;
        [SerializeField] private UnityEngine.UI.Image damageBufferFill;
        [SerializeField] private UnityEngine.UI.Image overhealFill;
        private readonly HealthDisplayModel model = new HealthDisplayModel();
        private readonly char[] digits = new char[256];
        private bool low, reduceMotion, initialized, textDirty;
        private float damageUntil, bufferFill = 1f, bufferHoldUntil;

        /// <summary>Preallocates the TMP buffers before the initial gameplay snapshot.</summary>
        public void Initialize()
        {
            if (initialized) return;
            initialized = true;
            HudText.Prewarm(currentText); HudText.Prewarm(overflowText);
            textDirty = true;
            if (damageEdge != null) damageEdge.enabled = false;
        }

        /// <summary>Applies a health mutation without formatting or allocations.</summary>
        public void Render(float current, float maximum)
        {
            if (config == null || theme == null) return;
            model.Update(current, maximum);
            if (textDirty || model.NumbersChanged)
            {
                textDirty = false;
                HudText.Template(currentText, "{0}<size=20> / {1}</size>", model.Base, model.Maximum, digits);

                HudText.Template(overflowText, "+{0}", model.Overflow, 0, digits);
                if (overflowGroup != null) overflowGroup.SetActive(model.Overflow > 0);
            }
            if (model.FillChanged)
            {
                float old = fill != null ? fill.fillAmount : 0f;
                if (fill != null) fill.fillAmount = model.BaseFill;
                if (leadingTick != null)
                {
                    bool showTick = model.BaseFill > 0.005f && model.BaseFill < 0.995f;
                    leadingTick.enabled = showTick;
                    if (showTick)
                    {
                        RectTransform tick = leadingTick.rectTransform;
                        Vector2 anchor = tick.anchorMin; anchor.x = model.BaseFill;
                        tick.anchorMin = tick.anchorMax = anchor;
                    }
                }
                if (!reduceMotion && (old - model.BaseFill) > 0.005f && damageEdge != null)
                {
                    RectTransform edge = damageEdge.rectTransform;
                    Vector2 min = edge.anchorMin; min.x = model.BaseFill;
                    Vector2 max = edge.anchorMax; max.x = old;
                    edge.anchorMin = min; edge.anchorMax = max;
                    edge.offsetMin = edge.offsetMax = Vector2.zero;
                    damageEdge.enabled = true; damageUntil = GamePause.UnscaledTime + 0.12f;
                }
                if (model.BaseFill < bufferFill && !reduceMotion)
                    bufferHoldUntil = GamePause.UnscaledTime + 0.18f;
                else
                    bufferFill = model.BaseFill;
                if (damageBufferFill != null) damageBufferFill.fillAmount = bufferFill;
            }
            if (overhealFill != null)
            {
                overhealFill.enabled = model.Overflow > 0;
                overhealFill.fillAmount = model.Maximum > 0 ? Mathf.Clamp01((float)model.Overflow / model.Maximum) : 0f;
            }
            low = HudLowStateRules.IsLowHealth(current, maximum, config.LowHealthPercent);
            if (warningChip != null) warningChip.SetActive(low);
            if (lowBorder != null) lowBorder.enabled = low;
        }

        /// <summary>Immediately removes motion while preserving the low-state warning.</summary>
        public void SetReduceMotion(bool value)
        {
            reduceMotion = value;
            if (value)
            {
                if (damageEdge != null) damageEdge.enabled = false;
                bufferFill = model.BaseFill;
                if (damageBufferFill != null) damageBufferFill.fillAmount = bufferFill;
            }
            if (lowBorder != null && theme != null) lowBorder.color = theme.MenuTheme.Danger;
        }

        private void Update()
        {
            if (low && lowBorder != null && theme != null && config != null && !reduceMotion)
            {
                Color color = theme.MenuTheme.Danger;
                color.a = 0.775f + 0.225f * Mathf.Cos(GamePause.UnscaledTime * Mathf.PI * 2f * config.LowPulseHz);
                lowBorder.color = color;
            }
            if (damageEdge != null && damageEdge.enabled && GamePause.UnscaledTime >= damageUntil) damageEdge.enabled = false;
            if (!reduceMotion && damageBufferFill != null && bufferFill > model.BaseFill && GamePause.UnscaledTime >= bufferHoldUntil)
            {
                bufferFill = Mathf.MoveTowards(bufferFill, model.BaseFill, 1.35f * GamePause.UnscaledDeltaTime);
                damageBufferFill.fillAmount = bufferFill;
            }
        }
    }
}
