using System;
using System.Collections.Generic;

/// <summary>
/// Plain serialisable class that holds all persistent player data.
/// Serialised to/from JSON by SaveSystem.cs.
/// Keeping this a pure data class (no MonoBehaviour) makes it easy to test
/// and to migrate to cloud saves later.
/// </summary>

namespace ColourMatch.Data
{
    [Serializable]
    public class PlayerProgressData
    {
        // -----------------------------------------------------------------------
        //  Global stats
        // -----------------------------------------------------------------------
        public int  totalScore          = 0;
        public int  levelsCompleted     = 0;
        public int  highestLevelUnlocked = 0;   // 0-based index
        public bool isMusicEnabled      = true;
        public bool isSfxEnabled        = true;
        public float masterVolume       = 1f;

        // -----------------------------------------------------------------------
        //  Per-level records
        // -----------------------------------------------------------------------
        public List<LevelRecord> levelRecords = new List<LevelRecord>();

        // -----------------------------------------------------------------------
        //  Helpers
        // -----------------------------------------------------------------------
        /// <summary>Returns the saved record for a level, or a blank one if not yet played.</summary>
        public LevelRecord GetRecord(int levelIndex)
        {
            LevelRecord rec = levelRecords.Find(r => r.levelIndex == levelIndex);
            if (rec == null)
            {
                rec = new LevelRecord { levelIndex = levelIndex };
                levelRecords.Add(rec);
            }
            return rec;
        }

        /// <summary>Updates (or inserts) a level record if the new score is better.</summary>
        public void UpdateRecord(int levelIndex, int score, int stars, int movesUsed)
        {
            LevelRecord rec = GetRecord(levelIndex);
            if (score > rec.bestScore)
            {
                rec.bestScore  = score;
                rec.bestStars  = stars;
                rec.movesUsed  = movesUsed;
                rec.completed  = true;
            }

            // Always mark as attempted
            rec.attempted = true;

            // Unlock next level
            if (rec.completed && levelIndex + 1 > highestLevelUnlocked)
                highestLevelUnlocked = levelIndex + 1;

            if (rec.completed)
                levelsCompleted = Math.Max(levelsCompleted, levelIndex + 1);

            totalScore += score;
        }

        public bool IsLevelUnlocked(int levelIndex)
        {
            return levelIndex == 0 || levelIndex <= highestLevelUnlocked;
        }
    }

    // ---------------------------------------------------------------------------
    //  Per-level record – nested, but kept serialisable
    // ---------------------------------------------------------------------------
    [Serializable]
    public class LevelRecord
    {
        public int  levelIndex = 0;
        public int  bestScore  = 0;
        public int  bestStars  = 0;
        public int  movesUsed  = 0;
        public bool completed  = false;
        public bool attempted  = false;
    }
}
