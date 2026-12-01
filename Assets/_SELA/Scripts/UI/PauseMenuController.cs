using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;
using SELA.Core;
using SELA.Narrative;

namespace SELA.UI
{
    public class PauseMenuController : MonoBehaviour
    {
        public static PauseMenuController Instance { get; private set; }
        public static bool IsPaused { get; private set; }
        internal bool IsLogOpen { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
            IsPaused = false;
        }

        [Header("Navigation")]
        [SerializeField] string mainMenuSceneName = "MainMenu";

        [Header("Audio Mixer")]
        [SerializeField] AudioMixer mainMixer;

        [Header("Panels")]
        [SerializeField] GameObject rootOverlay;
        [SerializeField] GameObject mainPausePanel;
        [SerializeField] GameObject settingsPanel;

        [Header("Main Pause Controls")]
        [SerializeField] TMP_Text statusSubtitleText;
        [SerializeField] UnityEngine.UI.Button resumeButton;
        [SerializeField] UnityEngine.UI.Button restartDayButton;
        [SerializeField] UnityEngine.UI.Button riftHelpButton;
        [SerializeField] UnityEngine.UI.Button settingsButton;
        [SerializeField] UnityEngine.UI.Button mainMenuButton;
        [SerializeField] UnityEngine.UI.Button quitButton;

        [Header("Settings Controls")]
        [SerializeField] UnityEngine.UI.Slider masterVolumeSlider;
        [SerializeField] TMP_Text masterVolumeValue;
        [SerializeField] UnityEngine.UI.Slider bgmVolumeSlider;
        [SerializeField] TMP_Text bgmVolumeValue;
        [SerializeField] UnityEngine.UI.Slider ambienceVolumeSlider;
        [SerializeField] TMP_Text ambienceVolumeValue;
        [SerializeField] UnityEngine.UI.Slider effectsVolumeSlider;
        [SerializeField] TMP_Text effectsVolumeValue;
        [SerializeField] UnityEngine.UI.Slider sensitivitySlider;
        [SerializeField] TMP_Text sensitivityValue;
        [SerializeField] UnityEngine.UI.Slider fovSlider;
        [SerializeField] TMP_Text fovValue;
        [SerializeField] UnityEngine.UI.Toggle invertYToggle;
        [SerializeField] UnityEngine.UI.Toggle reduceMotionToggle;
        [SerializeField] UnityEngine.UI.Toggle lowAtmosphereToggle;
        [SerializeField] UnityEngine.UI.Button textScaleButton;
        [SerializeField] TMP_Text textScaleValue;
        [SerializeField] UnityEngine.UI.Button closeSettingsButton;

        [Header("Optional Audio Hooks")]
        [SerializeField] AudioSource uiAudioSource;
        [SerializeField] AudioClip clickClip;

        UnityEngine.UI.Button riftHintButton;
        bool wasBlockedBeforePause;
        CursorLockMode prevCursorLock;
        bool prevCursorVisible;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            IsPaused = false;
            Time.timeScale = 1f;

            GameSettings.ApplyAudio();

            BindButtons();
            CreateLogButton();
            CreateRiftHintButton();
            BindSettings();

            if (rootOverlay != null) rootOverlay.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (mainPausePanel != null) mainPausePanel.SetActive(true);
        }

        void Start()
        {
            GameSettings.ApplyMixer(mainMixer);
            GameSettings.OnTextScaleChanged += HandleTextScaleChanged;
            HandleTextScaleChanged();
        }

        void OnDestroy()
        {
            GameSettings.OnTextScaleChanged -= HandleTextScaleChanged;
            if (Instance == this)
            {
                Instance = null;
                IsPaused = false;
                Time.timeScale = 1f;
            }
        }

