using System;
using System.Collections.Generic;
using NUnit.Framework;
using RetroFPS.Meta;
using RetroFPS.Settings;
using RetroFPS.Tutorial;
using UnityEngine;

namespace RetroFPS.Tests
{
    /// <summary>Verifies tutorial progress, persistence, routing and combat safeguards.</summary>
    public sealed class TutorialCoreAndHintsTests
    {
        /// <summary>Isolates static tutorial listeners between tests.</summary>
        [SetUp, TearDown]
        public void ClearEvents() => TutorialEvents.ResetForTesting();

        /// <summary>Checks every stable profile bit and shared Turkish and English key.</summary>
        [Test]
        public void CatalogHasExactlySevenDiscoveryHints()
        {
            string[] names = Enum.GetNames(typeof(TutorialHintId));
            Assert.AreEqual(7, TutorialHintCatalog.Count);
            Assert.AreEqual(7, names.Length);
            CollectionAssert.DoesNotContain(names, "BladeSecretWall");
            int mask = 0;
            void Check(TutorialHintId id, int index, string slug)
            {
                Assert.AreEqual(index, (int)id);
                Assert.IsTrue(TutorialHintCatalog.IsValid(id));
                int bit = TutorialHintCatalog.GetBit(id);
                Assert.AreEqual(1 << index, bit);
                Assert.AreEqual(0, mask & bit);
                mask |= bit;
                Assert.AreEqual($"hud.hint.{slug}.title", TutorialHintCatalog.GetTitleKey(id));
                Assert.AreEqual($"hud.hint.{slug}.body", TutorialHintCatalog.GetBodyKey(id));
            }
            Check(TutorialHintId.KefaretAltar, 0, "kefaret_altar");
            Check(TutorialHintId.CurseBlessingCards, 1, "curse_cards");
            Check(TutorialHintId.OathFork, 2, "oath_fork");
            Check(TutorialHintId.ActiveRelic, 3, "active_relic");
            Check(TutorialHintId.BoneKeyAndReliquary, 4, "bone_key");
            Check(TutorialHintId.PurificationShrine, 5, "purification_shrine");
            Check(TutorialHintId.ArafSecondChance, 6, "araf_second_chance");
            Assert.AreEqual(127, mask);
            Assert.AreEqual(mask, TutorialHintCatalog.AllValidMask);
        }

        /// <summary>Invalid IDs cannot alias a valid bit or reach subscribers.</summary>
        [TestCase(-1), TestCase(7), TestCase(32)]
        public void RejectsUnknownHints(int value)
        {
            var id = (TutorialHintId)value;
            var profile = new MetaProfileData();
            Assert.IsFalse(TutorialHintCatalog.IsValid(id));
            Assert.AreEqual(0, TutorialHintCatalog.GetBit(id));
            Assert.IsFalse(profile.TryMarkTutorialHintSeen(id));
            Assert.IsFalse(profile.HasSeenTutorialHint(id));
            TutorialEvents.OnDiscoveryHintRequested += _ => Assert.Fail("Unexpected discovery");
            TutorialEvents.RaiseDiscoveryHint(id);
        }

        /// <summary>Checks legacy saves, default values and one-time invitation behavior.</summary>
        [Test]
        public void SchemaTwoRemainsCompatible()
        {
            Assert.AreEqual(2, MetaProfileData.CurrentSchemaVersion);
            var legacy = JsonUtility.FromJson<MetaProfileData>(@"{""schemaVersion"":2,""soulShards"":17}");
            legacy.EnsureValid();
            Assert.AreEqual(17, legacy.SoulShards);
            foreach (var profile in new[] { new MetaProfileData(), legacy })
            {
                Assert.IsFalse(profile.TutorialPrompted);
                Assert.IsFalse(profile.TutorialCompleted);
                Assert.AreEqual(0, profile.SeenTutorialHintsMask);
                Assert.IsTrue(profile.MarkTutorialPrompted());
                Assert.IsTrue(profile.TutorialPrompted);
                Assert.IsFalse(profile.MarkTutorialPrompted());
                Assert.IsFalse(profile.TutorialCompleted);
            }
        }

