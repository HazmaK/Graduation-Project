using System;
using System.IO;
using System.Security;

namespace RetroFPS.Save
{
    /// <summary>Single-writer storage with a previous-generation recovery file.</summary>
    public static class SaveFileIO
    {
        /// <summary>Publishes a complete temporary file and retains the previous primary.</summary>
        public static bool WriteAtomicWithBackup(string filePath, string json)
        {
            if (string.IsNullOrWhiteSpace(filePath) || string.IsNullOrEmpty(json)) return false;
            string temp = filePath + ".tmp";
            string backup = filePath + ".bak";
            try
            {
                string directory = Path.GetDirectoryName(filePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                File.WriteAllText(temp, json);
                if (!File.Exists(filePath)) File.Move(temp, filePath);
                else
                {
                    try { File.Replace(temp, filePath, backup); }
                    catch (Exception e) when (e is NotSupportedException || e is IOException)
                    {
                        // Some Unity targets lack Replace. Keep a complete backup across the rename gap.
                        File.Copy(filePath, backup, true);
                        File.Delete(filePath);
                        File.Move(temp, filePath);
                    }
                }
                return true;
            }
            catch (Exception e) when (IsFileError(e)) { return false; }
            finally { TryDelete(temp); }
        }

        /// <summary>Reads the first decodable and validated generation, preferring the primary.</summary>
        public static bool TryReadWithBackup<T>(string filePath, Func<string, T> deserializer,
            Func<T, bool> validator, out T result)
        {
            result = default;
            return !string.IsNullOrWhiteSpace(filePath) &&
                (TryRead(filePath, deserializer, validator, out result) ||
                 TryRead(filePath + ".bak", deserializer, validator, out result));
        }

        private static bool TryRead<T>(string path, Func<string, T> decode, Func<T, bool> validate, out T result)
        {
            result = default;
            try
            {
                if (!File.Exists(path)) return false;
                T value = decode(File.ReadAllText(path));
                if (value is null || !validate(value)) return false;
                result = value;
                return true;
            }
            catch (Exception) { return false; } // A decoder or validator can throw format-specific errors.
        }

        /// <summary>Removes all generations, including interrupted writes.</summary>
        public static void DeleteWithBackup(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath)) return;
            TryDelete(filePath + ".bak");
            TryDelete(filePath);
            TryDelete(filePath + ".tmp");
        }

        private static void TryDelete(string path)
        {
            try { File.Delete(path); }
            catch (Exception e) when (IsFileError(e)) { }
        }

        private static bool IsFileError(Exception e) => e is IOException || e is NotSupportedException ||
            e is UnauthorizedAccessException || e is SecurityException || e is ArgumentException;
    }
}