        void HandleTextScaleChanged()
        {
            SelaUiTheme.ApplyTextScaleToHierarchy(transform);
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

            if (IsPaused)
            {
                if (IsLogOpen)
                {
                    CloseLog();
                    return;
                }
                PlayClick();
                if (settingsPanel != null && settingsPanel.activeSelf)
                {
                    CloseSettings();
                }
                else
                {
                    Resume();
                }
                return;
            }

            // Let active gameplay overlays (Sleep, Ending, Laptop, or CoreLoop panel) consume Escape first.
            if (SleepMenuController.IsOpen || SleepMenuController.IsSleeping ||
                EndingFlowController.IsOpen ||
                LaptopInteraction.AnyOpen || CoreLoopDebugUI.IsPanelOpen)
                return;

            Pause();
        }

        void BindButtons()
        {
            if (resumeButton) resumeButton.onClick.AddListener(OnResumeClicked);
            if (restartDayButton) restartDayButton.onClick.AddListener(OnRestartDayClicked);
            if (riftHelpButton) riftHelpButton.onClick.AddListener(OnRiftHelpClicked);
            if (settingsButton) settingsButton.onClick.AddListener(OnOpenSettingsClicked);
            if (mainMenuButton) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
            if (quitButton) quitButton.onClick.AddListener(OnQuitClicked);
            if (closeSettingsButton) closeSettingsButton.onClick.AddListener(OnCloseSettingsClicked);
        }

        void CreateLogButton()
        {
            if (!settingsButton || !mainPausePanel) return;
            var logButton = Instantiate(settingsButton, settingsButton.transform.parent, false);
            logButton.name = "DialogueLogButton";
            logButton.transform.SetSiblingIndex(settingsButton.transform.GetSiblingIndex() + 1);
            logButton.GetComponentInChildren<TMP_Text>(true).text = "Log";
            logButton.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            logButton.onClick.AddListener(OpenLog);
        }

        void CreateRiftHintButton()
        {
            if (!riftHelpButton || !mainPausePanel) return;
            riftHintButton = Instantiate(riftHelpButton, riftHelpButton.transform.parent, false);
            riftHintButton.name = "RiftHintButton";
            riftHintButton.transform.SetSiblingIndex(riftHelpButton.transform.GetSiblingIndex());
            var label = riftHintButton.GetComponentInChildren<TMP_Text>(true);
            if (label != null) label.text = "Tampilkan Petunjuk";
            riftHintButton.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            riftHintButton.onClick.AddListener(OnRiftHintClicked);
            riftHintButton.gameObject.SetActive(false);
        }

        void OpenLog()
        {
            PlayClick();
            IsLogOpen = true;
            mainPausePanel.SetActive(false);
            SelaUiTheme.FocusControl(null);
        }

        internal void CloseLog()
        {
            PlayClick();
            IsLogOpen = false;
            mainPausePanel.SetActive(true);
            SelaUiTheme.FocusControl(resumeButton);
        }

        void BindSettings()
        {
            if (masterVolumeSlider)
                masterVolumeSlider.onValueChanged.AddListener(v => { GameSettings.MasterVolume = v; GameSettings.ApplyMixer(mainMixer); UpdateSettingsLabels(); });
            if (bgmVolumeSlider)
                bgmVolumeSlider.onValueChanged.AddListener(v => { GameSettings.BgmVolume = v; GameSettings.ApplyMixer(mainMixer); UpdateSettingsLabels(); });
            if (ambienceVolumeSlider)
                ambienceVolumeSlider.onValueChanged.AddListener(v => { GameSettings.AmbienceVolume = v; GameSettings.ApplyMixer(mainMixer); UpdateSettingsLabels(); });
            if (effectsVolumeSlider)
                effectsVolumeSlider.onValueChanged.AddListener(v => { GameSettings.EffectsVolume = v; GameSettings.ApplyMixer(mainMixer); UpdateSettingsLabels(); });
            if (sensitivitySlider)
                sensitivitySlider.onValueChanged.AddListener(v => { GameSettings.MouseSensitivity = v; UpdateSettingsLabels(); });
            if (fovSlider)
                fovSlider.onValueChanged.AddListener(v =>
                {
                    GameSettings.FieldOfView = v;
                    ApplyLiveCameraFov();
                    UpdateSettingsLabels();
                });
            if (invertYToggle)
                invertYToggle.onValueChanged.AddListener(v => GameSettings.InvertY = v);
            if (reduceMotionToggle)
                reduceMotionToggle.onValueChanged.AddListener(v => GameSettings.ReduceMotion = v);
            if (lowAtmosphereToggle)
                lowAtmosphereToggle.onValueChanged.AddListener(v => GameSettings.LowAtmosphere = v);
            if (textScaleButton)
                textScaleButton.onClick.AddListener(() =>
                {
                    PlayClick();
                    GameSettings.TextScaleIndex = (GameSettings.TextScaleIndex + 1) % 3;
                    UpdateSettingsLabels();
                });
        }


