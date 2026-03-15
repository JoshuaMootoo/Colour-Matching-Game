using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ColourMatch.Core;
using ColourMatch.Data;

/// <summary>
/// Owns the grid data and all grid-level operations:
///   • Spawning tiles at level start
///   • Swapping two tiles (player-initiated)
///   • Detecting matches after a swap
///   • Removing matched tiles and refilling with new ones (cascade loop)
///   • Forwarding scores to ScoreManager
///   • Checking move/time limits and triggering game-over
///
/// The grid is a 2-D array [col, row] where col 0 is left and row 0 is bottom.
/// World-space layout: tiles are spaced by tileSize, centred on the GridManager's
/// transform position.
/// </summary>

namespace ColourMatch.Grid
{
    [RequireComponent(typeof(HintSystem))]
    public class GridManager : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Singleton
        // -----------------------------------------------------------------------
        public static GridManager Instance { get; private set; }

        // -----------------------------------------------------------------------
        //  Inspector config
        // -----------------------------------------------------------------------
        [Header("Tile Prefab")]
        [Tooltip("Prefab containing the Tile script + SpriteRenderer hierarchy.")]
        public GameObject tilePrefab;

        [Header("Layout")]
        [Tooltip("World-space size of one tile (including gap).")]
        public float tileSize = 1.0f;

        [Header("Input")]
        [Tooltip("Set to true while a swap/cascade animation is running to block further input.")]
        public bool IsAnimating { get; private set; }

        // -----------------------------------------------------------------------
        //  Runtime data
        // -----------------------------------------------------------------------
        public TileState[,] GridState  { get; private set; }  // logical grid

        private Tile[,]     _tileObjs;                         // visual GameObjects
        private LevelData   _level;
        private int         _cols, _rows;
        private Tile        _selectedTile;

        // Countdown timer support
        private float _timeRemaining;
        private bool  _timerActive;

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Start()
        {
            _level = LevelManager.Instance?.CurrentLevelData;
            if (_level == null)
            {
                Debug.LogError("[GridManager] No level data – did LevelManager.SetCurrentLevel() run?");
                return;
            }

            BuildGrid();

            // Initialise sub-systems
            ScoreManager.Instance?.Initialise(
                _level.targetScore,
                _level.pointsPerTile,
                _level.bonusPerExtraTile,
                _level.cascadeMultiplier);

            GetComponent<HintSystem>()?.Initialise(_level.maxHints);

            // Timer
            if (_level.timeLimitSeconds > 0f)
            {
                _timeRemaining = _level.timeLimitSeconds;
                _timerActive   = true;
            }
        }

        private void Update()
        {
            if (_timerActive)
            {
                _timeRemaining -= Time.deltaTime;
                InGameUI.Instance?.UpdateTimer(_timeRemaining);

                if (_timeRemaining <= 0f)
                {
                    _timerActive = false;
                    GameManager.Instance?.TriggerGameOver();
                }
            }
        }

        // -----------------------------------------------------------------------
        //  Grid construction
        // -----------------------------------------------------------------------

        private void BuildGrid()
        {
            _cols     = _level.columns;
            _rows     = _level.rows;
            GridState = new TileState[_cols, _rows];
            _tileObjs = new Tile[_cols, _rows];

            // Centre the grid on this transform
            float offsetX = (_cols - 1) * tileSize * 0.5f;
            float offsetY = (_rows - 1) * tileSize * 0.5f;

            for (int c = 0; c < _cols; c++)
            {
                for (int r = 0; r < _rows; r++)
                {
                    TileState state = GenerateRandomState();
                    GridState[c, r] = state;

                    Vector3 pos = transform.position +
                                  new Vector3(c * tileSize - offsetX,
                                              r * tileSize - offsetY, 0f);
                    SpawnTile(c, r, state, pos);
                }
            }

            // Resolve any accidental matches at spawn time (re-roll until clean)
            ResolveInitialMatches();
        }

