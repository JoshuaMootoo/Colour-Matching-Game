using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ColourMatch.Core;
using ColourMatch.Animation;

/// <summary>
/// Shown when the player reaches the target score and completes the level.
///
/// Expected Canvas hierarchy:
///   LevelCompleteCanvas (disabled at start)
///   └── Panel_Complete (CanvasGroup)
///       ├── Text_Title          "Level Complete!"
///       ├── Text_Score          final score with animated count-up
///       ├── Stars_Row
///       │   ├── Star_1 (Image)
///       │   ├── Star_2 (Image)
///       │   └── Star_3 (Image)
///       ├── Text_BestScore      "Best: X" (shown if new record)
///       ├── Btn_Next            → OnNextClicked()
///       ├── Btn_Retry           → OnRetryClicked()
///       └── Btn_Menu            → OnMenuClicked()
/// </summary>

namespace ColourMatch.UI
{
    public class LevelCompleteUI : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Inspector references
        // -----------------------------------------------------------------------
        [Header("Panel")]
        [SerializeField] private GameObject  _panel;
        [SerializeField] private CanvasGroup _panelGroup;

        [Header("Score")]
        [SerializeField] private TextMeshProUGUI _scoreText;
        [SerializeField] private TextMeshProUGUI _bestScoreText;

        [Header("Stars")]
        [SerializeField] private Image[] _stars;   // array of 3 star Image components

        [Header("Star Colours")]
        [SerializeField] private Color _starFilledColour  = new Color(1f, 0.85f, 0.1f);
        [SerializeField] private Color _starEmptyColour   = new Color(0.3f, 0.3f, 0.3f, 0.6f);

        [Header("Buttons")]
        [SerializeField] private Button _btnNext;
        [SerializeField] private Button _btnRetry;
        [SerializeField] private Button _btnMenu;

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void Awake()
        {
            if (_panel) _panel.SetActive(false);

            if (_btnNext)  _btnNext .onClick.AddListener(OnNextClicked);
            if (_btnRetry) _btnRetry.onClick.AddListener(OnRetryClicked);
            if (_btnMenu)  _btnMenu .onClick.AddListener(OnMenuClicked);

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
            if (state == GameManager.GameState.LevelComplete)
                StartCoroutine(ShowComplete());
        }

        // -----------------------------------------------------------------------
        //  Show
        // -----------------------------------------------------------------------
        private IEnumerator ShowComplete()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.LevelComplete);

            int finalScore  = ScoreManager.Instance?.CurrentScore ?? 0;
            int levelIndex  = LevelManager.Instance?.CurrentLevelIndex ?? 0;
            var levelData   = LevelManager.Instance?.CurrentLevelData;
            int stars       = levelData?.GetStarRating(finalScore) ?? 1;
            int prevBest    = SaveSystem.GetBestScore(levelIndex);
            bool isNewBest  = finalScore > prevBest;

            // Enable Next button only if there are more levels
            if (_btnNext)
            {
                int totalLevels = LevelManager.Instance?.TotalLevels ?? 1;
                _btnNext.interactable = (levelIndex + 1 < totalLevels);
            }

            // Show panel
            if (_panel) _panel.SetActive(true);
            if (_panelGroup != null)
            {
                _panelGroup.alpha = 0f;
                yield return StartCoroutine(TileAnimator.FadeCanvasGroup(_panelGroup, 0f, 1f, 0.35f));
            }

            // Animate score count-up
            if (_scoreText != null)
                yield return StartCoroutine(TileAnimator.CountUp(_scoreText, 0, finalScore, 0.7f));

            // Animate stars (one per 0.25s)
            for (int i = 0; i < _stars.Length; i++)
            {
                if (_stars[i] == null) continue;
                bool filled = (i < stars);
                _stars[i].color = _starEmptyColour;

                yield return new WaitForSeconds(0.25f);

                _stars[i].color = filled ? _starFilledColour : _starEmptyColour;
                if (filled)
                    yield return StartCoroutine(TileAnimator.PunchScale(_stars[i].transform, 1.4f, 0.3f));
            }

            // Best score badge
            if (_bestScoreText)
            {
                _bestScoreText.gameObject.SetActive(isNewBest);
                _bestScoreText.text = isNewBest ? "NEW BEST!" : "";
            }
        }

        // -----------------------------------------------------------------------
        //  Button callbacks
        // -----------------------------------------------------------------------
        public void OnNextClicked()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.ButtonClick);
            GameManager.Instance?.LoadNextLevel();
        }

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
    }
}