        public void Pause()
        {
            if (IsPaused) return;

            wasBlockedBeforePause = PlayerInteractor.Blocked;
            prevCursorLock = Cursor.lockState;
            prevCursorVisible = Cursor.visible;

            IsPaused = true;
            PlayerInteractor.Blocked = true;
            Time.timeScale = 0f;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (rootOverlay != null) rootOverlay.SetActive(true);
            if (mainPausePanel != null) mainPausePanel.SetActive(true);
            if (settingsPanel != null) settingsPanel.SetActive(false);

            RefreshDynamicState();
            SyncSettingsUI();
            SelaUiTheme.FocusControl(resumeButton);
        }

        public void Resume()
        {
            if (!IsPaused) return;

            GameSettings.Save();
            IsLogOpen = false;
            IsPaused = false;
            Time.timeScale = 1f;

            if (rootOverlay != null) rootOverlay.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (SleepMenuController.IsOpen) SleepMenuController.Instance?.FocusOptions();
            else SelaUiTheme.FocusControl(null);

            PlayerInteractor.Blocked = wasBlockedBeforePause;
            Cursor.lockState = wasBlockedBeforePause ? prevCursorLock : CursorLockMode.Locked;
            Cursor.visible = wasBlockedBeforePause ? prevCursorVisible : false;
        }

        public void OpenSettings()
        {
            SyncSettingsUI();
            if (mainPausePanel != null) mainPausePanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
            SelaUiTheme.FocusControl(masterVolumeSlider);
        }

        public void CloseSettings()
        {
            GameSettings.Save();
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (mainPausePanel != null) mainPausePanel.SetActive(true);
            RefreshDynamicState();
            SelaUiTheme.FocusControl(settingsButton);
        }

        void RefreshDynamicState()
        {
            var ctrl = GameLoopController.Instance;
            var state = ctrl != null ? ctrl.State : null;

            if (statusSubtitleText != null)
            {
                statusSubtitleText.text = state != null
                    ? $"Hari {state.day}  ·  {state.FormattedTime}  ·  {state.session}"
                    : "Kamar 07";
            }

            bool inRift = state != null && state.phase == GamePhase.InRift;

            if (restartDayButton != null)
            {
                bool hasCheckpoint = ctrl != null && ctrl.Engine != null && ctrl.Engine.Save.HasDayStartCheckpoint();
                restartDayButton.gameObject.SetActive(!inRift);
                restartDayButton.interactable = hasCheckpoint && !inRift;
            }

            if (riftHintButton != null)
                riftHintButton.gameObject.SetActive(inRift);

            if (riftHelpButton != null)
                riftHelpButton.gameObject.SetActive(inRift);
        }

        void SyncSettingsUI()
        {
            if (masterVolumeSlider) masterVolumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            if (bgmVolumeSlider) bgmVolumeSlider.SetValueWithoutNotify(GameSettings.BgmVolume);
            if (ambienceVolumeSlider) ambienceVolumeSlider.SetValueWithoutNotify(GameSettings.AmbienceVolume);
            if (effectsVolumeSlider) effectsVolumeSlider.SetValueWithoutNotify(GameSettings.EffectsVolume);
            if (sensitivitySlider) sensitivitySlider.SetValueWithoutNotify(GameSettings.MouseSensitivity);
            if (fovSlider) fovSlider.SetValueWithoutNotify(GameSettings.FieldOfView);
            if (invertYToggle) invertYToggle.SetIsOnWithoutNotify(GameSettings.InvertY);
            if (reduceMotionToggle) reduceMotionToggle.SetIsOnWithoutNotify(GameSettings.ReduceMotion);
            if (lowAtmosphereToggle) lowAtmosphereToggle.SetIsOnWithoutNotify(GameSettings.LowAtmosphere);
            UpdateSettingsLabels();
        }

