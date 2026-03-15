using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ColourMatch.Data;

/// <summary>
/// MonoBehaviour attached to every tile GameObject in the grid.
/// Owns the visual representation (SpriteRenderer + pattern text) and
/// exposes a simple state API used by GridManager and InputHandler.
///
/// Visual hierarchy expected:
///   Tile (this script, SpriteRenderer for background)
///   └── PatternLabel (TextMeshPro – shows the pattern glyph)
///   └── HighlightOverlay (SpriteRenderer – tinted white when selected)
///   └── HintArrow (SpriteRenderer – shown by HintSystem)
/// </summary>

namespace ColourMatch.Grid
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class Tile : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  State
        // -----------------------------------------------------------------------
        public TileState State     { get; private set; }
        public int       Col       { get; private set; }
        public int       Row       { get; private set; }
        public bool      IsSelected { get; private set; }
        public bool      IsEmpty   => State.IsEmpty;

        // -----------------------------------------------------------------------
        //  Component references (auto-found on Awake or set by TileFactory)
        // -----------------------------------------------------------------------
        private SpriteRenderer _bg;
        private SpriteRenderer _highlight;
        private SpriteRenderer _hintOverlay;
        private TextMeshPro    _patternLabel;

        // -----------------------------------------------------------------------
        //  Visual config
        // -----------------------------------------------------------------------
        [Header("Visual")]
        [SerializeField] private Color _selectedTint  = new Color(1f, 1f, 0.6f, 1f);
        [SerializeField] private Color _hintTint      = new Color(0.6f, 1f, 0.6f, 0.8f);
        [SerializeField] private float _selectedScale = 1.1f;
        [SerializeField] private float _normalScale   = 1.0f;

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void Awake()
        {
            _bg = GetComponent<SpriteRenderer>();

            // Find or create the highlight child
            Transform hlTf = transform.Find("Highlight");
            if (hlTf != null) _highlight = hlTf.GetComponent<SpriteRenderer>();

            // Find or create the hint overlay
            Transform hintTf = transform.Find("HintOverlay");
            if (hintTf != null) _hintOverlay = hintTf.GetComponent<SpriteRenderer>();

            // Find the pattern label
            _patternLabel = GetComponentInChildren<TextMeshPro>();

            SetHighlight(false);
            SetHint(false);
        }

        // -----------------------------------------------------------------------
        //  Initialisation
        // -----------------------------------------------------------------------

        /// <summary>Called by GridManager after spawning to assign grid position and state.</summary>
        public void Initialise(int col, int row, TileState state)
        {
            Col = col;
            Row = row;
            SetState(state);
        }

        /// <summary>Updates the tile's logical state and refreshes visuals.</summary>
        public void SetState(TileState state)
        {
            State = state;
            RefreshVisuals();
        }

        // -----------------------------------------------------------------------
        //  Selection
        // -----------------------------------------------------------------------
        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            SetHighlight(selected);
            transform.localScale = Vector3.one * (selected ? _selectedScale : _normalScale);
        }

        // -----------------------------------------------------------------------
        //  Hint
        // -----------------------------------------------------------------------
        public void SetHint(bool show)
        {
            if (_hintOverlay != null) _hintOverlay.enabled = show;
        }

        // -----------------------------------------------------------------------
        //  Visual refresh
        // -----------------------------------------------------------------------
        private void RefreshVisuals()
        {
            if (_bg == null) return;

            if (State.IsEmpty)
            {
                _bg.color = Color.clear;
                if (_patternLabel != null) _patternLabel.text = "";
                return;
            }

            // Background colour
            _bg.color = TileColourPalette.GetUnityColour(State.Colour);

            // Pattern glyph
            if (_patternLabel != null)
            {
                _patternLabel.text  = TileColourPalette.GetPatternGlyph(State.Pattern);
                _patternLabel.color = new Color(0f, 0f, 0f, 0.45f); // dark translucent
            }
        }

        private void SetHighlight(bool on)
        {
            if (_highlight == null) return;
            _highlight.enabled = on;
            _highlight.color   = on ? _selectedTint : Color.white;
        }

        // -----------------------------------------------------------------------
        //  Animation helpers (called by TileAnimator)
        // -----------------------------------------------------------------------

        /// <summary>Coroutine: fades the tile out then deactivates it.</summary>
        public IEnumerator FadeOut(float duration = 0.25f)
        {
            float t = 0f;
            Color start = _bg != null ? _bg.color : Color.white;
            while (t < duration)
            {
                t += Time.deltaTime;
                float a = Mathf.Lerp(1f, 0f, t / duration);
                if (_bg != null) _bg.color = new Color(start.r, start.g, start.b, a);
                if (_patternLabel != null) _patternLabel.alpha = a;
                yield return null;
            }
        }

        /// <summary>Coroutine: scales tile up then back to normal (pop effect).</summary>
        public IEnumerator PopScale(float peak = 1.3f, float duration = 0.15f)
        {
            float half = duration * 0.5f;
            float t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                float s = Mathf.Lerp(_normalScale, peak, t / half);
                transform.localScale = Vector3.one * s;
                yield return null;
            }
            t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                float s = Mathf.Lerp(peak, _normalScale, t / half);
                transform.localScale = Vector3.one * s;
                yield return null;
            }
            transform.localScale = Vector3.one * _normalScale;
        }

        /// <summary>Coroutine: slides the tile from its current position to targetWorld.</summary>
        public IEnumerator SlideToPosition(Vector3 targetWorld, float duration = 0.12f)
        {
            Vector3 start = transform.position;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(start, targetWorld, t / duration);
                yield return null;
            }
            transform.position = targetWorld;
        }

        /// <summary>Coroutine: shakes the tile to indicate an invalid swap.</summary>
        public IEnumerator Shake(float magnitude = 0.08f, float duration = 0.3f)
        {
            Vector3 origin = transform.localPosition;
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float x = origin.x + Mathf.Sin(t * 60f) * magnitude * (1f - t / duration);
                transform.localPosition = new Vector3(x, origin.y, origin.z);
                yield return null;
            }
            transform.localPosition = origin;
        }
    }
}