        /// <summary>Completion implies invitation and survives resetting discovery history.</summary>
        [Test]
        public void ProfileRoundTripsAndDeduplicates()
        {
            var profile = new MetaProfileData();
            Assert.IsTrue(profile.MarkTutorialCompleted());
            Assert.IsTrue(profile.TutorialPrompted);
            Assert.IsFalse(profile.MarkTutorialCompleted());
            Assert.IsFalse(profile.MarkTutorialPrompted());
            foreach (TutorialHintId id in Enum.GetValues(typeof(TutorialHintId)))
            {
                Assert.IsFalse(profile.HasSeenTutorialHint(id));
                Assert.IsTrue(profile.TryMarkTutorialHintSeen(id));
                Assert.IsFalse(profile.TryMarkTutorialHintSeen(id));
            }
            profile = JsonUtility.FromJson<MetaProfileData>(JsonUtility.ToJson(profile));
            Assert.AreEqual(127, profile.SeenTutorialHintsMask);
            Assert.IsTrue(profile.HasSeenTutorialHint(TutorialHintId.OathFork));
            Assert.IsTrue(profile.ResetTutorialHints());
            Assert.IsFalse(profile.ResetTutorialHints());
            Assert.AreEqual(0, profile.SeenTutorialHintsMask);
            Assert.IsTrue(profile.TutorialCompleted && profile.TutorialPrompted);
        }

        /// <summary>Validation strips unknown bits and repairs inconsistent flags.</summary>
        [Test]
        public void RepairsInvalidProfile()
        {
            var profile = JsonUtility.FromJson<MetaProfileData>(
                @"{""tutorialCompleted"":true,""tutorialPrompted"":false,""seenTutorialHintsMask"":-128}");
            profile.EnsureValid();
            Assert.AreEqual(0, profile.SeenTutorialHintsMask);
            Assert.IsTrue(profile.TutorialPrompted);
        }

        private sealed class Backend : ISettingsPreferences, IDisplayApplier, IAudioVolumeApplier
        {
            private readonly Dictionary<string, int> ints = new Dictionary<string, int>();
            float ISettingsPreferences.GetFloat(string key, float fallback) => fallback;
            int ISettingsPreferences.GetInt(string key, int fallback) => ints.TryGetValue(key, out int v) ? v : fallback;
            string ISettingsPreferences.GetString(string key, string fallback) => fallback;
            void ISettingsPreferences.SetFloat(string key, float value) { }
            void ISettingsPreferences.SetInt(string key, int value) => ints[key] = value;
            void ISettingsPreferences.SetString(string key, string value) { }
            void ISettingsPreferences.Save() { }
            void IDisplayApplier.Apply(WindowModeSetting mode, int width, int height) { }
            void IAudioVolumeApplier.Apply(GameSettingsData data) { }
        }

        /// <summary>Exercises the PlayerPrefs adapter without changing user preferences.</summary>
        [Test]
        public void HintsSurviveAllSettingsCopies()
        {
            var backend = new Backend();
            ISettingsPreferences prefs = backend;
            var store = new PlayerPrefsSettingsStore(backend);
            var defaults = GameSettingsData.Defaults();
            Assert.IsTrue(defaults.ShowTutorialHints);
            Assert.IsTrue(store.Load(defaults).ShowTutorialHints);
            prefs.SetInt("showTutorialHints", -1);
            Assert.IsTrue(store.Load(defaults).ShowTutorialHints);
            var service = new SettingsService(store, backend, backend, defaults);
            int changes = 0;
            service.Changed += _ => changes++;
            service.SetShowTutorialHints(false);
            service.SetShowTutorialHints(false);
            Assert.AreEqual(1, changes);
            Assert.AreEqual(0, prefs.GetInt("showTutorialHints", -1));
            Assert.IsFalse(store.Load(defaults).Clamp(defaults).ShowTutorialHints);
            service.SetVolume("musicVolume", 0.1f);
            service.SetSensitivity(0.9f);
            service.SetDifficulty(DifficultySetting.Easy);
            service.SetLanguage(LanguageSetting.Turkish);
            service.SetReduceMotion(true);
            service.SetPostProcessing(false);
            service.RequestDisplay(WindowModeSetting.Windowed, 1280, 720);
            Assert.IsFalse(service.Current.ShowTutorialHints);
            service.RevertDisplay();
            Assert.IsFalse(service.Current.ShowTutorialHints);
            Assert.IsFalse(store.Load(defaults).ShowTutorialHints);
            prefs.SetInt("showTutorialHints", 2);
            Assert.IsFalse(store.Load(service.Current).ShowTutorialHints);
            service.SetShowTutorialHints(true);
            Assert.AreEqual(1, prefs.GetInt("showTutorialHints", -1));
            Assert.IsTrue(store.Load(defaults).ShowTutorialHints);
        }

