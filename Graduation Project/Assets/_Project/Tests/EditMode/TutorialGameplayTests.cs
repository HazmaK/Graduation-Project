using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using RetroFPS.Combat;
using RetroFPS.Meta;
using RetroFPS.Player;
using RetroFPS.Relics;
using RetroFPS.Run;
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
        private PlayerParryController _parry;
        private BladeSecretWall _seal;
        private GameObject _entry;
        private GameObject _exit;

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
                TutorialHintId.ActiveRelic, TutorialHintId.BoneKeyAndReliquary,
                TutorialHintId.PurificationShrine, TutorialHintId.ArafSecondChance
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
            Assert.AreEqual(7, _requests.Count);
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
            RunEvents.RaiseWorldPromptChanged(true, "hud.tutorial.portal.prompt");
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

        private void EnableDirector(bool protectedBefore = false)
        {
            _director = _root.AddComponent<TutorialDirector>();
            _health = _root.AddComponent<PlayerHealth>();
            _health.PreventDeath = protectedBefore;
            _movement = _root.GetComponent<PlayerMovement>();
            _parry = _root.AddComponent<PlayerParryController>();
            _seal = Child("Seal").AddComponent<BladeSecretWall>();
            _entry = Child("Entry");
            _exit = Child("Exit");
            var prefab = Child("Practice eye");
            prefab.SetActive(false);
            prefab.AddComponent<FlyingEyeAI>();
            _director.Configure(_movement, _health, _parry, _root.AddComponent<WeaponController>(),
                _root.AddComponent<PlayerAmmoInventory>(), _root.AddComponent<PlayerEnergy>(),
                _root.transform, _seal, _entry, _exit, _root.transform, prefab);
            InvokeLifecycle(_director, "OnEnable");
        }

        /// <summary>Both possible prior protection states survive tutorial teardown.</summary>
        [TestCase(false), TestCase(true)]
        public void TutorialOwnsProtectionOnlyWhileEnabled(bool protectedBefore)
        {
            EnableDirector(protectedBefore);
            Assert.IsTrue(TutorialEvents.IsInTutorial);
            Assert.IsTrue(_health.PreventDeath);
            Assert.IsFalse(_entry.activeSelf);
            Assert.IsTrue(_exit.activeSelf);
            InvokeLifecycle(_director, "OnDisable");
            Assert.IsFalse(TutorialEvents.IsInTutorial);
            Assert.AreEqual(protectedBefore, _health.PreventDeath);
            Assert.IsNull(Listener<Action>(_movement, nameof(PlayerMovement.OnSlideStarted)));
        }

        /// <summary>Exercises subscribed movement and weapon events plus the seal poll.</summary>
        [Test]
        public void ActionsCompleteOnlyTheirOwnObjectivesOnce()
        {
            EnableDirector();
            int completions = 0;
            TutorialEvents.OnStationCompleted += _ => completions++;
            var slide = Listener<Action>(_movement, nameof(PlayerMovement.OnSlideStarted));
            slide();
            slide();
            Assert.IsTrue(_director.Flow.IsStepDone(TutorialStep.Slide));
            Listener<Action>(_movement, nameof(PlayerMovement.OnDashStarted))();
            Assert.IsTrue(_director.Flow.IsStepDone(TutorialStep.Dash));
            Listener<Action>(_movement, nameof(PlayerMovement.OnGrappleEnded))();
            Assert.IsTrue(_director.Flow.IsStepDone(TutorialStep.ShotgunHook));
            var detonate = (Action<bool>)typeof(ArbalestImpalerBolt)
                .GetField(nameof(ArbalestImpalerBolt.OnImpalerDetonated), BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(null);
            detonate(false);
            Assert.IsFalse(_director.Flow.IsStepDone(TutorialStep.ArbalestSuperDetonate));
            detonate(true);
            Assert.IsTrue(_director.Flow.IsStepDone(TutorialStep.ArbalestSuperDetonate));
            InvokeLifecycle(_director, "Update");
            Assert.IsFalse(_director.Flow.IsStepDone(TutorialStep.BladeBreakSeal));
            _seal.gameObject.SetActive(false);
            InvokeLifecycle(_director, "Update");
            Assert.IsTrue(_director.Flow.IsStepDone(TutorialStep.BladeBreakSeal));
            Assert.AreEqual(5, completions);
        }

        private GameObject _arbalestGate;
        private GameObject _shotgunGate;

        private void EnableWeaponRooms()
        {
            EnableDirector();
            var ghoul = Child("Practice ghoul");
            ghoul.SetActive(false);
            ghoul.AddComponent<BasicEnemyAI>();
            _arbalestGate = Child("Arbalest gate");
            _shotgunGate = Child("Shotgun gate");
            _arbalestGate.SetActive(false);
            _shotgunGate.SetActive(false);
            var pair = new[] { Child("Left").transform, Child("Right").transform };
            _director.ConfigureWeaponRooms(ghoul, _arbalestGate, pair, pair, pair,
                _shotgunGate, pair[0], pair[1]);
            Assert.IsTrue(_arbalestGate.activeSelf && _shotgunGate.activeSelf);
        }

        private TutorialStationTrigger Enter(TutorialRoom room)
        {
            var station = Child(room.ToString()).AddComponent<TutorialStationTrigger>();
            station.Configure(_director, room, string.Empty, string.Empty);
            _director.HandleStationEntered(station);
            return station;
        }

        private static T WeaponEvent<T>(Type weapon, string name) where T : Delegate =>
            (T)weapon.GetField(name, BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

        private IEncounterEnemy[] Pair(string field)
        {
            var slots = (IEncounterEnemy[])typeof(TutorialDirector).GetField(field, Private).GetValue(_director);
            var pair = new[] { slots[0], slots[1] };
            foreach (var enemy in pair)
            {
                Assert.IsNotNull(enemy);
                enemy.EnemyTransform.SetParent(_root.transform);
                if (enemy is BasicEnemyAI ghoul) Assert.IsFalse(ghoul.AutoRespawn);
                else Assert.IsFalse(((FlyingEyeAI)enemy).AutoRespawn);
            }
            Assert.IsNull(slots[2]);
            return pair;
        }

        private static void Kill(IEncounterEnemy enemy) =>
            Listener<Action<IEncounterEnemy>>(enemy, nameof(IEncounterEnemy.OnEnemyDeath))(enemy);

        private void Expire(string field, float delay)
        {
            var timer = typeof(TutorialDirector).GetField(field, Private);
            Assert.AreEqual(delay, (float)timer.GetValue(_director));
            timer.SetValue(_director, 0f);
            InvokeLifecycle(_director, "Update");
        }

        /// <summary>A lethal weapon action reports its technique after damage dispatches both deaths.</summary>
        [TestCase(TutorialRoom.Arbalest), TestCase(TutorialRoom.Shotgun)]
        public void LethalTechniqueCancelsRetry(TutorialRoom room)
        {
            EnableWeaponRooms();
            Enter(room);
            bool shotgun = room == TutorialRoom.Shotgun;
            var pair = Pair(shotgun ? "_shotgunEnemies" : "_arbalestEnemies");
            Kill(pair[0]);
            Kill(pair[1]);
            if (shotgun)
                WeaponEvent<Action<bool>>(typeof(GothicShotgunWeapon), nameof(GothicShotgunWeapon.OnMeatHookLatched))(true);
            else
                WeaponEvent<Action<bool>>(typeof(ArbalestImpalerBolt), nameof(ArbalestImpalerBolt.OnImpalerDetonated))(true);
            Assert.IsFalse((shotgun ? _shotgunGate : _arbalestGate).activeSelf);
            Assert.IsFalse(TutorialEvents.IsStationPromptVisible);
        }

        /// <summary>One missed wave grants a retry. The gate waits for both kills.</summary>
        [TestCase(true), TestCase(false)]
        public void ArbalestRetryOpensGateAfterSecondWave(bool superDetonate)
        {
            EnableWeaponRooms();
            var station = Enter(TutorialRoom.Arbalest);
            var first = Pair("_arbalestEnemies");
            Assert.IsInstanceOf<BasicEnemyAI>(first[0]);
            Assert.IsInstanceOf<BasicEnemyAI>(first[1]);
            Kill(first[0]);
            Kill(first[1]);
            Assert.IsTrue(_arbalestGate.activeSelf);
            _director.HandleStationExited(station);
            _director.HandleStationEntered(station);
            Assert.AreEqual("hud.tutorial.arbalest_retry.title", TutorialEvents.ActiveStationTitleKey);
            Expire("_arbalestRespawnTimer", 1.4f);
            var retry = Pair("_arbalestEnemies");
            Assert.AreNotSame(first[0], retry[0]);
            WeaponEvent<Action<bool>>(typeof(ArbalestImpalerBolt),
                nameof(ArbalestImpalerBolt.OnImpalerDetonated))(superDetonate);
            Kill(retry[0]);
            Assert.IsTrue(_arbalestGate.activeSelf);
            Kill(retry[1]);
            Assert.AreEqual(superDetonate ? 1 : 2, _director.Flow.ArbalestNonSuperClears);
            Assert.IsTrue(_director.Flow.IsArbalestRoomCleared);
            Assert.IsFalse(_arbalestGate.activeSelf);
            Assert.IsFalse(TutorialEvents.IsStationPromptVisible);
        }

        /// <summary>Lunge advances to the slam wave, with a timed fallback for early kills.</summary>
        [TestCase(false), TestCase(true)]
        public void BladeCombosLeadToSeal(bool lateLunge)
        {
            EnableWeaponRooms();
            Enter(TutorialRoom.Blade);
            var first = Pair("_bladeEnemies");
            Assert.AreEqual("hud.tutorial.blade_lunge.title", TutorialEvents.ActiveStationTitleKey);
            var lunge = WeaponEvent<Action>(typeof(ExecutionerBladeWeapon),
                nameof(ExecutionerBladeWeapon.OnBladeLungeExecuted));
            if (!lateLunge) lunge();
            Kill(first[0]);
            Kill(first[1]);
            if (lateLunge) Expire("_bladeAdvanceTimer", 1f);
            var second = Pair("_bladeEnemies");
            Assert.AreNotSame(first[0], second[0]);
            Assert.AreEqual("hud.tutorial.blade_slam.title", TutorialEvents.ActiveStationTitleKey);
            if (lateLunge) lunge();
            Kill(second[0]);
            Kill(second[1]);
            WeaponEvent<Action<bool>>(typeof(ExecutionerBladeWeapon),
                nameof(ExecutionerBladeWeapon.OnMeteorSlamLandedEvent))(true);
            Assert.IsTrue(_director.Flow.IsBladeCombosDone);
            Assert.AreEqual("hud.tutorial.blade.title", TutorialEvents.ActiveStationTitleKey);
            _seal.gameObject.SetActive(false);
            InvokeLifecycle(_director, "Update");
            Assert.IsTrue(_director.Flow.IsStepDone(TutorialStep.BladeBreakSeal));
            Assert.IsFalse(TutorialEvents.IsStationPromptVisible);
        }

        /// <summary>The hook and both mixed-wave kills unlock the bridge, including after a retry.</summary>
        [TestCase(false), TestCase(true)]
        public void ShotgunHookAndClearOpenGate(bool retry)
        {
            EnableWeaponRooms();
            Enter(TutorialRoom.Shotgun);
            var pair = Pair("_shotgunEnemies");
            Assert.IsInstanceOf<BasicEnemyAI>(pair[0]);
            Assert.IsInstanceOf<FlyingEyeAI>(pair[1]);
            if (retry)
            {
                Kill(pair[0]);
                Kill(pair[1]);
                Assert.AreEqual("hud.tutorial.shotgun_retry.title", TutorialEvents.ActiveStationTitleKey);
                Expire("_shotgunRespawnTimer", 1.4f);
                pair = Pair("_shotgunEnemies");
            }
            WeaponEvent<Action<bool>>(typeof(GothicShotgunWeapon), nameof(GothicShotgunWeapon.OnMeatHookLatched))(true);
            Assert.IsTrue(_director.Flow.IsStepDone(TutorialStep.ShotgunHook));
            Kill(pair[1]);
            Assert.IsTrue(_shotgunGate.activeSelf);
            Kill(pair[0]);
            Assert.IsTrue(_director.Flow.IsShotgunRoomCleared);
            Assert.IsFalse(_shotgunGate.activeSelf);
            Assert.IsFalse(TutorialEvents.IsStationPromptVisible);
        }

        private FlyingEyeAI PracticeEye()
        {
            var eye = (FlyingEyeAI)typeof(TutorialDirector).GetField("_activePracticeEye", Private).GetValue(_director);
            Assert.IsTrue(eye != null);
            eye.transform.SetParent(_root.transform);
            Assert.IsFalse(eye.AutoRespawn);
            return eye;
        }

        /// <summary>Verifies immediate parry victory and the timed two-kill bypass.</summary>
        [TestCase(false), TestCase(true)]
        public void ParryRoomOpensBothGatesAfterVictory(bool parried)
        {
            EnableDirector();
            var station = Child("Parry").AddComponent<TutorialStationTrigger>();
            station.Configure(_director, TutorialRoom.Parry, "hud.tutorial.parry.title", "hud.tutorial.parry.body");
            _director.HandleStationEntered(station);
            Assert.IsTrue(_entry.activeSelf && _exit.activeSelf);
            var first = PracticeEye();
            if (parried) Listener<Action<bool>>(_parry, nameof(PlayerParryController.OnParrySuccess))(true);
            Listener<Action<IEncounterEnemy>>(first, nameof(FlyingEyeAI.OnEnemyDeath))(first);
            if (!parried)
            {
                Assert.IsFalse(_director.Flow.IsRoom3Cleared);
                Assert.IsTrue(_exit.activeSelf);
                Assert.AreEqual("hud.tutorial.parry_retry.title", TutorialEvents.ActiveStationTitleKey);
                var timer = typeof(TutorialDirector).GetField("_parryRespawnTimer", Private);
                Assert.Greater((float)timer.GetValue(_director), 0f);
                timer.SetValue(_director, 0f);
                InvokeLifecycle(_director, "Update");
                var second = PracticeEye();
                Assert.AreNotSame(first, second);
                Listener<Action<IEncounterEnemy>>(second, nameof(FlyingEyeAI.OnEnemyDeath))(second);
            }
            Assert.IsTrue(_director.Flow.IsRoom3Cleared);
            Assert.AreEqual(!parried, _director.Flow.IsParryBypassUnlocked);
            Assert.IsFalse(_entry.activeSelf);
            Assert.IsFalse(_exit.activeSelf);
        }

        /// <summary>An incomplete station prompt remains pinned after exit until its objective completes.</summary>
        [Test]
        public void IncompleteStationPromptStaysVisibleAfterExitUntilCompleted()
        {
            EnableDirector();
            var arbalest = Child("Arbalest").AddComponent<TutorialStationTrigger>();
            arbalest.Configure(_director, TutorialRoom.Arbalest,
                "hud.tutorial.arbalest.title", "hud.tutorial.arbalest.body", false, TutorialStep.ArbalestSuperDetonate, true);
            var slide = Child("Slide").AddComponent<TutorialStationTrigger>();
            slide.Configure(_director, TutorialRoom.Movement,
                "hud.tutorial.slide.title", "hud.tutorial.slide.body", false, TutorialStep.Slide, true);

            Listener<Action>(_movement, nameof(PlayerMovement.OnSlideStarted))();
            _director.HandleStationEntered(arbalest);
            Assert.IsTrue(TutorialEvents.IsStationPromptVisible);
            Assert.AreEqual("hud.tutorial.arbalest.title", TutorialEvents.ActiveStationTitleKey);

            // Leaving the trigger before completing the objective must NOT clear the prompt.
            _director.HandleStationExited(arbalest);
            Assert.IsTrue(TutorialEvents.IsStationPromptVisible);
            Assert.AreEqual("hud.tutorial.arbalest.title", TutorialEvents.ActiveStationTitleKey);

            // Re-entering an already-completed trigger must NOT clear the active incomplete prompt.
            _director.HandleStationEntered(slide);
            Assert.IsTrue(TutorialEvents.IsStationPromptVisible);
            Assert.AreEqual("hud.tutorial.arbalest.title", TutorialEvents.ActiveStationTitleKey);

            // Completing the required objective clears the prompt.
            var detonate = (Action<bool>)typeof(ArbalestImpalerBolt)
                .GetField(nameof(ArbalestImpalerBolt.OnImpalerDetonated), BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(null);
            detonate(true);
            Assert.IsFalse(TutorialEvents.IsStationPromptVisible);
        }
    }
}
