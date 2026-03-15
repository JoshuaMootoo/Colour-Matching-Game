using System.Collections.Generic;
using UnityEngine;
using ColourMatch.Data;

/// <summary>
/// Pure-logic class (no MonoBehaviour) that analyses a 2-D TileState grid
/// and returns all match groups.
///
/// Match rules:
///   • 3 or more adjacent tiles in a row OR column with the same COLOUR are a colour-match.
///   • 3 or more adjacent tiles in a row OR column with the same PATTERN (non-Solid) are a pattern-match.
///   • A group that qualifies on BOTH colour AND pattern earns a "both" bonus in ScoreManager.
///
/// Wild tiles count as any colour.
/// </summary>

namespace ColourMatch.Grid
{
    public static class MatchDetector
    {
        // -----------------------------------------------------------------------
        //  Public result type
        // -----------------------------------------------------------------------
        public class MatchGroup
        {
            public List<Vector2Int> Cells      = new List<Vector2Int>();
            public bool             IsColour   = false;
            public bool             IsPattern  = false;
            public bool             IsBoth     => IsColour && IsPattern;
        }

        // -----------------------------------------------------------------------
        //  Public API
        // -----------------------------------------------------------------------

        /// <summary>
        /// Scans every row and column of the grid and returns all distinct match groups.
        /// Overlapping matches (e.g. T-shape) are merged into one group.
        /// </summary>
        public static List<MatchGroup> FindAllMatches(TileState[,] grid)
        {
            int cols = grid.GetLength(0);
            int rows = grid.GetLength(1);

            // Collect raw runs from rows and columns
            var rawGroups = new List<MatchGroup>();
            ScanLines(grid, cols, rows, horizontal: true,  rawGroups);
            ScanLines(grid, cols, rows, horizontal: false, rawGroups);

            // Merge overlapping groups
            return MergeGroups(rawGroups);
        }

        /// <summary>
        /// Quick check: does swapping two cells create at least one match?
        /// Used by GridManager to validate moves and by HintSystem to find hints.
        /// </summary>
        public static bool SwapCreatesMatch(TileState[,] grid, Vector2Int a, Vector2Int b)
        {
            // Temporarily swap
            TileState tmp     = grid[a.x, a.y];
            grid[a.x, a.y]   = grid[b.x, b.y];
            grid[b.x, b.y]   = tmp;

            bool hasMatch = FindAllMatches(grid).Count > 0;

            // Swap back
            tmp             = grid[a.x, a.y];
            grid[a.x, a.y] = grid[b.x, b.y];
            grid[b.x, b.y] = tmp;

            return hasMatch;
        }

        // -----------------------------------------------------------------------
        //  Private scanning helpers
        // -----------------------------------------------------------------------

        private static void ScanLines(TileState[,] grid, int cols, int rows,
                                      bool horizontal, List<MatchGroup> output)
        {
            int outer = horizontal ? rows : cols;
            int inner = horizontal ? cols : rows;

            for (int o = 0; o < outer; o++)
            {
                int runStart = 0;
                while (runStart < inner)
                {
                    // Find a run of at least 3 colour-matching tiles
                    int runLen = GetColourRunLength(grid, cols, rows, o, runStart, horizontal);
                    if (runLen >= 3)
                    {
                        var group = new MatchGroup { IsColour = true };
                        for (int i = runStart; i < runStart + runLen; i++)
                        {
                            group.Cells.Add(horizontal
                                ? new Vector2Int(i, o)
                                : new Vector2Int(o, i));
                        }

                        // Check if same cells also share a pattern
                        group.IsPattern = DoAllSharePattern(grid, group.Cells);

                        output.Add(group);
                        runStart += runLen;
                        continue;
                    }

                    // Find a run of at least 3 pattern-matching tiles (pattern ≠ Solid)
                    int pRunLen = GetPatternRunLength(grid, cols, rows, o, runStart, horizontal);
                    if (pRunLen >= 3)
                    {
                        var group = new MatchGroup { IsPattern = true };
                        for (int i = runStart; i < runStart + pRunLen; i++)
                        {
                            group.Cells.Add(horizontal
                                ? new Vector2Int(i, o)
                                : new Vector2Int(o, i));
                        }
                        group.IsColour = DoAllShareColour(grid, group.Cells);
                        output.Add(group);
                        runStart += pRunLen;
                        continue;
                    }

                    runStart++;
                }
            }
        }

