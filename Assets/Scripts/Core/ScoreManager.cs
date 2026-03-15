using System;
using UnityEngine;

/// <summary>
/// Tracks current score, combo multiplier, and determines when the level is won.
/// Other scripts call AddScore(); this class decides whether to fire LevelComplete.
/// </summary>

namespace ColourMatch.Core
{
    public class ScoreManager : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Singleton
        // -----------------------------------------------------------------------
        public static ScoreManager Instance { get; private set; }

        // -----------------------------------------------------------------------
        //  Runtime state
        // -----------------------------------------------------------------------
        public int   CurrentScore     { get; private set; }
        public float ComboMultiplier  { get; private set; } = 1f;
        public int   ComboCount       { get; private set; } = 0;

        private int _targetScore;

        // -----------------------------------------------------------------------
        //  Events – UI scripts subscribe to update the HUD without polling
        // -----------------------------------------------------------------------
        public static event Action<int>   OnScoreChanged;    // new total score
        public static event Action<float> OnComboChanged;    // new multiplier
        public static event Action        OnTargetReached;   // fire when level is won

        // -----------------------------------------------------------------------
        //  Configuration (set by GridManager at level start)
        // -----------------------------------------------------------------------
        private int   _pointsPerTile      = 50;
        private float _bonusPerExtraTile  = 1.5f;
        private float _cascadeMultiplier  = 1.25f;

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        // -----------------------------------------------------------------------
        //  Public API
        // -----------------------------------------------------------------------

        /// <summary>Initialises score state from level data at the start of each level.</summary>
        public void Initialise(int targetScore, int pointsPerTile,
                               float bonusPerExtraTile, float cascadeMultiplier)
        {
            CurrentScore          = 0;
            ComboMultiplier       = 1f;
            ComboCount            = 0;
            _targetScore          = targetScore;
            _pointsPerTile        = pointsPerTile;
            _bonusPerExtraTile    = bonusPerExtraTile;
            _cascadeMultiplier    = cascadeMultiplier;

            OnScoreChanged?.Invoke(CurrentScore);
            OnComboChanged?.Invoke(ComboMultiplier);
        }

        /// <summary>
        /// Adds points for a single match group.
        /// matchSize   – number of tiles in the match (≥ 3)
        /// cascadeLevel – 0 = player-initiated, 1+ = cascade chain
        /// isBothMatch  – true when both colour AND pattern matched (bonus)
        /// </summary>
        public void AddMatchScore(int matchSize, int cascadeLevel = 0, bool isBothMatch = false)
        {
            if (matchSize < 3) return;

            // Base points: each tile scores pointsPerTile
            float points = matchSize * _pointsPerTile;

            // Bonus for extra tiles beyond minimum 3
            int extraTiles = matchSize - 3;
            if (extraTiles > 0)
                points *= Mathf.Pow(_bonusPerExtraTile, extraTiles);

            // Cascade bonus
            if (cascadeLevel > 0)
                points *= Mathf.Pow(_cascadeMultiplier, cascadeLevel);

            // Colour + pattern combo bonus
            if (isBothMatch)
                points *= 1.5f;

            // Current combo multiplier (incremented each cascade chain or consecutive match)
            points *= ComboMultiplier;

            int earned = Mathf.RoundToInt(points);
            CurrentScore += earned;

            OnScoreChanged?.Invoke(CurrentScore);
            Debug.Log($"[ScoreManager] +{earned} pts (match={matchSize}, cascade={cascadeLevel}, both={isBothMatch}) | Total={CurrentScore}");

            // Check win condition
            if (CurrentScore >= _targetScore)
            {
                OnTargetReached?.Invoke();
                GameManager.Instance?.TriggerLevelComplete();
            }
        }

        /// <summary>Increments the combo chain (call after each cascade step).</summary>
        public void IncrementCombo()
        {
            ComboCount++;
            // Multiplier grows each cascade: 1x → 1.2x → 1.4x … capped at 3x
            ComboMultiplier = Mathf.Min(1f + ComboCount * 0.2f, 3f);
            OnComboChanged?.Invoke(ComboMultiplier);
        }

        /// <summary>Resets combo after a non-matching move.</summary>
        public void ResetCombo()
        {
            ComboCount      = 0;
            ComboMultiplier = 1f;
            OnComboChanged?.Invoke(ComboMultiplier);
        }

        /// <summary>Fraction of target score reached (0–1), used by progress bar.</summary>
        public float ProgressFraction() =>
            _targetScore > 0 ? Mathf.Clamp01((float)CurrentScore / _targetScore) : 0f;
    }
}
