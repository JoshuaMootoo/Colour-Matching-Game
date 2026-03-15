using UnityEngine;
using ColourMatch.Data;

/// <summary>
/// ScriptableObject that holds all configuration for one puzzle level.
/// Create instances via Assets > Create > ColourMatch > Level Data.
/// Levels can be created or tweaked entirely in the Unity Inspector.
/// </summary>

namespace ColourMatch.Data
{
    [CreateAssetMenu(menuName = "ColourMatch/Level Data", fileName = "LevelData_00")]
    public class LevelData : ScriptableObject
    {
        // -----------------------------------------------------------------------
        //  Basic identity
        // -----------------------------------------------------------------------
        [Header("Identity")]
        [Tooltip("Human-readable level name shown on the level-select screen.")]
        public string levelName = "Level 1";

        [Tooltip("Zero-based index used throughout the codebase to reference this level.")]
        public int levelIndex = 0;

        // -----------------------------------------------------------------------
        //  Grid dimensions
        // -----------------------------------------------------------------------
        [Header("Grid")]
        [Range(3, 8)]
        public int columns = 5;

        [Range(3, 8)]
        public int rows = 5;

        // -----------------------------------------------------------------------
        //  Tile palette – only these colours appear in this level
        // -----------------------------------------------------------------------
        [Header("Tile Palette")]
        [Tooltip("Colours available in this level. More colours = harder.")]
        public TileColour[] availableColours = { TileColour.Red, TileColour.Blue, TileColour.Green };

        [Tooltip("Patterns available in this level. Set to {Solid} for colour-only matching.")]
        public TilePattern[] availablePatterns = { TilePattern.Solid };

        [Tooltip("Probability (0-1) that a Wild tile spawns in place of a normal tile.")]
        [Range(0f, 0.2f)]
        public float wildTileChance = 0f;

        // -----------------------------------------------------------------------
        //  Win conditions
        // -----------------------------------------------------------------------
        [Header("Win Conditions")]
        [Tooltip("Score the player must reach to complete the level.")]
        public int targetScore = 500;

        [Tooltip("Maximum number of swaps before game over. 0 = unlimited (time-based instead).")]
        public int maxMoves = 20;

        [Tooltip("If > 0, level uses a countdown timer (seconds) instead of move limit.")]
        public float timeLimitSeconds = 0f;

        // -----------------------------------------------------------------------
        //  Scoring multipliers
        // -----------------------------------------------------------------------
        [Header("Scoring")]
        [Tooltip("Base points awarded per tile in a match.")]
        public int pointsPerTile = 50;

        [Tooltip("Bonus multiplier applied per extra tile beyond 3 in a single match.")]
        public float bonusPerExtraTile = 1.5f;

        [Tooltip("Multiplier applied to the score for each chain-reaction cascade level.")]
        public float cascadeMultiplier = 1.25f;

        // -----------------------------------------------------------------------
        //  Hints
        // -----------------------------------------------------------------------
        [Header("Hints")]
        [Tooltip("Maximum number of hints the player may use on this level.")]
        public int maxHints = 3;

        // -----------------------------------------------------------------------
        //  Star-rating thresholds (show 1/2/3 stars on complete screen)
        // -----------------------------------------------------------------------
        [Header("Star Ratings")]
        public int oneStarScore   = 500;
        public int twoStarScore   = 800;
        public int threeStarScore = 1200;

        // -----------------------------------------------------------------------
        //  Helpers
        // -----------------------------------------------------------------------
        /// <summary>Returns a random colour from this level's palette.</summary>
        public TileColour GetRandomColour()
        {
            if (availableColours == null || availableColours.Length == 0)
                return TileColour.Red;

            if (wildTileChance > 0f && Random.value < wildTileChance)
                return TileColour.Wild;

            return availableColours[Random.Range(0, availableColours.Length)];
        }

        /// <summary>Returns a random pattern from this level's palette.</summary>
        public TilePattern GetRandomPattern()
        {
            if (availablePatterns == null || availablePatterns.Length == 0)
                return TilePattern.Solid;
            return availablePatterns[Random.Range(0, availablePatterns.Length)];
        }

        /// <summary>Calculates the star rating (1-3) for a given final score.</summary>
        public int GetStarRating(int score)
        {
            if (score >= threeStarScore) return 3;
            if (score >= twoStarScore)   return 2;
            if (score >= oneStarScore)   return 1;
            return 0;
        }
    }
}
