using System.Globalization;
using RetroFPS.Combat;
using RetroFPS.Meta;
using RetroFPS.Settings;
using RetroFPS.UI.Menu;
using TMPro;
using UnityEngine;

namespace RetroFPS.UI.HUD
{
    /// <summary>Zero-GC HUD toast banner announcing completed mini bounties and shard payouts.</summary>
    public sealed class BountyToastView : MonoBehaviour
    {
        private const int QueueCapacity = 8;

        [SerializeField] private GameObject toastRoot;
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text detailText;
        [SerializeField] private StringTable strings;
        [SerializeField] private float displayDuration = 2.8f;
        [SerializeField] private float fadeDuration = 0.25f;

        private readonly MetaBountyId[] _queueIds = new MetaBountyId[QueueCapacity];
        private readonly int[] _queueRewards = new int[QueueCapacity];
        private int _queueHead;
        private int _queueCount;
        private bool _showing;
        private float _timer;
        private bool _subscribed;

        /// <summary>Ensures hidden initial state and subscribes to bounty completion events.</summary>
        public void Initialize()
        {
            Subscribe();
            if (!_showing && toastRoot != null) toastRoot.SetActive(false);
        }

        private void OnEnable()
        {
            Subscribe();
            if (!_showing && toastRoot != null) toastRoot.SetActive(false);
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
            MetaRuntime.OnBountyCompleted += HandleBountyCompleted;
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            MetaRuntime.OnBountyCompleted -= HandleBountyCompleted;
        }

        private void ClearQueue()
        {
            _queueHead = 0;
            _queueCount = 0;
            _showing = false;
            _timer = 0f;
            if (toastRoot != null) toastRoot.SetActive(false);
        }

        private void HandleBountyCompleted(MetaBountyId id, int reward)
        {
            if (_queueCount >= QueueCapacity) return;
            int tail = (_queueHead + _queueCount) % QueueCapacity;
            _queueIds[tail] = id;
            _queueRewards[tail] = reward;
            _queueCount++;
            if (!_showing) ShowNext();
        }

        private void ShowNext()
        {
            if (_queueCount <= 0)
            {
                _showing = false;
                if (toastRoot != null) toastRoot.SetActive(false);
                return;
            }

            MetaBountyId id = _queueIds[_queueHead];
            int reward = _queueRewards[_queueHead];
            _queueHead = (_queueHead + 1) % QueueCapacity;
            _queueCount--;

            LanguageSetting language = GameSettings.Current.Language;
            if (titleText != null && strings != null)
                titleText.text = strings.Get("hud.bounty.toast.title", language);

            if (detailText != null && strings != null)
            {
                string bountyName = strings.Get(MetaBountyCatalog.GetNameKey(id), language);
                string fmt = strings.Get("hud.bounty.toast.detail", language);
                detailText.text = string.Format(CultureInfo.InvariantCulture, fmt, bountyName, reward);
            }

            _showing = true;
            _timer = 0f;
            if (toastRoot != null) toastRoot.SetActive(true);
            if (canvasGroup != null) canvasGroup.alpha = GameSettings.Current.ReduceMotion ? 1f : 0f;

            if (CombatAudio.Instance != null)
                CombatAudio.Instance.PlayAmmoPickup();
        }

        private void Update()
        {
            if (!_showing) return;

            _timer += Time.unscaledDeltaTime;
            float fade = Mathf.Max(0.05f, fadeDuration);
            float total = Mathf.Max(fade * 2f, displayDuration);

            if (canvasGroup != null)
            {
                if (GameSettings.Current.ReduceMotion)
                    canvasGroup.alpha = 1f;
                else if (_timer < fade)
                    canvasGroup.alpha = Mathf.Clamp01(_timer / fade);
                else if (_timer > total - fade)
                    canvasGroup.alpha = Mathf.Clamp01((total - _timer) / fade);
                else
                    canvasGroup.alpha = 1f;
            }

            if (_timer >= total)
                ShowNext();
        }
    }
}
