using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using SELA.Core;
using SELA.Narrative;

namespace SELA.UI.Toolkit
{
    /// <summary>
    /// Complete native Unity UI Toolkit controller for ALL SELA Gameplay scenes
    /// (Kos_Main + Kos_RetakanSatu/Dua/Tiga), powered 100% by the modular Figma v3 UXML screens
    /// and reusable dynamic item templates.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class SelaGameplayToolkitController : MonoBehaviour
    {
        [Header("Audio")]
        [SerializeField] AudioMixer mainMixer;
        [SerializeField] AudioSource uiAudioSource;
        [SerializeField] AudioClip clickClip;

        [Header("Global Style")]
        [SerializeField] StyleSheet globalStyleSheet;

        [Header("Figma v3 UXML — HUD, Pause, Log, Save/Load, Settings")]
        [SerializeField] VisualTreeAsset hudFreeRoamUxml;
        [SerializeField] VisualTreeAsset hudRiftUxml;
        [SerializeField] VisualTreeAsset pauseUxml;
        [SerializeField] VisualTreeAsset pauseLogUxml;
        [SerializeField] VisualTreeAsset logEntryItemUxml;
        [SerializeField] VisualTreeAsset saveManualUxml;
        [SerializeField] VisualTreeAsset loadManualUxml;
        [SerializeField] VisualTreeAsset confirmSlotUxml;
        [SerializeField] VisualTreeAsset settingsUxml;
        [SerializeField] VisualTreeAsset creditsUxml;

        [Header("Figma v3 UXML — Sleep, Confirm, Jeda 6/6, Dialog 3D")]
        [SerializeField] VisualTreeAsset sleepUxml;
        [SerializeField] VisualTreeAsset sleepTransitionUxml;
        [SerializeField] VisualTreeAsset confirmActivityUxml;
        [SerializeField] VisualTreeAsset jedaUxml;
        [SerializeField] VisualTreeAsset dialogDitaUxml;
        [SerializeField] VisualTreeAsset dialogueChoiceItemUxml;

        [Header("Figma v3 UXML — Room Stations")]
        [SerializeField] VisualTreeAsset boardUxml;
        [SerializeField] VisualTreeAsset calendarUxml;
        [SerializeField] VisualTreeAsset notesUxml;
        [SerializeField] VisualTreeAsset offerFolderUxml;

        [Header("Figma v3 UXML — Phone & Laptop OS")]
        [SerializeField] VisualTreeAsset phoneHomeUxml;
        [SerializeField] VisualTreeAsset phoneInboxUxml;
        [SerializeField] VisualTreeAsset phoneChatUxml;
        [SerializeField] VisualTreeAsset laptopHomeUxml;
        [SerializeField] VisualTreeAsset laptopJobsUxml;
        [SerializeField] VisualTreeAsset laptopCvUxml;
        [SerializeField] VisualTreeAsset laptopEmailUxml;
        [SerializeField] VisualTreeAsset workEmailItemUxml;
        [SerializeField] VisualTreeAsset laptopInterviewUxml;

        [Header("Figma v3 UXML — Ending Flow")]
        [SerializeField] VisualTreeAsset decisionUxml;
        [SerializeField] VisualTreeAsset riskModalUxml;
        [SerializeField] VisualTreeAsset epilogueUxml;
        [SerializeField] VisualTreeAsset reflectionUxml;

        UIDocument uiDocument;
        VisualElement root;
        VisualElement hudLayer;
        VisualElement panelLayer;
        VisualElement sleepTransitionLayer;
        VisualElement pauseLayer;
        VisualElement modalLayer;
        Label toastLabel;

        // HUD elements
        VisualElement hudContainer;
        bool hudIsRiftVariant;
        VisualElement hudClockSlip;
        VisualElement hudStatSlip;
        VisualElement hudObjectiveCard;
        VisualElement hudMiniPill;
        VisualElement hudMiniUnreadWrap;
        Label hudSessionLabel;
        Label hudClockLabel;
        VisualElement[] hudEnergySlots;
        Label hudEnergyValue;
        VisualElement[] hudPressureSlots;
        Label hudPressureValue;
        Label hudObjectiveBody;
        VisualElement hudUnreadBadge;
        VisualElement hudThoughtBar;
        Label hudThoughtLabel;
        VisualElement hudInteractPrompt;
        VisualElement hudCrosshair;
        string lastRenderedPrompt;
        string lastObjectiveText;
        float objectiveRevealTimer;
        int hudCalmMode; // 0 = Ringkas (auto-collapse objective), 1 = Lengkap, 2 = Imersif (minimal)

        // Pause & Log elements
        VisualElement pauseContainer;
        VisualElement pauseCard;
        VisualElement pauseLogContainer;
        bool pauseLogOpen;
        Button pauseRiftHintBtn;
        Button pauseRiftSkipBtn;
        Button pauseSaveBtn;
        Button pauseLoadBtn;

        // Sleep & Transition elements
        VisualElement sleepContainer;
        VisualElement sleepTransitionContainer;
        Label wakeKickerLabel;
        Label wakeCaptionLabel;
        SleepTarget selectedSleepTarget = SleepTarget.UntilNoon;

        // Confirm / Jeda / Dita elements
        VisualElement confirmActivityContainer;
        VisualElement jedaContainer;
        VisualElement ditaContainer;

        // Modular sub-views
        SelaSaveLoadToolkitView saveLoadView;
        SelaSettingsCreditsToolkitView settingsView;
        SelaStationsToolkitView stationsView;
        SelaDevicesToolkitView devicesView;
        SelaEndingToolkitView endingView;

        CoreLoopDebugUI debugUi;
        Coroutine toastRoutine;
        Coroutine endingTransitionRoutine;
        Coroutine sceneFadeRoutine;
        VisualElement endingTransitionOverlay;
        bool endingTransitionSkipRequested;
        string lastPanelKey;
        string lastSleepKey;
        string lastConfirmKey;
        bool jedaBound;
        string lastDialogueText;
        int lastDialogueChoice = -999;
        bool wasPaused;
        bool wasSleepOpen;
        int stateVersionCounter;

        void OnEnable()
        {
            GameSettings.UseFigmaToolkitUI = true;
            GameSettings.OnTextScaleChanged += HandleTextScaleChanged;
        }

        void OnDisable()
        {
            GameSettings.UseFigmaToolkitUI = false;
            GameSettings.OnTextScaleChanged -= HandleTextScaleChanged;
            UnsubscribeEngine();
        }

        void Awake()
        {
            uiDocument = GetComponent<UIDocument>();
        }

        void Start()
        {
            debugUi = FindFirstObjectByType<CoreLoopDebugUI>();
            if (mainMixer == null && PauseMenuController.Instance != null)
                mainMixer = PauseMenuController.Instance.MainMixer;

            GameSettings.ApplyMixer(mainMixer);
            BuildLayers();
            TrySubscribeEngine();
            SyncHud();
        }

        void TrySubscribeEngine()
        {
            var ctrl = GameLoopController.Instance;
            if (ctrl != null && ctrl.Engine != null)
            {
                ctrl.Engine.OnStateChanged -= HandleEngineStateChanged;
                ctrl.Engine.OnStateChanged += HandleEngineStateChanged;
            }
        }

        void UnsubscribeEngine()
        {
            var ctrl = GameLoopController.Instance;
            if (ctrl != null && ctrl.Engine != null)
                ctrl.Engine.OnStateChanged -= HandleEngineStateChanged;
        }

        void HandleEngineStateChanged(GameState _)
        {
            stateVersionCounter++;
        }

        void HandleTextScaleChanged()
        {
            if (root != null)
                SelaFigmaUiRuntime.ApplyTextScale(root, GameSettings.TextScaleMultiplier);
        }

        void BuildLayers()
        {
            SelaFigmaUiRuntime.ClearFontCache();
            root = uiDocument.rootVisualElement;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            if (globalStyleSheet != null && !root.styleSheets.Contains(globalStyleSheet))
                root.styleSheets.Add(globalStyleSheet);

            hudLayer = MakeLayer("HudLayer", true);
            panelLayer = MakeLayer("PanelLayer", true);
            sleepTransitionLayer = MakeLayer("SleepTransitionLayer", true);
            pauseLayer = MakeLayer("PauseLayer", true);
            modalLayer = MakeLayer("ModalLayer", true);

            toastLabel = new Label();
            toastLabel.AddToClassList("sela-toast-bar");
            toastLabel.style.display = DisplayStyle.None;
            toastLabel.pickingMode = PickingMode.Ignore;
            root.Add(toastLabel);

            var saveSys = GameLoopController.Instance?.Engine?.Save ?? new SaveSystem();

            saveLoadView = new SelaSaveLoadToolkitView(
                modalLayer,
                loadManualUxml,
                saveManualUxml,
                confirmSlotUxml,
                saveSys,
                currentStateProvider: () => GameLoopController.Instance?.State,
                onLoadSlot: slot =>
                {
                    saveLoadView.CloseImmediate();
                    PauseMenuController.Instance?.LoadSlotFromPause(slot);
                },
                onSaveSlot: slot =>
                {
                    var res = GameLoopController.Instance?.Engine?.SaveManualSlot(slot);
                    if (res.HasValue) ShowToast(res.Value.Message);
                    RefreshPauseCard();
                },
                onDeleteSlot: slot =>
                {
                    ShowToast($"Slot {slot:00} dihapus.");
                    RefreshPauseCard();
                },
                onClosed: () =>
                {
                    if (pauseContainer != null && PauseMenuController.IsPaused)
                        pauseContainer.style.display = DisplayStyle.Flex;
                    RefreshPauseCard();
                },
                playClick: PlayClick);

            settingsView = new SelaSettingsCreditsToolkitView(
                modalLayer,
                settingsUxml,
                creditsUxml,
                mainMixer,
                onClosed: () =>
                {
                    ApplyLiveCameraFov();
                    if (pauseContainer != null && PauseMenuController.IsPaused)
                        pauseContainer.style.display = DisplayStyle.Flex;
                },
                onToast: ShowToast,
                playClick: PlayClick);

            stationsView = new SelaStationsToolkitView(panelLayer, boardUxml, calendarUxml, notesUxml, offerFolderUxml, PlayClick);
            devicesView = new SelaDevicesToolkitView(
                panelLayer,
                phoneHomeUxml,
                phoneInboxUxml,
                phoneChatUxml,
                laptopHomeUxml,
                laptopJobsUxml,
                laptopCvUxml,
                laptopEmailUxml,
                workEmailItemUxml,
                laptopInterviewUxml,
                PlayClick);
            endingView = new SelaEndingToolkitView(
                panelLayer,
                decisionUxml,
                riskModalUxml,
                epilogueUxml,
                reflectionUxml,
                PlayClick,
                onDecisionConfirmed: StartDramaticEndingTransition,
                onStartNewGame: () => StartFadeToBlackAndLoadScene(() =>
                {
                    endingView?.SetShowingReflection(false);
                    GameSettings.PendingBootMode = BootLoadMode.NewGame;
                    Time.timeScale = 1f;
                    PlayerInteractor.Blocked = false;
                    SceneManager.LoadScene(GameLoopController.MainGameplaySceneName);
                }),
                onReturnToMainMenu: () => StartFadeToBlackAndLoadScene(() =>
                {
                    endingView?.SetShowingReflection(false);
                    Time.timeScale = 1f;
                    PlayerInteractor.Blocked = false;
                    UnityEngine.Cursor.lockState = CursorLockMode.None;
                    UnityEngine.Cursor.visible = true;
                    SceneManager.LoadScene("MainMenu");
                }));
        }

        VisualElement MakeLayer(string name, bool ignorePicking)
        {
            var el = new VisualElement { name = name };
            el.style.position = Position.Absolute;
            el.style.left = 0; el.style.top = 0; el.style.right = 0; el.style.bottom = 0;
            el.pickingMode = ignorePicking ? PickingMode.Ignore : PickingMode.Position;
            root.Add(el);
            return el;
        }

        void Update()
        {
            if (root == null) return;
            if (debugUi == null) debugUi = FindFirstObjectByType<CoreLoopDebugUI>();

            var ctrl = GameLoopController.Instance;
            var engine = ctrl != null ? ctrl.Engine : null;
            var state = ctrl != null ? ctrl.State : null;
            if (engine == null || state == null) return;

            HandleEscapeInput(engine, state);
            SyncPause(state);
            SyncSleep(engine, state);
            SyncSleepTransition(state);
            SyncHud();
            SyncActiveGameplayPanel(engine, state);
        }

        void HandleEscapeInput(GameLoopEngine engine, GameState state)
        {
            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

            if (endingTransitionRoutine != null)
            {
                endingTransitionSkipRequested = true;
                return;
            }

            if (PauseMenuController.IsPaused)
            {
                if (saveLoadView != null && saveLoadView.HandleEscape()) return;
                if (settingsView != null && settingsView.HandleEscape()) return;
                if (pauseLogOpen)
                {
                    PlayClick();
                    SetPauseLogOpen(false);
                    return;
                }
                PlayClick();
                PauseMenuController.Instance?.Resume();
                return;
            }

            if (endingView != null && endingView.HandleEscape(engine, state))
                return;
        }

        // ==================== 1. HUD (06 Free Roam & 07 Retakan) ====================
        void SyncHud()
        {
            var ctrl = GameLoopController.Instance;
            var state = ctrl != null ? ctrl.State : null;
            if (state == null) return;

            bool hideHud = PauseMenuController.IsPaused ||
                           SleepMenuController.IsOpen ||
                           SleepMenuController.IsSleeping ||
                           EndingFlowController.IsOpen ||
                           (debugUi != null && debugUi.ToolkitIsPanelOpen) ||
                           state.phase == GamePhase.FinalDecision ||
                           state.phase == GamePhase.Epilogue ||
                           state.phase == GamePhase.AwaitingJeda;

            hudLayer.style.display = hideHud ? DisplayStyle.None : DisplayStyle.Flex;
            if (hideHud) return;

            bool isRift = state.phase == GamePhase.InRift || ctrl.IsInRiftScene;
            if (hudContainer == null || hudIsRiftVariant != isRift)
            {
                hudLayer.Clear();
                hudIsRiftVariant = isRift;
                lastRenderedPrompt = null;
                lastObjectiveText = null;
                objectiveRevealTimer = 5.5f;
                var asset = isRift ? (hudRiftUxml ?? hudFreeRoamUxml) : hudFreeRoamUxml;
                if (asset == null) return;

                hudContainer = SelaFigmaUiRuntime.InstantiateScreen(asset, hudLayer, stripMockupRoom: true, keepDimOverlay: false, passThroughPointerOnRoot: true);
                CacheHudReferences(hudContainer, isRift);
                SelaFigmaUiRuntime.ApplyTextScale(hudContainer, GameSettings.TextScaleMultiplier);
            }

            // [H] toggles HUD density during Free Roam: Ringkas (default) -> Lengkap -> Imersif (hide HUD)
            var kb = Keyboard.current;
            if (kb != null && kb.hKey.wasPressedThisFrame && !PlayerInteractor.Blocked)
            {
                hudCalmMode = (hudCalmMode + 1) % 3;
                if (hudCalmMode == 1) objectiveRevealTimer = 0f;
                string modeLabel = hudCalmMode == 0 ? "HUD: Ringkas"
                    : hudCalmMode == 1 ? "HUD: Lengkap"
                    : "HUD: Imersif (Sembunyi)";
                ShowToast(modeLabel);
            }

            if (hudSessionLabel != null)
                hudSessionLabel.text = $"HARI {state.day} · {state.session.ToString().ToUpperInvariant()}";
            if (hudClockLabel != null)
                hudClockLabel.text = state.FormattedTime;

            if (hudEnergyValue != null) hudEnergyValue.text = $"{state.energy}/{GameState.MaxEnergy}";
            if (hudEnergySlots != null)
            {
                for (int i = 0; i < hudEnergySlots.Length; i++)
                    hudEnergySlots[i].style.backgroundColor = i < state.energy ? SelaFigmaUiRuntime.Terracotta : SelaFigmaUiRuntime.PaperFold;
            }
            if (hudPressureValue != null) hudPressureValue.text = $"{state.pressure}/{GameState.MaxPressure}";
            if (hudPressureSlots != null)
            {
                Color pCol = state.pressure >= 5 ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.SlateAccent;
                for (int i = 0; i < hudPressureSlots.Length; i++)
                    hudPressureSlots[i].style.backgroundColor = i < state.pressure ? pCol : SelaFigmaUiRuntime.PaperFold;
            }

            string objText = isRift
                ? NarrativeContent.GetRiftHint(state.activeRiftIndex > 0 ? state.activeRiftIndex : ctrl.ActiveSceneRiftIndex)
                : SelaStationsToolkitView.ComputeCurrentObjective(state);

            if (objText != lastObjectiveText)
            {
                lastObjectiveText = objText;
                objectiveRevealTimer = 5.5f;
            }
            else if (objectiveRevealTimer > 0f)
            {
                objectiveRevealTimer -= Time.unscaledDeltaTime;
            }

            if (hudObjectiveBody != null)
                hudObjectiveBody.text = objText;

            bool hasUnread = !isRift && CoreLoopDebugUI.HasUnreadPhoneMessages(state);
            if (hudUnreadBadge != null && !isRift)
                hudUnreadBadge.style.display = hasUnread ? DisplayStyle.Flex : DisplayStyle.None;

            // Apply calm HUD visibility (Imersif hides clock/stats/objective; Ringkas auto-tucks objective after 5.5s)
            bool hideChrome = !isRift && hudCalmMode == 2;
            if (hudClockSlip != null) hudClockSlip.style.display = hideChrome ? DisplayStyle.None : DisplayStyle.Flex;
            if (hudStatSlip != null) hudStatSlip.style.display = hideChrome ? DisplayStyle.None : DisplayStyle.Flex;

            bool showFullObjective = isRift
                ? hudCalmMode != 2
                : (hudCalmMode == 1 || (hudCalmMode == 0 && objectiveRevealTimer > 0f));

            if (hudObjectiveCard != null)
                hudObjectiveCard.style.display = showFullObjective ? DisplayStyle.Flex : DisplayStyle.None;

            if (hudMiniPill != null)
            {
                bool showMini = !isRift && !showFullObjective && hudCalmMode == 0;
                hudMiniPill.style.display = showMini ? DisplayStyle.Flex : DisplayStyle.None;
                if (hudMiniUnreadWrap != null)
                    hudMiniUnreadWrap.style.display = hasUnread ? DisplayStyle.Flex : DisplayStyle.None;
            }

            bool showThought = debugUi != null && debugUi.ToolkitCanShowThought && !string.IsNullOrEmpty(debugUi.ToolkitThought.Text);
            if (hudThoughtBar != null)
            {
                hudThoughtBar.style.display = showThought ? DisplayStyle.Flex : DisplayStyle.None;
                if (showThought && hudThoughtLabel != null)
                {
                    var th = debugUi.ToolkitThought;
                    hudThoughtLabel.text = string.IsNullOrEmpty(th.Speaker) ? th.Text : $"{th.Speaker}: \"{th.Text}\"";
                }
            }

            string prompt = PlayerInteractor.CurrentPromptMessage;
            bool hasPrompt = !string.IsNullOrEmpty(prompt);
            if (hudInteractPrompt != null)
            {
                hudInteractPrompt.style.display = hasPrompt ? DisplayStyle.Flex : DisplayStyle.None;
                if (hasPrompt && prompt != lastRenderedPrompt)
                {
                    lastRenderedPrompt = prompt;
                    Color promptTextColor = hudIsRiftVariant
                        ? SelaFigmaUiRuntime.CardPaper
                        : SelaFigmaUiRuntime.InkDark;
                    SelaFigmaUiRuntime.PopulateRichKeybindRow(
                        hudInteractPrompt,
                        prompt,
                        promptTextColor,
                        fontSize: 14f,
                        boldText: true,
                        compactKeyCap: false);
                }
            }
        }

        void CacheHudReferences(VisualElement container, bool isRift)
        {
            hudSessionLabel = container.Q<Label>(className: isRift ? "hari-1-siang-vars" : "hari-1-pagi-vars");
            hudClockLabel = container.Q<Label>(className: isRift ? "_14-00-vars" : "_08-00-vars");

            hudClockSlip = container.Q(className: isRift ? "clockslip-vars-2" : "clockslip-vars");
            if (hudClockSlip != null) SelaFigmaUiRuntime.ApplyGap(hudClockSlip, 10f, isRow: true);

            hudStatSlip = container.Q(className: isRift ? "statslip-vars-2" : "statslip-vars");
            if (hudStatSlip != null)
            {
                SelaFigmaUiRuntime.ApplyGap(hudStatSlip, 6f, isRow: false);
                hudStatSlip.style.left = StyleKeyword.Auto;
                hudStatSlip.style.right = 24;
                hudStatSlip.style.width = StyleKeyword.Auto;
            }

            var tenagaRoot = container.Q(className: "sela-statmeter-tenaga");
            if (tenagaRoot != null)
            {
                var nameLbl = tenagaRoot.Q<Label>("text-0");
                if (nameLbl != null)
                {
                    nameLbl.style.width = StyleKeyword.Auto;
                    nameLbl.style.minWidth = 76;
                    nameLbl.style.whiteSpace = WhiteSpace.NoWrap;
                }
                hudEnergyValue = tenagaRoot.Q<Label>("text-1");
                var barWrap = tenagaRoot.Q(className: "sela-statmeter-tenaga__e-2");
                if (barWrap != null)
                {
                    SelaFigmaUiRuntime.ApplyGap(barWrap, 4f, isRow: true);
                    hudEnergySlots = new VisualElement[barWrap.childCount];
                    for (int i = 0; i < barWrap.childCount; i++) hudEnergySlots[i] = barWrap[i];
                }
            }

            var tekananRoot = container.Q(className: "sela-statmeter-tekanan");
            if (tekananRoot != null)
            {
                var nameLbl = tekananRoot.Q<Label>("text-0");
                if (nameLbl != null)
                {
                    nameLbl.style.width = StyleKeyword.Auto;
                    nameLbl.style.minWidth = 76;
                    nameLbl.style.whiteSpace = WhiteSpace.NoWrap;
                }
                hudPressureValue = tekananRoot.Q<Label>("text-1");
                var barWrap = tekananRoot.Q(className: "sela-statmeter-tekanan__e-2");
                if (barWrap != null)
                {
                    SelaFigmaUiRuntime.ApplyGap(barWrap, 3f, isRow: true);
                    hudPressureSlots = new VisualElement[barWrap.childCount];
                    for (int i = 0; i < barWrap.childCount; i++) hudPressureSlots[i] = barWrap[i];
                }
            }

            hudCrosshair = container.Q(className: "ellipse-vars");
            hudObjectiveBody = container.Q<Label>(className: isRift ? "dekati-meja-belajar-di-ujung-ruangan-vars" : "cek-pesan-ibu-di-ponsel-vars");
            hudObjectiveCard = hudObjectiveBody?.parent;
            if (hudObjectiveBody != null)
            {
                hudObjectiveBody.style.whiteSpace = WhiteSpace.Normal;
                hudObjectiveBody.style.maxWidth = 306;
                hudObjectiveBody.style.marginTop = 4;
                if (hudObjectiveCard != null)
                {
                    hudObjectiveCard.style.height = StyleKeyword.Auto;
                    hudObjectiveCard.style.bottom = 22;
                    hudObjectiveCard.style.top = StyleKeyword.Auto;
                }
            }

            // Upgrade raw "[Tab]" / "[P]" / "[Esc]" header labels inside the objective card to real SELA KeyCap UI!
            if (hudObjectiveCard != null && hudObjectiveCard.childCount > 0)
            {
                var headerRow = hudObjectiveCard[0];
                if (!isRift)
                {
                    var tabLbl = headerRow.Q<Label>(className: "tujuan-tab-vars");
                    if (tabLbl != null)
                    {
                        var keyRow = new VisualElement();
                        keyRow.style.flexDirection = FlexDirection.Row;
                        keyRow.style.alignItems = Align.Center;
                        keyRow.style.flexGrow = 1;
                        SelaFigmaUiRuntime.PopulateRichKeybindRow(keyRow, "TUJUAN  [Tab]", SelaFigmaUiRuntime.Terracotta, 11f, true, compactKeyCap: true);
                        int idx = headerRow.IndexOf(tabLbl);
                        headerRow.Remove(tabLbl);
                        headerRow.Insert(idx, keyRow);
                    }
                    var unreadEl = container.Q(className: "sela-statusbadge-unread");
                    hudUnreadBadge = unreadEl?.parent;
                    if (unreadEl != null)
                    {
                        SelaFigmaUiRuntime.PopulateRichKeybindRow(unreadEl, "Pesan Baru", SelaFigmaUiRuntime.RiskBrick, 10f, true, compactKeyCap: true);
                    }
                }
                else
                {
                    var escBadge = container.Q(className: "sela-statusbadge-neutral");
                    if (escBadge != null)
                        SelaFigmaUiRuntime.PopulateRichKeybindRow(escBadge, "[Esc] Lewati", SelaFigmaUiRuntime.InkDark, 10f, true, compactKeyCap: true);
                }
            }

            // Build sleek bottom-left compact mini pill shown when the objective sticky note is auto-tucked
            hudMiniPill = null;
            hudMiniUnreadWrap = null;
            if (!isRift)
            {
                var screenRoot = SelaFigmaUiRuntime.GetScreenRoot(container);
                if (screenRoot != null)
                {
                    hudMiniPill = new VisualElement();
                    hudMiniPill.AddToClassList("sela-hud-mini-pill");
                    hudMiniPill.pickingMode = PickingMode.Ignore;
                    SelaFigmaUiRuntime.PopulateRichKeybindRow(
                        hudMiniPill,
                        "[Tab] Catatan  ·  [H] HUD",
                        SelaFigmaUiRuntime.InkDark,
                        11f,
                        boldText: true,
                        compactKeyCap: true);

                    hudMiniUnreadWrap = new VisualElement();
                    hudMiniUnreadWrap.style.flexDirection = FlexDirection.Row;
                    hudMiniUnreadWrap.style.alignItems = Align.Center;
                    hudMiniUnreadWrap.style.marginLeft = 10;
                    hudMiniUnreadWrap.style.paddingLeft = 8;
                    hudMiniUnreadWrap.style.borderLeftWidth = 1;
                    hudMiniUnreadWrap.style.borderLeftColor = SelaFigmaUiRuntime.PaperBorder;
                    SelaFigmaUiRuntime.PopulateRichKeybindRow(
                        hudMiniUnreadWrap,
                        "Pesan Baru di HP",
                        SelaFigmaUiRuntime.RiskBrick,
                        11f,
                        boldText: true,
                        compactKeyCap: true);
                    hudMiniPill.Add(hudMiniUnreadWrap);
                    screenRoot.Add(hudMiniPill);
                }
            }

            hudThoughtBar = container.Q(className: isRift ? "riftline-vars" : "thoughtbar-vars");
            hudThoughtLabel = hudThoughtBar?.Q<Label>();
            if (hudThoughtBar != null)
            {
                if (isRift)
                {
                    hudThoughtBar.style.left = 396;
                    hudThoughtBar.style.right = 24;
                    hudThoughtBar.style.translate = new Translate(0, 0);
                    hudThoughtBar.style.maxWidth = 860;
                    hudThoughtBar.style.bottom = 78;
                    hudThoughtBar.style.top = StyleKeyword.Auto;
                }
                else
                {
                    hudThoughtBar.style.left = Length.Percent(50);
                    hudThoughtBar.style.right = StyleKeyword.Auto;
                    hudThoughtBar.style.translate = new Translate(Length.Percent(-50), 0);
                    hudThoughtBar.style.maxWidth = 760;
                    hudThoughtBar.style.bottom = 128;
                    hudThoughtBar.style.top = StyleKeyword.Auto;
                }
            }
            if (hudThoughtLabel != null)
            {
                hudThoughtLabel.style.whiteSpace = WhiteSpace.Normal;
                hudThoughtLabel.style.flexShrink = 1;
            }

            hudInteractPrompt = container.Q(className: isRift ? "interactprompt-vars-2" : "interactprompt-vars")
                                ?? container.Q(className: "interactprompt-vars");
            if (hudInteractPrompt != null)
            {
                // Center prompt horizontally at bottom center so multi-key prompts never clip right edge!
                hudInteractPrompt.style.left = Length.Percent(50);
                hudInteractPrompt.style.right = StyleKeyword.Auto;
                hudInteractPrompt.style.bottom = 22;
                hudInteractPrompt.style.top = StyleKeyword.Auto;
                hudInteractPrompt.style.translate = new Translate(Length.Percent(-50), 0);
                hudInteractPrompt.style.paddingLeft = 14;
                hudInteractPrompt.style.paddingRight = 16;
                hudInteractPrompt.style.paddingTop = 7;
                hudInteractPrompt.style.paddingBottom = 7;
                hudInteractPrompt.pickingMode = PickingMode.Ignore;
                if (isRift)
                {
                    hudInteractPrompt.style.backgroundColor = new Color(0.10f, 0.13f, 0.12f, 0.94f);
                    Color riftBorder = new Color(0.85f, 0.79f, 0.67f, 0.88f);
                    hudInteractPrompt.style.borderTopColor = riftBorder;
                    hudInteractPrompt.style.borderRightColor = riftBorder;
                    hudInteractPrompt.style.borderBottomColor = riftBorder;
                    hudInteractPrompt.style.borderLeftColor = riftBorder;
                }
            }
        }

        // ==================== 2. PAUSE (05) + STANDALONE LOG DIALOG (05B) ====================
        void SyncPause(GameState state)
        {
            bool paused = PauseMenuController.IsPaused;
            if (paused == wasPaused) return;
            wasPaused = paused;

            if (!paused)
            {
                saveLoadView?.CloseImmediate();
                settingsView?.Close();
                SetPauseLogOpen(false);
                if (pauseContainer != null) pauseContainer.style.display = DisplayStyle.None;
                return;
            }

            EnsurePauseMounted();
            if (pauseContainer != null)
            {
                pauseContainer.style.display = DisplayStyle.Flex;
                SetPauseLogOpen(false);
                RefreshPauseCard();
                SelaFigmaUiRuntime.ApplyTextScale(pauseContainer, GameSettings.TextScaleMultiplier);
            }
        }

        void EnsurePauseMounted()
        {
            if (pauseContainer != null || pauseUxml == null) return;
            pauseContainer = SelaFigmaUiRuntime.InstantiateScreen(pauseUxml, pauseLayer, stripMockupRoom: true, keepDimOverlay: true);
            pauseCard = pauseContainer.Q(className: "pausecard-vars");

            if (pauseCard != null)
            {
                pauseCard.style.height = StyleKeyword.Auto;
                SelaFigmaUiRuntime.ApplyGap(pauseCard, 8f, isRow: false);

                var btnResume = SelaFigmaUiRuntime.FindButtonExact(pauseCard, "Lanjutkan");
                var btnSettings = SelaFigmaUiRuntime.FindButtonExact(pauseCard, "Pengaturan");
                var btnLog = SelaFigmaUiRuntime.FindButtonExact(pauseCard, "Log Dialog");
                pauseSaveBtn = SelaFigmaUiRuntime.FindButtonContaining(pauseCard, "Simpan Permainan");
                pauseLoadBtn = SelaFigmaUiRuntime.FindButtonContaining(pauseCard, "Muat Simpanan");
                pauseRiftHintBtn = SelaFigmaUiRuntime.FindButtonContaining(pauseCard, "Petunjuk Retakan");
                pauseRiftSkipBtn = SelaFigmaUiRuntime.FindButtonContaining(pauseCard, "Lewati Adegan Retakan");
                var btnMenu = SelaFigmaUiRuntime.FindButtonContaining(pauseCard, "Menu Utama");
                var btnQuit = SelaFigmaUiRuntime.FindButtonExact(pauseCard, "Keluar");

                SelaFigmaUiRuntime.BindButton(btnResume, () => PauseMenuController.Instance?.Resume(), PlayClick);
                SelaFigmaUiRuntime.BindButton(btnSettings, () =>
                {
                    pauseContainer.style.display = DisplayStyle.None;
                    settingsView?.OpenSettings();
                }, PlayClick);
                SelaFigmaUiRuntime.BindButton(btnLog, () => SetPauseLogOpen(true), PlayClick);
                SelaFigmaUiRuntime.BindButton(pauseSaveBtn, () =>
                {
                    pauseContainer.style.display = DisplayStyle.None;
                    saveLoadView?.Open(SelaSaveLoadToolkitView.Mode.Save);
                }, PlayClick);
                SelaFigmaUiRuntime.BindButton(pauseLoadBtn, () =>
                {
                    pauseContainer.style.display = DisplayStyle.None;
                    saveLoadView?.Open(SelaSaveLoadToolkitView.Mode.Load);
                }, PlayClick);
                SelaFigmaUiRuntime.BindButton(pauseRiftHintBtn, () => PauseMenuController.Instance?.TriggerRiftHint(), PlayClick);
                SelaFigmaUiRuntime.BindButton(pauseRiftSkipBtn, () => PauseMenuController.Instance?.TriggerRiftSkip(), PlayClick);
                SelaFigmaUiRuntime.BindButton(btnMenu, () => PauseMenuController.Instance?.TriggerMainMenu(), PlayClick);
                SelaFigmaUiRuntime.BindButton(btnQuit, () => PauseMenuController.Instance?.TriggerQuit(), PlayClick);
            }
        }

        void SetPauseLogOpen(bool open)
        {
            pauseLogOpen = open;
            if (!open)
            {
                if (pauseLogContainer != null)
                {
                    pauseLogContainer.RemoveFromHierarchy();
                    pauseLogContainer = null;
                }
                if (pauseContainer != null && PauseMenuController.IsPaused)
                    pauseContainer.style.display = DisplayStyle.Flex;
                return;
            }

            if (pauseLogUxml == null) return;
            if (pauseContainer != null) pauseContainer.style.display = DisplayStyle.None;

            if (pauseLogContainer != null)
            {
                pauseLogContainer.RemoveFromHierarchy();
                pauseLogContainer = null;
            }

            pauseLogContainer = SelaFigmaUiRuntime.InstantiateScreen(pauseLogUxml, modalLayer, stripMockupRoom: true, keepDimOverlay: true);
            var closeLogBtn = SelaFigmaUiRuntime.FindButtonContaining(pauseLogContainer, "Tutup");
            SelaFigmaUiRuntime.BindButton(closeLogBtn, () => SetPauseLogOpen(false), PlayClick);

            PopulateDialogueLog();
            SelaFigmaUiRuntime.ApplyTextScale(pauseLogContainer, GameSettings.TextScaleMultiplier);
        }

        void RefreshPauseCard()
        {
            if (pauseCard == null) return;
            var ctrl = GameLoopController.Instance;
            var state = ctrl != null ? ctrl.State : null;
            bool inRift = (state != null && state.phase == GamePhase.InRift) || (ctrl != null && ctrl.IsInRiftScene);
            bool hasSave = ctrl?.Engine?.Save?.HasAnyManualSave() ?? false;

            var badge = pauseCard.Q<Label>("text-0");
            if (badge != null && state != null)
                badge.text = $"H{state.day} · {state.FormattedTime}";

            // Keep Simpan Permainan visible in normal play (hidden in Rift), and ALWAYS keep Muat Simpanan visible!
            if (pauseSaveBtn != null)
                pauseSaveBtn.style.display = inRift ? DisplayStyle.None : DisplayStyle.Flex;

            if (pauseLoadBtn != null)
            {
                pauseLoadBtn.style.display = DisplayStyle.Flex;
                pauseLoadBtn.SetEnabled(hasSave);
                pauseLoadBtn.text = hasSave ? "Muat Simpanan" : "Muat Simpanan (Kosong)";
            }

            if (pauseRiftHintBtn != null) pauseRiftHintBtn.style.display = inRift ? DisplayStyle.Flex : DisplayStyle.None;
            if (pauseRiftSkipBtn != null) pauseRiftSkipBtn.style.display = inRift ? DisplayStyle.Flex : DisplayStyle.None;

            // Center PauseCard vertically depending on visible button count
            pauseCard.style.top = inRift ? 56 : 76;
        }

        void PopulateDialogueLog()
        {
            if (pauseLogContainer == null) return;
            var state = GameLoopController.Instance?.State;
            var scrollContent = SelaFigmaUiRuntime.FindScrollContent(pauseLogContainer);
            if (scrollContent == null) return;
            scrollContent.Clear();

            if (state == null || state.dialogueLog == null || state.dialogueLog.Count == 0)
            {
                var empty = new Label("Belum ada riwayat percakapan tercatat.");
                empty.style.color = SelaFigmaUiRuntime.MutedInk;
                empty.style.fontSize = 14;
                empty.style.marginTop = 12;
                scrollContent.Add(empty);
                return;
            }

            for (int i = 0; i < state.dialogueLog.Count; i++)
            {
                var entry = state.dialogueLog[i];
                bool isRaka = entry.speaker != null && entry.speaker.StartsWith("Raka");

                if (logEntryItemUxml != null)
                {
                    var inst = logEntryItemUxml.Instantiate();
                    inst.style.alignSelf = Align.Stretch;
                    if (i > 0) inst.style.marginTop = 8;

                    var box = inst.Q(className: "sela-item-logentry") ?? inst;
                    box.style.backgroundColor = isRaka ? SelaFigmaUiRuntime.SageSoft : SelaFigmaUiRuntime.KertasBeras;

                    var spk = inst.Q<Label>("text-0");
                    if (spk != null)
                    {
                        spk.text = (entry.speaker ?? "CATATAN").ToUpperInvariant();
                        spk.style.color = isRaka ? SelaFigmaUiRuntime.SlateAccent : SelaFigmaUiRuntime.Terracotta;
                    }
                    var body = inst.Q<Label>("text-1");
                    if (body != null)
                    {
                        body.text = entry.text ?? "";
                        body.style.whiteSpace = WhiteSpace.Normal;
                    }
                    scrollContent.Add(inst);
                }
            }
        }

        // ==================== 3. SLEEP MENU (08) & WAKE/DIEGETIC TRANSITION (08B) ====================
        void SyncSleep(GameLoopEngine engine, GameState state)
        {
            bool open = SleepMenuController.IsOpen && !PauseMenuController.IsPaused;
            if (!open)
            {
                if (wasSleepOpen)
                {
                    wasSleepOpen = false;
                    lastSleepKey = null;
                    if (sleepContainer != null) sleepContainer.style.display = DisplayStyle.None;
                }
                return;
            }
            wasSleepOpen = true;

            if (sleepContainer == null && sleepUxml != null)
            {
                sleepContainer = SelaFigmaUiRuntime.InstantiateScreen(sleepUxml, panelLayer, stripMockupRoom: false, keepDimOverlay: false);
                var sr = SelaFigmaUiRuntime.GetScreenRoot(sleepContainer);
                if (sr != null) sr.style.backgroundColor = SelaFigmaUiRuntime.BackdropDim;
            }
            if (sleepContainer == null) return;

            sleepContainer.style.display = DisplayStyle.Flex;
            string sleepSig = $"{state.day}|{state.currentHour}|{(int)selectedSleepTarget}|{stateVersionCounter}";
            if (sleepSig != lastSleepKey)
            {
                lastSleepKey = sleepSig;
                BindSleepSheet(sleepContainer, engine, state);
                SelaFigmaUiRuntime.ApplyTextScale(sleepContainer, GameSettings.TextScaleMultiplier);
            }
        }

        void SyncSleepTransition(GameState state)
        {
            float sleepAlpha = SleepMenuController.SleepOverlayAlpha;
            float diegAlpha = SELA.Gameplay.DiegeticActivityController.OverlayAlpha;
            bool isSleep = SleepMenuController.IsSleeping || sleepAlpha > 0.001f;
            bool isDieg = SELA.Gameplay.DiegeticActivityController.IsBusy || diegAlpha > 0.001f;
            float alpha = Mathf.Max(sleepAlpha, diegAlpha);
            bool show = (isSleep || isDieg) && alpha > 0.001f;

            if (!show)
            {
                if (sleepTransitionContainer != null) sleepTransitionContainer.style.display = DisplayStyle.None;
                return;
            }

            if (sleepTransitionContainer == null && sleepTransitionUxml != null)
            {
                sleepTransitionContainer = SelaFigmaUiRuntime.InstantiateScreen(sleepTransitionUxml, sleepTransitionLayer, stripMockupRoom: false, keepDimOverlay: false);
                wakeKickerLabel = sleepTransitionContainer.Q<Label>(className: "wakekicker-vars");
                wakeCaptionLabel = sleepTransitionContainer.Q<Label>(className: "wakecaption-vars");
                var card = sleepTransitionContainer.Q(className: "wakecard-vars");
                if (card != null) SelaFigmaUiRuntime.ApplyGap(card, 10f, isRow: false);
            }
            if (sleepTransitionContainer == null) return;

            sleepTransitionContainer.style.display = DisplayStyle.Flex;
            sleepTransitionContainer.style.opacity = Mathf.Clamp01(alpha);

            if (wakeKickerLabel != null && state != null)
                wakeKickerLabel.text = $"HARI {state.day} · {state.FormattedTime} · {state.session.ToString().ToUpperInvariant()}";

            string caption = isSleep
                ? SleepMenuController.CurrentWakeCaption
                : SELA.Gameplay.DiegeticActivityController.CurrentCaption;
            if (wakeCaptionLabel != null)
            {
                wakeCaptionLabel.style.whiteSpace = WhiteSpace.Normal;
                wakeCaptionLabel.text = string.IsNullOrEmpty(caption) ? "Beristirahat sejenak..." : caption;
            }
        }

        void BindSleepSheet(VisualElement root, GameLoopEngine engine, GameState state)
        {
            var sheet = root.Q(className: "sleepsheet_v2-vars");
            if (sheet == null) return;
            SelaFigmaUiRuntime.ApplyGap(sheet, 18f, isRow: false);

            var badge = sheet.Q<Label>("text-0");
            bool hasInterviewToday = state.HasScheduledInterviewOn(state.day, out CompanyId scheduled) && state.currentHour <= GameState.InterviewHour;
            if (badge != null && badge.parent != null)
            {
                badge.parent.style.display = hasInterviewToday ? DisplayStyle.Flex : DisplayStyle.None;
                if (hasInterviewToday)
                    badge.text = $"Interview {ActivitySystem.GetCompanyName(scheduled)} · 13:00";
            }

            var pNoon = engine.GetSleepPreview(SleepTarget.UntilNoon);
            var pNight = engine.GetSleepPreview(SleepTarget.UntilNight);
            var pMorning = engine.GetSleepPreview(SleepTarget.UntilMorning);

            if (!engine.GetSleepPreview(selectedSleepTarget).IsAvailable)
            {
                if (pNoon.IsAvailable) selectedSleepTarget = SleepTarget.UntilNoon;
                else if (pNight.IsAvailable) selectedSleepTarget = SleepTarget.UntilNight;
                else selectedSleepTarget = SleepTarget.UntilMorning;
            }

            var cNoon = sheet.Q(className: "_12-00-vars");
            var cNight = sheet.Q(className: "_18-00-vars");
            var cMorning = sheet.Q(className: "_08-00-vars-2");
            if (cNoon != null && cNoon.parent != null)
                SelaFigmaUiRuntime.ApplyGap(cNoon.parent, 16f, isRow: true);

            BindSleepCard(cNoon, SleepTarget.UntilNoon, pNoon, $"Siang · Hari {state.day}");
            BindSleepCard(cNight, SleepTarget.UntilNight, pNight, $"Malam · Hari {state.day}");
            BindSleepCard(cMorning, SleepTarget.UntilMorning, pMorning,
                pMorning.OpensFinalDecision ? "Tutup Hari 7 · Keputusan Akhir" : $"Pagi · Hari {pMorning.TargetDay}");

            var cancelBtn = SelaFigmaUiRuntime.FindButtonContaining(sheet, "Batal");
            var confirmBtn = SelaFigmaUiRuntime.FindButtonContaining(sheet, "Istirahat") ?? SelaFigmaUiRuntime.FindButtonContaining(sheet, "Tutup Hari");
            if (cancelBtn != null && cancelBtn.parent != null)
                SelaFigmaUiRuntime.ApplyGap(cancelBtn.parent, 14f, isRow: true);

            if (cancelBtn != null) cancelBtn.text = "Batal";
            SelaFigmaUiRuntime.BindButton(cancelBtn, () => SleepMenuController.Instance?.CloseDialog(), PlayClick);
            if (confirmBtn != null)
            {
                string targetTime = selectedSleepTarget == SleepTarget.UntilNoon ? "12:00"
                    : selectedSleepTarget == SleepTarget.UntilNight ? "18:00"
                    : (pMorning.OpensFinalDecision ? "Keputusan Akhir" : "08:00");
                confirmBtn.text = selectedSleepTarget == SleepTarget.UntilMorning && pMorning.OpensFinalDecision
                    ? "Tutup Hari 7 & Putuskan"
                    : $"Istirahat sampai {targetTime}";
                confirmBtn.SetEnabled(engine.GetSleepPreview(selectedSleepTarget).IsAvailable);
                SelaFigmaUiRuntime.BindButton(confirmBtn, () => SleepMenuController.Instance?.ChooseSleep(selectedSleepTarget), PlayClick);
            }
        }

        void BindSleepCard(VisualElement card, SleepTarget target, SleepPreview p, string subtitle)
        {
            if (card == null) return;
            SelaFigmaUiRuntime.ApplyGap(card, 8f, isRow: false);

            bool selected = selectedSleepTarget == target && p.IsAvailable;
            card.style.opacity = p.IsAvailable ? 1f : 0.45f;
            card.style.borderTopWidth = selected ? 2.5f : 1.5f;
            card.style.borderRightWidth = selected ? 2.5f : 1.5f;
            card.style.borderBottomWidth = selected ? 2.5f : 1.5f;
            card.style.borderLeftWidth = selected ? 2.5f : 1.5f;
            Color bd = selected ? SelaFigmaUiRuntime.FocusBlue : (p.WillMissScheduledInterview ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.PaperBorder);
            card.style.borderTopColor = bd;
            card.style.borderRightColor = bd;
            card.style.borderBottomColor = bd;
            card.style.borderLeftColor = bd;
            card.style.backgroundColor = p.WillMissScheduledInterview
                ? SelaFigmaUiRuntime.RiskSoft
                : (selected ? SelaFigmaUiRuntime.SageSoft : SelaFigmaUiRuntime.CardPaper);

            var stamp = card.Q(className: "sela-craft-inkstamp-risky");
            if (stamp != null) stamp.style.display = p.WillMissScheduledInterview ? DisplayStyle.Flex : DisplayStyle.None;

            // Update subtitle label cleanly
            if (card.childCount >= 3 && card[2] is Label subLbl)
            {
                subLbl.style.whiteSpace = WhiteSpace.Normal;
                subLbl.text = p.IsAvailable ? subtitle : p.UnavailableReason;
            }

            // Update the 2 stat delta chips dynamically (fixes fake hardcoded "LEWAT 13:00" on Card 2!)
            if (card.childCount >= 4)
            {
                var chipsRow = card[3];
                var chipLabels = chipsRow.Query<Label>("text-0").ToList();
                int eDelta = p.EnergyAfter - p.EnergyBefore;
                int pDelta = p.PressureAfter - p.PressureBefore;

                if (chipLabels.Count >= 1)
                {
                    if (p.OpensFinalDecision)
                        chipLabels[0].text = "KEPUTUSAN AKHIR";
                    else if (eDelta == 0)
                        chipLabels[0].text = "TENAGA PENUH";
                    else
                        chipLabels[0].text = eDelta > 0 ? $"+{eDelta} TENAGA" : $"{eDelta} TENAGA";
                }
                if (chipLabels.Count >= 2)
                {
                    if (p.WillMissScheduledInterview)
                        chipLabels[1].text = "LEWAT 13:00";
                    else if (p.OpensFinalDecision)
                        chipLabels[1].text = "HARI TERAKHIR";
                    else if (pDelta == 0)
                        chipLabels[1].text = "TEKANAN TENANG";
                    else
                        chipLabels[1].text = pDelta > 0 ? $"+{pDelta} TEKANAN" : $"{pDelta} TEKANAN";

                    // Recolor second chip from Risky to Sage when NOT missing an interview!
                    var chipBox = chipLabels[1].parent;
                    if (chipBox != null)
                    {
                        bool riskyChip = p.WillMissScheduledInterview || pDelta > 0;
                        chipBox.style.backgroundColor = riskyChip ? SelaFigmaUiRuntime.RiskSoft : SelaFigmaUiRuntime.SageSoft;
                        Color cBd = riskyChip ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.SageGreen;
                        chipBox.style.borderTopColor = cBd;
                        chipBox.style.borderRightColor = cBd;
                        chipBox.style.borderBottomColor = cBd;
                        chipBox.style.borderLeftColor = cBd;
                        chipLabels[1].style.color = riskyChip ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.InkDark;
                    }
                }
            }

            SelaFigmaUiRuntime.BindClick(card, p.IsAvailable ? (System.Action)(() =>
            {
                selectedSleepTarget = target;
                stateVersionCounter++;
            }) : null, PlayClick);
        }

        // ==================== 4. ACTIVE GAMEPLAY PANEL ROUTER ====================
        void SyncActiveGameplayPanel(GameLoopEngine engine, GameState state)
        {
            if (PauseMenuController.IsPaused || SleepMenuController.IsOpen || SleepMenuController.IsSleeping)
            {
                HideNonSleepPanels();
                return;
            }

            if (state.phase == GamePhase.FinalDecision || state.phase == GamePhase.Epilogue)
            {
                HideModalPanelsExcept("Ending");
                endingView?.Sync(engine, state);
                return;
            }
            endingView?.Hide();

            if (state.phase == GamePhase.AwaitingJeda)
            {
                HideModalPanelsExcept("Jeda");
                SyncJeda(engine);
                return;
            }
            if (jedaContainer != null) jedaContainer.style.display = DisplayStyle.None;

            if (debugUi == null || !debugUi.ToolkitIsPanelOpen)
            {
                HideNonSleepPanels();
                return;
            }

            if (debugUi.ToolkitPendingRequest.HasValue)
            {
                HideModalPanelsExcept("ConfirmActivity");
                SyncConfirmActivity(engine, debugUi.ToolkitPendingRequest.Value);
                return;
            }
            if (confirmActivityContainer != null) confirmActivityContainer.style.display = DisplayStyle.None;

            if (debugUi.ToolkitIsDitaOpen)
            {
                HideModalPanelsExcept("Dita");
                SyncDitaDialogue(state);
                return;
            }
            if (ditaContainer != null) ditaContainer.style.display = DisplayStyle.None;

            if (debugUi.ToolkitIsLaptopOpen)
            {
                HideModalPanelsExcept("Devices");
                string sig = $"L|{debugUi.ToolkitLaptopPageIndex}|{(int)debugUi.ToolkitSelectedJobCompany}|{debugUi.ToolkitDialogue != null}|{debugUi.ToolkitDialogue?.Current?.Text}|{debugUi.ToolkitDialogueChoice}|{stateVersionCounter}";
                if (sig != lastPanelKey)
                {
                    lastPanelKey = sig;
                    devicesView?.SyncLaptop(debugUi, engine, state);
                }
                return;
            }

            if (debugUi.ToolkitIsPhoneOpen)
            {
                HideModalPanelsExcept("Devices");
                if (devicesView != null && devicesView.TickPhoneTyping(debugUi))
                    stateVersionCounter++;
                int replyCount = state.phoneChatReplies != null ? state.phoneChatReplies.Count : 0;
                int pv = devicesView != null ? devicesView.PhoneViewVersion : 0;
                bool typing = devicesView != null && devicesView.IsPhoneTyping;
                string sig = $"P|{debugUi.ToolkitPhonePageIndex}|{replyCount}|{pv}|{typing}|{stateVersionCounter}";
                if (sig != lastPanelKey)
                {
                    lastPanelKey = sig;
                    devicesView?.SyncPhone(debugUi, state);
                }
                return;
            }
            devicesView?.Hide();

            string stSig = $"S|{debugUi.ToolkitActiveSection}|{stateVersionCounter}";
            if (stSig != lastPanelKey)
            {
                lastPanelKey = stSig;
                stationsView?.Sync(debugUi.ToolkitActiveSection, debugUi, engine, state);
            }
        }

        void HideNonSleepPanels()
        {
            lastPanelKey = null;
            lastConfirmKey = null;
            stationsView?.Hide();
            devicesView?.Hide();
            endingView?.Hide();
            if (confirmActivityContainer != null) confirmActivityContainer.style.display = DisplayStyle.None;
            if (jedaContainer != null) jedaContainer.style.display = DisplayStyle.None;
            if (ditaContainer != null) ditaContainer.style.display = DisplayStyle.None;
        }

        void HideModalPanelsExcept(string keep)
        {
            if (keep != "Stations") stationsView?.Hide();
            if (keep != "Devices") devicesView?.Hide();
            if (keep != "Ending") endingView?.Hide();
            if (keep != "ConfirmActivity")
            {
                lastConfirmKey = null;
                if (confirmActivityContainer != null) confirmActivityContainer.style.display = DisplayStyle.None;
            }
            if (keep != "Jeda" && jedaContainer != null) jedaContainer.style.display = DisplayStyle.None;
            if (keep != "Dita" && ditaContainer != null) ditaContainer.style.display = DisplayStyle.None;
            if (keep != "Devices" && keep != "Stations") lastPanelKey = null;
        }

        // --- Screen 09: Standalone Activity Confirm Slip ---
        void SyncConfirmActivity(GameLoopEngine engine, ActivityRequest req)
        {
            if (confirmActivityContainer == null && confirmActivityUxml != null)
                confirmActivityContainer = SelaFigmaUiRuntime.InstantiateScreen(confirmActivityUxml, panelLayer, stripMockupRoom: true, keepDimOverlay: true);
            if (confirmActivityContainer == null) return;
            confirmActivityContainer.style.display = DisplayStyle.Flex;

            string cSig = $"{(int)req.Type}|{(int)req.Company}|{stateVersionCounter}";
            if (cSig == lastConfirmKey) return;
            lastConfirmKey = cSig;

            var confirmCard = confirmActivityContainer.Q(className: "activityconfirmslip-vars");
            if (confirmCard == null) return;
            SelaFigmaUiRuntime.ApplyGap(confirmCard, 12f, isRow: false);

            var prev = engine.GetPreview(req);
            var kicker = SelaFigmaUiRuntime.FindLabelContaining(confirmCard, "KONFIRMASI AKTIVITAS");
            if (kicker != null)
                kicker.text = $"KONFIRMASI AKTIVITAS  ·  {(string.IsNullOrEmpty(prev.Location) ? "KAMAR 07" : prev.Location.ToUpperInvariant())}";
            var title = confirmCard.Q<Label>(className: "kirim-lamaran-studio-lajur-vars");
            if (title != null) title.text = prev.Title;

            var chips = confirmCard.Query<Label>("text-0").ToList();
            if (chips.Count >= 3)
            {
                chips[0].text = $"{prev.StartHour:00}:00 → {prev.EndHour:00}:00";
                chips[1].text = $"TENAGA {prev.EnergyBefore} → {prev.EnergyAfter}";
                chips[2].text = $"TEKANAN {prev.PressureBefore} → {prev.PressureAfter}";
            }

            var alertBox = confirmCard.Q(className: "riftalert-vars");
            var alertLbl = alertBox?.Q<Label>();
            string alertMsg = !prev.Availability.IsAvailable ? prev.Availability.Reason
                : prev.WillTriggerRift > 0 ? "Tekanan sangat tinggi — pikiranmu mungkin tak tenang setelah ini."
                : prev.WillTriggerJeda ? "Tekanan penuh — kamu perlu jeda sebentar setelah ini."
                : !string.IsNullOrEmpty(prev.PressureNote) ? prev.PressureNote
                : null;

            if (alertBox != null)
            {
                SelaFigmaUiRuntime.ApplyGap(alertBox, 8f, isRow: true);
                alertBox.style.display = string.IsNullOrEmpty(alertMsg) ? DisplayStyle.None : DisplayStyle.Flex;
                if (alertLbl != null && !string.IsNullOrEmpty(alertMsg)) alertLbl.text = alertMsg;
            }

            var btnCancel = SelaFigmaUiRuntime.FindButtonContaining(confirmCard, "Batal");
            var btnRun = SelaFigmaUiRuntime.FindButtonContaining(confirmCard, "Jalankan") ?? SelaFigmaUiRuntime.FindButtonContaining(confirmCard, "Sambung");
            if (btnCancel != null && btnCancel.parent != null)
                SelaFigmaUiRuntime.ApplyGap(btnCancel.parent, 12f, isRow: true);

            if (btnCancel != null) btnCancel.text = "Batal";
            SelaFigmaUiRuntime.BindButton(btnCancel, () => debugUi.ToolkitBackFromConfirmation(), PlayClick);
            if (btnRun != null)
            {
                btnRun.SetEnabled(prev.Availability.IsAvailable);
                btnRun.text = req.Type == ActivityType.AttendInterview ? "Sambungkan" : "Jalankan";
                SelaFigmaUiRuntime.BindButton(btnRun, () => debugUi.ToolkitStartPendingActivity(), PlayClick);
            }

            SelaFigmaUiRuntime.ApplyTextScale(confirmActivityContainer, GameSettings.TextScaleMultiplier);
        }

        // --- Screen 09B: Standalone Jeda Singkat 6/6 ---
        void SyncJeda(GameLoopEngine engine)
        {
            if (jedaContainer == null && jedaUxml != null)
            {
                jedaContainer = SelaFigmaUiRuntime.InstantiateScreen(jedaUxml, panelLayer, stripMockupRoom: true, keepDimOverlay: true);
                jedaBound = false;
            }
            if (jedaContainer == null) return;
            jedaContainer.style.display = DisplayStyle.Flex;

            if (!jedaBound)
            {
                jedaBound = true;
                var jedaCard = jedaContainer.Q(className: "jedacadangancard-vars");
                if (jedaCard != null)
                {
                    SelaFigmaUiRuntime.ApplyGap(jedaCard, 12f, isRow: false);
                    var btn = jedaCard.Q<Button>();
                    SelaFigmaUiRuntime.BindButton(btn, () => engine.ResolveJeda(), PlayClick);
                }
                SelaFigmaUiRuntime.ApplyTextScale(jedaContainer, GameSettings.TextScaleMultiplier);
            }
        }

        // --- Screen 10: Dialog 3D (Dita Kamar 06) using SELA---Item---DialogueChoice ---
        void SyncDitaDialogue(GameState state)
        {
            if (ditaContainer == null && dialogDitaUxml != null)
                ditaContainer = SelaFigmaUiRuntime.InstantiateScreen(dialogDitaUxml, panelLayer, stripMockupRoom: true, keepDimOverlay: false);
            if (ditaContainer == null) return;

            ditaContainer.style.display = DisplayStyle.Flex;

            var dlg = debugUi.ToolkitDialogue;
            string curText = dlg != null && !dlg.IsComplete ? dlg.Current?.Text : "__DONE__";
            int choice = debugUi.ToolkitDialogueChoice;
            if (curText == lastDialogueText && choice == lastDialogueChoice) return;
            lastDialogueText = curText;
            lastDialogueChoice = choice;

            var card = ditaContainer.Q(className: "dialoguecard_v2-vars");
            if (card == null) return;
            card.style.height = StyleKeyword.Auto;
            card.style.top = StyleKeyword.Auto;
            card.style.bottom = 22;
            SelaFigmaUiRuntime.ApplyGap(card, 8f, isRow: false);
            var ditaScroll = card.Q<ScrollView>();
            if (ditaScroll != null)
            {
                ditaScroll.style.height = StyleKeyword.Auto;
                ditaScroll.style.maxHeight = 250;
            }

            // Sync top-right stat chips honestly (hide 2 JAM / +2 TENAGA / -2 TEKANAN during 0-hour quick corridor chat)
            bool isQuickChat = debugUi.ToolkitIsDitaQuickChat;
            var ditaChips = card.Query<Label>("text-0").ToList();
            if (ditaChips.Count >= 3)
            {
                ditaChips[0].text = isQuickChat ? "0 JAM" : "2 JAM";
                if (ditaChips[1].parent != null)
                {
                    ditaChips[1].parent.style.display = isQuickChat ? DisplayStyle.Flex : DisplayStyle.Flex;
                    ditaChips[1].text = isQuickChat ? "OBROLAN SINGKAT" : "+2 TENAGA";
                }
                if (ditaChips[2].parent != null)
                    ditaChips[2].parent.style.display = isQuickChat ? DisplayStyle.None : DisplayStyle.Flex;
            }

            var batalLbl = SelaFigmaUiRuntime.FindLabelContaining(card, "Batal");
            if (batalLbl != null && batalLbl.parent != null)
                SelaFigmaUiRuntime.BindClick(batalLbl.parent, () => debugUi.ToolkitClosePanel(), PlayClick);

            var speakerLbl = card.Q<Label>(className: "dita-kamar-06-vars-5");
            var bodyLbl = card.Q<Label>(className: "gimana-tawaran-yang-masuk-sudah-kamu-bandingkan-isinya-satu-satu-vars-2");
            var choicesContent = SelaFigmaUiRuntime.FindScrollContent(card);
            if (choicesContent == null) return;
            choicesContent.Clear();

            if (dlg == null || dlg.IsComplete)
            {
                if (speakerLbl != null) speakerLbl.text = "DITA  ·  KAMAR 06";
                if (bodyLbl != null) bodyLbl.text = debugUi.ToolkitDitaPreview.Availability.Reason ?? "Dita sedang istirahat.";
                AddDialogueChoiceRow(choicesContent, "Esc", "Tutup percakapan", true, () => debugUi.ToolkitClosePanel());
                return;
            }

            var node = dlg.Current;
            if (speakerLbl != null) speakerLbl.text = node.Speaker.ToUpperInvariant() + "  ·  KAMAR 06";
            if (bodyLbl != null)
            {
                bodyLbl.style.whiteSpace = WhiteSpace.Normal;
                bodyLbl.text = node.ChoiceCount > 0 ? node.Text : $"\"{node.Text}\"";
            }

            if (node.ChoiceCount == 0)
            {
                AddDialogueChoiceRow(choicesContent, "Enter", "Lanjutkan", true, () => debugUi.ToolkitAdvanceDialogue(-1));
            }
            else
            {
                for (int i = 0; i < node.ChoiceCount; i++)
                {
                    int idx = i;
                    bool isSel = choice == i || (choice < 0 && i == 0);
                    AddDialogueChoiceRow(choicesContent, (i + 1).ToString(), node.ChoiceAt(i).Text, isSel, () => debugUi.ToolkitAdvanceDialogue(idx));
                }
            }

            SelaFigmaUiRuntime.ApplyTextScale(ditaContainer, GameSettings.TextScaleMultiplier);
        }

        void AddDialogueChoiceRow(VisualElement parent, string keyText, string bodyText, bool selected, System.Action onClick)
        {
            VisualElement rowRoot;
            VisualElement card;

            if (dialogueChoiceItemUxml != null)
            {
                rowRoot = dialogueChoiceItemUxml.Instantiate();
                rowRoot.style.alignSelf = Align.Stretch;
                card = rowRoot.Q(className: "sela-item-dialoguechoice") ?? rowRoot;
                SelaFigmaUiRuntime.ApplyGap(card, 12f, isRow: true);
                var kLbl = rowRoot.Q<Label>("text-0");
                var tLbl = rowRoot.Q<Label>("text-1");
                if (kLbl != null) kLbl.text = keyText;
                if (tLbl != null)
                {
                    tLbl.text = bodyText;
                    tLbl.style.whiteSpace = WhiteSpace.Normal;
                }
            }
            else
            {
                card = new VisualElement();
                card.style.paddingLeft = 14; card.style.paddingRight = 14;
                card.style.paddingTop = 10; card.style.paddingBottom = 10;
                card.style.borderTopLeftRadius = 4; card.style.borderTopRightRadius = 4;
                card.style.borderBottomLeftRadius = 4; card.style.borderBottomRightRadius = 4;
                card.style.backgroundColor = SelaFigmaUiRuntime.CardPaper;
                card.Add(new Label($"{keyText}   {bodyText}"));
                rowRoot = card;
            }

            if (parent.childCount > 0) rowRoot.style.marginTop = 8;

            card.style.borderTopWidth = selected ? 2.5f : 1.25f;
            card.style.borderRightWidth = selected ? 2.5f : 1.25f;
            card.style.borderBottomWidth = selected ? 2.5f : 1.25f;
            card.style.borderLeftWidth = selected ? 2.5f : 1.25f;
            Color bd = selected ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
            card.style.borderTopColor = bd;
            card.style.borderRightColor = bd;
            card.style.borderBottomColor = bd;
            card.style.borderLeftColor = bd;

            SelaFigmaUiRuntime.BindClick(card, onClick, PlayClick);
            parent.Add(rowRoot);
        }

        void ApplyLiveCameraFov()
        {
            var cam = Camera.main;
            if (cam != null) cam.fieldOfView = GameSettings.FieldOfView;
        }

        void ShowToast(string msg)
        {
            if (toastLabel == null || string.IsNullOrEmpty(msg)) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastCoroutine(msg));
        }

