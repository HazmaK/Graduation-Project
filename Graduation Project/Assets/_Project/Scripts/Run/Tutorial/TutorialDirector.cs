using RetroFPS.Combat;
using RetroFPS.Meta;
using RetroFPS.Pause;
using RetroFPS.Player;
using RetroFPS.Run.Cards;
using RetroFPS.Run.Tower;
using RetroFPS.Tutorial;
using RetroFPS.Weapons;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RetroFPS.Run.Tutorial
{
    [DefaultExecutionOrder(100)]
    public sealed class TutorialDirector : MonoBehaviour
    {
        [SerializeField] private PlayerMovement playerMovement;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private WeaponController weaponController;
        [SerializeField] private PlayerAmmoInventory ammoInventory;
        [SerializeField] private GameObject[] gates;
        [SerializeField] private GameObject portal;
        [SerializeField] private CardCatalog cardCatalog;
        [SerializeField] private Wave[] waves;
        [SerializeField] private float safeRegenDelay = 2f;
        [SerializeField] private float safeRegenRate = 20f;
        [SerializeField] private float safeRegenFloor = 65f;
        [SerializeField] private int minBoltsSafety = 12;
        [SerializeField] private int minShellsSafety = 6;
        [SerializeField] private float ammoSafetyCheckInterval = 1.25f;

        [System.Serializable]
        public sealed class Wave
        {
            [SerializeField] private GameObject[] actors;
            private IEncounterEnemy[] _cached;
            private bool _usedOriginal;
            public Wave(params GameObject[] enemies) => actors = enemies;
            public int Count => actors.Length;
            public void Cache()
            {
                if (_cached != null) return;
                _cached = new IEncounterEnemy[actors.Length];
                for (int i = 0; i < actors.Length; i++)
                    _cached[i] = actors[i].GetComponent<IEncounterEnemy>();
            }

            public IEncounterEnemy Activate(int i, Transform target)
            {
                GameObject instance;
                IEncounterEnemy enemy;
                if (Application.isPlaying || _usedOriginal)
                {
                    Transform src = actors[i].transform;
                    instance = Object.Instantiate(actors[i], src.position, src.rotation, src.parent);
                    instance.SetActive(true);
                    enemy = instance.GetComponent<IEncounterEnemy>();
                }
                else
                {
                    instance = actors[i];
                    instance.SetActive(true);
                    enemy = _cached != null && i < _cached.Length ? _cached[i] : instance.GetComponent<IEncounterEnemy>();
                }
                if (enemy is BasicEnemyAI ghoul)
                {
                    ghoul.AutoRespawn = false;
                    ghoul.BeginHunt(target, null);
                }
                else if (enemy is FlyingEyeAI eye)
                {
                    eye.AutoRespawn = false;
                    eye.BeginHunt(target, null);
                }
                if (i == actors.Length - 1) _usedOriginal = true;
                return enemy;
            }
        }

        private readonly TutorialFlowState _flow = new TutorialFlowState();
        private bool _guideShownBeforeWaveOne;
        private readonly IEncounterEnemy[] _alive = new IEncounterEnemy[8];
        private System.Action<IEncounterEnemy> _death;
        private readonly string[] _rewardIds = new string[CardInventory.MaxCards];
        private RunState _sandbox;
        private int _count;
        private WeaponSlot _unlocked = WeaponSlot.ExecutionerBlade;
        private PlayerParryController _parry;
        private bool _farShot;
        private bool _listening, _previousPreventDeath, _active, _technique, _latched, _offering;
        private float _delay, _timeSinceDamage, _ammoTimer;
        public TutorialFlowState Flow => _flow;
        public Transform PlayerTransform => playerMovement != null ? playerMovement.transform : null;
        public bool IsLoadingNextScene { get; private set; }

        public void Configure(PlayerMovement movement, PlayerHealth health, WeaponController weapons,
            PlayerAmmoInventory ammo, GameObject[] exits, GameObject towerPortal, CardCatalog catalog, Wave[] encounters)
        {
            playerMovement = movement;
            playerHealth = health;
            weaponController = weapons;
            ammoInventory = ammo;
            gates = exits;
            portal = towerPortal;
            cardCatalog = catalog;
            waves = encounters;
        }

        private void OnEnable()
        {
            if (_listening) return;
            _listening = true;
            TutorialEvents.EnterTutorial();
            _sandbox ??= new RunState(System.Environment.TickCount);
            _sandbox.SetPhase(RunPhase.Tower);
            RunEvents.PublishRun(_sandbox);
            if (Application.isPlaying)
                TowerDirector.ApplyFloorAtmosphere(TowerFloorEscalation.GetProfile(0));
            RunEvents.OnCardOfferResolved += OnResolved;
            if (playerHealth != null)
            {
                _previousPreventDeath = playerHealth.PreventDeath;
                playerHealth.PreventDeath = true;
                playerHealth.OnDamageTaken += OnDamageTaken;
            }
            if (weaponController != null)
            {
                weaponController.OnPrimaryFired += OnPrimary;
                weaponController.EquipUnlockedReward(_unlocked);
                weaponController.SetSlotUnlocked(WeaponSlot.GothicShotgun, _unlocked == WeaponSlot.GothicShotgun);
                weaponController.SetSlotUnlocked(WeaponSlot.RepeaterArbalest, _unlocked != WeaponSlot.ExecutionerBlade);
            }
            if (playerMovement != null) playerMovement.OnGrappleEnded += OnReleased;
            if (playerMovement != null && playerMovement.TryGetComponent(out _parry))
                _parry.OnParrySuccess += OnParry;
            ExecutionerBladeWeapon.OnBladeLungeExecuted += OnLunge;
            ExecutionerBladeWeapon.OnMeteorSlamLandedEvent += OnSlam;
            ArbalestImpalerBolt.OnImpalerDetonated += OnDetonation;
            GothicShotgunWeapon.OnMeatHookLatched += OnHook;
            _death ??= OnDeath;
            if (waves != null) foreach (var wave in waves) wave.Cache();
            for (int i = _count - 1; i >= 0; i--)
            {
                if (!_alive[i].IsAlive) OnDeath(_alive[i]);
                else _alive[i].OnEnemyDeath += _death;
            }
            if (_active || _flow.Next == TutorialStep.Jump) ShowObjective();
            else if (_flow.Next == TutorialStep.Slide) Pin("hud.tutorial.slide.title", "hud.tutorial.slide.body");
        }

        private void OnDestroy() => OnDisable();

        private void OnDisable()
        {
            if (!_listening) return;
            _listening = false;
            if (weaponController != null)
            {
                weaponController.OnPrimaryFired -= OnPrimary;
                weaponController.UnlockAllSlots();
            }
            if (playerHealth != null)
            {
                playerHealth.OnDamageTaken -= OnDamageTaken;
                playerHealth.PreventDeath = _previousPreventDeath;
            }
            if (playerMovement != null) playerMovement.OnGrappleEnded -= OnReleased;
            if (_parry != null) _parry.OnParrySuccess -= OnParry;
            ExecutionerBladeWeapon.OnBladeLungeExecuted -= OnLunge;
            ExecutionerBladeWeapon.OnMeteorSlamLandedEvent -= OnSlam;
            ArbalestImpalerBolt.OnImpalerDetonated -= OnDetonation;
            GothicShotgunWeapon.OnMeatHookLatched -= OnHook;
            RunEvents.OnCardOfferResolved -= OnResolved;
            for (int i = 0; i < _count; i++) _alive[i].OnEnemyDeath -= _death;
            if (RunEvents.CurrentRun == _sandbox)
            {
                if (_offering) RunEvents.CancelCardOffer();
                RunEvents.PublishRun(null);
            }
            _offering = false;
            TutorialEvents.ExitTutorial();
        }

        public void HandleStationExited(TutorialStationTrigger station) { }

        public void HandleStationEntered(TutorialStationTrigger station)
        {
            if (!_listening || station == null || station.Room != _flow.CurrentRoom ||
                station.EnterStep != _flow.Next || _active) return;
            if (station.MarksStepOnEnter)
            {
                if (_flow.Next > TutorialStep.Jump) return;
                Finish();
                if (_flow.Next == TutorialStep.Jump) ShowObjective();
                return;
            }
            if (_flow.Next == TutorialStep.ArbalestPrimary) Unlock(WeaponSlot.RepeaterArbalest);
            if (_flow.Next == TutorialStep.ShotgunHook) Unlock(WeaponSlot.GothicShotgun);
            if (_flow.Next == TutorialStep.Parry && playerHealth != null)
                playerHealth.ConsumeHealthOrOverheal(playerHealth.CurrentHealth - 75f, 75f);
            StartObjective();
        }

        private void Unlock(WeaponSlot slot)
        {
            if (weaponController == null) return;
            _unlocked = slot;
            weaponController.EquipUnlockedReward(slot);
            if (CombatAudio.Instance != null) CombatAudio.Instance.PlayAmmoPickup();
        }

        private static void Pin(string title, string body) => TutorialEvents.SetStationPrompt(true, title, body);

        private void ShowObjective()
        {
            switch (_flow.Next)
            {
                case TutorialStep.Jump: Pin("hud.tutorial.jump.title", "hud.tutorial.jump.body"); break;
                case TutorialStep.BladeLunge: Pin("hud.tutorial.blade_lunge.title", "hud.tutorial.blade_lunge.body"); break;
                case TutorialStep.BladeMeteorSlam: Pin("hud.tutorial.blade_slam.title", "hud.tutorial.blade_slam.body"); break;
                case TutorialStep.ArbalestPrimary: Pin("hud.tutorial.arbalest_primary.title", "hud.tutorial.arbalest_primary.body"); break;
                case TutorialStep.ArbalestSuperDetonate:
                    if (_flow.ArbalestNonSuperClears == 0) Pin("hud.tutorial.arbalest.title", "hud.tutorial.arbalest.body");
                    else Pin("hud.tutorial.arbalest_retry.title", "hud.tutorial.arbalest_retry.body");
                    break;
                case TutorialStep.ShotgunHook: Pin("hud.tutorial.shotgun.title", "hud.tutorial.shotgun.body"); break;
                case TutorialStep.ShotgunBlast: Pin("hud.tutorial.blast.title", "hud.tutorial.blast.body"); break;
                case TutorialStep.Parry: Pin("hud.tutorial.parry.title", "hud.tutorial.parry.body"); break;
                case TutorialStep.WaveOne: Pin("hud.tutorial.wave1.title", "hud.tutorial.wave1.body"); break;
                case TutorialStep.WaveTwo: Pin("hud.tutorial.wave2.title", "hud.tutorial.wave2.body"); break;
                case TutorialStep.Cards: Pin("hud.tutorial.cards.title", "hud.tutorial.cards.body"); break;
                case TutorialStep.EnterTowerPortal: Pin("hud.tutorial.sanctum.title", "hud.tutorial.sanctum.body"); break;
            }
        }

        private void StartObjective()
        {
            if (_flow.Next == TutorialStep.WaveOne && !_guideShownBeforeWaveOne)
            {
                _guideShownBeforeWaveOne = true;
                _active = true;
                if (TutorialEvents.RequestControlsGuide(StartObjective))
                    return;
            }
            _active = true;
            _technique = false;
            ShowObjective();
            int index = _flow.Next switch
            {
                TutorialStep.BladeLunge => 0,
                TutorialStep.BladeMeteorSlam => 1,
                TutorialStep.ArbalestPrimary => 2,
                TutorialStep.ArbalestSuperDetonate => 3 + _flow.ArbalestNonSuperClears,
                TutorialStep.ShotgunHook => 5,
                TutorialStep.ShotgunBlast => _count == 0 ? 5 : -1,
                TutorialStep.Parry => 8 + _flow.UnparriedKills,
                TutorialStep.WaveOne => 6,
                TutorialStep.WaveTwo => 7,
                _ => -1
            };
            if (index < 0) return;
            Wave wave = waves[index];
            for (int i = 0; i < wave.Count; i++)
            {
                var enemy = wave.Activate(i, PlayerTransform);
                enemy.OnEnemyDeath += _death;
                _alive[_count++] = enemy;
            }
        }

        private void OnDeath(IEncounterEnemy enemy)
        {
            for (int i = 0; i < _count; i++)
            {
                if (!ReferenceEquals(enemy, _alive[i])) continue;
                enemy.OnEnemyDeath -= _death;
                _alive[i] = _alive[--_count];
                _alive[_count] = null;
                return;
            }
        }

        private void OnDamageTaken(float _) => _timeSinceDamage = 0f;
        private void OnParry(bool projectile)
        {
            if (projectile) Credit(TutorialStep.Parry);
        }

        private void OnLunge() => Credit(TutorialStep.BladeLunge);

        private void OnSlam(bool hit) => Credit(TutorialStep.BladeMeteorSlam);
        private void OnDetonation(bool super) { if (super) Credit(TutorialStep.ArbalestSuperDetonate); }
        private void Credit(TutorialStep step) { if (_active && _flow.Next == step) _technique = true; }
        private void OnPrimary(WeaponSlot slot)
        {
            if (slot == WeaponSlot.RepeaterArbalest) Credit(TutorialStep.ArbalestPrimary);
            if (slot != WeaponSlot.GothicShotgun || !_active || _flow.CurrentRoom != TutorialRoom.ShotgunHook) return;
            _farShot = true;
            Credit(TutorialStep.ShotgunBlast);
        }

        private void OnHook(bool enemy)
        {
            if (_active && _flow.Next == TutorialStep.ShotgunHook && PlayerTransform.position.z < 122f)
            {
                _latched = true;
                _farShot = false;
            }
        }

        private void OnReleased()
        {
            if (_latched) Credit(TutorialStep.ShotgunHook);
            _latched = false;
        }

        private void Finish()
        {
            _flow.Complete(_flow.Next);
            Flash();
        }

        private void Flash()
        {
            _active = false;
            string title = TutorialEvents.ActiveStationTitleKey;
            TutorialEvents.RaiseStationCompleted(title);
            TutorialEvents.SetStationPrompt(false, null, null);
        }

        // Death callbacks may precede the triggering hit event. Commit only after all Updates.
        private void LateUpdate()
        {
            if (GamePause.IsSimulationBlocked) return;
            if (_delay > 0f)
            {
                _delay -= Time.deltaTime;
                if (_delay <= 0f) StartObjective();
                return;
            }
            if (!_active) return;
            if (_flow.Next == TutorialStep.ShotgunHook)
            {
                if (!_technique || !playerMovement.IsGrounded) return;
                _technique = false;
                if (PlayerTransform.position.z < 122f || PlayerTransform.position.y < 3.9f)
                {
                    _farShot = false;
                    return;
                }
                Finish();
                StartObjective();
                _technique = _farShot;
                return;
            }
            if (_count != 0) return;
            switch (_flow.Next)
            {
                case TutorialStep.BladeLunge:
                case TutorialStep.ArbalestPrimary:
                    if (!_technique)
                    {
                        _active = false;
                        _delay = 1.0f;
                        return;
                    }
                    Finish();
                    _delay = 0.65f;
                    break;
                case TutorialStep.BladeMeteorSlam:
                case TutorialStep.ShotgunBlast:
                    if (!_technique)
                    {
                        _active = false;
                        _delay = 1.0f;
                        return;
                    }
                    int gate = (int)_flow.CurrentRoom;
                    Finish();
                    gates[gate].SetActive(false);
                    break;
                case TutorialStep.ArbalestSuperDetonate:
                    if (_flow.RecordArbalestWaveClear(_technique))
                    {
                        Flash();
                        gates[1].SetActive(false);
                    }
                    else StartObjective();
                    break;
                case TutorialStep.Parry:
                    if (_flow.RecordWatcherKill(_technique))
                    {
                        Flash();
                        _delay = 2f;
                    }
                    else StartObjective();
                    break;
                case TutorialStep.WaveOne:
                    Finish();
                    _delay = 1.2f;
                    break;
                case TutorialStep.WaveTwo:
                    Finish();
                    StartObjective();
                    TryOffer();
                    break;
                case TutorialStep.Cards: TryOffer(); break;
            }
        }

        private void TryOffer()
        {
            if (_offering || !ArenaClearCardOfferDirector.CanTriggerDirectOffer()) return;
            if (!_sandbox.CardOffers.TryRollTower(cardCatalog, _sandbox.Cards, CardRarityMultipliers.One, out var offer)) return;
            _offering = true;
            if (!ArenaClearCardOfferDirector.TriggerDirectOffer(offer, null)) _offering = false;
        }

        private void OnResolved(CurseBlessingDefinition chosen)
        {
            if (!_offering || _flow.Next != TutorialStep.Cards || RunEvents.CurrentRun != _sandbox) return;
            _offering = false;
            Finish();
            portal.SetActive(true);
            StartObjective();
        }

        private void Update()
        {
            if (GamePause.IsSimulationBlocked) return;
            float dt = Time.deltaTime;
            _timeSinceDamage += dt;
            if (playerHealth != null && !playerHealth.IsDead && _timeSinceDamage >= safeRegenDelay &&
                playerHealth.CurrentHealth < safeRegenFloor)
                playerHealth.Heal(Mathf.Min(safeRegenRate * dt, safeRegenFloor - playerHealth.CurrentHealth), false);
            _ammoTimer -= dt;
            if (_ammoTimer > 0f || ammoInventory == null) return;
            _ammoTimer = ammoSafetyCheckInterval;
            if (ammoInventory.CurrentBolts < minBoltsSafety)
                ammoInventory.AddAmmo(AmmoType.Bolts, minBoltsSafety - ammoInventory.CurrentBolts);
            if (ammoInventory.CurrentShells < minShellsSafety)
                ammoInventory.AddAmmo(AmmoType.Shells, minShellsSafety - ammoInventory.CurrentShells);
        }

        public void CompleteTutorialAndEnterTower()
        {
            const string target = TutorialEvents.FallbackTowerSceneName;
            if (!_listening || IsLoadingNextScene || _flow.Next != TutorialStep.EnterTowerPortal ||
                !Application.CanStreamedLevelBeLoaded(target)) return;
            IsLoadingNextScene = true;
            Finish();
            MetaRuntime.LoadIfNeeded();
            MetaRuntime.Profile.MarkTutorialCompleted();
            MetaRuntime.Save();
            CaptureRewards();
            TutorialEvents.RaiseTutorialCompleted();
            SceneManager.LoadSceneAsync(target, LoadSceneMode.Single);
        }

        private void CaptureRewards()
        {
            var cards = _sandbox.Cards;
            var ids = cards.Count == 0 ? null : _rewardIds;
            for (int i = 0; i < cards.Count; i++) ids[i] = cards.Get(i).Id;
            TutorialEvents.SetCarryOverCardIds(ids);
            TutorialEvents.MarkArrivedFromTutorial();
        }
    }
}
