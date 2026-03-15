// ============================================================================
//  GameSetup.cs  –  Unity Editor-only utility
//  Menu: ColourMatch > Setup Project
//
//  Run this ONCE after importing the scripts into a fresh Unity 2D project.
//  It will:
//    1. Create three scenes (MainMenu, LevelSelect, Game) and add them to Build Settings.
//    2. Populate each scene with all required GameObjects, components, and references.
//    3. Create a Tile prefab with the correct visual hierarchy.
//    4. Create default LevelData ScriptableObject assets in Resources/Levels/.
//    5. Create a default ThemeData asset.
//
//  Pre-requisites:
//    • TextMeshPro package installed (Window > Package Manager > TextMeshPro)
//    • All scripts from Assets/Scripts/ imported without compile errors
// ============================================================================

#if UNITY_EDITOR
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using ColourMatch.Data;

namespace ColourMatch.Editor
{
    public static class GameSetup
    {
        private const string SCENES_FOLDER    = "Assets/Scenes";
        private const string PREFABS_FOLDER   = "Assets/Prefabs";
        private const string RESOURCES_LEVELS = "Assets/Resources/Levels";
        private const string RESOURCES_THEMES = "Assets/Resources/Themes";

        // -----------------------------------------------------------------------
        //  Menu entry point
        // -----------------------------------------------------------------------
        [MenuItem("ColourMatch/Setup Project %#s")]
        public static void SetupProject()
        {
            if (!EditorUtility.DisplayDialog("ColourMatch Setup",
                "This will create scenes, prefabs, and ScriptableObject assets.\n" +
                "Any existing scenes with the same names will be overwritten.\n\n" +
                "Continue?", "Yes", "Cancel"))
                return;

            EnsureFolders();
            CreateTilePrefab();
            CreateDefaultTheme();
            CreateDefaultLevelAssets();
            CreateMainMenuScene();
            CreateLevelSelectScene();
            CreateGameScene();
            AddScenesToBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorUtility.DisplayDialog("ColourMatch Setup",
                "Project setup complete!\n\n" +
                "Open Assets/Scenes/MainMenu.unity and press Play to start.", "OK");
        }

        // -----------------------------------------------------------------------
        //  Folder creation
        // -----------------------------------------------------------------------
        private static void EnsureFolders()
        {
            string[] folders =
            {
                SCENES_FOLDER, PREFABS_FOLDER,
                RESOURCES_LEVELS, RESOURCES_THEMES,
                "Assets/Scripts/Core", "Assets/Scripts/Grid",
                "Assets/Scripts/Input", "Assets/Scripts/Animation",
                "Assets/Scripts/UI", "Assets/Scripts/Data"
            };

            foreach (string f in folders)
            {
                if (!AssetDatabase.IsValidFolder(f))
                {
                    string parent = Path.GetDirectoryName(f).Replace("\\", "/");
                    string child  = Path.GetFileName(f);
                    AssetDatabase.CreateFolder(parent, child);
                }
            }
        }

        // -----------------------------------------------------------------------
        //  Tile Prefab
        // -----------------------------------------------------------------------
        private static void CreateTilePrefab()
        {
            string path = $"{PREFABS_FOLDER}/Tile.prefab";

            // Root
            var root = new GameObject("Tile");

            // Background SpriteRenderer (1×1 white square)
            var bgSr = root.AddComponent<SpriteRenderer>();
            bgSr.sprite = GetOrCreateWhiteSprite();
            bgSr.color  = Color.red; // placeholder; GridManager sets real colour

            // BoxCollider2D for input raycasting
            var col = root.AddComponent<BoxCollider2D>();
            col.size = Vector2.one * 0.9f;

            // Add Tile script
            root.AddComponent<ColourMatch.Grid.Tile>();

            // Highlight child (semi-transparent overlay)
            var hlGo = new GameObject("Highlight");
            hlGo.transform.SetParent(root.transform);
            hlGo.transform.localPosition = Vector3.zero;
            hlGo.transform.localScale    = Vector3.one;
            var hlSr = hlGo.AddComponent<SpriteRenderer>();
            hlSr.sprite       = GetOrCreateWhiteSprite();
            hlSr.color        = new Color(1f, 1f, 0.5f, 0.35f);
            hlSr.sortingOrder = 1;
            hlGo.SetActive(true);

            // HintOverlay child
            var hintGo = new GameObject("HintOverlay");
            hintGo.transform.SetParent(root.transform);
            hintGo.transform.localPosition = Vector3.zero;
            hintGo.transform.localScale    = Vector3.one;
            var hintSr = hintGo.AddComponent<SpriteRenderer>();
            hintSr.sprite       = GetOrCreateWhiteSprite();
            hintSr.color        = new Color(0.4f, 1f, 0.4f, 0.45f);
            hintSr.sortingOrder = 2;
            hintGo.SetActive(true);

            // Pattern label (world-space TextMeshPro)
            var labelGo = new GameObject("PatternLabel");
            labelGo.transform.SetParent(root.transform);
            labelGo.transform.localPosition = new Vector3(0f, 0f, -0.1f);
            labelGo.transform.localScale    = Vector3.one * 0.6f;
            var tmp = labelGo.AddComponent<TextMeshPro>();
            tmp.alignment         = TextAlignmentOptions.Center;
            tmp.fontSize          = 3f;
            tmp.text              = "●";
            tmp.color             = new Color(0f, 0f, 0f, 0.4f);
            tmp.sortingOrder      = 3;

            // Save prefab
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);

