using UnityEngine;

/// <summary>
/// Centralised audio manager. Provides a simple Fire-and-Forget API.
/// Audio clips are optional; the game still runs silently without them.
///
/// Usage:  AudioManager.Instance.PlaySfx(AudioManager.SfxId.Match);
/// </summary>

namespace ColourMatch.Core
{
    public class AudioManager : MonoBehaviour
    {
        // -----------------------------------------------------------------------
        //  Singleton
        // -----------------------------------------------------------------------
        public static AudioManager Instance { get; private set; }

        // -----------------------------------------------------------------------
        //  Sound IDs – add entries here when you add new clips
        // -----------------------------------------------------------------------
        public enum SfxId
        {
            TileSelect,
            TileSwap,
            TileSwapInvalid,
            Match,
            Cascade,
            LevelComplete,
            GameOver,
            ButtonClick,
            Hint
        }

        // -----------------------------------------------------------------------
        //  Inspector references
        // -----------------------------------------------------------------------
        [Header("Music")]
        [SerializeField] private AudioSource _musicSource;
        [SerializeField] private AudioClip   _menuMusic;
        [SerializeField] private AudioClip   _gameMusic;

        [Header("SFX Source")]
        [SerializeField] private AudioSource _sfxSource;

        [Header("SFX Clips")]
        [SerializeField] private AudioClip _clipTileSelect;
        [SerializeField] private AudioClip _clipTileSwap;
        [SerializeField] private AudioClip _clipSwapInvalid;
        [SerializeField] private AudioClip _clipMatch;
        [SerializeField] private AudioClip _clipCascade;
        [SerializeField] private AudioClip _clipLevelComplete;
        [SerializeField] private AudioClip _clipGameOver;
        [SerializeField] private AudioClip _clipButtonClick;
        [SerializeField] private AudioClip _clipHint;

        // -----------------------------------------------------------------------
        //  Unity lifecycle
        // -----------------------------------------------------------------------
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            // Create audio sources if not assigned in Inspector
            if (_musicSource == null) _musicSource = gameObject.AddComponent<AudioSource>();
            if (_sfxSource   == null) _sfxSource   = gameObject.AddComponent<AudioSource>();

            _musicSource.loop = true;
            _sfxSource.playOnAwake = false;

            ApplySettings();
        }

        // -----------------------------------------------------------------------
        //  Music
        // -----------------------------------------------------------------------
        public void PlayMenuMusic()  => PlayMusic(_menuMusic);
        public void PlayGameMusic()  => PlayMusic(_gameMusic);
        public void StopMusic()      => _musicSource.Stop();

        private void PlayMusic(AudioClip clip)
        {
            if (clip == null || _musicSource.clip == clip) return;
            _musicSource.clip = clip;
            _musicSource.Play();
        }

        // -----------------------------------------------------------------------
        //  SFX
        // -----------------------------------------------------------------------
        public void PlaySfx(SfxId id)
        {
            if (!SaveSystem.Data.isSfxEnabled) return;
            AudioClip clip = ResolveClip(id);
            if (clip != null) _sfxSource.PlayOneShot(clip);
        }

        private AudioClip ResolveClip(SfxId id) => id switch
        {
            SfxId.TileSelect      => _clipTileSelect,
            SfxId.TileSwap        => _clipTileSwap,
            SfxId.TileSwapInvalid => _clipSwapInvalid,
            SfxId.Match           => _clipMatch,
            SfxId.Cascade         => _clipCascade,
            SfxId.LevelComplete   => _clipLevelComplete,
            SfxId.GameOver        => _clipGameOver,
            SfxId.ButtonClick     => _clipButtonClick,
            SfxId.Hint            => _clipHint,
            _                     => null
        };

        // -----------------------------------------------------------------------
        //  Settings
        // -----------------------------------------------------------------------
        public void ApplySettings()
        {
            _musicSource.mute   = !SaveSystem.Data.isMusicEnabled;
            _sfxSource.mute     = !SaveSystem.Data.isSfxEnabled;
            _musicSource.volume = SaveSystem.Data.masterVolume;
            _sfxSource.volume   = SaveSystem.Data.masterVolume;
        }

        public void SetMusicEnabled(bool on)
        {
            SaveSystem.Data.isMusicEnabled = on;
            _musicSource.mute = !on;
            SaveSystem.SavePlayerData();
        }

        public void SetSfxEnabled(bool on)
        {
            SaveSystem.Data.isSfxEnabled = on;
            _sfxSource.mute = !on;
            SaveSystem.SavePlayerData();
        }

        public void SetMasterVolume(float v)
        {
            v = Mathf.Clamp01(v);
            SaveSystem.Data.masterVolume = v;
            _musicSource.volume = v;
            _sfxSource.volume   = v;
            SaveSystem.SavePlayerData();
        }
    }
}
