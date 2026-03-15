using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ColourMatch.Core;

/// <summary>
/// Settings panel – can be embedded inside any scene (menu, in-game, etc.).
///
/// Expected hierarchy:
///   Panel_Settings
///   ├── Toggle_Music        → OnMusicToggled(bool)
///   ├── Toggle_SFX          → OnSFXToggled(bool)
///   ├── Slider_Volume       → OnVolumeChanged(float)
///   ├── Btn_DeleteSave      → OnDeleteSaveClicked()
///   └── Btn_Close           → OnCloseClicked()
/// </summary>

namespace ColourMatch.UI
{
    public class SettingsUI : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Inspector references
        // -----------------------------------------------------------------------
        [Header("Controls")]
        [SerializeField] private Toggle _musicToggle;
        [SerializeField] private Toggle _sfxToggle;
        [SerializeField] private Slider _volumeSlider;

        [Header("Info")]
        [SerializeField] private TextMeshProUGUI _buildText;

        [Header("Buttons")]
        [SerializeField] private Button _btnClose;
        [SerializeField] private Button _btnDeleteSave;

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void OnEnable()
        {
            // Sync controls to saved state every time the panel opens
            var data = SaveSystem.Data;
            if (_musicToggle)  _musicToggle .isOn = data.isMusicEnabled;
            if (_sfxToggle)    _sfxToggle   .isOn = data.isSfxEnabled;
            if (_volumeSlider) _volumeSlider.value = data.masterVolume;
            if (_buildText)    _buildText.text = $"Build {Application.version}";
        }

        private void Awake()
        {
            if (_musicToggle)  _musicToggle .onValueChanged.AddListener(OnMusicToggled);
            if (_sfxToggle)    _sfxToggle   .onValueChanged.AddListener(OnSFXToggled);
            if (_volumeSlider) _volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
            if (_btnClose)     _btnClose    .onClick        .AddListener(OnCloseClicked);
            if (_btnDeleteSave)_btnDeleteSave.onClick       .AddListener(OnDeleteSaveClicked);
        }

        // -----------------------------------------------------------------------
        //  Callbacks
        // -----------------------------------------------------------------------
        public void OnMusicToggled(bool on)  => AudioManager.Instance?.SetMusicEnabled(on);
        public void OnSFXToggled(bool on)    => AudioManager.Instance?.SetSfxEnabled(on);
        public void OnVolumeChanged(float v) => AudioManager.Instance?.SetMasterVolume(v);

        public void OnCloseClicked()
        {
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.ButtonClick);
            gameObject.SetActive(false);
        }

        public void OnDeleteSaveClicked()
        {
            // Show a simple confirmation via Debug in prototype;
            // replace with a modal dialog for production.
            AudioManager.Instance?.PlaySfx(AudioManager.SfxId.ButtonClick);
            SaveSystem.DeleteSave();
            Debug.Log("[SettingsUI] Save deleted. Restart the app to reset progress.");
        }
    }
}
