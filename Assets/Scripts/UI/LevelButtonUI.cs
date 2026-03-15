using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ColourMatch.Core;
using ColourMatch.Data;

/// <summary>
/// Controls a single level-select button.
/// Populated by LevelSelectUI at runtime – one button per level.
///
/// Expected prefab hierarchy:
///   LevelButton (Button)
///   ├── Text_LevelNumber  (TextMeshProUGUI) – e.g. "1"
///   ├── Image_Lock        (Image)           – shown when locked
///   ├── Stars_Container   (RectTransform)
///   │   ├── Star_1        (Image)           – filled/empty
///   │   ├── Star_2        (Image)
///   │   └── Star_3        (Image)
///   └── Text_BestScore    (TextMeshProUGUI) – optional
/// </summary>

namespace ColourMatch.UI
{
    public class LevelButtonUI : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Inspector references
        // -----------------------------------------------------------------------
        [SerializeField] private TextMeshProUGUI _levelNumberText;
        [SerializeField] private GameObject      _lockOverlay;
        [SerializeField] private Image[]         _stars;            // array of 3 star images
        [SerializeField] private TextMeshProUGUI _bestScoreText;
        [SerializeField] private Button          _button;

        // -----------------------------------------------------------------------
        //  Runtime data
        // -----------------------------------------------------------------------
        private int _levelIndex;

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void Awake()
        {
            if (_button == null) _button = GetComponent<Button>();
            _button?.onClick.AddListener(OnClicked);
        }

        // -----------------------------------------------------------------------
        //  Public API
        // -----------------------------------------------------------------------

        /// <summary>Called by LevelSelectUI to configure this button for a specific level.</summary>
        public void Populate(LevelData data, bool unlocked, int bestScore, int bestStars)
        {
            _levelIndex = data.levelIndex;

            // Level number label
            if (_levelNumberText) _levelNumberText.text = (data.levelIndex + 1).ToString();

            // Lock state
            if (_lockOverlay) _lockOverlay.SetActive(!unlocked);
            if (_button)      _button.interactable = unlocked;

            // Stars
            for (int i = 0; i < _stars.Length; i++)
            {
                if (_stars[i] != null)
                    _stars[i].color = (i < bestStars)
                        ? new Color(1f, 0.85f, 0.1f)   // gold
                        : new Color(0.3f, 0.3f, 0.3f); // dim grey
            }

            // Best score
            if (_bestScoreText)
            {
                _bestScoreText.text = bestScore > 0 ? $"{bestScore:N0}" : "";
                _bestScoreText.gameObject.SetActive(unlocked && bestScore > 0);
            }
        }

        // -----------------------------------------------------------------------
        //  Button callback
        // -----------------------------------------------------------------------
        private void OnClicked()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.ButtonClick);
            GameManager.Instance?.StartLevel(_levelIndex);
        }
    }
}
