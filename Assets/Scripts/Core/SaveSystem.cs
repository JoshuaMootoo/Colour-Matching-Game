using UnityEngine;
using System.IO;
using ColourMatch.Data;

/// <summary>
/// Handles reading and writing player progress to persistent storage using JSON.
/// Centralised here so the save format can be swapped (PlayerPrefs, cloud, etc.)
/// without touching any other script.
/// </summary>

namespace ColourMatch.Core
{
    public static class SaveSystem
    {
        // -----------------------------------------------------------------------
        //  Constants
        // -----------------------------------------------------------------------
        private const string SAVE_FILE_NAME = "player_progress.json";

        // Cached in-memory copy so every system can reference it cheaply
        private static PlayerProgressData _data;

        public static PlayerProgressData Data
        {
            get
            {
                if (_data == null) LoadPlayerData();
                return _data;
            }
        }

        // -----------------------------------------------------------------------
        //  Public API
        // -----------------------------------------------------------------------

        /// <summary>Loads player data from disk into memory. Safe to call multiple times.</summary>
        public static void LoadPlayerData()
        {
            string path = GetSavePath();

            if (File.Exists(path))
            {
                try
                {
                    string json = File.ReadAllText(path);
                    _data = JsonUtility.FromJson<PlayerProgressData>(json);
                    Debug.Log("[SaveSystem] Data loaded from " + path);
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning("[SaveSystem] Failed to load save – creating fresh. " + ex.Message);
                    _data = new PlayerProgressData();
                }
            }
            else
            {
                Debug.Log("[SaveSystem] No save found – starting fresh.");
                _data = new PlayerProgressData();
            }
        }

        /// <summary>Writes the current in-memory data to disk.</summary>
        public static void SavePlayerData()
        {
            if (_data == null) return;

            try
            {
                string json = JsonUtility.ToJson(_data, prettyPrint: true);
                File.WriteAllText(GetSavePath(), json);
                Debug.Log("[SaveSystem] Data saved.");
            }
            catch (System.Exception ex)
            {
                Debug.LogError("[SaveSystem] Failed to save: " + ex.Message);
            }
        }

        /// <summary>Deletes the save file and resets in-memory state (debug / settings use).</summary>
        public static void DeleteSave()
        {
            string path = GetSavePath();
            if (File.Exists(path)) File.Delete(path);
            _data = new PlayerProgressData();
            Debug.Log("[SaveSystem] Save deleted.");
        }

        // -----------------------------------------------------------------------
        //  Convenience wrappers used by other systems
        // -----------------------------------------------------------------------
        public static bool IsLevelUnlocked(int levelIndex) => Data.IsLevelUnlocked(levelIndex);

        public static int GetBestScore(int levelIndex) => Data.GetRecord(levelIndex).bestScore;

        public static int GetBestStars(int levelIndex) => Data.GetRecord(levelIndex).bestStars;

        public static void RecordLevelResult(int levelIndex, int score, int stars, int movesUsed)
        {
            Data.UpdateRecord(levelIndex, score, stars, movesUsed);
            SavePlayerData();
        }

        // -----------------------------------------------------------------------
        //  Private helpers
        // -----------------------------------------------------------------------
        private static string GetSavePath() =>
            Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);
    }
}
