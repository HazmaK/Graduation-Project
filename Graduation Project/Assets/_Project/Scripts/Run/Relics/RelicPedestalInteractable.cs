using RetroFPS.Meta;
using RetroFPS.Pause;
using RetroFPS.Relics;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RetroFPS.Run.Relics
{
    internal static class RelicAccess
    {
        private static readonly RaycastHit[] Hit = new RaycastHit[1];

        internal static bool HasSight(Vector3 origin, Vector3 target)
        {
            Vector3 delta = target - origin;
            float distance = delta.magnitude;
            return distance < .001f || Physics.RaycastNonAlloc(origin, delta / distance, Hit,
                distance, GameLayers.GroundMask, QueryTriggerInteraction.Ignore) == 0;
        }
    }

    /// <summary>Shares one prompt and input press among nearby relic objects.</summary>
    [DisallowMultipleComponent]
    public abstract class RelicInteraction : MonoBehaviour
    {
        [SerializeField] private float interactionRadius = 3.2f;
        private static RelicInteraction _nearest;
        private static RelicInteraction _shown;
        private static float _distance;
        private static int _frame = -1;
        private PlayerHealth _player;
        private string _prompt;
        private string _subject;
        private RunState _run;

        protected abstract string Prompt(RunState run);
        protected virtual string Subject => "";
        protected abstract void Interact(RunState run, Transform player);

        protected void Start() => _player = FindAnyObjectByType<PlayerHealth>();

        protected void OnDisable()
        {
            if (_nearest == this) _nearest = null;
            Hide();
        }

        private void Hide()
        {
            if (_shown != this) return;
            _shown = null;
            RunEvents.RaiseWorldPromptChanged(false, "");
        }

        protected void Update()
        {
            if (_frame != Time.frameCount)
            {
                _frame = Time.frameCount;
                _nearest = null;
                _distance = float.PositiveInfinity;
            }
            if (_player == null || _player.IsDead || RunEvents.CurrentRun == null ||
                GamePause.IsGameplayInputBlocked || GamePause.IsSimulationBlocked) return;
            float sq = (_player.transform.position - transform.position).sqrMagnitude;
            if (sq > interactionRadius * interactionRadius || sq >= _distance) return;
            if (!RelicAccess.HasSight(_player.transform.position + Vector3.up, transform.position + Vector3.up)) return;
            _nearest = this;
            _distance = sq;
        }

        protected void LateUpdate()
        {
            if (_nearest != this || _frame != Time.frameCount)
            {
                Hide();
                return;
            }
            RunState run = RunEvents.CurrentRun;
            if (run == null || GamePause.IsGameplayInputBlocked || GamePause.IsSimulationBlocked)
            {
                Hide();
                return;
            }
            string prompt = Prompt(run);
            string subject = Subject;
            if (_shown != this || _run != run || _prompt != prompt || _subject != subject)
            {
                _shown = this;
                _run = run;
                _prompt = prompt;
                _subject = subject;
                RunEvents.RaiseWorldPromptChanged(true, prompt, subject);
            }
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if ((keyboard != null && keyboard.eKey.wasPressedThisFrame) ||
                (pad != null && pad.buttonWest.wasPressedThisFrame)) Interact(run, _player.transform);
        }
    }

    /// <summary>Stores the remaining charge with the relic returned to the pedestal.</summary>
    public sealed class RelicPedestalInteractable : RelicInteraction
    {
        [SerializeField] private ActiveRelicId relicId = ActiveRelicId.BellOfPenance;
        [SerializeField] private Renderer orbRenderer;
        [SerializeField] private Light pedestalLight;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _tint;
        private int _storedCharge = -1;

        /// <summary>Sets the offered relic and its optional visual tint.</summary>
        public void Configure(ActiveRelicId id)
        {
            relicId = id;
            _storedCharge = -1;
            Color color = ActiveRelicCatalog.Get(id).AccentColor;
            if (pedestalLight != null) pedestalLight.color = color;
            if (orbRenderer == null) return;
            if (_tint == null) _tint = new MaterialPropertyBlock();
            orbRenderer.GetPropertyBlock(_tint);
            _tint.SetColor(BaseColor, color);
            _tint.SetColor(Emission, color * 2f);
            orbRenderer.SetPropertyBlock(_tint);
        }

        protected override string Subject => ActiveRelicCatalog.Get(relicId).NameKey;
        protected override string Prompt(RunState run) => run.ActiveRelic.HasRelic
            ? "hud.prompt.relic_swap" : "hud.prompt.relic_take";

        protected override void Interact(RunState run, Transform player)
        {
            int previousCharge = run.ActiveRelic.Charge;
            ActiveRelicId previous = run.ActiveRelic.Equip(relicId, _storedCharge < 0);
            if (_storedCharge > 0) run.ActiveRelic.AddCharge(_storedCharge);
            if (previous == ActiveRelicId.None)
            {
                gameObject.SetActive(false);
                return;
            }
            Configure(previous);
            _storedCharge = previousCharge;
        }

        internal static RelicPedestalInteractable CreateFallback(Transform parent)
        {
            GameObject gem = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            gem.name = "Relic";
            gem.transform.SetParent(parent, false);
            gem.transform.localPosition = Vector3.up;
            gem.transform.localScale = Vector3.one * 0.45f;
            gem.layer = GameLayers.Pickup;
            gem.GetComponent<Collider>().isTrigger = true;
            var pedestal = gem.AddComponent<RelicPedestalInteractable>();
            pedestal.orbRenderer = gem.GetComponent<Renderer>();
            return pedestal;
        }
    }

    /// <summary>Common single-use chest reward and pedestal reveal.</summary>
    public abstract class ReliquaryInteraction : RelicInteraction
    {
        [SerializeField] private Transform lidTransform;
        [SerializeField] private GameObject lockEmblem;
        [SerializeField] private RelicPedestalInteractable pedestal;
        [SerializeField] private GameObject relicPedestalPrefab;

        protected void HideLock()
        {
            if (lockEmblem != null) lockEmblem.SetActive(false);
        }

        protected void Open(RunState run, int shards, bool offerRelic = true)
        {
            enabled = false;
            if (lidTransform != null) lidTransform.gameObject.SetActive(false);
            HideLock();
            MetaRuntime.Profile.AddSoulShards(shards);
            MetaRuntime.Save();
            if (!offerRelic) return;
            if (pedestal == null && relicPedestalPrefab != null)
            {
                GameObject instance = Instantiate(relicPedestalPrefab, transform.position + Vector3.up,
                    transform.rotation, transform);
                pedestal = instance.GetComponentInChildren<RelicPedestalInteractable>(true);
            }
            if (pedestal == null) pedestal = RelicPedestalInteractable.CreateFallback(transform);
            pedestal.Configure(ActiveRelicCatalog.RollRandom(run.GetStream(RunStream.RelicLoot), run.ActiveRelic.Equipped));
            pedestal.gameObject.SetActive(true);
        }
    }
}