        IEnumerator ToastCoroutine(string msg)
        {
            toastLabel.text = msg;
            toastLabel.style.display = DisplayStyle.Flex;
            yield return new WaitForSecondsRealtime(2.4f);
            toastLabel.style.display = DisplayStyle.None;
            toastRoutine = null;
        }

        void StartDramaticEndingTransition(OfferChoice choice, EndingType ending, string epilogueTitle)
        {
            if (modalLayer == null) return;
            if (endingTransitionRoutine != null)
            {
                StopCoroutine(endingTransitionRoutine);
                endingTransitionRoutine = null;
            }
            if (endingTransitionOverlay != null)
            {
                endingTransitionOverlay.RemoveFromHierarchy();
                endingTransitionOverlay = null;
            }
            endingTransitionSkipRequested = false;
            endingTransitionRoutine = StartCoroutine(DramaticEndingTransitionCoroutine(choice, ending, epilogueTitle));
        }

        IEnumerator DramaticEndingTransitionCoroutine(OfferChoice choice, EndingType ending, string epilogueTitle)
        {
            bool risky = choice == OfferChoice.AksesPrima || ending == EndingType.KontrakYangMengunci;
            Color bgCol = risky ? new Color(0.055f, 0.045f, 0.052f, 1f) : new Color(0.055f, 0.068f, 0.062f, 1f);
            Color accentCol = choice switch
            {
                OfferChoice.StudioLajur => new Color(0.45f, 0.62f, 0.54f, 1f),
                OfferChoice.KoperasiPijar => new Color(0.48f, 0.60f, 0.50f, 1f),
                OfferChoice.AksesPrima => new Color(0.75f, 0.30f, 0.27f, 1f),
                _ => new Color(0.77f, 0.45f, 0.31f, 1f)
            };

            string beatLine = choice switch
            {
                OfferChoice.StudioLajur => "Tanda tangan selesai. Pintu Kamar 07 terasa sedikit lebih ringan malam ini.",
                OfferChoice.KoperasiPijar => "Email balasan terkirim. Ritme baru dimulai tanpa harus tergesa.",
                OfferChoice.AksesPrima => "Kontrak dikunci. Lampu kamar terasa jauh lebih redup dari kemarin.",
                _ => "Tas sudah terlipat rapi. Tiket bus pagi ada di saku jaket."
            };

            string beatSub = choice switch
            {
                OfferChoice.StudioLajur => "STUDIO LAJUR  ·  LANGKAH YANG DIPILIH DENGAN SADAR",
                OfferChoice.KoperasiPijar => "KOPERASI PIJAR  ·  RUANG AMAN UNTUK TUMBUH PELAN",
                OfferChoice.AksesPrima => "AKSES PRIMA  ·  GAJI BESAR, DENGAN HARGA YANG MENUNGGU",
                _ => "PULANG  ·  JEDA YANG JUJUR SEBELUM MELANGKAH LAGI"
            };

            // Build full-screen cinematic curtain on modalLayer above the Epilogue screen
            var overlay = new VisualElement { name = "EndingDramaticTransition" };
            overlay.style.position = Position.Absolute;
            overlay.style.left = 0; overlay.style.top = 0; overlay.style.right = 0; overlay.style.bottom = 0;
            overlay.style.backgroundColor = bgCol;
            overlay.style.alignItems = Align.Center;
            overlay.style.justifyContent = Justify.Center;
            overlay.style.opacity = 0f;
            overlay.pickingMode = PickingMode.Position;
            overlay.RegisterCallback<ClickEvent>(_ => endingTransitionSkipRequested = true);

            var centerCol = new VisualElement();
            centerCol.style.width = 760;
            centerCol.style.alignItems = Align.Center;
            centerCol.style.justifyContent = Justify.Center;
            centerCol.pickingMode = PickingMode.Ignore;
            overlay.Add(centerCol);

            var topBar = new VisualElement();
            topBar.style.height = 3;
            topBar.style.width = 0;
            topBar.style.backgroundColor = accentCol;
            topBar.style.marginBottom = 26;
            topBar.style.borderTopLeftRadius = 2; topBar.style.borderTopRightRadius = 2;
            topBar.style.borderBottomLeftRadius = 2; topBar.style.borderBottomRightRadius = 2;
            topBar.pickingMode = PickingMode.Ignore;
            centerCol.Add(topBar);

            var kickerLbl = new Label(risky ? "KEPUTUSAN DIKUNCI" : "SELA  ·  MALAM HARI 7");
            kickerLbl.style.fontSize = 12;
            kickerLbl.style.letterSpacing = 3.5f;
            kickerLbl.style.color = accentCol;
            kickerLbl.style.unityFontStyleAndWeight = FontStyle.Bold;
            kickerLbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            kickerLbl.style.marginBottom = 16;
            kickerLbl.style.opacity = 0f;
            kickerLbl.pickingMode = PickingMode.Ignore;
            centerCol.Add(kickerLbl);

            var mainLbl = new Label(beatLine);
            mainLbl.style.fontSize = 24;
            mainLbl.style.color = new Color(0.96f, 0.93f, 0.87f, 1f);
            mainLbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            mainLbl.style.whiteSpace = WhiteSpace.Normal;
            mainLbl.style.marginBottom = 14;
            mainLbl.style.opacity = 0f;
            mainLbl.pickingMode = PickingMode.Ignore;
            centerCol.Add(mainLbl);

            var subLbl = new Label(beatSub);
            subLbl.style.fontSize = 12;
            subLbl.style.letterSpacing = 2.0f;
            subLbl.style.color = new Color(0.73f, 0.69f, 0.61f, 1f);
            subLbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            subLbl.style.whiteSpace = WhiteSpace.Normal;
            subLbl.style.opacity = 0f;
            subLbl.pickingMode = PickingMode.Ignore;
            centerCol.Add(subLbl);

            var bottomBar = new VisualElement();
            bottomBar.style.height = 1;
            bottomBar.style.width = 0;
            bottomBar.style.backgroundColor = new Color(accentCol.r, accentCol.g, accentCol.b, 0.45f);
            bottomBar.style.marginTop = 26;
            bottomBar.pickingMode = PickingMode.Ignore;
            centerCol.Add(bottomBar);

            var hintLbl = new Label("Klik atau tekan [Spasi] untuk lanjut");
            hintLbl.style.position = Position.Absolute;
            hintLbl.style.right = 28;
            hintLbl.style.bottom = 22;
            hintLbl.style.fontSize = 11;
            hintLbl.style.color = new Color(0.66f, 0.63f, 0.56f, 0.72f);
            hintLbl.style.opacity = 0f;
            hintLbl.pickingMode = PickingMode.Ignore;
            overlay.Add(hintLbl);

            endingTransitionOverlay = overlay;
            modalLayer.Add(overlay);
            overlay.BringToFront();

            // Audio cue + gentle BGM ducking for dramatic weight
            AudioSource bgmSrc = GameObject.Find("BGM_Game")?.GetComponent<AudioSource>();
            float originalBgmVol = bgmSrc != null ? bgmSrc.volume : 0.55f;
            if (SFXManager.instance != null && SFXManager.instance.door != null)
                SFXManager.instance.PlaySFX(SFXManager.instance.door);

            bool fast = GameSettings.ReduceMotion;

            // Phase 1: Fade curtain in + duck BGM
            float fadeInDur = fast ? 0.25f : 0.85f;
            float t = 0f;
            while (t < fadeInDur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / fadeInDur));
                overlay.style.opacity = k;
                if (bgmSrc != null) bgmSrc.volume = Mathf.Lerp(originalBgmVol, originalBgmVol * 0.22f, k);
                yield return null;
            }
            overlay.style.opacity = 1f;

            // Phase 2: Reveal decision beat
            float beatRevealDur = fast ? 0.2f : 0.75f;
            t = 0f;
            while (t < beatRevealDur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / beatRevealDur));
                topBar.style.width = Mathf.Lerp(0f, 96f, k);
                bottomBar.style.width = Mathf.Lerp(0f, 180f, k);
                kickerLbl.style.opacity = k;
                mainLbl.style.opacity = k;
                subLbl.style.opacity = k * 0.9f;
                yield return null;
            }
            hintLbl.style.opacity = 0.8f;

            // Hold beat 1 (skippable via click or Space/Enter)
            float hold1 = fast ? 0.55f : 2.15f;
            t = 0f;
            while (t < hold1 && !endingTransitionSkipRequested)
            {
                t += Time.unscaledDeltaTime;
                var kb = Keyboard.current;
                if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                    endingTransitionSkipRequested = true;
                yield return null;
            }

            // Phase 3: Cross-fade text to "HARI 8 · PAGI" + Epilogue Title
            if (!endingTransitionSkipRequested)
            {
                float textFadeDur = fast ? 0.15f : 0.45f;
                t = 0f;
                while (t < textFadeDur)
                {
                    t += Time.unscaledDeltaTime;
                    float k = 1f - Mathf.Clamp01(t / textFadeDur);
                    kickerLbl.style.opacity = k;
                    mainLbl.style.opacity = k;
                    subLbl.style.opacity = k;
                    yield return null;
                }

                kickerLbl.text = "HARI 8  ·  PAGI";
                mainLbl.text = string.IsNullOrWhiteSpace(epilogueTitle) ? "Surat Pagi" : epilogueTitle;
                mainLbl.style.fontSize = 32;
                mainLbl.style.unityFontStyleAndWeight = FontStyle.Bold;
                subLbl.text = risky ? "SURAT PENUTUP KAMAR 07" : "PAGI BARU DI KAMAR 07";

                t = 0f;
                while (t < textFadeDur)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / textFadeDur));
                    kickerLbl.style.opacity = k;
                    mainLbl.style.opacity = k;
                    subLbl.style.opacity = k * 0.85f;
                    topBar.style.width = Mathf.Lerp(96f, 140f, k);
                    yield return null;
                }

                float hold2 = fast ? 0.50f : 1.75f;
                t = 0f;
                while (t < hold2 && !endingTransitionSkipRequested)
                {
                    t += Time.unscaledDeltaTime;
                    var kb = Keyboard.current;
                    if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                        endingTransitionSkipRequested = true;
                    yield return null;
                }
            }

            // Phase 4: Dissolve curtain to reveal Day 8 Epilogue + swell BGM back in
            float fadeOutDur = fast ? 0.25f : 1.05f;
            overlay.pickingMode = PickingMode.Ignore;
            t = 0f;
            while (t < fadeOutDur)
            {
                t += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / fadeOutDur));
                overlay.style.opacity = 1f - k;
                if (bgmSrc != null) bgmSrc.volume = Mathf.Lerp(originalBgmVol * 0.22f, originalBgmVol, k);
                yield return null;
            }

            if (bgmSrc != null) bgmSrc.volume = originalBgmVol;
            overlay.RemoveFromHierarchy();
            if (endingTransitionOverlay == overlay) endingTransitionOverlay = null;
            endingTransitionRoutine = null;
        }

        void StartFadeToBlackAndLoadScene(Action loadSceneAction)
        {
            if (sceneFadeRoutine != null) return;
            if (modalLayer == null)
            {
                loadSceneAction?.Invoke();
                return;
            }
            sceneFadeRoutine = StartCoroutine(FadeToBlackAndLoadSceneCoroutine(loadSceneAction));
        }

        IEnumerator FadeToBlackAndLoadSceneCoroutine(Action loadSceneAction)
        {
            var curtain = new VisualElement { name = "ReflectionFadeToBlack" };
            curtain.style.position = Position.Absolute;
            curtain.style.left = 0; curtain.style.top = 0; curtain.style.right = 0; curtain.style.bottom = 0;
            curtain.style.backgroundColor = Color.black;
            curtain.style.opacity = 0f;
            curtain.pickingMode = PickingMode.Position;
            modalLayer.Add(curtain);
            curtain.BringToFront();

            AudioSource bgmSrc = GameObject.Find("BGM_Game")?.GetComponent<AudioSource>();
            float startVol = bgmSrc != null ? bgmSrc.volume : 0.55f;

            float duration = GameSettings.ReduceMotion ? 0.22f : 0.85f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                curtain.style.opacity = k;
                if (bgmSrc != null) bgmSrc.volume = Mathf.Lerp(startVol, 0f, k);
                yield return null;
            }

            curtain.style.opacity = 1f;
            if (bgmSrc != null) bgmSrc.volume = 0f;
            yield return new WaitForSecondsRealtime(GameSettings.ReduceMotion ? 0.05f : 0.18f);

            sceneFadeRoutine = null;
            loadSceneAction?.Invoke();
        }

        void PlayClick()
        {
            if (uiAudioSource != null && clickClip != null)
                uiAudioSource.PlayOneShot(clickClip, GameSettings.EffectsVolume);
        }

