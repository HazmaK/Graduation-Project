using RetroFPS.Run;
using RetroFPS.Settings;
using TMPro;
using UnityEngine;

namespace RetroFPS.UI.HUD
{
    /// <summary>Zero-GC HUD toast banner announcing Procedural Tower floor titles and room modifiers.</summary>
    [DisallowMultipleComponent]
    public sealed class TowerBannerToastView : MonoBehaviour
    {
        private const int QueueCapacity = 8;

        private struct BannerEntry
        {
            public string Title;
            public string Subtitle;
        }

        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text subtitleText;
        [SerializeField, Min(0.01f)] private float fadeInDuration = 0.25f;
        [SerializeField, Min(0f)] private float holdDuration = 2.8f;
        [SerializeField, Min(0.01f)] private float fadeOutDuration = 0.45f;

        private readonly BannerEntry[] _queue = new BannerEntry[QueueCapacity];
        private int _queueHead;
        private int _queueCount;
        private bool _showing;
        private float _timer;
        private bool _subscribed;
        private bool _choosing;
        private Vector2 _subtitleSize;
        private const float ChoiceExpansion = 88f;
        private RectTransform _bottomRule;

        private void ResizeChoice(float delta)
        {
            if (transform is not RectTransform plate) return;
            plate.sizeDelta += Vector2.up * delta;
            if (_bottomRule == null) _bottomRule = plate.Find("BottomEmberRule") as RectTransform;
            if (_bottomRule != null) _bottomRule.anchoredPosition += Vector2.down * delta;
        }

        /// <summary>Wires serialized UI references from editor builders.</summary>
        public void Configure(CanvasGroup cg, TMP_Text title, TMP_Text subtitle)
        {
            canvasGroup = cg;
            titleText = title;
            subtitleText = subtitle;
        }

        private void OnEnable()
        {
            Subscribe();
            if (!_showing && canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
        }

        private void OnDisable()
        {
            Unsubscribe();
            ClearQueue();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            ClearQueue();
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            RunEvents.OnTowerBannerRequested += HandleBannerRequested;
            RunEvents.OnTowerChoiceChanged += ShowChoice;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            RunEvents.OnTowerBannerRequested -= HandleBannerRequested;
            RunEvents.OnTowerChoiceChanged -= ShowChoice;
            if (_choosing) ShowChoice(null, null);
        }

        private void ShowChoice(string left, string right)
        {
            if (left == null)
            {
                if (!_choosing) return;
                _choosing = false;
                ResizeChoice(-ChoiceExpansion);
                if (subtitleText != null) subtitleText.rectTransform.sizeDelta = _subtitleSize;
                ShowNext();
                return;
            }
            if (!_choosing) ResizeChoice(ChoiceExpansion);
            if (titleText != null) titleText.text = "SONRAKİ SAVAŞ • Diğer yol kapanır";
            if (subtitleText != null)
            {
                var rect = subtitleText.rectTransform;
                if (!_choosing) _subtitleSize = rect.sizeDelta;
                rect.sizeDelta = _subtitleSize + Vector2.up * ChoiceExpansion;
                subtitleText.text = left + "\n\n" + right;
            }
            _choosing = _showing = true;
            if (canvasGroup != null) canvasGroup.alpha = 1f;
        }

        private void ClearQueue()
        {
            for (int i = 0; i < QueueCapacity; i++)
                _queue[i] = default;

            _queueHead = 0;
            _queueCount = 0;
            _showing = false;
            _timer = 0f;

            if (canvasGroup != null)
                canvasGroup.alpha = 0f;
        }

        private void HandleBannerRequested(string title, string subtitle)
        {
            if (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(subtitle))
                return;

            if (_queueCount >= QueueCapacity)
                return;

            int tail = (_queueHead + _queueCount) % QueueCapacity;
            _queue[tail] = new BannerEntry
            {
                Title = title,
                Subtitle = subtitle
            };
            _queueCount++;

            if (!_showing)
                ShowNext();
        }

        private void ShowNext()
        {
            if (_queueCount <= 0)
            {
                _showing = false;
                if (canvasGroup != null)
                    canvasGroup.alpha = 0f;
                return;
            }

            BannerEntry entry = _queue[_queueHead];
            _queue[_queueHead] = default;
            _queueHead = (_queueHead + 1) % QueueCapacity;
            _queueCount--;

            if (titleText != null)
                titleText.text = entry.Title ?? string.Empty;

            if (subtitleText != null)
                subtitleText.text = entry.Subtitle ?? string.Empty;

            _showing = true;
            _timer = 0f;

            if (canvasGroup != null)
            {
                canvasGroup.alpha = GameSettings.Current.ReduceMotion ? 1f : 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
        }

        private void Update()
        {
            if (!_showing || _choosing) return;

            _timer += Time.unscaledDeltaTime;
            float fadeIn = Mathf.Max(0.01f, fadeInDuration);
            float hold = Mathf.Max(0f, holdDuration);
            float fadeOut = Mathf.Max(0.01f, fadeOutDuration);
            float total = fadeIn + hold + fadeOut;

            if (canvasGroup != null)
            {
                if (GameSettings.Current.ReduceMotion)
                    canvasGroup.alpha = 1f;
                else if (_timer < fadeIn)
                    canvasGroup.alpha = Mathf.Clamp01(_timer / fadeIn);
                else if (_timer < fadeIn + hold)
                    canvasGroup.alpha = 1f;
                else
                    canvasGroup.alpha = Mathf.Clamp01((total - _timer) / fadeOut);
            }

            if (_timer >= total)
                ShowNext();
        }
    }
}