            Debug.Log($"[GameSetup] Tile prefab created at {path}");
        }

        // -----------------------------------------------------------------------
        //  Theme ScriptableObject
        // -----------------------------------------------------------------------
        private static void CreateDefaultTheme()
        {
            string path = $"{RESOURCES_THEMES}/Theme_Default.asset";
            if (File.Exists(path)) return;

            var theme = ScriptableObject.CreateInstance<ThemeData>();
            theme.themeName = "Classic";
            AssetDatabase.CreateAsset(theme, path);
            Debug.Log("[GameSetup] Default theme created.");
        }

        // -----------------------------------------------------------------------
        //  LevelData assets
        // -----------------------------------------------------------------------
        private static void CreateDefaultLevelAssets()
        {
            // The levels are also generated at runtime by LevelManager, but having
            // real assets means designers can tweak them in the Inspector.

            var definitions = new (int idx, string name, int cols, int rows,
                                   TileColour[] colours, TilePattern[] patterns,
                                   int target, int moves, int hints)[]
            {
                (0, "Warm-Up",    5, 5,
                 new[]{TileColour.Red,TileColour.Blue,TileColour.Green},
                 new[]{TilePattern.Solid},
                 400, 20, 3),
                (1, "Four Hues",  5, 5,
                 new[]{TileColour.Red,TileColour.Blue,TileColour.Green,TileColour.Yellow},
                 new[]{TilePattern.Solid,TilePattern.Circle},
                 600, 18, 2),
                (2, "Patterned",  6, 6,
                 new[]{TileColour.Red,TileColour.Blue,TileColour.Green,TileColour.Yellow},
                 new[]{TilePattern.Solid,TilePattern.Circle,TilePattern.Diamond},
                 900, 22, 2),
                (3, "Five Shades",6, 6,
                 new[]{TileColour.Red,TileColour.Blue,TileColour.Green,TileColour.Yellow,TileColour.Purple},
                 new[]{TilePattern.Solid,TilePattern.Circle,TilePattern.Star},
                 1200, 20, 2),
                (4, "Spectrum",   7, 7,
                 new[]{TileColour.Red,TileColour.Blue,TileColour.Green,
                       TileColour.Yellow,TileColour.Purple,TileColour.Orange},
                 new[]{TilePattern.Solid,TilePattern.Circle,TilePattern.Diamond,
                       TilePattern.Star,TilePattern.Cross},
                 2000, 25, 1),
            };

            foreach (var d in definitions)
            {
                string assetPath = $"{RESOURCES_LEVELS}/LevelData_{d.idx:00}.asset";
                if (File.Exists(assetPath)) continue;

                var ld = ScriptableObject.CreateInstance<LevelData>();
                ld.levelIndex        = d.idx;
                ld.levelName         = d.name;
                ld.columns           = d.cols;
                ld.rows              = d.rows;
                ld.availableColours  = d.colours;
                ld.availablePatterns = d.patterns;
                ld.targetScore       = d.target;
                ld.maxMoves          = d.moves;
                ld.maxHints          = d.hints;
                ld.oneStarScore      = d.target;
                ld.twoStarScore      = Mathf.RoundToInt(d.target * 1.5f);
                ld.threeStarScore    = d.target * 2;
                ld.name              = $"LevelData_{d.idx:00}";
                AssetDatabase.CreateAsset(ld, assetPath);
            }

            Debug.Log("[GameSetup] LevelData assets created in Resources/Levels/.");
        }

