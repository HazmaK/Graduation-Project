using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.Combat;
using RetroFPS.Meta;
using RetroFPS.Player;
using RetroFPS.Relics;
using RetroFPS.Run;
using RetroFPS.Run.Cards;
using RetroFPS.Run.Tutorial;
using RetroFPS.Settings;
using RetroFPS.Tutorial;
using RetroFPS.Weapons;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RetroFPS.Tests
{
    /// <summary>Exercises the gameplay directors with isolated profile and settings state.</summary>
    public sealed class TutorialGameplayTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<TutorialHintId> _requests = new List<TutorialHintId>();
        private GameObject _root;
        private TutorialHintDirector _hints;
        private TutorialDirector _director;
        private PlayerHealth _health;
        private PlayerMovement _movement;
        private WeaponController _weapons;
        private GameObject[] _gates;
        private GameObject _portal;

        private sealed class Backend : ISettingsStore, IDisplayApplier, IAudioVolumeApplier
        {
            GameSettingsData ISettingsStore.Load(GameSettingsData defaults) => defaults;
            void ISettingsStore.Write(GameSettingsData data) { }
            void ISettingsStore.Save() { }
            void IDisplayApplier.Apply(WindowModeSetting mode, int width, int height) { }
            void IAudioVolumeApplier.Apply(GameSettingsData data) { }
        }

        // Ordinary MonoBehaviours do not receive play-mode callbacks in EditMode.
        private static void InvokeLifecycle(MonoBehaviour target, string name) =>
            target.GetType().GetMethod(name, Private).Invoke(target, null);

        private static T Listener<T>(object source, string name) where T : Delegate =>
            (T)source.GetType().GetField(name, Private).GetValue(source);

        private GameObject Child(string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(_root.transform);
            return child;
        }

        /// <summary>Uses in-memory settings and a profile that never writes to the player's save.</summary>
        [SetUp]
        public void SetUp()
        {
            TutorialEvents.ResetForTesting();
            MetaRuntime.SetForTesting(new MetaProfileData());
            var backend = new Backend();
            GameSettings.SetServiceForTests(new SettingsService(backend, backend, backend, GameSettingsData.Defaults()));
            _requests.Clear();
            TutorialEvents.OnDiscoveryHintRequested += _requests.Add;
            _root = new GameObject("Tutorial gameplay test");
            _root.SetActive(false);
            _hints = _root.AddComponent<TutorialHintDirector>();
            InvokeLifecycle(_hints, "OnEnable");
        }

        /// <summary>Releases scene objects, listeners and test services even after assertion failures.</summary>
        [TearDown]
        public void TearDown()
        {
            if (_director != null) InvokeLifecycle(_director, "OnDisable");
            if (_hints != null) InvokeLifecycle(_hints, "OnDisable");
            if (_root != null) Object.DestroyImmediate(_root);
            TutorialEvents.ResetForTesting();
            GameSettings.SetServiceForTests(null);
            MetaRuntime.ResetForTesting();
        }

        private static void DiscoverAll()
        {
            RunEvents.RaiseAltarPromptChanged(true);
            try { RunEvents.RaiseCardOfferOpened(default); }
            finally { RunEvents.CancelCardOffer(); }
            RunEvents.ShowTowerChoice("left", "right");
            RunEvents.RaiseActiveRelicChanged(ActiveRelicId.BellOfPenance, 1, 2);
            RunEvents.RaiseActiveRelicChanged(ActiveRelicId.BloodChalice, 1, 2);
            RunEvents.RaiseActiveRelicChanged(ActiveRelicId.CinderFlask, 1, 2);
            RunEvents.RaiseActiveRelicChanged(ActiveRelicId.PurgatoryMirror, 1, 2);
            RunEvents.RaiseActiveRelicChanged(ActiveRelicId.BoneMagnet, 1, 2);
            RunEvents.RaiseBoneKeysChanged(1);
            RunEvents.RaisePurifyPromptChanged(true);
            RunEvents.RaiseEnteredAraf();
        }

        /// <summary>Checks each event mapping, persistence, duplicate suppression and reset.</summary>
        [Test]
        public void DiscoveriesAreOncePerProfileUntilReset()
        {
            var expected = new[]
            {
                TutorialHintId.KefaretAltar, TutorialHintId.CurseBlessingCards, TutorialHintId.OathFork,
                TutorialHintId.RelicBellOfPenance, TutorialHintId.RelicBloodChalice, TutorialHintId.RelicCinderFlask,
                TutorialHintId.RelicPurgatoryMirror, TutorialHintId.RelicBoneMagnet,
                TutorialHintId.BoneKeyAndReliquary, TutorialHintId.PurificationShrine, TutorialHintId.ArafSecondChance
            };
            DiscoverAll();
            DiscoverAll();
            CollectionAssert.AreEqual(expected, _requests);
            foreach (var id in expected) Assert.IsTrue(MetaRuntime.Profile.HasSeenTutorialHint(id));
            MetaRuntime.Profile.ResetTutorialHints();
            _requests.Clear();
            DiscoverAll();
            CollectionAssert.AreEqual(expected, _requests);
        }

        /// <summary>Suppression must leave every discovery available for later.</summary>
        [TestCase(true), TestCase(false)]
        public void SuppressionDoesNotConsumeHints(bool inTutorial)
        {
            if (inTutorial) TutorialEvents.EnterTutorial();
            else GameSettings.Service.SetShowTutorialHints(false);
            DiscoverAll();
            Assert.IsEmpty(_requests);
            if (inTutorial) TutorialEvents.ExitTutorial();
            else GameSettings.Service.SetShowTutorialHints(true);
            DiscoverAll();
            Assert.AreEqual(11, _requests.Count);
        }

        /// <summary>Only visible reliquary prompts share the bone key discovery.</summary>
        [TestCase("hud.prompt.locked_open")]
        [TestCase("hud.prompt.locked_need_key")]
        [TestCase("hud.prompt.supplies_open")]
        [TestCase("hud.prompt.supplies_need_key")]
        [TestCase("hud.prompt.cursed_open")]
        public void ReliquaryAndKeysShareOneHint(string key)
        {
            RunEvents.RaiseWorldPromptChanged(false, key);
            RunEvents.RaiseWorldPromptChanged(true, "hud.tutorial.parry.title", "hud.tutorial.parry.body");
            RunEvents.RaiseWorldPromptChanged(true, "hud.prompt.relic_take");
            RunEvents.RaiseWorldPromptChanged(true, "hud.prompt.blade_secret_wall");
            RunEvents.RaiseBoneKeysChanged(0);
            RunEvents.RaiseAltarPromptChanged(false);
            RunEvents.RaisePurifyPromptChanged(false);
            RunEvents.ShowTowerChoice(null, null);
            RunEvents.RaiseActiveRelicChanged(ActiveRelicId.None, 0, 0);
            Assert.IsFalse(_hints.TryTriggerHint((TutorialHintId)99));
            Assert.IsEmpty(_requests);
            RunEvents.RaiseWorldPromptChanged(true, key);
            CollectionAssert.AreEqual(new[] { TutorialHintId.BoneKeyAndReliquary }, _requests);
            RunEvents.RaiseBoneKeysChanged(1);
            Assert.AreEqual(1, _requests.Count);
        }

        /// <summary>First card acquisition pins the Card Codex guide until the player opens the ESC Card Codex.</summary>
        [Test]
        public void FirstCardAcquiredPinsCardCodexPromptUntilOpened()
        {
            var card = ScriptableObject.CreateInstance<CurseBlessingDefinition>();
            try
            {
                string completedTitle = null;
                TutorialEvents.OnStationCompleted += title => completedTitle = title;
                var acquired = (Action<CurseBlessingDefinition>)typeof(RunEvents)
                    .GetField(nameof(RunEvents.OnCardAcquired), BindingFlags.Static | BindingFlags.NonPublic)
                    .GetValue(null);
                acquired(card);
                Assert.IsTrue(TutorialEvents.IsStationPromptVisible);
                Assert.AreEqual("hud.hint.card_codex.title", TutorialEvents.ActiveStationTitleKey);
                Assert.IsFalse(MetaRuntime.Profile.HasSeenTutorialHint(TutorialHintId.CardCodex));

                TutorialEvents.RaiseCardCodexOpened();
                Assert.IsFalse(TutorialEvents.IsStationPromptVisible);
                Assert.AreEqual("hud.hint.card_codex.title", completedTitle);
                Assert.IsTrue(MetaRuntime.Profile.HasSeenTutorialHint(TutorialHintId.CardCodex));

                // Subsequent card pickups do not re-pin the codex prompt.
                acquired(card);
                Assert.IsFalse(TutorialEvents.IsStationPromptVisible);
            }
            finally
            {
                Object.DestroyImmediate(card);
            }
        }


        /// <summary>Only the player may cross the walk-in exit, including a tagged child collider.</summary>
        [Test]
        public void WalkInPortalAcceptsLayerOrTagAndIgnoresOtherActors()
        {
            var portal = Child("Exit").AddComponent<TutorialPortalInteractable>();
            portal.Configure(null);
            Assert.IsTrue(portal.GetComponent<BoxCollider>().isTrigger);
            var test = typeof(TutorialPortalInteractable).GetMethod("IsPlayer", BindingFlags.Static | BindingFlags.NonPublic);
            var actor = Child("Actor").AddComponent<BoxCollider>();
            var args = new object[] { actor };
            Assert.AreEqual(false, test.Invoke(null, args));
            actor.gameObject.layer = GameLayers.Player;
            Assert.AreEqual(true, test.Invoke(null, args));
            actor.gameObject.layer = 0;
            actor.gameObject.tag = "Player";
            Assert.AreEqual(true, test.Invoke(null, args));
        }

        private void EnableDirector(bool protectedBefore = false)
        {
            _director = _root.AddComponent<TutorialDirector>();
            _movement = _root.AddComponent<PlayerMovement>();
            _health = _root.AddComponent<PlayerHealth>();
            _health.PreventDeath = protectedBefore;
            _weapons = _root.AddComponent<WeaponController>();
            _gates = new[] { Child("Blade"), Child("Arbalest"), Child("Hook") };
            _portal = Child("Portal");
            _portal.SetActive(false);
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<CardCatalog>(
                "Assets/_Project/Data/Araf/Cards/CardCatalog_Default.asset");
            var waves = new TutorialDirector.Wave[10];
            int[] sizes = { 1, 3, 2, 3, 3, 2, 4, 5, 1, 1 };
            for (int i = 0; i < sizes.Length; i++)
            {
                var enemies = new GameObject[sizes[i]];
                for (int j = 0; j < enemies.Length; j++)
                {
                    enemies[j] = Child("Ghoul");
                    enemies[j].AddComponent<BasicEnemyAI>();
                    enemies[j].SetActive(false);
                }
                waves[i] = new TutorialDirector.Wave(enemies);
            }
            _director.Configure(_movement, _health, _weapons, null, _gates, _portal, catalog, waves);
            InvokeLifecycle(_director, "OnEnable");
        }

        private void Enter(TutorialStep step)
        {
            var station = Child("Station").AddComponent<TutorialStationTrigger>();
            station.Configure(_director, _director.Flow.CurrentRoom, null, null, step <= TutorialStep.Jump, step);
            _director.HandleStationEntered(station);
            _director.HandleStationExited(station);
        }

        private void Clear(int count)
        {
            var alive = ListenerArray();
            Assert.AreEqual(count, typeof(TutorialDirector).GetField("_count", Private).GetValue(_director));
            while (count > 0)
            {
                var enemy = (BasicEnemyAI)alive[--count];
                Assert.IsFalse(enemy.AutoRespawn);
                Listener<Action<IEncounterEnemy>>(enemy, "OnEnemyDeath")(enemy);
            }
        }

        private IEncounterEnemy[] ListenerArray() =>
            (IEncounterEnemy[])typeof(TutorialDirector).GetField("_alive", Private).GetValue(_director);

        private void Tick() => InvokeLifecycle(_director, "LateUpdate");
        private void AdvanceDelay(float expected)
        {
            var field = typeof(TutorialDirector).GetField("_delay", Private);
            Assert.AreEqual(expected, field.GetValue(_director));
            field.SetValue(_director, 0f);
            InvokeLifecycle(_director, "StartObjective");
        }

        [TestCase(true), TestCase(false)]
        public void ProtectionSandboxAndSlotMaskAreScoped(bool previous)
        {
            EnableDirector(previous);
            Assert.IsTrue(_health.PreventDeath);
            Assert.AreEqual(RunPhase.Tower, RunEvents.CurrentRun.Phase);
            Assert.AreEqual(8, ListenerArray().Length);
            Assert.IsFalse(_weapons.IsSlotUnlocked(WeaponSlot.RepeaterArbalest));
            Assert.IsTrue(_weapons.IsSlotUnlocked(WeaponSlot.ExecutionerBlade));
            Assert.IsFalse(_weapons.IsSlotUnlocked(WeaponSlot.GothicShotgun));
            Assert.IsFalse(_weapons.IsSlotUnlocked((WeaponSlot)32));
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                _weapons.SetSlotUnlocked(WeaponSlot.GothicShotgun, (i & 1) == 0);
                _weapons.IsSlotUnlocked(WeaponSlot.ExecutionerBlade);
            }
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.AreEqual(0, allocated);
            InvokeLifecycle(_director, "OnDisable");
            Assert.IsNull(RunEvents.CurrentRun);
            Assert.AreEqual(previous, _health.PreventDeath);
            for (int i = 0; i < 3; i++) Assert.IsTrue(_weapons.IsSlotUnlocked((WeaponSlot)i));
        }

        private void Signal(string method, object arg) =>
            typeof(TutorialDirector).GetMethod(method, Private).Invoke(_director, new[] { arg });

        [TestCase(true), TestCase(false)]
        public void FourSectionsRequireCrossingAndResolveRealOffer(bool pick)
        {
            EnableDirector();
            int shards = MetaRuntime.Profile.SoulShards;
            Enter(TutorialStep.Slide);
            Assert.AreEqual("hud.tutorial.jump.title", TutorialEvents.ActiveStationTitleKey);
            Enter(TutorialStep.Jump);
            Enter(TutorialStep.BladeLunge);
            Clear(1);
            Tick();
            Assert.AreEqual("hud.tutorial.blade_lunge.title", TutorialEvents.ActiveStationTitleKey);
            AdvanceDelay(1.0f);
            InvokeLifecycle(_director, "OnLunge");
            Clear(1);
            Tick();
            AdvanceDelay(0.65f);
            InvokeLifecycle(_director, "OnLunge");
            Signal("OnSlam", true);
            Clear(3);
            Tick();
            Assert.IsFalse(_gates[0].activeSelf);
            Enter(TutorialStep.ArbalestPrimary);
            Assert.IsTrue(_weapons.IsSlotUnlocked(WeaponSlot.RepeaterArbalest));
            Assert.IsFalse(_weapons.IsSlotUnlocked(WeaponSlot.GothicShotgun));
            Signal("OnPrimary", WeaponSlot.RepeaterArbalest);
            Clear(2);
            Tick();
            AdvanceDelay(0.65f);
            Clear(3);
            if (pick) Signal("OnDetonation", true);
            Tick();
            if (!pick)
            {
                Assert.IsTrue(_gates[1].activeSelf);
                Clear(3);
                Tick();
            }
            Assert.IsFalse(_gates[1].activeSelf);
            Enter(TutorialStep.ShotgunHook);
            Assert.IsTrue(_weapons.IsSlotUnlocked(WeaponSlot.GothicShotgun));
            Clear(2);
            Tick();
            Assert.IsTrue(_gates[2].activeSelf);
            _movement.transform.position = new Vector3(0, 4, 109);
            Signal("OnHook", false);
            InvokeLifecycle(_director, "OnReleased");
            _movement.transform.position = new Vector3(0, 4, 124);
            typeof(PlayerMovement).GetField("_isGrounded", Private).SetValue(_movement, true);
            Tick();
            Signal("OnPrimary", WeaponSlot.GothicShotgun);
            Clear(2);
            Tick();
            Assert.IsFalse(_gates[2].activeSelf);
            typeof(PlayerHealth).GetField("_currentHealth", Private).SetValue(_health, 100f);
            Enter(TutorialStep.Parry);
            Assert.AreEqual(75f, _health.CurrentHealth);
            Assert.AreEqual("hud.tutorial.parry.title", TutorialEvents.ActiveStationTitleKey);
            Signal("OnParry", pick);
            Clear(1);
            Tick();
            if (!pick)
            {
                Assert.AreEqual(TutorialStep.Parry, _director.Flow.Next);
                Clear(1);
                Tick();
            }
            Assert.AreEqual(TutorialStep.WaveOne, _director.Flow.Next);
            AdvanceDelay(2f);
            Clear(4);
            Tick();
            AdvanceDelay(1.2f);
            Assert.IsFalse(RunEvents.IsCardOfferOpen);
            Clear(5);
            Tick();
            Assert.IsTrue(RunEvents.IsCardOfferOpen);
            Assert.AreEqual("hud.tutorial.cards.title", TutorialEvents.ActiveStationTitleKey);
            Assert.IsFalse(_portal.activeSelf);
            RunEvents.ResolveCardOffer(pick ? RunEvents.CurrentCardOffer.Get(0) : null);
            Assert.IsTrue(_portal.activeSelf);
            InvokeLifecycle(_director, "CaptureRewards");
            var tower = new RunState(101);
            var catalog = UnityEditor.AssetDatabase.LoadAssetAtPath<CardCatalog>(
                "Assets/_Project/Data/Araf/Cards/CardCatalog_Default.asset");
            var import = typeof(RunDirector).GetMethod("ImportTutorialCards", BindingFlags.Static | BindingFlags.NonPublic);
            var ids = TutorialEvents.ConsumeCarryOverCardIds();
            Assert.AreEqual(pick ? 1 : 0, import.Invoke(null, new object[] { tower, catalog, ids }));
            Assert.AreEqual(pick ? 1 : 0, tower.Cards.Count);
            if (pick)
            {
                Assert.AreSame(RunEvents.CurrentRun.Cards.Get(0), tower.Cards.Get(0));
                Assert.AreEqual(RunEvents.CurrentRun.Stats.Count, tower.Stats.Count);
            }
            Assert.IsNull(TutorialEvents.ConsumeCarryOverCardIds());
            Assert.AreEqual("hud.tutorial.sanctum.title", TutorialEvents.ActiveStationTitleKey);
            Assert.AreEqual(TutorialStep.EnterTowerPortal, _director.Flow.Next);
            Assert.AreEqual("ProceduralTower", TutorialEvents.FallbackTowerSceneName);
            Assert.AreEqual(shards, MetaRuntime.Profile.SoulShards);
        }

        /// <summary>Any Meteor Slam (from JumpPad, Overlook, or Lunge+Slam) unlocks the Blade exit gate once enemies are cleared.</summary>
        [Test]
        public void BladeSlamWithoutMidAirLungeStillOpensExitGate()
        {
            EnableDirector();
            Enter(TutorialStep.Slide);
            Enter(TutorialStep.Jump);
            Enter(TutorialStep.BladeLunge);
            InvokeLifecycle(_director, "OnLunge");
            Clear(1);
            Tick();
            AdvanceDelay(0.65f);
            // Slam from JumpPad/Overlook without pressing Lunge immediately prior.
            Signal("OnSlam", true);
            Clear(3);
            Tick();
            Assert.IsFalse(_gates[0].activeSelf);
            Assert.AreEqual(TutorialStep.ArbalestPrimary, _director.Flow.Next);
        }

        /// <summary>Killing enemies without the required technique respawns the wave until performed.</summary>
        [Test]
        public void KillingEnemiesWithoutTechniqueRespawnsWave()
        {
            EnableDirector();
            Enter(TutorialStep.Slide);
            Enter(TutorialStep.Jump);
            Enter(TutorialStep.BladeLunge);
            InvokeLifecycle(_director, "OnLunge");
            Clear(1);
            Tick();
            AdvanceDelay(0.65f);
            // Kill all 3 pit Ghouls without performing Meteor Slam -> schedules respawn.
            Clear(3);
            Tick();
            Assert.IsTrue(_gates[0].activeSelf);
            Assert.AreEqual(TutorialStep.BladeMeteorSlam, _director.Flow.Next);
            AdvanceDelay(1.0f);
            Assert.AreEqual(3, typeof(TutorialDirector).GetField("_count", Private).GetValue(_director));
            // Now perform Meteor Slam and clear -> exit gate opens.
            Signal("OnSlam", true);
            Clear(3);
            Tick();
            Assert.IsFalse(_gates[0].activeSelf);
            Assert.AreEqual(TutorialStep.ArbalestPrimary, _director.Flow.Next);
        }

        /// <summary>Opening the Kefaret Altar displays per-tab explanations (including Soul Shards) and clears on close.</summary>
        [Test]
        public void AltarTabsShowPerTabExplanationsAndClearOnClose()
        {
            RunEvents.RaiseAltarModalOpened();
            Assert.IsTrue(TutorialEvents.IsStationPromptVisible);
            Assert.AreEqual("hud.hint.altar_tab.0.title", TutorialEvents.ActiveStationTitleKey);

            TutorialEvents.RaiseAltarTabChanged(1);
            Assert.AreEqual("hud.hint.altar_tab.1.title", TutorialEvents.ActiveStationTitleKey);

            TutorialEvents.RaiseAltarTabChanged(2);
            Assert.AreEqual("hud.hint.altar_tab.2.title", TutorialEvents.ActiveStationTitleKey);

            TutorialEvents.RaiseAltarTabChanged(3);
            Assert.AreEqual("hud.hint.altar_tab.3.title", TutorialEvents.ActiveStationTitleKey);

            RunEvents.RaiseAltarModalClosed();
            Assert.IsFalse(TutorialEvents.IsStationPromptVisible);
        }
    }
}
