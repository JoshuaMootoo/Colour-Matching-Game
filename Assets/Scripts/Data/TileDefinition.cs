using UnityEngine;

/// <summary>
/// Defines all tile color and pattern enumerations used throughout the game.
/// Add new colors or patterns here to extend the game without modifying other scripts.
/// </summary>

namespace ColourMatch.Data
{
    // ---------------------------------------------------------------------------
    //  Tile colour palette – extend this to add more colours to harder levels
    // ---------------------------------------------------------------------------
    public enum TileColour
    {
        None    = 0,
        Red     = 1,
        Blue    = 2,
        Green   = 3,
        Yellow  = 4,
        Purple  = 5,
        Orange  = 6,
        Wild    = 7   // matches any colour (special power-up tile)
    }

    // ---------------------------------------------------------------------------
    //  Visual pattern displayed on top of the colour background
    // ---------------------------------------------------------------------------
    public enum TilePattern
    {
        Solid    = 0,   // plain – no overlay symbol
        Circle   = 1,   // ●
        Diamond  = 2,   // ◆
        Star     = 3,   // ★
        Cross    = 4,   // ✚
        Stripe   = 5    // ≡  (horizontal lines)
    }

    // ---------------------------------------------------------------------------
    //  Lightweight struct representing a single tile's logical state.
    //  Stored in the grid array; the Tile MonoBehaviour wraps this.
    // ---------------------------------------------------------------------------
    [System.Serializable]
    public struct TileState
    {
        public TileColour Colour;
        public TilePattern Pattern;
        public bool IsEmpty;      // true after a match removes the tile
        public bool IsWild;       // convenience shortcut for Colour == Wild

        public TileState(TileColour colour, TilePattern pattern)
        {
            Colour  = colour;
            Pattern = pattern;
            IsEmpty = false;
            IsWild  = colour == TileColour.Wild;
        }

        public static TileState Empty => new TileState { IsEmpty = true };

        /// <summary>Returns true when two tiles are considered a colour match.</summary>
        public static bool ColourMatch(TileState a, TileState b)
        {
            if (a.IsEmpty || b.IsEmpty) return false;
            if (a.IsWild || b.IsWild)   return true;
            return a.Colour == b.Colour;
        }

        /// <summary>Returns true when two tiles share the same pattern.</summary>
        public static bool PatternMatch(TileState a, TileState b)
        {
            if (a.IsEmpty || b.IsEmpty)           return false;
            if (a.Pattern == TilePattern.Solid ||
                b.Pattern == TilePattern.Solid)   return false; // solid never pattern-matches
            return a.Pattern == b.Pattern;
        }
    }

    // ---------------------------------------------------------------------------
    //  Pretty colour values used by the TileRenderer to tint SpriteRenderers
    // ---------------------------------------------------------------------------
    public static class TileColourPalette
    {
        public static Color GetUnityColour(TileColour tc) => tc switch
        {
            TileColour.Red    => new Color(0.92f, 0.25f, 0.25f),
            TileColour.Blue   => new Color(0.22f, 0.51f, 0.93f),
            TileColour.Green  => new Color(0.22f, 0.78f, 0.36f),
            TileColour.Yellow => new Color(0.99f, 0.86f, 0.18f),
            TileColour.Purple => new Color(0.61f, 0.27f, 0.92f),
            TileColour.Orange => new Color(1.00f, 0.59f, 0.12f),
            TileColour.Wild   => new Color(1.00f, 1.00f, 1.00f),
            _                 => Color.grey
        };

        /// <summary>Unicode glyph used as the pattern overlay on a Text component.</summary>
        public static string GetPatternGlyph(TilePattern tp) => tp switch
        {
            TilePattern.Solid   => "",
            TilePattern.Circle  => "●",
            TilePattern.Diamond => "◆",
            TilePattern.Star    => "★",
            TilePattern.Cross   => "✚",
            TilePattern.Stripe  => "≡",
            _                   => ""
        };
    }
}
