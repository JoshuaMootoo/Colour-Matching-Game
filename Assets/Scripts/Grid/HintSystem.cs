using System;
using System.Collections.Generic;
using UnityEngine;
using ColourMatch.Data;

/// <summary>
/// Analyses the current grid state and finds the swap that produces
/// the highest-value match.  Called by InGameUI when the player taps "Hint".
///
/// The hint is shown by flashing the two tiles involved in the best move.
/// </summary>

namespace ColourMatch.Grid
{
    public class HintSystem : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Singleton (lives on the GridManager GameObject)
        // -----------------------------------------------------------------------
        public static HintSystem Instance { get; private set; }

        // -----------------------------------------------------------------------
        //  Runtime state
        // -----------------------------------------------------------------------
        public int HintsRemaining { get; private set; } = 3;

        public static event Action<int> OnHintsChanged;  // fires after a hint is used

        private GridManager _grid;

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void Awake()
        {
            Instance = this;
            _grid    = GetComponent<GridManager>();
        }

        // -----------------------------------------------------------------------
        //  Public API
        // -----------------------------------------------------------------------

        /// <summary>Resets hints for a new level.</summary>
        public void Initialise(int maxHints)
        {
            HintsRemaining = maxHints;
            OnHintsChanged?.Invoke(HintsRemaining);
        }

        /// <summary>
        /// Tries to spend a hint.  If successful, highlights the best-move pair of tiles
        /// and returns true.  Returns false if no hints remain or no valid move exists.
        /// </summary>
        public bool UseHint()
        {
            if (HintsRemaining <= 0) return false;

            HintMove best = FindBestHint(_grid.GridState);
            if (best == null)
            {
                Debug.Log("[HintSystem] No valid moves found.");
                return false;
            }

            HintsRemaining--;
            OnHintsChanged?.Invoke(HintsRemaining);

            // Highlight the two tiles
            Tile tileA = _grid.GetTileAt(best.A.x, best.A.y);
            Tile tileB = _grid.GetTileAt(best.B.x, best.B.y);

            if (tileA != null) tileA.SetHint(true);
            if (tileB != null) tileB.SetHint(true);

            // Auto-clear the hint overlay after 2 seconds
            StartCoroutine(ClearHintAfterDelay(tileA, tileB, 2f));

            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.Hint);
            return true;
        }

        // -----------------------------------------------------------------------
        //  Hint search
        // -----------------------------------------------------------------------

        private class HintMove
        {
            public Vector2Int A, B;
            public int        Score;  // combined match cell count (higher = better)
        }

        /// <summary>
        /// Iterates every possible adjacent swap and scores it by the number of
        /// tiles that would be removed.  Returns the best move found.
        /// </summary>
        private HintMove FindBestHint(TileState[,] grid)
        {
            int cols = grid.GetLength(0);
            int rows = grid.GetLength(1);

            HintMove best = null;

            for (int c = 0; c < cols; c++)
            {
                for (int r = 0; r < rows; r++)
                {
                    // Try swapping with right neighbour
                    if (c + 1 < cols) EvalSwap(grid, c, r, c + 1, r, ref best);
                    // Try swapping with upper neighbour
                    if (r + 1 < rows) EvalSwap(grid, c, r, c, r + 1, ref best);
                }
            }

            return best;
        }

        private void EvalSwap(TileState[,] grid, int c1, int r1, int c2, int r2,
                               ref HintMove best)
        {
            if (grid[c1, r1].IsEmpty || grid[c2, r2].IsEmpty) return;

            // Temporary swap
            TileState tmp = grid[c1, r1];
            grid[c1, r1]  = grid[c2, r2];
            grid[c2, r2]  = tmp;

            List<MatchDetector.MatchGroup> matches = MatchDetector.FindAllMatches(grid);
            int score = 0;
            foreach (var m in matches) score += m.Cells.Count;

            // Undo swap
            tmp          = grid[c1, r1];
            grid[c1, r1] = grid[c2, r2];
            grid[c2, r2] = tmp;

            if (score > 0 && (best == null || score > best.Score))
            {
                best = new HintMove
                {
                    A     = new Vector2Int(c1, r1),
                    B     = new Vector2Int(c2, r2),
                    Score = score
                };
            }
        }

        // -----------------------------------------------------------------------
        //  Coroutine
        // -----------------------------------------------------------------------
        private System.Collections.IEnumerator ClearHintAfterDelay(Tile a, Tile b, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (a != null) a.SetHint(false);
            if (b != null) b.SetHint(false);
        }
    }
}
