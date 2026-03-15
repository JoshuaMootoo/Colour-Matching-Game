using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ColourMatch.Core;
using ColourMatch.Animation;

/// <summary>
/// Controls the Main Menu screen.
///
/// Expected Canvas hierarchy:
///   MainMenuCanvas
///   └── Panel_Root (CanvasGroup for fade-in)
///       ├── Text_Title          (TextMeshProUGUI)
///       ├── Btn_Play            → OnPlayClicked()
///       ├── Btn_Levels          → OnLevelsClicked()
///       ├── Btn_Settings        → OnSettingsClicked()
///       ├── Btn_Exit            → OnExitClicked()
///       └── Panel_Settings      (hidden until settings clicked)
///           └── … (SettingsUI handles this)
///
/// Attach this script to MainMenuCanvas or any root GameObject in the scene.
/// </summary>

namespace ColourMatch.UI
{
    public class MainMenuUI : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Inspector references
        // -----------------------------------------------------------------------
        [Header("Root")]
        [SerializeField] private CanvasGroup _rootGroup;

        [Header("Buttons")]
        [SerializeField] private Button _btnPlay;
        [SerializeField] private Button _btnLevels;
        [SerializeField] private Button _btnSettings;
        [SerializeField] private Button _btnExit;

        [Header("Settings Panel")]
        [SerializeField] private GameObject _settingsPanel;

        [Header("Version")]
        [SerializeField] private TextMeshProUGUI _versionText;

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void Awake()
        {
            // Wire buttons programmatically as a safety net even if Unity
            // On-Click events were not configured in the Inspector.
            if (_btnPlay)     _btnPlay    .onClick.AddListener(OnPlayClicked);
            if (_btnLevels)   _btnLevels  .onClick.AddListener(OnLevelsClicked);
            if (_btnSettings) _btnSettings.onClick.AddListener(OnSettingsClicked);
            if (_btnExit)     _btnExit    .onClick.AddListener(OnExitClicked);

            if (_settingsPanel) _settingsPanel.SetActive(false);

            if (_versionText) _versionText.text = $"v{Application.version}";
        }

        private void Start()
        {
            AudioManager.Instance?.PlayMenuMusic();

            // Fade the menu in
            if (_rootGroup != null)
                StartCoroutine(TileAnimator.FadeCanvasGroup(_rootGroup, 0f, 1f, 0.4f));
        }

        // -----------------------------------------------------------------------
        //  Button callbacks
        // -----------------------------------------------------------------------

        /// <summary>Jumps straight to the first unlocked level (quick-play).</summary>
        public void OnPlayClicked()
        {
            PlayClickSound();
            int firstLevel = SaveSystem.Data?.highestLevelUnlocked ?? 0;
            GameManager.Instance?.StartLevel(firstLevel);
        }

        /// <summary>Opens the level-select screen.</summary>
        public void OnLevelsClicked()
        {
            PlayClickSound();
            GameManager.Instance?.GoToLevelSelect();
        }

        /// <summary>Toggles the settings panel overlay.</summary>
        public void OnSettingsClicked()
        {
            PlayClickSound();
            if (_settingsPanel != null)
                _settingsPanel.SetActive(!_settingsPanel.activeSelf);
        }

        public void OnExitClicked()
        {
            PlayClickSound();
            GameManager.Instance?.QuitGame();
        }

        // -----------------------------------------------------------------------
        //  Helpers
        // -----------------------------------------------------------------------
        private void PlayClickSound() =>
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.ButtonClick);
    }
}
