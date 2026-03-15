using System.Collections.Generic;
using UnityEngine;
using ColourMatch.Data;

/// <summary>
/// Manages the catalogue of all levels and tracks which one is currently active.
///
/// Levels are stored as LevelData ScriptableObjects loaded from Resources/Levels/.
/// To add a new level: create a LevelData asset and drop it in that folder –
/// no code changes required.
/// </summary>

namespace ColourMatch.Core
{
    public class LevelManager : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Singleton
        // -----------------------------------------------------------------------
        public static LevelManager Instance { get; private set; }

        // -----------------------------------------------------------------------
        //  Level catalogue
        // -----------------------------------------------------------------------
        [Header("Level Catalogue")]
        [Tooltip("Drag all LevelData assets here, OR leave empty to load from Resources/Levels/ at runtime.")]
        public List<LevelData> levels = new List<LevelData>();

        // -----------------------------------------------------------------------
        //  Runtime state
        // -----------------------------------------------------------------------
        public int       CurrentLevelIndex { get; private set; } = 0;
        public LevelData CurrentLevelData  { get; private set; }
        public int       TotalLevels       => levels.Count;
        public int       MovesUsed         { get; private set; } = 0;

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            LoadLevelsFromResources();
        }

        // -----------------------------------------------------------------------
        //  Public API
        // -----------------------------------------------------------------------

        /// <summary>Sets the active level without loading a scene (scene load is handled by GameManager).</summary>
        public void SetCurrentLevel(int index)
        {
            index = Mathf.Clamp(index, 0, levels.Count - 1);
            CurrentLevelIndex = index;
            CurrentLevelData  = levels[index];
            MovesUsed         = 0;
            Debug.Log($"[LevelManager] Current level set to {index}: {CurrentLevelData?.levelName}");
        }

        /// <summary>Called each time the player makes a swap.</summary>
        public void RegisterMove()
        {
            MovesUsed++;
        }

        /// <summary>Returns how many moves the player has left; -1 if unlimited.</summary>
        public int MovesRemaining()
        {
            if (CurrentLevelData == null) return -1;
            if (CurrentLevelData.maxMoves <= 0) return -1;
            return Mathf.Max(0, CurrentLevelData.maxMoves - MovesUsed);
        }

        /// <summary>Unlocks the level after CurrentLevelIndex (saves via SaveSystem).</summary>
        public void UnlockNextLevel()
        {
            int next = CurrentLevelIndex + 1;
            if (next < levels.Count)
                SaveSystem.Data.highestLevelUnlocked =
                    Mathf.Max(SaveSystem.Data.highestLevelUnlocked, next);
        }

        // -----------------------------------------------------------------------
        //  Private helpers
        // -----------------------------------------------------------------------

        /// <summary>Loads all LevelData assets from Resources/Levels/ if the list is empty.</summary>
        private void LoadLevelsFromResources()
        {
            if (levels != null && levels.Count > 0) return;

            LevelData[] loaded = Resources.LoadAll<LevelData>("Levels");
            if (loaded != null && loaded.Length > 0)
            {
                levels = new List<LevelData>(loaded);
                // Sort by levelIndex so ordering is deterministic
                levels.Sort((a, b) => a.levelIndex.CompareTo(b.levelIndex));
                Debug.Log($"[LevelManager] Loaded {levels.Count} levels from Resources.");
            }
            else
            {
                // No assets found – generate default placeholder levels so the game runs
                Debug.LogWarning("[LevelManager] No LevelData assets found. Generating defaults.");
                levels = GenerateDefaultLevels();
            }
        }

        /// <summary>Generates a set of built-in levels so the prototype runs without assets.</summary>
        private List<LevelData> GenerateDefaultLevels()
        {
            var list = new List<LevelData>();

            // --- Level 1: 3 colours, 5x5, 20 moves ---
            list.Add(CreateLevel(0, "Warm-Up",     5, 5,
                new[] { TileColour.Red, TileColour.Blue, TileColour.Green },
                new[] { TilePattern.Solid },
                targetScore: 400, maxMoves: 20, hints: 3));

            // --- Level 2: 4 colours, 5x5 ---
            list.Add(CreateLevel(1, "Four Hues",   5, 5,
                new[] { TileColour.Red, TileColour.Blue, TileColour.Green, TileColour.Yellow },
                new[] { TilePattern.Solid, TilePattern.Circle },
                targetScore: 600, maxMoves: 18, hints: 2));

            // --- Level 3: 4 colours + patterns, 6x6 ---
            list.Add(CreateLevel(2, "Patterned",   6, 6,
                new[] { TileColour.Red, TileColour.Blue, TileColour.Green, TileColour.Yellow },
                new[] { TilePattern.Solid, TilePattern.Circle, TilePattern.Diamond },
                targetScore: 900, maxMoves: 22, hints: 2));

            // --- Level 4: 5 colours, 6x6 ---
            list.Add(CreateLevel(3, "Five Shades",  6, 6,
                new[] { TileColour.Red, TileColour.Blue, TileColour.Green, TileColour.Yellow, TileColour.Purple },
                new[] { TilePattern.Solid, TilePattern.Circle, TilePattern.Star },
                targetScore: 1200, maxMoves: 20, hints: 2));

            // --- Level 5: 6 colours, 7x7, fewer moves ---
            list.Add(CreateLevel(4, "Spectrum",    7, 7,
                new[] { TileColour.Red, TileColour.Blue, TileColour.Green,
                        TileColour.Yellow, TileColour.Purple, TileColour.Orange },
                new[] { TilePattern.Solid, TilePattern.Circle, TilePattern.Diamond,
                        TilePattern.Star, TilePattern.Cross },
                targetScore: 2000, maxMoves: 25, hints: 1));

            // --- Level 6: 6 colours + wild tiles, 7x7 ---
            var lvl6 = CreateLevel(5, "Wild Frenzy", 7, 7,
                new[] { TileColour.Red, TileColour.Blue, TileColour.Green,
                        TileColour.Yellow, TileColour.Purple, TileColour.Orange },
                new[] { TilePattern.Solid, TilePattern.Circle, TilePattern.Diamond,
                        TilePattern.Star,  TilePattern.Cross,  TilePattern.Stripe },
                targetScore: 3000, maxMoves: 28, hints: 1);
            lvl6.wildTileChance = 0.05f;
            list.Add(lvl6);

            // --- Level 7: timed level ---
            var lvl7 = CreateLevel(6, "Speed Run",  6, 6,
                new[] { TileColour.Red, TileColour.Blue, TileColour.Green, TileColour.Yellow },
                new[] { TilePattern.Solid, TilePattern.Circle },
                targetScore: 1500, maxMoves: 0, hints: 0);
            lvl7.timeLimitSeconds = 60f;
            list.Add(lvl7);

            // --- Level 8: large grid challenge ---
            list.Add(CreateLevel(7, "Grand Puzzle", 8, 8,
                new[] { TileColour.Red, TileColour.Blue, TileColour.Green,
                        TileColour.Yellow, TileColour.Purple, TileColour.Orange },
                new[] { TilePattern.Solid, TilePattern.Circle, TilePattern.Diamond,
                        TilePattern.Star,  TilePattern.Cross,  TilePattern.Stripe },
                targetScore: 4500, maxMoves: 35, hints: 1));

            return list;
        }

        private LevelData CreateLevel(int index, string name, int cols, int rows,
                                      TileColour[] colours, TilePattern[] patterns,
                                      int targetScore, int maxMoves, int hints)
        {
            var data = ScriptableObject.CreateInstance<LevelData>();
            data.levelIndex       = index;
            data.levelName        = name;
            data.columns          = cols;
            data.rows             = rows;
            data.availableColours = colours;
            data.availablePatterns= patterns;
            data.targetScore      = targetScore;
            data.maxMoves         = maxMoves;
            data.maxHints         = hints;
            data.oneStarScore     = targetScore;
            data.twoStarScore     = Mathf.RoundToInt(targetScore * 1.5f);
            data.threeStarScore   = targetScore * 2;
            data.name             = $"LevelData_{index:00}";
            return data;
        }
    }
}