        // -----------------------------------------------------------------------
        //  Run-length helpers
        // -----------------------------------------------------------------------

        private static int GetColourRunLength(TileState[,] grid, int cols, int rows,
                                              int outer, int start, bool horizontal)
        {
            TileState first = horizontal ? grid[start, outer] : grid[outer, start];
            if (first.IsEmpty) return 1;

            int limit = horizontal ? cols : rows;
            int len   = 1;
            for (int i = start + 1; i < limit; i++)
            {
                TileState cur = horizontal ? grid[i, outer] : grid[outer, i];
                if (!TileState.ColourMatch(first, cur)) break;
                len++;
            }
            return len;
        }

        private static int GetPatternRunLength(TileState[,] grid, int cols, int rows,
                                               int outer, int start, bool horizontal)
        {
            TileState first = horizontal ? grid[start, outer] : grid[outer, start];
            if (first.IsEmpty || first.Pattern == TilePattern.Solid) return 1;

            int limit = horizontal ? cols : rows;
            int len   = 1;
            for (int i = start + 1; i < limit; i++)
            {
                TileState cur = horizontal ? grid[i, outer] : grid[outer, i];
                if (!TileState.PatternMatch(first, cur)) break;
                len++;
            }
            return len;
        }

        // -----------------------------------------------------------------------
        //  Merge overlapping groups (e.g. T-shape becomes a single group)
        // -----------------------------------------------------------------------

        private static List<MatchGroup> MergeGroups(List<MatchGroup> raw)
        {
            // Union-Find style merge: if two groups share a cell they are combined
            bool merged = true;
            while (merged)
            {
                merged = false;
                for (int i = 0; i < raw.Count && !merged; i++)
                {
                    for (int j = i + 1; j < raw.Count && !merged; j++)
                    {
                        if (GroupsOverlap(raw[i], raw[j]))
                        {
                            MergeInto(raw[i], raw[j]);
                            raw.RemoveAt(j);
                            merged = true;
                        }
                    }
                }
            }
            return raw;
        }

        private static bool GroupsOverlap(MatchGroup a, MatchGroup b)
        {
            foreach (var cell in a.Cells)
                if (b.Cells.Contains(cell)) return true;
            return false;
        }

        private static void MergeInto(MatchGroup target, MatchGroup source)
        {
            foreach (var cell in source.Cells)
                if (!target.Cells.Contains(cell)) target.Cells.Add(cell);
            target.IsColour  = target.IsColour  || source.IsColour;
            target.IsPattern = target.IsPattern || source.IsPattern;
        }

        // -----------------------------------------------------------------------
        //  Convenience checks
        // -----------------------------------------------------------------------

        private static bool DoAllShareColour(TileState[,] grid, List<Vector2Int> cells)
        {
            if (cells.Count == 0) return false;
            TileState first = grid[cells[0].x, cells[0].y];
            for (int i = 1; i < cells.Count; i++)
                if (!TileState.ColourMatch(first, grid[cells[i].x, cells[i].y])) return false;
            return true;
        }

        private static bool DoAllSharePattern(TileState[,] grid, List<Vector2Int> cells)
        {
            if (cells.Count == 0) return false;
            TileState first = grid[cells[0].x, cells[0].y];
            if (first.Pattern == TilePattern.Solid) return false;
            for (int i = 1; i < cells.Count; i++)
                if (!TileState.PatternMatch(first, grid[cells[i].x, cells[i].y])) return false;
            return true;
        }
    }
}
