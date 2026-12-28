using NUnit.Framework;
using RetroFPS.Meta;
using UnityEngine;

namespace RetroFPS.Tests.EditMode
{
    /// <summary>Verifies permanent card discovery persistence and deduplication for the Card Codex.</summary>
    public sealed class CardCodexTests
    {
        [TearDown]
        public void TearDown()
        {
            MetaRuntime.ResetForTesting();
        }

        [Test]
        public void DiscoverCardRecordsUniqueIdsAndSurvivesJsonRoundTrip()
        {
            var profile = new MetaProfileData();
            Assert.That(profile.DiscoveredCardCount, Is.EqualTo(0));
            Assert.That(profile.IsCardDiscovered("blood_debt"), Is.False);

            Assert.That(profile.TryDiscoverCard("blood_debt"), Is.True);
            Assert.That(profile.TryDiscoverCard("blood_debt"), Is.False);
            Assert.That(profile.TryDiscoverCard(""), Is.False);
            Assert.That(profile.TryDiscoverCard(null), Is.False);
            Assert.That(profile.TryDiscoverCard("serrated_edge"), Is.True);
            Assert.That(profile.DiscoveredCardCount, Is.EqualTo(2));
            Assert.That(profile.IsCardDiscovered("blood_debt"), Is.True);
            Assert.That(profile.IsCardDiscovered("serrated_edge"), Is.True);

            string json = JsonUtility.ToJson(profile);
            var restored = JsonUtility.FromJson<MetaProfileData>(json);
            restored.EnsureValid();

            Assert.That(restored.DiscoveredCardCount, Is.EqualTo(2));
            Assert.That(restored.IsCardDiscovered("blood_debt"), Is.True);
            Assert.That(restored.IsCardDiscovered("serrated_edge"), Is.True);
            Assert.That(restored.IsCardDiscovered("iron_hide"), Is.False);
        }

        [Test]
        public void MetaRuntimeTryDiscoverCardNotifiesProfileChangedOncePerCard()
        {
            var profile = new MetaProfileData();
            MetaRuntime.SetForTesting(profile);

            int notifications = 0;
            MetaRuntime.OnProfileChanged += () => notifications++;

            Assert.That(MetaRuntime.TryDiscoverCard("bone_wings"), Is.True);
            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(MetaRuntime.TryDiscoverCard("bone_wings"), Is.False);
            Assert.That(notifications, Is.EqualTo(1));
            Assert.That(MetaRuntime.Profile.IsCardDiscovered("bone_wings"), Is.True);
        }
    }
}