        /// <summary>Checks room transitions, objective bits and a fresh visit.</summary>
        [Test]
        public void FlowTracksRoomsAndSteps()
        {
            var flow = new TutorialFlowState();
            Assert.AreEqual(TutorialRoom.Movement, flow.CurrentRoom);
            foreach (TutorialRoom room in Enum.GetValues(typeof(TutorialRoom)))
            {
                Assert.AreEqual(room != TutorialRoom.Movement, flow.EnterRoom(room));
                Assert.AreEqual(room, flow.CurrentRoom);
                Assert.IsFalse(flow.EnterRoom(room));
            }
            foreach (TutorialStep step in Enum.GetValues(typeof(TutorialStep)))
            {
                Assert.IsFalse(flow.IsStepDone(step));
                Assert.IsTrue(flow.MarkStep(step));
                Assert.IsTrue(flow.IsStepDone(step));
                Assert.IsFalse(flow.MarkStep(step));
                Assert.AreEqual((2 << (int)step) - 1, flow.CompletedStepsMask);
            }
            Assert.IsTrue(flow.IsTutorialFinished);
            flow.RecordParrySuccess();
            flow.Reset();
            Assert.AreEqual(TutorialRoom.Movement, flow.CurrentRoom);
            Assert.AreEqual(0, flow.CompletedStepsMask);
            Assert.AreEqual(0, flow.ParrySuccessCount);
            Assert.IsFalse(flow.IsTutorialFinished);
        }

        /// <summary>Either parry signal qualifies the next kill.</summary>
        [TestCase(true), TestCase(false)]
        public void ParryClearsOnKill(bool encounterFlag)
        {
            var flow = new TutorialFlowState();
            flow.EnterRoom(TutorialRoom.Parry);
            if (!encounterFlag) flow.RecordParrySuccess();
            Assert.AreEqual(encounterFlag ? 0 : 1, flow.ParrySuccessCount);
            Assert.IsFalse(flow.IsRoom3Cleared);
            Assert.IsTrue(flow.RecordParryRoomKill(encounterFlag));
            Assert.IsTrue(flow.IsRoom3Cleared);
            Assert.AreEqual(0, flow.ParryRoomNonParryKills);
            Assert.IsFalse(flow.IsParryBypassUnlocked);
        }

        /// <summary>Exactly two practice kills unlock the bypass.</summary>
        [Test]
        public void BypassRequiresSecondKill()
        {
            var flow = new TutorialFlowState();
            flow.EnterRoom(TutorialRoom.Parry);
            Assert.IsFalse(flow.RecordParryRoomKill(false));
            Assert.IsFalse(flow.IsRoom3Cleared);
            Assert.IsFalse(flow.IsParryBypassUnlocked);
            Assert.IsTrue(flow.RecordParryRoomKill(false));
            Assert.AreEqual(2, flow.ParryRoomNonParryKills);
            Assert.IsTrue(flow.IsParryBypassUnlocked);
            Assert.IsTrue(flow.IsRoom3Cleared);
            flow.Reset();
            Assert.AreEqual(0, flow.ParryRoomNonParryKills);
            Assert.IsFalse(flow.IsRoom3Cleared);
        }

        /// <summary>Verifies Arbalest, Blade combo and Shotgun room wave progression and two-wave safety bypass.</summary>
        [Test]
        public void WeaponRoomsSupportTechniqueClearAndTwoWaveBypass()
        {
            var flow = new TutorialFlowState();
            flow.EnterRoom(TutorialRoom.Arbalest);
            Assert.IsFalse(flow.RecordArbalestWaveClear(false));
            Assert.IsFalse(flow.IsArbalestRoomCleared);
            Assert.IsTrue(flow.RecordArbalestWaveClear(false));
            Assert.IsTrue(flow.IsArbalestRoomCleared);

            flow.EnterRoom(TutorialRoom.Blade);
            Assert.IsFalse(flow.IsBladeCombosDone);
            flow.MarkStep(TutorialStep.BladeLunge);
            Assert.IsFalse(flow.IsBladeCombosDone);
            flow.MarkStep(TutorialStep.BladeMeteorSlam);
            Assert.IsTrue(flow.IsBladeCombosDone);

            flow.EnterRoom(TutorialRoom.Shotgun);
            Assert.IsFalse(flow.RecordShotgunWaveClear(false));
            Assert.IsFalse(flow.IsShotgunRoomCleared);
            Assert.IsTrue(flow.RecordShotgunWaveClear(true));
            Assert.IsTrue(flow.IsShotgunRoomCleared);

            flow.Reset();
            Assert.IsFalse(flow.IsArbalestRoomCleared);
            Assert.IsFalse(flow.IsBladeCombosDone);
            Assert.IsFalse(flow.IsShotgunRoomCleared);
        }

