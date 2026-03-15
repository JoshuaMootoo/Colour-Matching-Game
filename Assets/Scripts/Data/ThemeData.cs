using UnityEngine;
using ColourMatch.Data;

/// <summary>
/// ScriptableObject that bundles the visual look of the game.
/// Swap themes at runtime by passing a different ThemeData to ThemeManager.
/// Create new themes via Assets > Create > ColourMatch > Theme Data.
/// </summary>

namespace ColourMatch.Data
{
    [CreateAssetMenu(menuName = "ColourMatch/Theme Data", fileName = "Theme_Default")]
    public class ThemeData : ScriptableObject
    {
        [Header("Identity")]
        public string themeName = "Classic";

        // -----------------------------------------------------------------------
        //  Background
        // -----------------------------------------------------------------------
        [Header("Colours")]
        public Color backgroundColour  = new Color(0.12f, 0.12f, 0.20f);
        public Color gridLineColour    = new Color(1f, 1f, 1f, 0.08f);
        public Color tileBorderColour  = new Color(1f, 1f, 1f, 0.25f);

        // -----------------------------------------------------------------------
        //  UI colours
        // -----------------------------------------------------------------------
        [Header("UI")]
        public Color primaryButtonColour   = new Color(0.22f, 0.51f, 0.93f);
        public Color secondaryButtonColour = new Color(0.33f, 0.33f, 0.40f);
        public Color panelColour           = new Color(0.15f, 0.15f, 0.25f, 0.95f);
        public Color headerTextColour      = Color.white;
        public Color bodyTextColour        = new Color(0.85f, 0.85f, 0.85f);
        public Color scoreTextColour       = new Color(1f, 0.86f, 0.18f);

        // -----------------------------------------------------------------------
        //  Tile overrides (leave null to use TileColourPalette defaults)
        // -----------------------------------------------------------------------
        [Header("Tile Colour Overrides (optional)")]
        public Color redOverride    = Color.clear;
        public Color blueOverride   = Color.clear;
        public Color greenOverride  = Color.clear;
        public Color yellowOverride = Color.clear;
        public Color purpleOverride = Color.clear;
        public Color orangeOverride = Color.clear;

        // -----------------------------------------------------------------------
        //  Sprites (optional – can remain null; code falls back to solid squares)
        // -----------------------------------------------------------------------
        [Header("Sprites (optional placeholders)")]
        public Sprite tileBackgroundSprite;
        public Sprite tileBorderSprite;
        public Sprite starFilledSprite;
        public Sprite starEmptySprite;
        public Sprite lockSprite;
        public Sprite hintSprite;

        // -----------------------------------------------------------------------
        //  Helper – resolve colour for a TileColour with optional theme override
        // -----------------------------------------------------------------------
        public Color ResolveTileColour(TileColour tc)
        {
            Color raw = tc switch
            {
                TileColour.Red    => redOverride,
                TileColour.Blue   => blueOverride,
                TileColour.Green  => greenOverride,
                TileColour.Yellow => yellowOverride,
                TileColour.Purple => purpleOverride,
                TileColour.Orange => orangeOverride,
                _                 => Color.clear
            };

            // If override is transparent/clear use the default palette
            return (raw.a > 0.01f) ? raw : TileColourPalette.GetUnityColour(tc);
        }
    }
}