        private void SpawnTile(int col, int row, TileState state, Vector3 worldPos)
        {
            if (tilePrefab == null)
            {
                Debug.LogError("[GridManager] tilePrefab is null. Assign it in the Inspector.");
                return;
            }

            GameObject go = Instantiate(tilePrefab, worldPos, Quaternion.identity, transform);
            go.name = $"Tile_{col}_{row}";

            Tile tile = go.GetComponent<Tile>();
            tile.Initialise(col, row, state);
            _tileObjs[col, row] = tile;
        }

        /// <summary>Re-rolls tiles that form matches on spawn so the board starts clean.</summary>
        private void ResolveInitialMatches()
        {
            const int maxAttempts = 100;
            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                List<MatchDetector.MatchGroup> matches = MatchDetector.FindAllMatches(GridState);
                if (matches.Count == 0) break;

                foreach (var match in matches)
                {
                    // Re-roll each cell in the match group
                    foreach (var cell in match.Cells)
                    {
                        TileState newState = GenerateRandomState();
                        GridState[cell.x, cell.y] = newState;
                        _tileObjs[cell.x, cell.y]?.SetState(newState);
                    }
                }
            }
        }

        // -----------------------------------------------------------------------
        //  Input entry point (called by InputHandler)
        // -----------------------------------------------------------------------

        /// <summary>
        /// Handles a tap on the tile at grid position (col, row).
        /// First tap = select; second tap = attempt swap.
        /// </summary>
        public void OnTileTapped(int col, int row)
        {
            if (IsAnimating) return;
            if (GameManager.Instance?.CurrentState != GameManager.GameState.Playing) return;

            Tile tapped = GetTileAt(col, row);
            if (tapped == null || tapped.IsEmpty) return;

            if (_selectedTile == null)
            {
                // First tap – select
                _selectedTile = tapped;
                _selectedTile.SetSelected(true);
                AudioManager.Instance?.PlaySfx(AudioManager.SfxId.TileSelect);
            }
            else if (_selectedTile == tapped)
            {
                // Tapped same tile – deselect
                _selectedTile.SetSelected(false);
                _selectedTile = null;
            }
            else
            {
                // Second tap – attempt swap (adjacency not required, but preferred)
                AttemptSwap(_selectedTile, tapped);
                _selectedTile.SetSelected(false);
                _selectedTile = null;
            }
        }

        // -----------------------------------------------------------------------
        //  Swap logic
        // -----------------------------------------------------------------------

        private void AttemptSwap(Tile a, Tile b)
        {
            Vector2Int posA = new Vector2Int(a.Col, a.Row);
            Vector2Int posB = new Vector2Int(b.Col, b.Row);

            // Only allow adjacent swaps
            if (!AreAdjacent(posA, posB))
            {
                // Select the new tile instead
                _selectedTile = b;
                _selectedTile.SetSelected(true);
                return;
            }

            bool createsMatch = MatchDetector.SwapCreatesMatch(GridState, posA, posB);

            if (!createsMatch)
            {
                // Invalid swap – shake tiles and return
                StartCoroutine(AnimateInvalidSwap(a, b));
                LevelManager.Instance?.RegisterMove();
                AudioManager.Instance?.PlaySfx(AudioManager.SfxId.TileSwapInvalid);
                CheckMoveLimit();
                return;
            }

            // Valid swap
            LevelManager.Instance?.RegisterMove();
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.TileSwap);

            // Swap logical state
            SwapStates(posA, posB);

            // Kick off animated cascade
            StartCoroutine(AnimateSwapAndCascade(a, b));
            CheckMoveLimit();
        }

        private void SwapStates(Vector2Int a, Vector2Int b)
        {
            TileState tmp   = GridState[a.x, a.y];
            GridState[a.x, a.y] = GridState[b.x, b.y];
            GridState[b.x, b.y] = tmp;

            // Keep visual components in sync
            _tileObjs[a.x, a.y].SetState(GridState[a.x, a.y]);
            _tileObjs[b.x, b.y].SetState(GridState[b.x, b.y]);
        }

        // -----------------------------------------------------------------------
        //  Cascade loop
        // -----------------------------------------------------------------------

        private IEnumerator AnimateSwapAndCascade(Tile a, Tile b)
        {
            IsAnimating = true;

            // Animate the physical swap (slide tiles)
            Vector3 posA = a.transform.position;
            Vector3 posB = b.transform.position;
            yield return StartCoroutine(SwapPositions(a, b, posA, posB));

            // Swap the tile references in the visual array
            _tileObjs[a.Col, a.Row] = b;
            _tileObjs[b.Col, b.Row] = a;

            // NOTE: After the state swap the Tile objects have correct states but wrong col/row.
            // Re-initialise positions.
            int tempCol = a.Col, tempRow = a.Row;
            a.Initialise(b.Col, b.Row, GridState[b.Col, b.Row]);
            b.Initialise(tempCol, tempRow, GridState[tempCol, tempRow]);

            yield return StartCoroutine(CascadeLoop());
            IsAnimating = false;
        }

        private IEnumerator CascadeLoop()
        {
            int cascadeLevel = 0;
            bool anyMatch    = true;

            while (anyMatch)
            {
                List<MatchDetector.MatchGroup> matches = MatchDetector.FindAllMatches(GridState);
                if (matches.Count == 0) { anyMatch = false; break; }

                if (cascadeLevel > 0) ScoreManager.Instance?.IncrementCombo();

                AudioManager.Instance?.PlaySfx(
                    cascadeLevel == 0 ? AudioManager.SfxId.Match : AudioManager.SfxId.Cascade);

                // Score all groups
                foreach (var group in matches)
                {
                    ScoreManager.Instance?.AddMatchScore(
                        group.Cells.Count, cascadeLevel, group.IsBoth);
                }

                // Animate match removal
                yield return StartCoroutine(AnimateMatchRemoval(matches));

                // Remove matched tiles from state
                foreach (var group in matches)
                    foreach (var cell in group.Cells)
                        GridState[cell.x, cell.y] = TileState.Empty;

                // Drop tiles down to fill gaps
                yield return StartCoroutine(DropAndRefill());

                cascadeLevel++;
                yield return new WaitForSeconds(0.1f);
            }

            ScoreManager.Instance?.ResetCombo();
        }

        // -----------------------------------------------------------------------
        //  Match removal animation
        // -----------------------------------------------------------------------

        private IEnumerator AnimateMatchRemoval(List<MatchDetector.MatchGroup> matches)
        {
            var routines = new List<Coroutine>();

            foreach (var group in matches)
            {
                foreach (var cell in group.Cells)
                {
                    Tile t = _tileObjs[cell.x, cell.y];
                    if (t != null)
                    {
                        var c1 = StartCoroutine(t.PopScale());
                        var c2 = StartCoroutine(t.FadeOut(0.3f));
                        routines.Add(c1);
                        routines.Add(c2);
                    }
                }
            }

            yield return new WaitForSeconds(0.35f);
        }

        // -----------------------------------------------------------------------
        //  Drop (gravity) and refill
        // -----------------------------------------------------------------------

        private IEnumerator DropAndRefill()
        {
            float offsetX = (_cols - 1) * tileSize * 0.5f;
            float offsetY = (_rows - 1) * tileSize * 0.5f;

            for (int c = 0; c < _cols; c++)
            {
                // Compact column downward (row 0 = bottom)
                int writeRow = 0;
                for (int r = 0; r < _rows; r++)
                {
                    if (!GridState[c, r].IsEmpty)
                    {
                        if (r != writeRow)
                        {
                            GridState[c, writeRow]  = GridState[c, r];
                            GridState[c, r]         = TileState.Empty;

                            _tileObjs[c, writeRow]  = _tileObjs[c, r];
                            _tileObjs[c, r]         = null;

                            Tile moved = _tileObjs[c, writeRow];
                            if (moved != null)
                            {
                                moved.Initialise(c, writeRow, GridState[c, writeRow]);
                                Vector3 target = transform.position +
                                                 new Vector3(c * tileSize - offsetX,
                                                             writeRow * tileSize - offsetY, 0f);
                                StartCoroutine(moved.SlideToPosition(target, 0.15f));
                            }
                        }
                        writeRow++;
                    }
                }

                // Fill empty slots at the top with new tiles
                for (int r = writeRow; r < _rows; r++)
                {
                    TileState newState = GenerateRandomState();
                    GridState[c, r]   = newState;

                    Vector3 spawnPos = transform.position +
                                       new Vector3(c * tileSize - offsetX,
                                                   (_rows + (r - writeRow)) * tileSize - offsetY, 0f);
                    Vector3 targetPos = transform.position +
                                       new Vector3(c * tileSize - offsetX,
                                                   r * tileSize - offsetY, 0f);

                    if (_tileObjs[c, r] == null)
                    {
                        SpawnTile(c, r, newState, spawnPos);
                    }
                    else
                    {
                        _tileObjs[c, r].transform.position = spawnPos;
                        _tileObjs[c, r].Initialise(c, r, newState);
                    }

                    StartCoroutine(_tileObjs[c, r].SlideToPosition(targetPos, 0.18f));
                }
            }

            yield return new WaitForSeconds(0.25f);
        }

        // -----------------------------------------------------------------------
        //  Invalid swap animation
        // -----------------------------------------------------------------------

        private IEnumerator AnimateInvalidSwap(Tile a, Tile b)
        {
            IsAnimating = true;
            var c1 = StartCoroutine(a.Shake());
            var c2 = StartCoroutine(b.Shake());
            yield return c1;
            yield return c2;
            IsAnimating = false;
        }

        // -----------------------------------------------------------------------
        //  Animated position swap (visual only)
        // -----------------------------------------------------------------------

        private IEnumerator SwapPositions(Tile a, Tile b, Vector3 posA, Vector3 posB)
        {
            float dur = 0.15f;
            float t   = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float f = t / dur;
                a.transform.position = Vector3.Lerp(posA, posB, f);
                b.transform.position = Vector3.Lerp(posB, posA, f);
                yield return null;
            }
            a.transform.position = posB;
            b.transform.position = posA;
        }

        // -----------------------------------------------------------------------
        //  Move limit check
        // -----------------------------------------------------------------------

        private void CheckMoveLimit()
        {
            if (_level == null || _level.maxMoves <= 0) return;

            int remaining = LevelManager.Instance?.MovesRemaining() ?? -1;
            InGameUI.Instance?.UpdateMoves(remaining);

            if (remaining == 0)
            {
                // Give animations a moment, then check score
                StartCoroutine(DelayedGameOverCheck());
            }
        }

        private IEnumerator DelayedGameOverCheck()
        {
            yield return new WaitForSeconds(0.5f);
            if (GameManager.Instance?.CurrentState == GameManager.GameState.Playing)
                GameManager.Instance?.TriggerGameOver();
        }

        // -----------------------------------------------------------------------
        //  Utility
        // -----------------------------------------------------------------------

        public Tile GetTileAt(int col, int row)
        {
            if (col < 0 || col >= _cols || row < 0 || row >= _rows) return null;
            return _tileObjs[col, row];
        }

        private TileState GenerateRandomState()
        {
            if (_level == null) return new TileState(TileColour.Red, TilePattern.Solid);
            return new TileState(_level.GetRandomColour(), _level.GetRandomPattern());
        }

        private static bool AreAdjacent(Vector2Int a, Vector2Int b)
        {
            int dx = Mathf.Abs(a.x - b.x);
            int dy = Mathf.Abs(a.y - b.y);
            return (dx == 1 && dy == 0) || (dx == 0 && dy == 1);
        }
    }
}
