using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using ColourMatch.Core;

/// <summary>
/// Central singleton that owns the game state machine.
/// Persists across scene loads so that level select → game → complete flow works
/// without data loss.
///
/// State machine:
///   MainMenu ─► LevelSelect ─► Playing ─► Paused ─► Playing
///                                      └─► GameOver
///                                      └─► LevelComplete ─► LevelSelect
/// </summary>

namespace ColourMatch.Core
{
    public class GameManager : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Singleton
        // -----------------------------------------------------------------------
        public static GameManager Instance { get; private set; }

        // -----------------------------------------------------------------------
        //  State
        // -----------------------------------------------------------------------
        public enum GameState
        {
            MainMenu,
            LevelSelect,
            Playing,
            Paused,
            GameOver,
            LevelComplete
        }

        public GameState CurrentState { get; private set; } = GameState.MainMenu;

        // -----------------------------------------------------------------------
        //  Events – subscribe in UI scripts to react to state changes
        // -----------------------------------------------------------------------
        public static event Action<GameState> OnStateChanged;

        // -----------------------------------------------------------------------
        //  Scene name constants – must match the Build Settings scene list
        // -----------------------------------------------------------------------
        private const string SCENE_MAIN_MENU    = "MainMenu";
        private const string SCENE_LEVEL_SELECT = "LevelSelect";
        private const string SCENE_GAME         = "Game";

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void Awake()
        {
            // Classic singleton guard
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Load saved data as early as possible
            SaveSystem.LoadPlayerData();
        }

        // -----------------------------------------------------------------------
        //  Public API – called by UI buttons and other systems
        // -----------------------------------------------------------------------

        /// <summary>Starts or restarts a specific level by index.</summary>
        public void StartLevel(int levelIndex)
        {
            LevelManager.Instance?.SetCurrentLevel(levelIndex);
            SceneManager.LoadScene(SCENE_GAME);
            ChangeState(GameState.Playing);
        }

        /// <summary>Pauses the game (stops time).</summary>
        public void PauseGame()
        {
            if (CurrentState != GameState.Playing) return;
            Time.timeScale = 0f;
            ChangeState(GameState.Paused);
        }

        /// <summary>Resumes from pause.</summary>
        public void ResumeGame()
        {
            if (CurrentState != GameState.Paused) return;
            Time.timeScale = 1f;
            ChangeState(GameState.Playing);
        }

        /// <summary>Triggers game-over flow (called by GridManager when moves run out).</summary>
        public void TriggerGameOver()
        {
            ChangeState(GameState.GameOver);
        }

        /// <summary>Triggers level-complete flow (called by ScoreManager when target reached).</summary>
        public void TriggerLevelComplete()
        {
            // Save high score / progress
            int level  = LevelManager.Instance?.CurrentLevelIndex ?? 0;
            int score  = ScoreManager.Instance?.CurrentScore     ?? 0;
            int stars  = LevelManager.Instance?.CurrentLevelData != null
                         ? LevelManager.Instance.CurrentLevelData.GetStarRating(score) : 1;
            int moves  = LevelManager.Instance?.MovesUsed        ?? 0;

            SaveSystem.RecordLevelResult(level, score, stars, moves);

            ChangeState(GameState.LevelComplete);
        }

        /// <summary>Restarts the current level.</summary>
        public void RestartCurrentLevel()
        {
            Time.timeScale = 1f;
            StartLevel(LevelManager.Instance?.CurrentLevelIndex ?? 0);
        }

        /// <summary>Loads the next level (wraps back if at the end).</summary>
        public void LoadNextLevel()
        {
            int next = (LevelManager.Instance?.CurrentLevelIndex ?? 0) + 1;
            int max  = LevelManager.Instance?.TotalLevels ?? 1;
            if (next >= max) next = 0;
            StartLevel(next);
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SCENE_MAIN_MENU);
            ChangeState(GameState.MainMenu);
        }

        public void GoToLevelSelect()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SCENE_LEVEL_SELECT);
            ChangeState(GameState.LevelSelect);
        }

        public void QuitGame()
        {
            SaveSystem.SavePlayerData();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // -----------------------------------------------------------------------
        //  Internal state machine
        // -----------------------------------------------------------------------
        private void ChangeState(GameState newState)
        {
            CurrentState = newState;
            OnStateChanged?.Invoke(newState);
            Debug.Log($"[GameManager] State → {newState}");
        }
    }
}
