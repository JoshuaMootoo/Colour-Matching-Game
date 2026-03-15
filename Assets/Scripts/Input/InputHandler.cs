using UnityEngine;
using ColourMatch.Grid;
using ColourMatch.Core;

/// <summary>
/// Translates raw touch / mouse input into game actions.
///
/// Supported gestures:
///   • Tap         – select / swap tiles
///   • Swipe       – quick directional swap (swipes the first touched tile in the swipe direction)
///   • Long press  – reserved for future power-up activation (currently unused)
///
/// Works on both editor (mouse) and device (touch) without ifdef blocks.
/// </summary>

namespace ColourMatch.Input
{
    public class InputHandler : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Tuning constants
        // -----------------------------------------------------------------------
        [Header("Gesture Thresholds")]
        [Tooltip("Minimum drag distance (pixels) to register as a swipe rather than a tap.")]
        [SerializeField] private float swipeThreshold = 40f;

        [Tooltip("Maximum time (seconds) between pointer-down and pointer-up for a tap.")]
        [SerializeField] private float tapMaxDuration = 0.3f;

        // -----------------------------------------------------------------------
        //  Runtime state
        // -----------------------------------------------------------------------
        private Vector2 _pointerDownPos;
        private float   _pointerDownTime;
        private bool    _isDragging;
        private Tile    _dragOriginTile;

        // Cache the main camera for repeated ray-casts
        private Camera _cam;

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void Awake()
        {
            _cam = Camera.main;
        }

        private void Update()
        {
            if (GameManager.Instance?.CurrentState != GameManager.GameState.Playing) return;
            if (GridManager.Instance?.IsAnimating == true) return;

#if UNITY_EDITOR || UNITY_STANDALONE || UNITY_WEBGL
            HandleMouseInput();
#else
            HandleTouchInput();
#endif
        }

        // -----------------------------------------------------------------------
        //  Mouse input (editor / desktop)
        // -----------------------------------------------------------------------

        private void HandleMouseInput()
        {
            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                _pointerDownPos  = UnityEngine.Input.mousePosition;
                _pointerDownTime = Time.unscaledTime;
                _isDragging      = false;
                _dragOriginTile  = RaycastToTile(UnityEngine.Input.mousePosition);
            }

            if (UnityEngine.Input.GetMouseButton(0))
            {
                float drag = Vector2.Distance(UnityEngine.Input.mousePosition, _pointerDownPos);
                if (drag > swipeThreshold && !_isDragging)
                    _isDragging = true;
            }

            if (UnityEngine.Input.GetMouseButtonUp(0))
            {
                float duration = Time.unscaledTime - _pointerDownTime;
                Vector2 delta  = (Vector2)UnityEngine.Input.mousePosition - _pointerDownPos;

                if (_isDragging && _dragOriginTile != null)
                    HandleSwipe(_dragOriginTile, delta);
                else if (duration <= tapMaxDuration)
                    HandleTap(UnityEngine.Input.mousePosition);

                _isDragging     = false;
                _dragOriginTile = null;
            }
        }

        // -----------------------------------------------------------------------
        //  Touch input (mobile)
        // -----------------------------------------------------------------------

        private void HandleTouchInput()
        {
            if (UnityEngine.Input.touchCount == 0) return;

            Touch touch = UnityEngine.Input.GetTouch(0);

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    _pointerDownPos  = touch.position;
                    _pointerDownTime = Time.unscaledTime;
                    _isDragging      = false;
                    _dragOriginTile  = RaycastToTile(touch.position);
                    break;

                case TouchPhase.Moved:
                    float drag = Vector2.Distance(touch.position, _pointerDownPos);
                    if (drag > swipeThreshold && !_isDragging)
                        _isDragging = true;
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    float dur   = Time.unscaledTime - _pointerDownTime;
                    Vector2 del = touch.position - _pointerDownPos;

                    if (_isDragging && _dragOriginTile != null)
                        HandleSwipe(_dragOriginTile, del);
                    else if (dur <= tapMaxDuration)
                        HandleTap(touch.position);

                    _isDragging     = false;
                    _dragOriginTile = null;
                    break;
            }
        }

        // -----------------------------------------------------------------------
        //  Gesture handlers
        // -----------------------------------------------------------------------

        private void HandleTap(Vector2 screenPos)
        {
            Tile tile = RaycastToTile(screenPos);
            if (tile == null) return;
            GridManager.Instance?.OnTileTapped(tile.Col, tile.Row);
        }

        /// <summary>
        /// Converts a swipe direction into a neighbouring cell index and asks
        /// GridManager to swap the origin tile with that neighbour.
        /// </summary>
        private void HandleSwipe(Tile origin, Vector2 delta)
        {
            // Determine dominant axis
            Vector2Int dir;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                dir = delta.x > 0 ? Vector2Int.right : Vector2Int.left;
            else
                dir = delta.y > 0 ? Vector2Int.up : Vector2Int.down;

            int targetCol = origin.Col + dir.x;
            int targetRow = origin.Row + dir.y;

            // Select origin first, then tap the neighbour to trigger the swap logic
            GridManager.Instance?.OnTileTapped(origin.Col, origin.Row);
            GridManager.Instance?.OnTileTapped(targetCol, targetRow);
        }

        // -----------------------------------------------------------------------
        //  Ray-cast helper
        // -----------------------------------------------------------------------

        /// <summary>Fires a ray from screen position and returns the Tile hit, or null.</summary>
        private Tile RaycastToTile(Vector2 screenPos)
        {
            if (_cam == null) return null;

            Vector3 world = _cam.ScreenToWorldPoint(new Vector3(screenPos.x, screenPos.y, 10f));
            RaycastHit2D hit = Physics2D.Raycast(world, Vector2.zero);

            return hit.collider != null ? hit.collider.GetComponent<Tile>() : null;
        }
    }
}
