using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TimeClone.Core;

namespace TimeClone.UI
{
    /// <summary>
    /// Main Menu controller for LOOPs (TimeClonePlatformer), modeled after the
    /// left-aligned Realize layout with SpriteSwap stone buttons (Normal/Hover/Pressed),
    /// Level Select overlay (Levels 1-5), and Settings overlay (Mode + Volume).
    /// Uses New Input System only.
    /// </summary>
    public class LoopsMainMenuController : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject panelMainMenu;
        public RectTransform menuContent;
        public GameObject panelLevelSelect;
        public GameObject panelSettings;

        [Header("Visual Polish")]
        public RectTransform logoRect;
        public float logoFloatAmplitude = 6f;
        public float logoFloatSpeed = 1.6f;

        [Header("Level Select Cards")]
        public Button[] levelCardButtons;
        public string[] levelSceneNames = { "Level_01", "Level_02", "Level_03", "Level_04", "Level_05" };
        public GameObject[] levelFocusHighlights;

        [Header("Settings Controls")]
        public Text modeLabel;
        public Slider volumeSlider;
        public Text volumeLabel;

        [Header("Audio")]
        public AudioClip hoverSfx;
        public AudioClip clickSfx;
        public AudioClip toggleSfx;

        [Header("Fade Overlay")]
        public CanvasGroup fadeOverlay;
        public float fadeDuration = 0.25f;

        private AudioSource _audio;
        private Vector2 _logoRestPos;
        private bool _logoCached;
        private int _focusedLevelIndex;
        private bool _isLoading;

        private void Awake()
        {
            _audio = GetComponent<AudioSource>();
            if (_audio == null)
            {
                _audio = gameObject.AddComponent<AudioSource>();
                _audio.playOnAwake = false;
                _audio.spatialBlend = 0f;
            }
            if (logoRect != null)
            {
                _logoRestPos = logoRect.anchoredPosition;
                _logoCached = true;
            }
        }

        private void Start()
        {
            if (panelMainMenu != null) panelMainMenu.SetActive(true);
            if (panelLevelSelect != null) panelLevelSelect.SetActive(false);
            if (panelSettings != null) panelSettings.SetActive(false);

            if (volumeSlider != null)
            {
                float savedVol = PlayerPrefs.GetFloat("MasterVolume", 1f);
                AudioListener.volume = savedVol;
                volumeSlider.SetValueWithoutNotify(savedVol);
                volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
                UpdateVolumeLabel(savedVol);
            }

            UpdateModeLabel();
            UpdateLevelFocusVisuals();

            if (fadeOverlay != null)
            {
                fadeOverlay.alpha = 1f;
                fadeOverlay.blocksRaycasts = false;
                StartCoroutine(FadeRoutine(1f, 0f, null));
            }
        }

