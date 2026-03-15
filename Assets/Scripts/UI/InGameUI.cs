using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ColourMatch.Core;
using ColourMatch.Grid;
using ColourMatch.Animation;

/// <summary>
/// Controls the in-game HUD shown during gameplay.
///
/// Expected Canvas hierarchy:
///   InGameCanvas
///   ├── Panel_TopBar
///   │   ├── Btn_Pause           → OnPauseClicked()
///   │   ├── Text_Score          (TextMeshProUGUI)
///   │   ├── Slider_ScoreProgress (Slider) – fills toward target score
///   │   ├── Text_Moves          (TextMeshProUGUI) – "Moves: 12"
///   │   └── Text_Timer          (TextMeshProUGUI) – shown only on timed levels
///   ├── Btn_Hint                → OnHintClicked()
///   │   └── Text_HintCount      (TextMeshProUGUI) – "3"
///   └── Panel_Pause             (PauseMenuUI or simple panel)
///       ├── Btn_Resume          → OnResumeClicked()
///       ├── Btn_Restart         → OnRestartClicked()
///       └── Btn_MainMenu        → OnMainMenuClicked()
/// </summary>

namespace ColourMatch.UI
{
    public class InGameUI : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Singleton (accessed by GridManager and ScoreManager)
        // -----------------------------------------------------------------------
        public static InGameUI Instance { get; private set; }

        // -----------------------------------------------------------------------
        //  Inspector references
        // -----------------------------------------------------------------------
        [Header("HUD")]
        [SerializeField] private TextMeshProUGUI _scoreText;
        [SerializeField] private TextMeshProUGUI _movesText;
        [SerializeField] private TextMeshProUGUI _timerText;
        [SerializeField] private Slider          _scoreProgressSlider;
        [SerializeField] private TextMeshProUGUI _comboText;

        [Header("Hint Button")]
        [SerializeField] private Button          _hintButton;
        [SerializeField] private TextMeshProUGUI _hintCountText;

        [Header("Pause Panel")]
        [SerializeField] private GameObject      _pausePanel;
        [SerializeField] private Button          _pauseButton;

        [Header("Level Name")]
        [SerializeField] private TextMeshProUGUI _levelNameText;

        // -----------------------------------------------------------------------
        //  Private state
        // -----------------------------------------------------------------------
        private int _displayedScore = 0;

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void Awake()
        {
            Instance = this;

            if (_pauseButton) _pauseButton.onClick.AddListener(OnPauseClicked);
            if (_hintButton)  _hintButton .onClick.AddListener(OnHintClicked);

            if (_pausePanel) _pausePanel.SetActive(false);
            if (_timerText)  _timerText.gameObject.SetActive(false);
            if (_comboText)  _comboText.gameObject.SetActive(false);
        }

        private void Start()
        {
            AudioManager.Instance?.PlayGameMusic();

            // Subscribe to score events
            ScoreManager.OnScoreChanged += RefreshScore;
            ScoreManager.OnComboChanged += RefreshCombo;
            HintSystem.OnHintsChanged   += RefreshHints;

            // Initialise labels
            var level = LevelManager.Instance?.CurrentLevelData;
            if (_levelNameText && level != null)
                _levelNameText.text = level.levelName;

            RefreshScore(0);
            RefreshMoves(LevelManager.Instance?.MovesRemaining() ?? -1);
            RefreshHints(level?.maxHints ?? 0);

            // Show timer only for timed levels
            if (level != null && level.timeLimitSeconds > 0f)
            {
                if (_timerText) _timerText.gameObject.SetActive(true);
                if (_movesText) _movesText.gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            ScoreManager.OnScoreChanged -= RefreshScore;
            ScoreManager.OnComboChanged -= RefreshCombo;
            HintSystem.OnHintsChanged   -= RefreshHints;
            if (Instance == this) Instance = null;
        }

        // -----------------------------------------------------------------------
        //  Public update methods (called by GridManager / timer)
        // -----------------------------------------------------------------------
        public void UpdateMoves(int movesRemaining)   => RefreshMoves(movesRemaining);
        public void UpdateTimer(float secondsLeft)    => RefreshTimer(secondsLeft);

        // -----------------------------------------------------------------------
        //  Private refresh methods
        // -----------------------------------------------------------------------

        private void RefreshScore(int newScore)
        {
            // Animate count-up if the jump is large
            if (Mathf.Abs(newScore - _displayedScore) > 50)
            {
                StartCoroutine(TileAnimator.CountUp(_scoreText, _displayedScore, newScore, 0.4f));
            }
            else if (_scoreText)
            {
                _scoreText.text = newScore.ToString("N0");
            }

            _displayedScore = newScore;

            // Progress bar
            if (_scoreProgressSlider)
                _scoreProgressSlider.value = ScoreManager.Instance?.ProgressFraction() ?? 0f;
        }

        private void RefreshMoves(int remaining)
        {
            if (_movesText == null) return;
            if (remaining < 0)
            {
                _movesText.text = "∞";
                return;
            }
            _movesText.text = $"Moves: {remaining}";
            _movesText.color = remaining <= 5 ? new Color(1f, 0.35f, 0.35f) : Color.white;
        }

        private void RefreshTimer(float secs)
        {
            if (_timerText == null) return;
            int m = Mathf.FloorToInt(secs / 60f);
            int s = Mathf.FloorToInt(secs % 60f);
            _timerText.text  = $"{m:00}:{s:00}";
            _timerText.color = secs <= 10f ? new Color(1f, 0.3f, 0.3f) : Color.white;
        }

        private void RefreshCombo(float multiplier)
        {
            if (_comboText == null) return;
            bool showCombo = multiplier > 1.01f;
            _comboText.gameObject.SetActive(showCombo);
            if (showCombo)
            {
                _comboText.text = $"×{multiplier:F1}";
                StartCoroutine(TileAnimator.PunchScale(_comboText.transform));
            }
        }

        private void RefreshHints(int remaining)
        {
            if (_hintCountText) _hintCountText.text = remaining.ToString();
            if (_hintButton)    _hintButton.interactable = remaining > 0;
        }

        // -----------------------------------------------------------------------
        //  Button callbacks
        // -----------------------------------------------------------------------
        public void OnPauseClicked()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.ButtonClick);
            if (_pausePanel)
            {
                bool nowPaused = !_pausePanel.activeSelf;
                _pausePanel.SetActive(nowPaused);
                if (nowPaused) GameManager.Instance?.PauseGame();
                else           GameManager.Instance?.ResumeGame();
            }
        }

        public void OnResumeClicked()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.ButtonClick);
            _pausePanel?.SetActive(false);
            GameManager.Instance?.ResumeGame();
        }

        public void OnRestartClicked()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.ButtonClick);
            GameManager.Instance?.RestartCurrentLevel();
        }

        public void OnMainMenuClicked()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.ButtonClick);
            GameManager.Instance?.GoToMainMenu();
        }

        public void OnHintClicked()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.ButtonClick);
            HintSystem.Instance?.UseHint();
        }
    }
}
