# Colour Matching Game — Unity Prototype

A fully modular **Color & Pattern Matching Puzzle** for Android (and any platform Unity supports).
Match 3+ tiles of the same colour or pattern to score points, chain cascade reactions, and progress through 8 built-in levels.

---

## Quick Start

### Requirements
| Tool | Version |
|------|---------|
| Unity Hub | any recent |
| Unity Editor | **2022.3 LTS** or newer (2D template) |
| TextMeshPro | included via Package Manager |

---

## Setup Steps (≈ 5 minutes)

### 1 — Create a new Unity project

1. Open **Unity Hub → New Project**
2. Template: **2D (Core)**
3. Name it anything (e.g. `ColourMatchGame`)
4. Click **Create Project**

### 2 — Import the scripts

Copy the following folders from this repository into your Unity project's `Assets/` folder:

```
Assets/
├── Scripts/
│   ├── Core/
│   ├── Grid/
│   ├── Input/
│   ├── Animation/
│   ├── UI/
│   └── Data/
├── Editor/
└── Packages/manifest.json   ← replace the existing one
```

Also replace `ProjectSettings/ProjectSettings.asset` and `ProjectSettings/QualitySettings.asset`.

> **Tip:** You can drag-and-drop the entire `Assets/` folder from your file manager into the Unity Project window.

### 3 — Import TextMeshPro

If prompted, click **Import TMP Essentials** in the TextMeshPro dialog that appears.

### 4 — Run the Setup Wizard

In Unity's top menu bar:

```
ColourMatch > Setup Project   (shortcut: Ctrl+Shift+S)
```

This wizard will:
- Create **three scenes**: `MainMenu`, `LevelSelect`, `Game`
- Create the **Tile prefab** with correct SpriteRenderer hierarchy
- Create **8 LevelData** ScriptableObjects in `Assets/Resources/Levels/`
- Create a default **ThemeData** asset
- Add all scenes to **Build Settings**

Click **Yes** when prompted.

### 5 — Press Play

1. Open `Assets/Scenes/MainMenu.unity`
2. Press ▶ **Play** in the Unity Editor
3. Click **PLAY** to jump straight to Level 1

---

## Project Structure

```
Assets/
├── Editor/
│   └── GameSetup.cs          ← Setup wizard (Editor-only)
│
├── Scripts/
│   ├── Core/
│   │   ├── GameManager.cs    ← State machine singleton (persists across scenes)
│   │   ├── LevelManager.cs   ← Level catalogue + current level tracking
│   │   ├── ScoreManager.cs   ← Score, combo multiplier, win detection
│   │   ├── AudioManager.cs   ← Music + SFX (fire-and-forget API)
│   │   └── SaveSystem.cs     ← JSON save/load to persistent storage
│   │
│   ├── Grid/
│   │   ├── GridManager.cs    ← Grid state, swap logic, cascade loop
│   │   ├── Tile.cs           ← Per-tile MonoBehaviour (visual + animations)
│   │   ├── MatchDetector.cs  ← Pure-logic match scanning (no MonoBehaviour)
│   │   └── HintSystem.cs     ← Brute-force best-move finder
│   │
│   ├── Input/
│   │   └── InputHandler.cs   ← Touch/mouse → tap/swipe → GridManager calls
│   │
│   ├── Animation/
│   │   └── TileAnimator.cs   ← Coroutine helpers (fade, slide, shake, count-up)
│   │
│   ├── UI/
│   │   ├── MainMenuUI.cs
│   │   ├── LevelSelectUI.cs
│   │   ├── LevelButtonUI.cs  ← Single level-select button
│   │   ├── InGameUI.cs       ← HUD (score, moves, timer, hint, pause)
│   │   ├── GameOverUI.cs
│   │   ├── LevelCompleteUI.cs
│   │   └── SettingsUI.cs
│   │
│   └── Data/
│       ├── TileDefinition.cs  ← Enums: TileColour, TilePattern + palette helpers
│       ├── LevelData.cs       ← ScriptableObject per level
│       ├── PlayerProgressData.cs ← Serialisable save data
│       └── ThemeData.cs       ← ScriptableObject for visual theming
│
├── Resources/
│   ├── Levels/               ← LevelData_00.asset … LevelData_07.asset
│   └── Themes/               ← Theme_Default.asset
│
├── Prefabs/
│   └── Tile.prefab           ← Created by Setup wizard
│
└── Scenes/
    ├── MainMenu.unity
    ├── LevelSelect.unity
    └── Game.unity
```