        /// <summary>Checks routing priority and visible prompt changes during entry and exit.</summary>
        [Test]
        public void RoutesAndSuppressesDuplicatePrompts()
        {
            Assert.AreEqual("ProceduralTower", TutorialEvents.ResolveNextGameplayScene(null));
            Assert.AreEqual("Fallback", TutorialEvents.ResolveNextGameplayScene("Fallback"));
            TutorialEvents.SetNextGameplayScene("Destination");
            Assert.AreEqual("Destination", TutorialEvents.ResolveNextGameplayScene("Fallback"));
            var modes = new List<bool>();
            TutorialEvents.OnTutorialModeChanged += modes.Add;
            int prompts = 0;
            TutorialEvents.OnStationPromptChanged += (visible, title, body) =>
            {
                prompts++;
                Assert.AreEqual(visible, TutorialEvents.IsStationPromptVisible);
                Assert.AreEqual(title, TutorialEvents.ActiveStationTitleKey);
                Assert.AreEqual(body, TutorialEvents.ActiveStationBodyKey);
            };
            TutorialEvents.SetStationPrompt(true, "old", "old");
            TutorialEvents.EnterTutorial();
            Assert.IsTrue(TutorialEvents.IsInTutorial);
            Assert.IsFalse(TutorialEvents.IsStationPromptVisible);
            TutorialEvents.SetStationPrompt(true, "title", "body");
            TutorialEvents.SetStationPrompt(true, "title", "body");
            Assert.AreEqual(3, prompts);
            TutorialEvents.SetStationPrompt(true, "title", "changed");
            Assert.AreEqual("changed", TutorialEvents.ActiveStationBodyKey);
            TutorialEvents.ExitTutorial();
            TutorialEvents.SetStationPrompt(false, "ignored", "ignored");
            Assert.AreEqual(5, prompts);
            Assert.IsFalse(TutorialEvents.IsInTutorial);
            Assert.IsFalse(TutorialEvents.IsStationPromptVisible);
            Assert.IsEmpty(TutorialEvents.ActiveStationTitleKey);
            Assert.IsEmpty(TutorialEvents.ActiveStationBodyKey);
            CollectionAssert.AreEqual(new[] { true, false }, modes);
        }

        /// <summary>Reset silently clears all cached values and subscribers.</summary>
        [Test]
        public void ResetRemovesEveryListener()
        {
            int calls = 0;
            TutorialEvents.OnStationCompleted += key => { Assert.AreEqual("title", key); calls++; };
            TutorialEvents.OnDiscoveryHintRequested += id => { Assert.AreEqual(TutorialHintId.OathFork, id); calls++; };
            TutorialEvents.OnTutorialCompleted += () => calls++;
            TutorialEvents.OnStationPromptChanged += (_, title, body) => calls++;
            TutorialEvents.OnTutorialModeChanged += _ => calls++;
            void Publish()
            {
                TutorialEvents.EnterTutorial();
                TutorialEvents.SetStationPrompt(true, "title", "body");
                TutorialEvents.RaiseStationCompleted("title");
                TutorialEvents.RaiseDiscoveryHint(TutorialHintId.OathFork);
                TutorialEvents.RaiseTutorialCompleted();
            }
            TutorialEvents.SetNextGameplayScene("Tower");
            Publish();
            Assert.AreEqual(5, calls);
            TutorialEvents.ResetForTesting();
            Assert.IsFalse(TutorialEvents.IsInTutorial);
            Assert.IsFalse(TutorialEvents.IsStationPromptVisible);
            Assert.IsEmpty(TutorialEvents.ActiveStationTitleKey);
            Assert.IsEmpty(TutorialEvents.ActiveStationBodyKey);
            Assert.AreEqual("ProceduralTower", TutorialEvents.ResolveNextGameplayScene());
            Publish();
            Assert.AreEqual(5, calls);
        }

        /// <summary>Both combat damage paths honor protection and recover normal death behavior.</summary>
        [TestCase(false), TestCase(true)]
        public void ProtectionPreventsLethalDamage(bool unparryable)
        {
            var player = new GameObject("Tutorial health test");
            var cursorLock = Cursor.lockState;
            bool cursorVisible = Cursor.visible;
            try
            {
                player.SetActive(false);
                var health = player.AddComponent<PlayerHealth>();
                health.ApplySavedSnapshot(50f, 0f);
                int deaths = 0;
                health.OnDied += () => deaths++;
                void Hit()
                {
                    if (unparryable) health.TakeUnparryableDamage(10000f, Vector3.zero, Vector3.up);
                    else health.TakeDamage(10000f, Vector3.zero, Vector3.up);
                }
                health.PreventDeath = true;
                Hit();
                Assert.AreEqual(1f, health.CurrentHealth);
                Assert.IsFalse(health.IsDead);
                Assert.AreEqual(0, deaths);
                health.PreventDeath = false;
                Hit();
                Assert.AreEqual(0f, health.CurrentHealth);
                Assert.IsTrue(health.IsDead);
                Assert.AreEqual(1, deaths);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(player);
                Cursor.lockState = cursorLock;
                Cursor.visible = cursorVisible;
            }
        }
    }
}