#if UNITY_EDITOR
        public void EditorVerifyOpenPauseLog() { SetPauseLogOpen(true); }
        public void EditorVerifyClosePauseLog() { SetPauseLogOpen(false); }
        public void EditorVerifyOpenSaveModal()
        {
            if (pauseContainer != null) pauseContainer.style.display = DisplayStyle.None;
            saveLoadView?.Open(SelaSaveLoadToolkitView.Mode.Save);
        }
        public void EditorVerifyShowOverwriteConfirm(int slot)
        {
            var saveSys = GameLoopController.Instance?.Engine?.Save ?? new SaveSystem();
            var slots = saveSys.GetManualSlots();
            if (slot >= 1 && slot <= slots.Length)
                saveLoadView?.ShowConfirm(slots[slot - 1], isDelete: false);
        }
        public void EditorVerifyCloseSaveLoad() { saveLoadView?.CloseImmediate(); }
        public void EditorVerifyShowReflection()
        {
            endingView?.SetShowingReflection(true);
            stateVersionCounter++;
        }
        public void EditorVerifyShowRiskModal(bool show)
        {
            endingView?.SetShowingRiskModal(show);
            stateVersionCounter++;
        }
        public void EditorVerifyForceRefresh()
        {
            lastPanelKey = null;
            lastDialogueText = null;
            stateVersionCounter++;
        }
        public void EditorVerifySetHudMode(int mode, float revealSec = 0f)
        {
            hudCalmMode = mode;
            objectiveRevealTimer = revealSec;
        }
        public Button EditorVerifyPauseSaveButton => pauseSaveBtn;
        public Button EditorVerifyPauseLoadButton => pauseLoadBtn;
#endif
    }
}