        // -----------------------------------------------------------------------
        //  Main Menu Scene
        // -----------------------------------------------------------------------
        private static void CreateMainMenuScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera");
            var cam   = camGo.AddComponent<Camera>();
            cam.clearFlags       = CameraClearFlags.SolidColor;
            cam.backgroundColor  = new Color(0.12f, 0.12f, 0.20f);
            cam.orthographic     = true;
            cam.orthographicSize = 5f;
            cam.tag              = "MainCamera";

            // Persistent singletons
            var gm = CreatePersistentSingletons();

            // Canvas
            var canvas = CreateCanvas("MainMenuCanvas");
            var canvasRt = canvas.GetComponent<RectTransform>();

            // Background panel
            var bgPanel = CreatePanel(canvas.transform, "Panel_Background",
                                      new Color(0.10f, 0.10f, 0.18f));
            StretchToFill(bgPanel.GetComponent<RectTransform>());

            // Root group (for fade)
            var root = CreatePanel(canvas.transform, "Panel_Root", Color.clear);
            StretchToFill(root.GetComponent<RectTransform>());
            var cg = root.AddComponent<CanvasGroup>();

            // Title text
            CreateTMPLabel(root.transform, "Text_Title", "COLOUR MATCH",
                           new Vector2(0, 80), new Vector2(500, 120), 52,
                           new Color(1f, 0.86f, 0.18f));

            // Buttons
            float btnY = 20f;
            CreateMenuButton(root.transform, "Btn_Play",     "PLAY",     new Vector2(0, btnY));
            btnY -= 70f;
            CreateMenuButton(root.transform, "Btn_Levels",   "LEVELS",   new Vector2(0, btnY));
            btnY -= 70f;
            CreateMenuButton(root.transform, "Btn_Settings", "SETTINGS", new Vector2(0, btnY));
            btnY -= 70f;
            CreateMenuButton(root.transform, "Btn_Exit",     "EXIT",     new Vector2(0, btnY));

            // Version label bottom-left
            CreateTMPLabel(root.transform, "Text_Version", $"v{Application.version}",
                           new Vector2(-350, -260), new Vector2(200, 30), 14,
                           new Color(0.5f, 0.5f, 0.5f));

            // Settings panel (hidden)
            var settingsPanel = CreatePanel(root.transform, "Panel_Settings",
                                            new Color(0.1f, 0.1f, 0.2f, 0.97f));
            settingsPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(420, 320);
            settingsPanel.AddComponent<ColourMatch.UI.SettingsUI>();
            settingsPanel.SetActive(false);

            // Wire MainMenuUI
            var mmUI = root.AddComponent<ColourMatch.UI.MainMenuUI>();
            SetPrivateField(mmUI, "_rootGroup", cg);

