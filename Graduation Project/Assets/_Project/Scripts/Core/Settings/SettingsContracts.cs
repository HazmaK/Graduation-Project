using System;

namespace RetroFPS.Settings
{
    /// <summary>Settings requests shared by menus and gameplay.</summary>
    public interface ISettingsService
    {
        /// <summary>Current live values, including a pending display preview.</summary>
        GameSettingsData Current { get; }
        /// <summary>Whether display confirmation is required.</summary>
        bool HasPendingDisplay { get; }
        /// <summary>Raised after a live settings change.</summary>
        event Action<GameSettingsData> Changed;
        /// <summary>Applies and stages persistence for one UX volume key.</summary>
        void SetVolume(string key, float value);
        /// <summary>Applies and stages persistence for normalized sensitivity.</summary>
        void SetSensitivity(float value);
        /// <summary>Applies and stages persistence for the accessibility preference.</summary>
        void SetReduceMotion(bool value);
        /// <summary>Applies and stages persistence for post-processing.</summary>
        void SetPostProcessing(bool value);
        /// <summary>Clamps brightness to -1..1 and stages persistence.</summary>
        void SetBrightness(float value);
        /// <summary>Clamps screen effect intensity to 0..1 and stages persistence.</summary>
        void SetScreenEffects(float value);
        /// <summary>Changes language immediately and stages committed persistence.</summary>
        void SetLanguage(LanguageSetting language);
        /// <summary>Changes difficulty immediately and stages committed persistence.</summary>
        void SetDifficulty(DifficultySetting difficulty);
        /// <summary>Enables or disables discovery hints.</summary>
        void SetShowTutorialHints(bool value);
        /// <summary>Previews display values without committing them.</summary>
        void RequestDisplay(WindowModeSetting mode, int width, int height);
        /// <summary>Commits the preview and flushes persistence.</summary>
        void ConfirmDisplay();
        /// <summary>Restores the last committed display values.</summary>
        void RevertDisplay();
        /// <summary>Flushes committed values; pending display values are excluded.</summary>
        void Save();
    }

    /// <summary>Typed preference boundary, replaceable with in-memory storage in tests.</summary>
    public interface ISettingsPreferences
    {
        /// <summary>Reads a float or the supplied missing-key default.</summary>
        float GetFloat(string key, float fallback);
        /// <summary>Reads an integer or the supplied missing-key default.</summary>
        int GetInt(string key, int fallback);
        /// <summary>Reads a string or the supplied missing-key default.</summary>
        string GetString(string key, string fallback);
        /// <summary>Stages a float.</summary>
        void SetFloat(string key, float value);
        /// <summary>Stages an integer.</summary>
        void SetInt(string key, int value);
        /// <summary>Stages a string.</summary>
        void SetString(string key, string value);
        /// <summary>Flushes staged preferences.</summary>
        void Save();
    }

    /// <summary>Persistence boundary for deterministic settings logic.</summary>
    public interface ISettingsStore
    {
        /// <summary>Loads saved values, using defaults for missing entries.</summary>
        GameSettingsData Load(GameSettingsData defaults);
        /// <summary>Stages a committed settings snapshot.</summary>
        void Write(GameSettingsData data);
        /// <summary>Flushes staged values to durable storage.</summary>
        void Save();
    }

    /// <summary>Platform display boundary.</summary>
    public interface IDisplayApplier
    {
        /// <summary>Requests a display mode and pixel size.</summary>
        void Apply(WindowModeSetting mode, int width, int height);
    }

    /// <summary>Audio output boundary, replaceable with a mixer adapter.</summary>
    public interface IAudioVolumeApplier
    {
        /// <summary>Applies audio gains from the snapshot.</summary>
        void Apply(GameSettingsData data);
    }
}
