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
        UnityEngine.UI.Button dialogueLogButton;
        UnityEngine.UI.Button manualSaveButton;
        UnityEngine.UI.Button manualLoadButton;
        SelaManualSaveModal manualSaveModal;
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

            NormalizeSettingsLabelsAndSliders();
            BindButtons();
            CreateLogButton();
            CreateManualSaveLoadButtons();
            CreateRiftHintButton();
            BindSettings();
            ApplyFigmaV2CraftAccents();

            if (rootOverlay != null) rootOverlay.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (manualSaveModal != null && manualSaveModal.Root != null) manualSaveModal.Root.SetActive(false);
            if (mainPausePanel != null) mainPausePanel.SetActive(true);
        }

        void NormalizeSettingsLabelsAndSliders()
        {
            if (ambienceVolumeSlider != null && ambienceVolumeSlider.transform.parent != null)
                ambienceVolumeSlider.transform.parent.gameObject.SetActive(false);

            RenameRowLabel(bgmVolumeSlider, "Volume Musik");
            RenameRowLabel(effectsVolumeSlider, "Volume SFX");
        }

        static void RenameRowLabel(UnityEngine.UI.Slider slider, string newLabel)
        {
            if (slider == null || slider.transform.parent == null) return;
            var texts = slider.transform.parent.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i].name.IndexOf("Val", System.StringComparison.OrdinalIgnoreCase) >= 0) continue;
                texts[i].text = newLabel;
                break;
            }
        }

        void ApplyFigmaV2CraftAccents()
        {
            if (mainPausePanel != null)
            {
                // Expand height slightly so all 7 manual-save pause buttons never overflow!
                var pRt = mainPausePanel.GetComponent<RectTransform>();
                if (pRt != null && pRt.sizeDelta.y < 600f)
                    pRt.sizeDelta = new Vector2(Mathf.Max(pRt.sizeDelta.x, 400f), 608f);

                ReplaceOldDogEar(mainPausePanel.transform);
                var pImg = mainPausePanel.GetComponent<UnityEngine.UI.Image>();
                if (pImg != null) SelaUiTheme.ApplyFigmaSliced(pImg, "poster_border_9s", Color.white);
                var oldOut = mainPausePanel.GetComponent<UnityEngine.UI.Outline>();
                if (oldOut != null) oldOut.enabled = false;
                SelaUiTheme.AddPaperShadow(mainPausePanel, 6f, -8f, 0.36f);

                StylePauseButton(resumeButton, "btn_primary_9s", SelaUiTheme.CardPaper);
                StylePauseButton(settingsButton, "btn_secondary_9s", SelaUiTheme.InkDark);
                StylePauseButton(dialogueLogButton, "btn_secondary_9s", SelaUiTheme.InkDark);
                StylePauseButton(manualSaveButton, "btn_warm_9s", SelaUiTheme.CardPaper);
                StylePauseButton(manualLoadButton, "btn_secondary_9s", SelaUiTheme.InkDark);
                StylePauseButton(mainMenuButton, "btn_subtle_9s", SelaUiTheme.InkDark);
                StylePauseButton(quitButton, "btn_subtle_9s", SelaUiTheme.InkDark);
                StylePauseButton(riftHelpButton, "btn_warm_9s", SelaUiTheme.CardPaper);
                StylePauseButton(riftHintButton, "btn_secondary_9s", SelaUiTheme.InkDark);
            }
            if (settingsPanel != null)
            {
                ReplaceOldDogEar(settingsPanel.transform);
                var sImg = settingsPanel.GetComponent<UnityEngine.UI.Image>();
                if (sImg != null) SelaUiTheme.ApplyFigmaSliced(sImg, "poster_border_9s", Color.white);
                var oldOut = settingsPanel.GetComponent<UnityEngine.UI.Outline>();
                if (oldOut != null) oldOut.enabled = false;
                SelaUiTheme.AddPaperShadow(settingsPanel, 6f, -8f, 0.36f);
                StylePauseButton(closeSettingsButton, "btn_primary_9s", SelaUiTheme.CardPaper);

                UpgradeToggleToFigmaPill(invertYToggle);
                UpgradeToggleToFigmaPill(reduceMotionToggle);
                UpgradeToggleToFigmaPill(lowAtmosphereToggle);
            }
        }

        static void ReplaceOldDogEar(Transform panelTransform)
        {
            var oldEar = panelTransform.Find("DogEar");
            if (oldEar != null) oldEar.gameObject.SetActive(false);
            if (panelTransform.Find("Craft_DogEar") == null)
                SelaUiTheme.AddDogEar(panelTransform, 24f);
        }

        static void UpgradeToggleToFigmaPill(UnityEngine.UI.Toggle toggle)
        {
            if (toggle == null || toggle.GetComponent<SelaPillSwitch>() != null) return;
            var le = toggle.GetComponent<UnityEngine.UI.LayoutElement>();
            if (le != null) { le.preferredWidth = 74f; le.preferredHeight = 28f; }
            var bgImg = toggle.targetGraphic as UnityEngine.UI.Image;
            if (bgImg != null)
            {
                SelaUiTheme.ApplyFigmaSliced(bgImg, "pill_9s", SelaUiTheme.PaperFold);
                var ol = bgImg.GetComponent<UnityEngine.UI.Outline>();
                if (ol != null) ol.enabled = false;
                if (toggle.graphic != null) toggle.graphic.gameObject.SetActive(false);
                toggle.graphic = null;

                var lbl = SelaUiTheme.CreateText("StateLabel", bgImg.transform, toggle.isOn ? "Aktif" : "Mati", 12f, SelaUiTheme.MutedInk, FontStyles.Bold, TextAlignmentOptions.Center);
                SelaUiTheme.Stretch(lbl.rectTransform);
                var pill = toggle.gameObject.AddComponent<SelaPillSwitch>();
                pill.Configure(bgImg, lbl);
            }
        }

        static void StylePauseButton(UnityEngine.UI.Button btn, string figmaSprite, Color textCol)
        {
            if (btn == null) return;
            var img = btn.GetComponent<UnityEngine.UI.Image>();
            if (img != null) SelaUiTheme.ApplyFigmaSliced(img, figmaSprite, Color.white);
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.93f, 0.91f, 0.88f, 1f);
            colors.pressedColor = new Color(0.84f, 0.82f, 0.78f, 1f);
            colors.selectedColor = new Color(0.95f, 0.93f, 0.89f, 1f);
            btn.colors = colors;
            var oldOutline = btn.GetComponent<UnityEngine.UI.Outline>();
            if (oldOutline != null) oldOutline.enabled = false;
            var lbl = btn.GetComponentInChildren<TMP_Text>(true);
            if (lbl != null) lbl.color = textCol;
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

        public AudioMixer MainMixer => mainMixer;
        public void TriggerRiftHint() => OnRiftHintClicked();
        public void TriggerRiftSkip() => OnRiftHelpClicked();
        public void TriggerMainMenu() => OnMainMenuClicked();
        public void TriggerQuit() => OnQuitClicked();
        public void LoadSlotFromPause(int slotIndex) => HandleLoadSlotFromPause(slotIndex);

        void Update()
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

            if (IsPaused)
            {
                if (GameSettings.UseFigmaToolkitUI)
                    return;

                if (manualSaveModal != null && manualSaveModal.HandleEscape())
                    return;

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
            dialogueLogButton = Instantiate(settingsButton, settingsButton.transform.parent, false);
            dialogueLogButton.name = "DialogueLogButton";
            dialogueLogButton.transform.SetSiblingIndex(settingsButton.transform.GetSiblingIndex() + 1);
            dialogueLogButton.GetComponentInChildren<TMP_Text>(true).text = "Log Dialog";
            dialogueLogButton.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            dialogueLogButton.onClick.AddListener(OpenLog);
        }

        void CreateManualSaveLoadButtons()
        {
            var template = settingsButton != null ? settingsButton : restartDayButton;
            if (template == null || mainPausePanel == null) return;

            int insertIdx = restartDayButton != null
                ? restartDayButton.transform.GetSiblingIndex()
                : template.transform.GetSiblingIndex() + 2;

            manualSaveButton = Instantiate(template, template.transform.parent, false);
            manualSaveButton.name = "ManualSaveButton";
            manualSaveButton.transform.SetSiblingIndex(insertIdx);
            var saveLbl = manualSaveButton.GetComponentInChildren<TMP_Text>(true);
            if (saveLbl != null) { saveLbl.text = "Simpan Permainan"; saveLbl.color = SelaUiTheme.CardPaper; }
            var saveImg = manualSaveButton.GetComponent<UnityEngine.UI.Image>();
            if (saveImg != null) saveImg.color = SelaUiTheme.Terracotta;
            manualSaveButton.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            manualSaveButton.onClick.AddListener(OnOpenManualSaveClicked);

            manualLoadButton = Instantiate(template, template.transform.parent, false);
            manualLoadButton.name = "ManualLoadButton";
            manualLoadButton.transform.SetSiblingIndex(insertIdx + 1);
            var loadLbl = manualLoadButton.GetComponentInChildren<TMP_Text>(true);
            if (loadLbl != null) { loadLbl.text = "Muat Simpanan"; loadLbl.color = SelaUiTheme.InkDark; }
            var loadImg = manualLoadButton.GetComponent<UnityEngine.UI.Image>();
            if (loadImg != null) loadImg.color = SelaUiTheme.CardPaper;
            manualLoadButton.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            manualLoadButton.onClick.AddListener(OnOpenManualLoadClicked);

            if (restartDayButton != null)
                restartDayButton.gameObject.SetActive(false);
        }

        void EnsureManualSaveModal()
        {
            if (manualSaveModal != null) return;
            var saveSys = GameLoopController.Instance != null && GameLoopController.Instance.Engine != null
                ? GameLoopController.Instance.Engine.Save
                : new SaveSystem();

            Transform parent = rootOverlay != null ? rootOverlay.transform : transform;
            manualSaveModal = new SelaManualSaveModal(
                parent,
                saveSys,
                onLoadSlot: HandleLoadSlotFromPause,
                onSaveSlot: HandleSaveSlotFromPause,
                onDeleteSlot: _ => RefreshDynamicState(),
                onClosed: () =>
                {
                    if (mainPausePanel != null) mainPausePanel.SetActive(true);
                    RefreshDynamicState();
                    SelaUiTheme.FocusControl(resumeButton);
                },
                playClick: PlayClick);
        }

        void OnOpenManualSaveClicked()
        {
            PlayClick();
            EnsureManualSaveModal();
            if (mainPausePanel != null) mainPausePanel.SetActive(false);
            var live = GameLoopController.Instance != null ? GameLoopController.Instance.State : null;
            manualSaveModal.Open(SelaManualSaveModal.Mode.Save, live);
        }

        void OnOpenManualLoadClicked()
        {
            PlayClick();
            EnsureManualSaveModal();
            if (mainPausePanel != null) mainPausePanel.SetActive(false);
            manualSaveModal.Open(SelaManualSaveModal.Mode.Load);
        }

        void HandleSaveSlotFromPause(int slotIndex)
        {
            var ctrl = GameLoopController.Instance;
            if (ctrl == null || ctrl.Engine == null) return;
            var res = ctrl.Engine.SaveManualSlot(slotIndex);
            manualSaveModal.Refresh(ctrl.State);
            if (res.Success && statusSubtitleText != null)
                statusSubtitleText.text = $"Tersimpan ke Slot {slotIndex:00} · H{ctrl.State.day} {ctrl.State.FormattedTime}";
        }

        void HandleLoadSlotFromPause(int slotIndex)
        {
            var ctrl = GameLoopController.Instance;
            if (ctrl == null || ctrl.Engine == null) return;

            manualSaveModal?.Close();
            if (ctrl.IsInRiftScene)
            {
                GameSettings.PendingLoadSlotIndex = slotIndex;
                GameSettings.PendingBootMode = BootLoadMode.LoadManualSlot;
                GameSettings.PendingRiftStateJson = null;
                IsPaused = false;
                Time.timeScale = 1f;
                PlayerInteractor.Blocked = false;
                SceneManager.LoadScene(GameLoopController.MainGameplaySceneName);
                return;
            }

            var res = ctrl.Engine.LoadManualSlot(slotIndex);
            if (res.Success)
                Resume();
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

            if (rootOverlay != null) rootOverlay.SetActive(!GameSettings.UseFigmaToolkitUI);
            if (mainPausePanel != null) mainPausePanel.SetActive(!GameSettings.UseFigmaToolkitUI);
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
            if (manualSaveModal != null && manualSaveModal.Root != null) manualSaveModal.Root.SetActive(false);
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
                restartDayButton.gameObject.SetActive(false);

            if (manualSaveButton != null)
                manualSaveButton.gameObject.SetActive(!inRift);

            if (manualLoadButton != null)
            {
                bool hasManualSave = ctrl != null && ctrl.Engine != null && ctrl.Engine.Save.HasAnyManualSave();
                manualLoadButton.gameObject.SetActive(hasManualSave);
                manualLoadButton.interactable = hasManualSave;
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
            if (invertYToggle) { invertYToggle.SetIsOnWithoutNotify(GameSettings.InvertY); invertYToggle.GetComponent<SelaPillSwitch>()?.ApplyVisual(GameSettings.InvertY); }
            if (reduceMotionToggle) { reduceMotionToggle.SetIsOnWithoutNotify(GameSettings.ReduceMotion); reduceMotionToggle.GetComponent<SelaPillSwitch>()?.ApplyVisual(GameSettings.ReduceMotion); }
            if (lowAtmosphereToggle) { lowAtmosphereToggle.SetIsOnWithoutNotify(GameSettings.LowAtmosphere); lowAtmosphereToggle.GetComponent<SelaPillSwitch>()?.ApplyVisual(GameSettings.LowAtmosphere); }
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