        private void Update()
        {
            if (_logoCached && logoRect != null)
            {
                float dy = Mathf.Sin(Time.unscaledTime * logoFloatSpeed) * logoFloatAmplitude;
                logoRect.anchoredPosition = _logoRestPos + new Vector2(0f, dy);
            }

            var kb = Keyboard.current;
            if (kb == null || _isLoading) return;

            bool levelOpen = panelLevelSelect != null && panelLevelSelect.activeSelf;
            bool settingsOpen = panelSettings != null && panelSettings.activeSelf;

            if (settingsOpen)
            {
                if (kb.escapeKey.wasPressedThisFrame) CloseSettings();
                return;
            }

            if (levelOpen)
            {
                if (kb.escapeKey.wasPressedThisFrame) CloseLevelSelect();
                else if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) NextLevelFocus();
                else if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) PrevLevelFocus();
                else if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame) LoadLevelByIndex(_focusedLevelIndex);
                return;
            }

            if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                OnPlayClicked();
        }

        public void OnPlayClicked()
        {
            PlaySfx(clickSfx, 0.55f);
            LoadSceneSmooth(levelSceneNames != null && levelSceneNames.Length > 0 ? levelSceneNames[0] : "Level_01");
        }

        public void OpenLevelSelect()
        {
            PlaySfx(clickSfx, 0.5f);
            if (panelSettings != null) panelSettings.SetActive(false);
            if (panelLevelSelect != null) panelLevelSelect.SetActive(true);
            UpdateLevelFocusVisuals();
        }

        public void CloseLevelSelect()
        {
            PlaySfx(clickSfx, 0.45f);
            if (panelLevelSelect != null) panelLevelSelect.SetActive(false);
        }

        public void OpenSettings()
        {
            PlaySfx(clickSfx, 0.5f);
            if (panelLevelSelect != null) panelLevelSelect.SetActive(false);
            if (panelSettings != null)
            {
                bool next = !panelSettings.activeSelf;
                panelSettings.SetActive(next);
                if (next) UpdateModeLabel();
            }
        }

        public void CloseSettings()
        {
            PlaySfx(clickSfx, 0.45f);
            if (panelSettings != null) panelSettings.SetActive(false);
        }

        public void ToggleMode()
        {
            var cur = GameManager.PersistedMode ?? GameMode.SoloTimeClone;
            GameManager.PersistedMode = cur == GameMode.SoloTimeClone
                ? GameMode.CoopTwoPlayers
                : GameMode.SoloTimeClone;
            PlaySfx(toggleSfx != null ? toggleSfx : clickSfx, 0.5f);
            UpdateModeLabel();
        }

        public void OnVolumeChanged(float v)
        {
            AudioListener.volume = v;
            PlayerPrefs.SetFloat("MasterVolume", v);
            UpdateVolumeLabel(v);
        }

        public void OnQuitClicked()
        {
            PlaySfx(clickSfx, 0.5f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void NextLevelFocus()
        {
            if (levelSceneNames == null || levelSceneNames.Length == 0) return;
            _focusedLevelIndex = (_focusedLevelIndex + 1) % levelSceneNames.Length;
            PlaySfx(hoverSfx, 0.35f);
            UpdateLevelFocusVisuals();
        }

        public void PrevLevelFocus()
        {
            if (levelSceneNames == null || levelSceneNames.Length == 0) return;
            _focusedLevelIndex = (_focusedLevelIndex - 1 + levelSceneNames.Length) % levelSceneNames.Length;
            PlaySfx(hoverSfx, 0.35f);
            UpdateLevelFocusVisuals();
        }

        public void LoadLevelByIndex(int index)
        {
            if (levelSceneNames == null || index < 0 || index >= levelSceneNames.Length) return;
            _focusedLevelIndex = index;
            PlaySfx(clickSfx, 0.55f);
            LoadSceneSmooth(levelSceneNames[index]);
        }

        public void PlayHoverSfx()
        {
            PlaySfx(hoverSfx, 0.35f);
        }

        private void UpdateModeLabel()
        {
            if (modeLabel == null) return;
            var cur = GameManager.PersistedMode ?? GameMode.SoloTimeClone;
            modeLabel.text = cur == GameMode.CoopTwoPlayers ? "MODE: 2P CO-OP" : "MODE: SOLO LOOP";
        }

        private void UpdateVolumeLabel(float v)
        {
            if (volumeLabel != null)
                volumeLabel.text = "VOLUME: " + Mathf.RoundToInt(v * 100f) + "%";
        }

        private void UpdateLevelFocusVisuals()
        {
            if (levelFocusHighlights == null) return;
            for (int i = 0; i < levelFocusHighlights.Length; i++)
            {
                if (levelFocusHighlights[i] != null)
                    levelFocusHighlights[i].SetActive(i == _focusedLevelIndex);
            }
        }

        private void LoadSceneSmooth(string sceneName)
        {
            if (_isLoading) return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogWarning("[LoopsMainMenu] Scene not in Build Settings: " + sceneName);
                return;
            }
            _isLoading = true;
            if (fadeOverlay != null)
            {
                fadeOverlay.blocksRaycasts = true;
                StartCoroutine(FadeRoutine(0f, 1f, () => SceneManager.LoadScene(sceneName)));
            }
            else
            {
                SceneManager.LoadScene(sceneName);
            }
        }

        private IEnumerator FadeRoutine(float from, float to, System.Action onComplete)
        {
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                fadeOverlay.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(t / fadeDuration));
                yield return null;
            }
            fadeOverlay.alpha = to;
            onComplete?.Invoke();
        }

        private void PlaySfx(AudioClip clip, float vol)
        {
            AudioManager.PlayUiOneShot(clip, vol);
        }

        public static void AttachHoverSfx(GameObject go, LoopsMainMenuController controller)
        {
            if (go == null || controller == null) return;
            var trigger = go.GetComponent<EventTrigger>() ?? go.AddComponent<EventTrigger>();
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            entry.callback.AddListener(_ => controller.PlayHoverSfx());
            trigger.triggers.Add(entry);
        }
    }
}