---

## Gameplay

| Action | Gesture |
|--------|---------|
| Select tile | Tap |
| Deselect | Tap same tile again |
| Swap tiles | Tap second adjacent tile (after selecting first) |
| Quick swap | Swipe from one tile toward a neighbour |
| Hint | Tap the **?** button (in-game) |
| Pause | Tap **II** (top-right) |

### Match rules
- **3 or more** consecutive tiles sharing the same **colour** in a row or column → colour match
- **3 or more** consecutive tiles sharing the same **pattern** (non-Solid) → pattern match
- Both colour **and** pattern match simultaneously → **1.5× bonus**
- Cascade chain reactions multiply the combo multiplier (up to **3×**)

### Scoring
```
base = matchSize × pointsPerTile
extra tiles bonus = base × bonusPerExtraTile^(matchSize - 3)
cascade bonus = base × cascadeMultiplier^cascadeLevel
both-match bonus = ×1.5
combo multiplier = 1.0 + 0.2 per cascade step (capped at 3.0)
```

---

## Built-in Levels

| # | Name | Grid | Colours | Patterns | Target | Moves |
|---|------|------|---------|----------|--------|-------|
| 1 | Warm-Up | 5×5 | 3 | Solid | 400 | 20 |
| 2 | Four Hues | 5×5 | 4 | Solid + Circle | 600 | 18 |
| 3 | Patterned | 6×6 | 4 | + Diamond | 900 | 22 |
| 4 | Five Shades | 6×6 | 5 | + Star | 1 200 | 20 |
| 5 | Spectrum | 7×7 | 6 | + Cross | 2 000 | 25 |
| 6 | Wild Frenzy | 7×7 | 6+Wild | All | 3 000 | 28 |
| 7 | Speed Run | 6×6 | 4 | Solid + Circle | 1 500 | ∞ (60 s) |
| 8 | Grand Puzzle | 8×8 | 6 | All | 4 500 | 35 |

---

## Adding New Levels

1. In the Unity Editor: **Assets > Create > ColourMatch > Level Data**
2. Fill in the Inspector fields (grid size, colours, target score, etc.)
3. Move the asset to `Assets/Resources/Levels/`
4. `LevelManager` will pick it up automatically on the next Play

No code changes required.

---

## Adding New Themes

1. **Assets > Create > ColourMatch > Theme Data**
2. Override colours and sprites in the Inspector
3. Pass the `ThemeData` asset to `ThemeManager` at runtime

---

## Building for Android

1. **File > Build Settings > Android > Switch Platform**
2. Set **Minimum API Level** to 22 (Android 5.1)
3. Enable **IL2CPP** scripting backend for release builds
4. Click **Build And Run**

> The project is configured for portrait orientation and 1080×1920 reference resolution with adaptive scaling.

---

## Extending the Game

| Feature | Where to add |
|---------|-------------|
| New tile colour | Add to `TileColour` enum in `TileDefinition.cs` + add entry to `TileColourPalette.GetUnityColour()` |
| New pattern | Add to `TilePattern` enum + add glyph in `GetPatternGlyph()` |
| New SFX | Add `SfxId` entry in `AudioManager.cs`, assign clip in Inspector |
| Power-up tiles | Subclass `Tile.cs` and override match behaviour in `MatchDetector.cs` |
| Cloud saves | Replace `SaveSystem.cs` implementation; the `PlayerProgressData` struct stays the same |

---

## Architecture Overview

```
GameManager (state machine)
    │
    ├── LevelManager  (level catalogue)
    ├── ScoreManager  (scoring + events)
    ├── AudioManager  (SFX / music)
    └── SaveSystem    (static, JSON)

Game Scene:
    GridManager ──► MatchDetector (static)
         │      ──► HintSystem
         │      ◄── InputHandler (touch/mouse)
         │
    Tile[] ──► TileAnimator (coroutines)
         │
    InGameUI ──► ScoreManager (events)
             ──► GameOverUI
             ──► LevelCompleteUI
```

All cross-scene communication goes through **GameManager** singleton events so no scene-specific references leak between scenes.

---

## License

MIT — free to use, modify, and distribute.