        void UpdateSettingsLabels()
        {
            if (masterVolumeValue) masterVolumeValue.text = $"{Mathf.RoundToInt(GameSettings.MasterVolume * 100f)}%";
            if (bgmVolumeValue) bgmVolumeValue.text = $"{Mathf.RoundToInt(GameSettings.BgmVolume * 100f)}%";
            if (ambienceVolumeValue) ambienceVolumeValue.text = $"{Mathf.RoundToInt(GameSettings.AmbienceVolume * 100f)}%";
            if (effectsVolumeValue) effectsVolumeValue.text = $"{Mathf.RoundToInt(GameSettings.EffectsVolume * 100f)}%";
            if (sensitivityValue) sensitivityValue.text = $"{GameSettings.MouseSensitivity:0.00}";
            if (fovValue) fovValue.text = $"{Mathf.RoundToInt(GameSettings.FieldOfView)}°";
            if (textScaleValue) textScaleValue.text = $"{Mathf.RoundToInt(GameSettings.TextScaleMultiplier * 100f)}%";
        }

        void ApplyLiveCameraFov()
        {
            var cam = Camera.main;
            if (cam != null) cam.fieldOfView = GameSettings.FieldOfView;
        }

        // --- Button Callbacks ---

        void OnResumeClicked()
        {
            PlayClick();
            Resume();
        }

        void OnRestartDayClicked()
        {
            PlayClick();
            var ctrl = GameLoopController.Instance;
            if (ctrl != null && ctrl.Engine != null)
                ctrl.Engine.LoadDayStartCheckpoint();
            Resume();
        }

        void OnRiftHintClicked()
        {
            PlayClick();
            var ctrl = GameLoopController.Instance;
            int riftIndex = ctrl != null && ctrl.State != null && ctrl.State.activeRiftIndex > 0
                ? ctrl.State.activeRiftIndex
                : (ctrl != null ? ctrl.ActiveSceneRiftIndex : 1);

            Resume();

            var r1 = FindFirstObjectByType<AdeganRetakan1Scene>();
            if (r1 != null) { r1.ShowHint(); return; }
            var r2 = FindFirstObjectByType<AdeganRetakan2Scene>();
            if (r2 != null) { r2.ShowHint(); return; }
            var r3 = FindFirstObjectByType<AdeganRetakan3Scene>();
            if (r3 != null) { r3.ShowHint(); return; }

            var ui = FindFirstObjectByType<CoreLoopDebugUI>();
            if (ui != null)
                ui.ShowNoticeThought(NarrativeContent.GetRiftHint(riftIndex));
        }

        void OnRiftHelpClicked()
        {
            PlayClick();
            var ctrl = GameLoopController.Instance;
            if (ctrl != null && ctrl.IsInRiftScene)
            {
                Resume();
                GameLoopController.FinishActiveRiftAndReturnToMain(ctrl.ActiveSceneRiftIndex, "Kos_Main", skippedViaHelp: true);
                return;
            }
            if (ctrl != null && ctrl.Engine != null)
                ctrl.Engine.ResolveRift(skippedViaHelp: true);
            Resume();
        }

        void OnOpenSettingsClicked()
        {
            PlayClick();
            OpenSettings();
        }

        void OnCloseSettingsClicked()
        {
            PlayClick();
            CloseSettings();
        }

        void OnMainMenuClicked()
        {
            PlayClick();
            GameSettings.Save();
            IsPaused = false;
            Time.timeScale = 1f;
            PlayerInteractor.Blocked = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
                SceneManager.LoadScene(mainMenuSceneName);
        }

        void OnQuitClicked()
        {
            PlayClick();
            GameSettings.Save();
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void PlayClick()
        {
            if (uiAudioSource && clickClip)
                uiAudioSource.PlayOneShot(clickClip, GameSettings.EffectsVolume);
        }
    }
}
