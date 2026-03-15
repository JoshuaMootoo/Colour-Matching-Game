using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ColourMatch.Core;
using ColourMatch.Animation;

/// <summary>
/// Shown when the player runs out of moves or time without reaching the target score.
///
/// Expected Canvas hierarchy:
///   GameOverCanvas (disabled at start)
///   └── Panel_GameOver (CanvasGroup)
///       ├── Text_Title         "Game Over"
///       ├── Text_Score         final score
///       ├── Text_TargetHint    "Target was X"
///       ├── Btn_Retry          → OnRetryClicked()
///       ├── Btn_Menu           → OnMenuClicked()
///       └── Btn_Levels         → OnLevelsClicked()
/// </summary>

namespace ColourMatch.UI
{
    public class GameOverUI : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Inspector references
        // -----------------------------------------------------------------------
        [Header("Panel")]
        [SerializeField] private GameObject  _panel;
        [SerializeField] private CanvasGroup _panelGroup;

        [Header("Labels")]
        [SerializeField] private TextMeshProUGUI _scoreText;
        [SerializeField] private TextMeshProUGUI _targetText;

        [Header("Buttons")]
        [SerializeField] private Button _btnRetry;
        [SerializeField] private Button _btnMenu;
        [SerializeField] private Button _btnLevels;

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void Awake()
        {
            if (_panel) _panel.SetActive(false);

            if (_btnRetry)  _btnRetry .onClick.AddListener(OnRetryClicked);
            if (_btnMenu)   _btnMenu  .onClick.AddListener(OnMenuClicked);
            if (_btnLevels) _btnLevels.onClick.AddListener(OnLevelsClicked);

            GameManager.OnStateChanged += OnStateChanged;
        }

        private void OnDestroy()
        {
            GameManager.OnStateChanged -= OnStateChanged;
        }

        // -----------------------------------------------------------------------
        //  State listener
        // -----------------------------------------------------------------------
        private void OnStateChanged(GameManager.GameState state)
        {
            if (state == GameManager.GameState.GameOver)
                StartCoroutine(ShowGameOver());
        }

        // -----------------------------------------------------------------------
        //  Show / hide
        // -----------------------------------------------------------------------
        private IEnumerator ShowGameOver()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.GameOver);

            // Populate labels
            int finalScore  = ScoreManager.Instance?.CurrentScore ?? 0;
            int targetScore = LevelManager.Instance?.CurrentLevelData?.targetScore ?? 0;

            if (_scoreText)  _scoreText .text = $"Score: {finalScore:N0}";
            if (_targetText) _targetText.text = $"Target: {targetScore:N0}";

            // Animate panel in
            if (_panel) _panel.SetActive(true);
            if (_panelGroup != null)
                yield return StartCoroutine(TileAnimator.FadeCanvasGroup(_panelGroup, 0f, 1f, 0.4f));
        }

        // -----------------------------------------------------------------------
        //  Button callbacks
        // -----------------------------------------------------------------------
        public void OnRetryClicked()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.ButtonClick);
            GameManager.Instance?.RestartCurrentLevel();
        }

        public void OnMenuClicked()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.ButtonClick);
            GameManager.Instance?.GoToMainMenu();
        }

        public void OnLevelsClicked()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.ButtonClick);
            GameManager.Instance?.GoToLevelSelect();
        }
    }
}
