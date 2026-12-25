using System.IO;
using UnityEngine;

namespace RetroFPS.Save
{
    /// <summary>Stores one resumable run at a configurable path.</summary>
    public sealed class RunSaveService
    {
        private readonly string _path;

        /// <summary>Uses the persistent player directory unless a path is supplied.</summary>
        public RunSaveService(string filePath = null)
        {
            _path = filePath ?? Path.Combine(Application.persistentDataPath, "purgator_run.json");
        }

        /// <summary>Loads the newest usable generation or returns null.</summary>
        public RunSaveData Load()
        {
            SaveFileIO.TryReadWithBackup(_path, Decode, data => data.IsStructurallyValid(), out RunSaveData result);
            return result;
        }

        internal static RunSaveData Decode(string json)
        {
            // Require explicit header fields even on Unity versions that run field initializers.
            var data = new RunSaveData { SchemaVersion = 0, FloorIndex = -1 };
            JsonUtility.FromJsonOverwrite(json, data);
            return data.IsStructurallyValid() ? data : null;
        }

        /// <summary>Writes a valid run without displacing a checkpoint with invalid data.</summary>
        public void Save(RunSaveData data)
        {
            if (data == null || !data.IsStructurallyValid()) return;
            data.EnsureValid();
            if (!SaveFileIO.WriteAtomicWithBackup(_path, JsonUtility.ToJson(data)))
                Debug.LogWarning("Run checkpoint could not be saved.");
        }

        /// <summary>Removes all checkpoint generations.</summary>
        public void Delete() => SaveFileIO.DeleteWithBackup(_path);

        /// <summary>Checks both generations for a usable checkpoint.</summary>
        public bool HasValidSave() => Load() != null;
    }

    /// <summary>Provides the menu-to-game handoff and a disk-free test mode.</summary>
    public static class RunSaveRuntime
    {
        private static RunSaveService _service;
        private static RunSaveData _pending;
        private static bool _testing;
        private static string _memory;
        private static RunSaveService Service => _service ??= new RunSaveService();

        /// <summary>Whether a checkpoint can be loaded.</summary>
        public static bool HasValidSave => Load() != null;

        /// <summary>Returns the current menu preview or an empty summary.</summary>
        public static RunSaveSummary PeekSummary() => Load()?.ToSummary() ?? default;

        /// <summary>Reads an independent copy of the saved run.</summary>
        public static RunSaveData Load()
        {
            if (!_testing) return Service.Load();
            return _memory == null ? null : RunSaveService.Decode(_memory);
        }

        /// <summary>Commits the current checkpoint.</summary>
        public static void Save(RunSaveData data)
        {
            if (!_testing) Service.Save(data);
            else if (data != null && data.IsStructurallyValid())
            {
                data.EnsureValid();
                _memory = JsonUtility.ToJson(data);
            }
        }

        /// <summary>Discards both stored and queued runs.</summary>
        public static void Delete()
        {
            _pending = null;
            if (_testing) _memory = null;
            else Service.Delete();
        }

        /// <summary>Queues a validated run for scene startup.</summary>
        public static void SetPendingResume(RunSaveData data) =>
            _pending = data != null && data.IsStructurallyValid() ? data : null;

        /// <summary>Transfers the queued run exactly once.</summary>
        public static RunSaveData ConsumePendingResume()
        {
            RunSaveData data = _pending;
            _pending = null;
            return data;
        }

        /// <summary>Whether the next director should resume.</summary>
        public static bool HasPendingResume => _pending != null;

        /// <summary>Isolates checkpoint operations from the player's files.</summary>
        public static void SetForTesting(RunSaveData initialSave = null)
        {
            ResetForTesting();
            _testing = true;
            Save(initialSave);
        }

        /// <summary>Clears transient state and restores disk-backed operation.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetForTesting()
        {
            _testing = false;
            _memory = null;
            _pending = null;
            _service = null;
        }
    }
}
