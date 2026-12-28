using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace RetroFPS.Run.Tower.Tests
{
    public sealed class TowerOathForkTests
    {
        private GameObject _root;
        private TowerOathFork _fork;
        private GameObject _safe;
        private GameObject _risk;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Oath fork");
            _fork = _root.AddComponent<TowerOathFork>();
            _safe = Gates("Left");
            _risk = Gates("Right");
            _fork.Configure(_safe, _risk);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        [TestCase(true)]
        [TestCase(false)]
        public void ChoiceClosesBothEndsAndSurvivesBacktracking(bool risk)
        {
            Assert.IsFalse(_safe.activeSelf);
            Assert.IsFalse(_risk.activeSelf);
            var choices = new List<bool>();
            _fork.Chosen += choices.Add;
            Assert.IsTrue(_fork.TryChoose(risk));
            _root.SetActive(false);
            _root.SetActive(true);
            Assert.IsFalse(_fork.TryChoose(!risk));
            Assert.IsFalse(_fork.TryChoose(risk));
            Assert.IsTrue(_fork.HasChosen);
            Assert.AreEqual(risk, _fork.ChoseRight);
            CollectionAssert.AreEqual(new[] { risk }, choices);
            for (int i = 0; i < 2; i++)
            {
                Assert.AreEqual(risk, _safe.transform.GetChild(i).gameObject.activeInHierarchy);
                Assert.AreEqual(!risk, _risk.transform.GetChild(i).gameObject.activeInHierarchy);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void BothLanesApplyTheAdvertisedRuleToTheBoundEncounter(bool right)
        {
            for (int i = 0; i < TowerOathFork.PairCount; i++)
            {
                var room = Child("Encounter", _root);
                var fork = room.AddComponent<TowerOathFork>();
                fork.Configure(Gates("Left"), Gates("Right"));
                fork.SetPair(i, 0);
                var controller = room.AddComponent<TowerRoomModifierController>();
                controller.BindChoice(fork, null, TowerFloorEscalation.GetProfile(0));
                Assert.IsTrue(fork.TryChoose(right));
                var expected = right ? fork.Right : fork.Left;
                Assert.AreEqual(expected.Kind, controller.Spec.Kind);
                Assert.AreEqual(expected.BonusSoulShards, controller.Spec.BonusSoulShards);
                Assert.IsFalse(fork.TryChoose(!right));
                Assert.AreEqual(expected.Kind, controller.Spec.Kind);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PlayerReceivesOnePreviewAndOneConfirmation(bool risk)
        {
            var preview = Child("Approach", _root).AddComponent<TowerOathTrigger>();
            preview.ConfigurePreview(_fork);
            var lane = Child("Lane", _root).AddComponent<TowerOathTrigger>();
            lane.Configure(_fork, risk);
            Assert.IsTrue(lane.GetComponent<BoxCollider>().isTrigger);
            var nonPlayer = Child("Other", _root).AddComponent<BoxCollider>();
            var player = Child("Player", _root);
            player.AddComponent<PlayerHealth>();
            var body = Child("Body", player).AddComponent<BoxCollider>();
            var enter = typeof(TowerOathTrigger).GetMethod("OnTriggerEnter",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            void Enter(TowerOathTrigger trigger, Collider collider) => enter.Invoke(trigger, new object[] { collider });
            var banners = new List<string>();
            void Record(string title, string subtitle) => banners.Add(title + " " + subtitle);
            void Preview(string left, string right)
            {
                if (left != null) Record(left, right);
            }
            RunEvents.OnTowerChoiceChanged += Preview;
            RunEvents.OnTowerBannerRequested += Record;
            try
            {
                Enter(preview, nonPlayer);
                Enter(lane, nonPlayer);
                Assert.IsEmpty(banners);
                Enter(preview, body);
                Enter(preview, body);
                Assert.IsFalse(_fork.HasChosen);
                Assert.AreEqual(1, banners.Count);
                StringAssert.Contains("SOL • " + _fork.Left.Subtitle, banners[0]);
                StringAssert.Contains("SAĞ • " + _fork.Right.Subtitle, banners[0]);
                Enter(lane, body);
                Enter(lane, body);
                Enter(preview, body);
                Assert.AreEqual(2, banners.Count);
                StringAssert.StartsWith((risk ? _fork.Right : _fork.Left).Title, banners[1]);
                Assert.IsTrue(_fork.HasChosen);
                Assert.AreEqual(risk, _fork.ChoseRight);
            }
            finally
            {
                RunEvents.OnTowerChoiceChanged -= Preview;
                RunEvents.OnTowerBannerRequested -= Record;
            }
        }

        [Test]
        public void FreshRunsCycleUniqueTradesAndRestoreWithoutRerolling()
        {
            var profile = new RetroFPS.Meta.MetaProfileData();
            var pairs = new HashSet<int>();
            for (int i = 0; i < TowerOathFork.PairCount; i++)
            {
                int rotation = profile.TakeTowerOath(TowerOathFork.PairCount);
                Assert.AreEqual(i, rotation);
                profile = JsonUtility.FromJson<RetroFPS.Meta.MetaProfileData>(JsonUtility.ToJson(profile));
                _fork.SetPair(rotation, 0);
                var left = _fork.Left;
                var right = _fork.Right;
                Assert.IsTrue(pairs.Add((1 << (int)left.Kind) | (1 << (int)right.Kind)));
                Assert.AreNotEqual(left.BonusSoulShards, right.BonusSoulShards);
                Assert.IsTrue(left.IsPlayerPact || right.IsPlayerPact);
                foreach (var spec in new[] { left, right })
                {
                    if (spec.IsPlayerPact)
                    {
                        Assert.AreEqual(1f, spec.HealthMultiplier);
                        Assert.AreEqual(1f, spec.DamageMultiplier);
                        Assert.AreEqual(1f, spec.SpeedMultiplier);
                        continue;
                    }
                    Assert.Less(Mathf.Min(spec.SpeedMultiplier, spec.HealthMultiplier, spec.DamageMultiplier), 1f);
                    Assert.Greater(Mathf.Max(spec.SpeedMultiplier, spec.HealthMultiplier, spec.DamageMultiplier), 1f);
                    Assert.AreEqual(1f, spec.SpeedMultiplier * spec.HealthMultiplier * spec.DamageMultiplier, .05f);
                }
                _fork.SetPair(rotation, 1);
                Assert.AreNotEqual(left.Kind, _fork.Right.Kind);
                Assert.AreNotEqual(right.Kind, _fork.Left.Kind);
                Assert.AreNotEqual(left.Kind, _fork.Left.Kind);
                Assert.AreNotEqual(right.Kind, _fork.Right.Kind);
                var run = new RunState(342, rotation);
                var snapshot = RunSaveMapper.Capture(run, "Tower", null, null, null, null);
                var restored = RunSaveMapper.RestoreRunState(
                    JsonUtility.FromJson<RetroFPS.Save.RunSaveData>(JsonUtility.ToJson(snapshot)), null, profile);
                Assert.AreEqual(rotation, restored.TowerOath);
                _fork.SetPair(restored.TowerOath, 0);
                Assert.AreEqual(left.Kind, _fork.Left.Kind);
                Assert.AreEqual(right.Kind, _fork.Right.Kind);
            }
            Assert.AreEqual(0, profile.TakeTowerOath(TowerOathFork.PairCount));
        }

        private GameObject Gates(string name)
        {
            GameObject gates = Child(name, _root);
            Child("Entry", gates).AddComponent<BoxCollider>();
            Child("Exit", gates).AddComponent<BoxCollider>();
            return gates;
        }

        private static GameObject Child(string name, GameObject parent)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent.transform, false);
            return child;
        }
    }
}
