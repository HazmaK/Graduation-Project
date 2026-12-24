using System;
using System.IO;
using System.Security;
using UnityEngine;

namespace RetroFPS.Meta
{
    /// <summary>JSON profile persistence with recovery and staged writes.</summary>
    public sealed class MetaProfileService
    {
        private readonly string _filePath;

        /// <summary>Uses the persistent data directory unless an explicit profile path is supplied.</summary>
        public MetaProfileService(string filePath = null)
        {
            _filePath = filePath ?? Path.Combine(Application.persistentDataPath, "purgator_profile.json");
        }

        /// <summary>Loads and validates a profile, falling back to defaults for missing or corrupt data.</summary>
        public MetaProfileData Load()
        {
            MetaProfileData profile = null;
            try
            {
                if (File.Exists(_filePath))
                    profile = JsonUtility.FromJson<MetaProfileData>(File.ReadAllText(_filePath));
            }
            catch (Exception exception) when (IsPersistenceException(exception))
            {
                // Missing, unreadable and malformed profiles all recover to a playable default.
            }
            if (profile == null) profile = new MetaProfileData();
            profile.EnsureValid();
            return profile;
        }

        /// <summary>Stages JSON beside the destination, then replaces it or copies on unsupported platforms.</summary>
        public void Save(MetaProfileData data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            string temporaryPath = _filePath + ".tmp";
            try
            {
                data.EnsureValid();
                string directory = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, true));
                if (File.Exists(_filePath))
                {
                    try
                    {
                        File.Replace(temporaryPath, _filePath, null);
                    }
                    catch (Exception exception) when (exception is IOException || exception is NotSupportedException)
                    {
                        File.Copy(temporaryPath, _filePath, true);
                    }
                }
                else
                {
                    File.Move(temporaryPath, _filePath);
                }
            }
            catch (Exception exception) when (IsPersistenceException(exception))
            {
                Debug.LogWarning("Meta profile could not be saved: " + exception.Message);
            }
            finally
            {
                try
                {
                    if (File.Exists(temporaryPath)) File.Delete(temporaryPath);
                }
                catch (Exception exception) when (IsPersistenceException(exception))
                {
                    // Cleanup failure must not interrupt gameplay or hide the original error.
                }
            }
        }

        private static bool IsPersistenceException(Exception exception) =>
            exception is IOException || exception is UnauthorizedAccessException ||
            exception is ArgumentException || exception is NotSupportedException || exception is SecurityException;
    }

    /// <summary>Shared lazy profile access and change notifications for gameplay and menus.</summary>
    public static class MetaRuntime
    {
        private static MetaProfileData _profile;
        private static MetaProfileService _service;
        private static bool _testOverride;
        private static Func<MetaBountyId, int> _bountyProgressProvider;

        /// <summary>Raised after a save request, including in-memory test saves.</summary>
        public static event Action OnProfileChanged;

        /// <summary>Raised after a newly completed bounty has been rewarded and saved.</summary>
        public static event Action<MetaBountyId, int> OnBountyCompleted;

        /// <summary>Registers a runtime provider that reports current-run progress for each bounty.</summary>
        public static void SetBountyProgressProvider(Func<MetaBountyId, int> provider) => _bountyProgressProvider = provider;

        /// <summary>Returns the current run's progress count for a bounty, or zero when no run is active.</summary>
        public static int GetBountyProgress(MetaBountyId id)
        {
            if (_bountyProgressProvider == null) return 0;
            int value = _bountyProgressProvider(id);
            return value > 0 ? value : 0;
        }

        /// <summary>Validated shared profile, loaded on first access.</summary>
        public static MetaProfileData Profile
        {
            get
            {
                LoadIfNeeded();
                return _profile;
            }
        }

        /// <summary>Loads the profile once without replacing an in-memory override.</summary>
        public static void LoadIfNeeded()
        {
            if (_profile != null) return;
            if (_service == null) _service = new MetaProfileService();
            _profile = _service.Load();
        }

        /// <summary>Saves the current profile outside tests and notifies subscribers.</summary>
        public static void Save()
        {
            LoadIfNeeded();
            if (!_testOverride) _service.Save(_profile);
            OnProfileChanged?.Invoke();
        }

        /// <summary>Purchases one upgrade level and saves only when successful.</summary>
        public static bool TryPurchase(MetaUpgradeId id)
        {
            if (!Profile.TryPurchase(id)) return false;
            Save();
            return true;
        }

        /// <summary>Unlocks a card and saves only when the purchase succeeds.</summary>
        public static bool TryPurchaseCardUnlock(string cardId)
        {
            if (!Profile.TryPurchaseCardUnlock(cardId)) return false;
            Save();
            return true;
        }

        /// <summary>Unlocks a rune and saves only when the purchase succeeds.</summary>
        public static bool TryPurchaseRune(WeaponRuneId rune)
        {
            if (!Profile.TryPurchaseRune(rune)) return false;
            Save();
            return true;
        }

        /// <summary>Equips or clears a valid rune slot and saves on success.</summary>
        public static bool TryEquipRune(int weaponSlotIndex, WeaponRuneId rune)
        {
            if (!Profile.TryEquipRune(weaponSlotIndex, rune)) return false;
            Save();
            return true;
        }

        /// <summary>Rewards a bounty once, saves the profile, then notifies bounty subscribers.</summary>
        public static bool TryCompleteBounty(MetaBountyId id, out int reward)
        {
            if (!Profile.TryCompleteBounty(id, out reward)) return false;
            Save();
            OnBountyCompleted?.Invoke(id, reward);
            return true;
        }

        /// <summary>Credits a run reward, records its outcome, saves and returns the supplied amount.</summary>
        public static int AwardRunShards(int amount, bool victory)
        {
            MetaProfileData profile = Profile;
            profile.AddSoulShards(amount);
            profile.RecordRunFinished(victory);
            Save();
            return amount;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Dev-only helper that adds soul shards and persists/notifies listeners.</summary>
        public static void DevAddShards(int amount)
        {
            if (amount <= 0) return;
            Profile.AddSoulShards(amount);
            Save();
        }

        /// <summary>Dev-only helper that replaces the active profile with a clean default and persists it.</summary>
        public static void DevResetProfile()
        {
            LoadIfNeeded();
            _profile = new MetaProfileData();
            _profile.EnsureValid();
            Save();
        }
#endif

        /// <summary>Installs a validated in-memory profile, disabling disk access until reset.</summary>
        public static void SetForTesting(MetaProfileData profile)
        {
            _profile = profile ?? new MetaProfileData();
            _profile.EnsureValid();
            _service = null;
            _testOverride = true;
        }

        /// <summary>Clears the profile, persistence adapter, override and event subscribers.</summary>
        public static void ResetForTesting() => ResetStatics();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _profile = null;
            _service = null;
            _testOverride = false;
            OnProfileChanged = null;
            OnBountyCompleted = null;
            _bountyProgressProvider = null;
        }
    }
}