            EditorSceneManager.SaveScene(scene, $"{SCENES_FOLDER}/MainMenu.unity");
            Debug.Log("[GameSetup] MainMenu scene created.");
        }

        // -----------------------------------------------------------------------
        //  Level Select Scene
        // -----------------------------------------------------------------------
        private static void CreateLevelSelectScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera");
            var cam   = camGo.AddComponent<Camera>();
            cam.clearFlags      = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.12f, 0.20f);
            cam.orthographic    = true;
            cam.tag             = "MainCamera";

            CreatePersistentSingletons();

            var canvas = CreateCanvas("LevelSelectCanvas");

            // Background
            var bg = CreatePanel(canvas.transform, "Panel_Background", new Color(0.10f, 0.10f, 0.18f));
            StretchToFill(bg.GetComponent<RectTransform>());

            // Root
            var root = CreatePanel(canvas.transform, "Panel_Root", Color.clear);
            StretchToFill(root.GetComponent<RectTransform>());

            // Title
            CreateTMPLabel(root.transform, "Text_Title", "SELECT LEVEL",
                           new Vector2(0, 200), new Vector2(400, 60), 36, Color.white);

            // Back button
            var btnBack = CreateMenuButton(root.transform, "Btn_Back", "← BACK",
                                           new Vector2(-300, 200), new Vector2(120, 50));

            // ScrollRect
            var scrollGo = new GameObject("ScrollRect_Levels");
            scrollGo.transform.SetParent(root.transform, false);
            var scrollRect = scrollGo.AddComponent<ScrollRect>();
            var scrollRt   = scrollGo.GetComponent<RectTransform>();
            scrollRt.anchoredPosition = new Vector2(0, -30);
            scrollRt.sizeDelta        = new Vector2(680, 380);

            // Viewport
            var viewportGo = new GameObject("Viewport");
            viewportGo.transform.SetParent(scrollGo.transform, false);
            viewportGo.AddComponent<Image>().color = Color.clear;
            viewportGo.AddComponent<Mask>().showMaskGraphic = false;
            var vpRt = viewportGo.GetComponent<RectTransform>();
            StretchToFill(vpRt);

            // Content (Grid Layout)
            var contentGo = new GameObject("Content");
            contentGo.transform.SetParent(viewportGo.transform, false);
            var contentRt = contentGo.AddComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0, 1);
            contentRt.anchorMax = new Vector2(1, 1);
            contentRt.pivot     = new Vector2(0.5f, 1f);
            contentRt.offsetMin = Vector2.zero;
            contentRt.offsetMax = Vector2.zero;
            var grid = contentGo.AddComponent<GridLayoutGroup>();
            grid.cellSize        = new Vector2(130, 130);
            grid.spacing         = new Vector2(12, 12);
            grid.padding         = new RectOffset(12, 12, 12, 12);
            grid.constraint      = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            contentGo.AddComponent<ContentSizeFitter>().verticalFit =
                ContentSizeFitter.FitMode.PreferredSize;

            scrollRect.viewport  = vpRt;
            scrollRect.content   = contentRt;
            scrollRect.horizontal = false;

            // LevelSelectUI
            var lsUI = root.AddComponent<ColourMatch.UI.LevelSelectUI>();
            SetPrivateField(lsUI, "_levelGrid", contentGo.transform);
            SetPrivateField(lsUI, "_btnBack", btnBack.GetComponent<Button>());

            // Level button prefab reference will be set manually or found at runtime
            EditorSceneManager.SaveScene(scene, $"{SCENES_FOLDER}/LevelSelect.unity");
            Debug.Log("[GameSetup] LevelSelect scene created.");
        }

        // -----------------------------------------------------------------------
        //  Game Scene
        // -----------------------------------------------------------------------
        private static void CreateGameScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var camGo = new GameObject("Main Camera");
            var cam   = camGo.AddComponent<Camera>();
            cam.clearFlags      = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.12f, 0.20f);
            cam.orthographic    = true;
            cam.orthographicSize = 5f;
            cam.tag             = "MainCamera";

            CreatePersistentSingletons();

            // GridManager GameObject
            var gridGo = new GameObject("GridManager");
            var gm     = gridGo.AddComponent<ColourMatch.Grid.GridManager>();
            gridGo.AddComponent<ColourMatch.Grid.HintSystem>();

            // Try to assign tile prefab
            var tilePrefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PREFABS_FOLDER}/Tile.prefab");
            if (tilePrefab != null)
                SetPrivateField(gm, "tilePrefab", tilePrefab);

            // InputHandler
            var inputGo = new GameObject("InputHandler");
            inputGo.AddComponent<ColourMatch.Input.InputHandler>();

            // ScoreManager
            var smGo = new GameObject("ScoreManager");
            smGo.AddComponent<ColourMatch.Core.ScoreManager>();

            // InGame Canvas
            var canvas = CreateCanvas("InGameCanvas");

            // Top bar
            var topBar = CreatePanel(canvas.transform, "Panel_TopBar", new Color(0,0,0,0.5f));
            var topRt  = topBar.GetComponent<RectTransform>();
            topRt.anchorMin        = new Vector2(0, 1);
            topRt.anchorMax        = new Vector2(1, 1);
            topRt.pivot            = new Vector2(0.5f, 1f);
            topRt.anchoredPosition = Vector2.zero;
            topRt.sizeDelta        = new Vector2(0, 90);

            var scoreLabel = CreateTMPLabel(topBar.transform, "Text_Score", "0",
                             new Vector2(0, -30), new Vector2(200, 50), 36,
                             new Color(1f, 0.86f, 0.18f));

            var movesLabel = CreateTMPLabel(topBar.transform, "Text_Moves", "Moves: 20",
                             new Vector2(220, -30), new Vector2(180, 40), 22, Color.white);

            var timerLabel = CreateTMPLabel(topBar.transform, "Text_Timer", "01:00",
                             new Vector2(220, -30), new Vector2(180, 40), 24, Color.white);
            timerLabel.gameObject.SetActive(false);

            var levelLabel = CreateTMPLabel(topBar.transform, "Text_LevelName", "Level 1",
                             new Vector2(-220, -30), new Vector2(200, 40), 20, Color.white);

            var pauseBtn = CreateMenuButton(topBar.transform, "Btn_Pause", "II",
                           new Vector2(320, -30), new Vector2(60, 50));

            // Score progress slider
            var sliderGo = new GameObject("Slider_ScoreProgress");
            sliderGo.transform.SetParent(canvas.transform, false);
            var slider = sliderGo.AddComponent<Slider>();
            var sliderRt = sliderGo.GetComponent<RectTransform>();
            sliderRt.anchorMin        = new Vector2(0, 1);
            sliderRt.anchorMax        = new Vector2(1, 1);
            sliderRt.pivot            = new Vector2(0.5f, 1f);
            sliderRt.anchoredPosition = new Vector2(0, -90);
            sliderRt.sizeDelta        = new Vector2(-20, 10);
            slider.minValue = 0; slider.maxValue = 1; slider.value = 0;

            // Hint button (bottom right)
            var hintBtn = CreateMenuButton(canvas.transform, "Btn_Hint", "?",
                          new Vector2(310, -400), new Vector2(80, 80));
            CreateTMPLabel(hintBtn.transform, "Text_HintCount", "3",
                           new Vector2(0, -35), new Vector2(60, 25), 16, Color.white);

            // Combo text
            var comboLabel = CreateTMPLabel(canvas.transform, "Text_Combo", "×1.0",
                             new Vector2(-280, -100), new Vector2(120, 50), 28,
                             new Color(1f, 0.6f, 0.1f));
            comboLabel.gameObject.SetActive(false);

            // Pause panel (full-screen overlay)
            var pausePanel = CreatePanel(canvas.transform, "Panel_Pause",
                                         new Color(0, 0, 0, 0.75f));
            StretchToFill(pausePanel.GetComponent<RectTransform>());
            CreateTMPLabel(pausePanel.transform, "Text_Paused", "PAUSED",
                           new Vector2(0, 80), new Vector2(300, 80), 44, Color.white);
            CreateMenuButton(pausePanel.transform, "Btn_Resume",  "RESUME",   new Vector2(0,   0));
            CreateMenuButton(pausePanel.transform, "Btn_Restart", "RESTART",  new Vector2(0, -70));
            CreateMenuButton(pausePanel.transform, "Btn_Menu",    "MENU",     new Vector2(0,-140));
            pausePanel.SetActive(false);

            // Game Over panel
            var gameOverPanel = CreatePanel(canvas.transform, "Panel_GameOver",
                                            new Color(0, 0, 0, 0.85f));
            StretchToFill(gameOverPanel.GetComponent<RectTransform>());
            gameOverPanel.SetActive(false);
            var goCg  = gameOverPanel.AddComponent<CanvasGroup>();
            var goTxt = CreateTMPLabel(gameOverPanel.transform, "Text_Title", "GAME OVER",
                                       new Vector2(0, 80), new Vector2(400, 80), 48,
                                       new Color(1f, 0.3f, 0.3f));
            var goScore = CreateTMPLabel(gameOverPanel.transform, "Text_Score", "Score: 0",
                                         new Vector2(0, 10), new Vector2(300, 50), 28, Color.white);
            var goTarget= CreateTMPLabel(gameOverPanel.transform, "Text_TargetHint", "Target: 500",
                                         new Vector2(0,-30), new Vector2(300, 40), 22,
                                         new Color(0.7f, 0.7f, 0.7f));
            var goRetry = CreateMenuButton(gameOverPanel.transform, "Btn_Retry",  "RETRY",  new Vector2(0, -90));
            var goLevels= CreateMenuButton(gameOverPanel.transform, "Btn_Levels", "LEVELS", new Vector2(0,-160));
            var goMenu  = CreateMenuButton(gameOverPanel.transform, "Btn_Menu",   "MENU",   new Vector2(0,-230));
            var goUI    = gameOverPanel.AddComponent<ColourMatch.UI.GameOverUI>();
            SetPrivateField(goUI, "_panel",       gameOverPanel);
            SetPrivateField(goUI, "_panelGroup",  goCg);
            SetPrivateField(goUI, "_scoreText",   goScore.GetComponent<TextMeshProUGUI>());
            SetPrivateField(goUI, "_targetText",  goTarget.GetComponent<TextMeshProUGUI>());
            SetPrivateField(goUI, "_btnRetry",    goRetry.GetComponent<Button>());
            SetPrivateField(goUI, "_btnMenu",     goMenu .GetComponent<Button>());
            SetPrivateField(goUI, "_btnLevels",   goLevels.GetComponent<Button>());

            // Level Complete panel
            var completePanel = CreatePanel(canvas.transform, "Panel_Complete",
                                            new Color(0, 0, 0, 0.85f));
            StretchToFill(completePanel.GetComponent<RectTransform>());
            completePanel.SetActive(false);
            var cpCg      = completePanel.AddComponent<CanvasGroup>();
            CreateTMPLabel(completePanel.transform, "Text_Title", "LEVEL COMPLETE!",
                           new Vector2(0, 130), new Vector2(500, 70), 42,
                           new Color(0.22f, 0.78f, 0.36f));
            var cpScore   = CreateTMPLabel(completePanel.transform, "Text_Score", "0",
                            new Vector2(0, 60), new Vector2(300, 60), 44,
                            new Color(1f, 0.86f, 0.18f));
            var cpBest    = CreateTMPLabel(completePanel.transform, "Text_BestScore", "NEW BEST!",
                            new Vector2(0, 15), new Vector2(250, 35), 20,
                            new Color(1f, 0.6f, 0.1f));
            cpBest.gameObject.SetActive(false);
            var cpNext    = CreateMenuButton(completePanel.transform, "Btn_Next",   "NEXT →",  new Vector2(0, -60));
            var cpRetry   = CreateMenuButton(completePanel.transform, "Btn_Retry",  "RETRY",   new Vector2(0,-130));
            var cpMenu    = CreateMenuButton(completePanel.transform, "Btn_Menu",   "MENU",    new Vector2(0,-200));
            var cpUI      = completePanel.AddComponent<ColourMatch.UI.LevelCompleteUI>();
            SetPrivateField(cpUI, "_panel",         completePanel);
            SetPrivateField(cpUI, "_panelGroup",    cpCg);
            SetPrivateField(cpUI, "_scoreText",     cpScore.GetComponent<TextMeshProUGUI>());
            SetPrivateField(cpUI, "_bestScoreText", cpBest .GetComponent<TextMeshProUGUI>());
            SetPrivateField(cpUI, "_btnNext",       cpNext .GetComponent<Button>());
            SetPrivateField(cpUI, "_btnRetry",      cpRetry.GetComponent<Button>());
            SetPrivateField(cpUI, "_btnMenu",       cpMenu .GetComponent<Button>());

            // Wire InGameUI
            var igUI = canvas.AddComponent<ColourMatch.UI.InGameUI>();
            SetPrivateField(igUI, "_scoreText",          scoreLabel.GetComponent<TextMeshProUGUI>());
            SetPrivateField(igUI, "_movesText",          movesLabel.GetComponent<TextMeshProUGUI>());
            SetPrivateField(igUI, "_timerText",          timerLabel.GetComponent<TextMeshProUGUI>());
            SetPrivateField(igUI, "_scoreProgressSlider",slider);
            SetPrivateField(igUI, "_comboText",          comboLabel.GetComponent<TextMeshProUGUI>());
            SetPrivateField(igUI, "_hintButton",         hintBtn.GetComponent<Button>());
            SetPrivateField(igUI, "_pausePanel",         pausePanel);
            SetPrivateField(igUI, "_pauseButton",        pauseBtn.GetComponent<Button>());
            SetPrivateField(igUI, "_levelNameText",      levelLabel.GetComponent<TextMeshProUGUI>());

            EditorSceneManager.SaveScene(scene, $"{SCENES_FOLDER}/Game.unity");
            Debug.Log("[GameSetup] Game scene created.");
        }

        // -----------------------------------------------------------------------
        //  Build Settings
        // -----------------------------------------------------------------------
        private static void AddScenesToBuildSettings()
        {
            var scenes = new[]
            {
                new EditorBuildSettingsScene($"{SCENES_FOLDER}/MainMenu.unity",    true),
                new EditorBuildSettingsScene($"{SCENES_FOLDER}/LevelSelect.unity", true),
                new EditorBuildSettingsScene($"{SCENES_FOLDER}/Game.unity",        true),
            };
            EditorBuildSettings.scenes = scenes;
            Debug.Log("[GameSetup] Build settings updated.");
        }

        // -----------------------------------------------------------------------
        //  Persistent Singletons GameObject
        // -----------------------------------------------------------------------
        private static GameObject CreatePersistentSingletons()
        {
            var go = new GameObject("_PersistentSingletons");
            go.AddComponent<ColourMatch.Core.GameManager>();
            go.AddComponent<ColourMatch.Core.LevelManager>();
            go.AddComponent<ColourMatch.Core.AudioManager>();
            return go;
        }

        // -----------------------------------------------------------------------
        //  UI building helpers
        // -----------------------------------------------------------------------

        private static GameObject CreateCanvas(string name)
        {
            var go      = new GameObject(name);
            var canvas  = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 0;
            go.AddComponent<CanvasScaler>().uiScaleMode =
                CanvasScaler.ScaleMode.ScaleWithScreenSize;
            go.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1080, 1920);
            go.GetComponent<CanvasScaler>().screenMatchMode =
                CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            go.GetComponent<CanvasScaler>().matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return go;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color colour)
        {
            var go  = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = colour;
            go.AddComponent<RectTransform>();
            return go;
        }

        private static GameObject CreateMenuButton(Transform parent, string name, string label,
                                                   Vector2 anchoredPos,
                                                   Vector2 size = default)
        {
            if (size == default) size = new Vector2(260, 60);

            var go  = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt  = go.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta        = size;

            var img = go.AddComponent<Image>();
            img.color = new Color(0.22f, 0.51f, 0.93f);

            var btn = go.AddComponent<Button>();
            var cs  = btn.colors;
            cs.highlightedColor = new Color(0.35f, 0.62f, 1f);
            cs.pressedColor     = new Color(0.15f, 0.38f, 0.75f);
            btn.colors = cs;

            // Label
            var labelGo = new GameObject("Text");
            labelGo.transform.SetParent(go.transform, false);
            var labelRt = labelGo.AddComponent<RectTransform>();
            StretchToFill(labelRt);
            var tmp = labelGo.AddComponent<TextMeshProUGUI>();
            tmp.text      = label;
            tmp.fontSize  = 22;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color     = Color.white;

            return go;
        }

        private static GameObject CreateTMPLabel(Transform parent, string name, string text,
                                                  Vector2 anchoredPos, Vector2 size,
                                                  float fontSize, Color colour)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta        = size;
            var tmp  = go.AddComponent<TextMeshProUGUI>();
            tmp.text      = text;
            tmp.fontSize  = fontSize;
            tmp.color     = colour;
            tmp.alignment = TextAlignmentOptions.Center;
            return go;
        }

        private static void StretchToFill(RectTransform rt)
        {
            rt.anchorMin        = Vector2.zero;
            rt.anchorMax        = Vector2.one;
            rt.offsetMin        = Vector2.zero;
            rt.offsetMax        = Vector2.zero;
            rt.anchoredPosition = Vector2.zero;
        }

        // -----------------------------------------------------------------------
        //  Reflection helper to set [SerializeField] private fields
        // -----------------------------------------------------------------------
        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName,
                System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance);
            if (field != null)
                field.SetValue(target, value);
            else
                Debug.LogWarning($"[GameSetup] Field '{fieldName}' not found on {target.GetType().Name}");
        }

        // -----------------------------------------------------------------------
        //  Sprite helper
        // -----------------------------------------------------------------------
        private static Sprite GetOrCreateWhiteSprite()
        {
            // Unity's built-in white sprite
            return AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd")
                   ?? Sprite.Create(Texture2D.whiteTexture,
                                    new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
        }
    }
}
#endif
