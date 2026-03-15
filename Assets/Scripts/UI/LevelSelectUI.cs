using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using ColourMatch.Core;
using ColourMatch.Data;

/// <summary>
/// Populates the level-select grid with one LevelButtonUI per available level.
///
/// Expected Canvas hierarchy:
///   LevelSelectCanvas
///   └── Panel_Root
///       ├── Btn_Back            → OnBackClicked()
///       ├── Text_Title          (TextMeshProUGUI) – "Select Level"
///       └── ScrollRect_Levels
///           └── Content (Grid Layout Group)
///               └── … (buttons spawned at runtime)
/// </summary>

namespace ColourMatch.UI
{
    public class LevelSelectUI : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Inspector references
        // -----------------------------------------------------------------------
        [Header("Level Grid")]
        [Tooltip("Parent transform inside the ScrollRect Content – needs a GridLayoutGroup.")]
        [SerializeField] private Transform     _levelGrid;

        [Tooltip("Prefab for each level button (must have LevelButtonUI attached).")]
        [SerializeField] private GameObject    _levelButtonPrefab;

        [Header("Navigation")]
        [SerializeField] private Button _btnBack;

        // -----------------------------------------------------------------------
        //  Private
        // -----------------------------------------------------------------------
        private readonly List<GameObject> _spawnedButtons = new List<GameObject>();

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void Awake()
        {
            if (_btnBack) _btnBack.onClick.AddListener(OnBackClicked);
        }

        private void Start()
        {
            AudioManager.Instance?.PlayMenuMusic();
            PopulateLevelGrid();
        }

        // -----------------------------------------------------------------------
        //  Grid population
        // -----------------------------------------------------------------------

        private void PopulateLevelGrid()
        {
            // Clear previous entries (e.g. after returning from a level)
            foreach (var go in _spawnedButtons) Destroy(go);
            _spawnedButtons.Clear();

            if (LevelManager.Instance == null || _levelButtonPrefab == null) return;

            List<LevelData> levels = LevelManager.Instance.levels;
            if (levels == null) return;

            for (int i = 0; i < levels.Count; i++)
            {
                LevelData data     = levels[i];
                bool      unlocked = SaveSystem.IsLevelUnlocked(i);
                int       best     = SaveSystem.GetBestScore(i);
                int       stars    = SaveSystem.GetBestStars(i);

                GameObject go = Instantiate(_levelButtonPrefab, _levelGrid);
                go.name = $"LevelBtn_{i}";
                _spawnedButtons.Add(go);

                LevelButtonUI btn = go.GetComponent<LevelButtonUI>();
                btn?.Populate(data, unlocked, best, stars);
            }
        }

        // -----------------------------------------------------------------------
        //  Navigation
        // -----------------------------------------------------------------------
        public void OnBackClicked()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.ButtonClick);
            GameManager.Instance?.GoToMainMenu();
        }
    }
}
