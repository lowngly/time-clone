using UnityEngine;

namespace TimeClone.Core
{
    /// <summary>
    /// Persistent audio manager (DontDestroyOnLoad singleton) that keeps looping BGM
    /// playing seamlessly across scene transitions and provides a persistent 2D UI SFX
    /// channel so button clicks (e.g. Next / Play / Level Select) never cut off when
    /// SceneManager.LoadScene runs immediately.
    /// </summary>
    [DisallowMultipleComponent]
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Background Music")]
        public AudioClip bgmClip;
        [Range(0f, 1f)] public float bgmVolume = 0.60f;
        public bool playBgmOnStart = true;

        private AudioSource _bgmSource;
        private AudioSource _uiSfxSource;

        public bool IsBgmPlaying => _bgmSource != null && _bgmSource.isPlaying;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (playBgmOnStart && bgmClip != null && !Instance.IsBgmPlaying)
                    Instance.PlayBgm(bgmClip, bgmVolume);
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureSources();

            float savedVol = PlayerPrefs.GetFloat("MasterVolume", 1f);
            AudioListener.volume = savedVol;

            if (playBgmOnStart && bgmClip != null)
                PlayBgm(bgmClip, bgmVolume);
        }

        private void OnValidate()
        {
            if (_bgmSource != null)
                _bgmSource.volume = bgmVolume;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void EnsureSources()
        {
            if (_bgmSource == null)
            {
                var bgmGo = new GameObject("BGM_Source");
                bgmGo.transform.SetParent(transform, false);
                _bgmSource = bgmGo.AddComponent<AudioSource>();
                _bgmSource.playOnAwake = false;
                _bgmSource.loop = true;
                _bgmSource.spatialBlend = 0f;
                _bgmSource.priority = 0;
                _bgmSource.ignoreListenerPause = true;
                _bgmSource.volume = bgmVolume;
            }

            if (_uiSfxSource == null)
            {
                var sfxGo = new GameObject("UI_SFX_Source");
                sfxGo.transform.SetParent(transform, false);
                _uiSfxSource = sfxGo.AddComponent<AudioSource>();
                _uiSfxSource.playOnAwake = false;
                _uiSfxSource.loop = false;
                _uiSfxSource.spatialBlend = 0f;
                _uiSfxSource.priority = 16;
                _uiSfxSource.ignoreListenerPause = true;
            }
        }

        public void PlayBgm(AudioClip clip, float volume = -1f)
        {
            EnsureSources();
            if (volume >= 0f)
                bgmVolume = Mathf.Clamp01(volume);

            _bgmSource.volume = bgmVolume;

            if (clip == null) return;
            if (_bgmSource.clip == clip && _bgmSource.isPlaying) return;

            _bgmSource.clip = clip;
            _bgmSource.loop = true;
            _bgmSource.Play();
        }

        public void SetBgmVolume(float volume)
        {
            bgmVolume = Mathf.Clamp01(volume);
            if (_bgmSource != null)
                _bgmSource.volume = bgmVolume;
        }

        public static void PlayUiOneShot(AudioClip clip, float volume = 1f)
        {
            if (clip == null) return;

            if (Instance == null)
            {
                var go = new GameObject("AudioManager");
                Instance = go.AddComponent<AudioManager>();
            }

            Instance.EnsureSources();
            Instance._uiSfxSource.PlayOneShot(clip, volume);
        }
    }
}
