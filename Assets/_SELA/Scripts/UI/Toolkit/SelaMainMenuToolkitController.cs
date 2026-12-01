using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using SELA.Core;

namespace SELA.UI.Toolkit
{
    /// <summary>
    /// Native Unity UI Toolkit Main Menu powered directly by the imported Figma UXML screens
    /// (01, 01B, 02, 03, 04) rendered cleanly over the live 3D Kamar 07 camera.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class SelaMainMenuToolkitController : MonoBehaviour
    {
        [Header("Scene & Audio")]
        [SerializeField] string gameplaySceneName = "Kos_Main";
        [SerializeField] AudioMixer mainMixer;
        [SerializeField] AudioSource uiAudioSource;
        [SerializeField] AudioClip clickClip;
        [SerializeField] AudioClip hoverClip; 
        [Range(0f, 0.9f)]
        [SerializeField] float skipAwalClick = 0.45f;

        [Header("Figma UXML Screens")]
        [SerializeField] VisualTreeAsset mainMenuWithSaveUxml;
        [SerializeField] VisualTreeAsset mainMenuNoSaveUxml;
        [SerializeField] VisualTreeAsset loadSaveUxml;
        [SerializeField] VisualTreeAsset confirmSlotUxml;
        [SerializeField] VisualTreeAsset contentNoticeUxml;
        [SerializeField] VisualTreeAsset settingsUxml;
        [SerializeField] VisualTreeAsset creditsUxml;
        [SerializeField] StyleSheet globalStyleSheet;

        UIDocument uiDocument;
        SaveSystem saveSystem;

        VisualElement root;
        VisualElement menuLayer;
        VisualElement modalLayer;
        VisualElement fadeOverlay;
        Label toastLabel;

        VisualElement noticeContainer;
        Label noticeScaleVal;
        Label noticeMotionVal;
        Label noticeAtmoVal;

        SelaSaveLoadToolkitView loadView;
        SelaSettingsCreditsToolkitView settingsCreditsView;

        readonly List<(VisualElement row, System.Action action)> navItems = new List<(VisualElement, System.Action)>();
        int selectedNavIndex;
        bool isTransitioning;
        Coroutine toastRoutine;

        void Awake()
        {
            uiDocument = GetComponent<UIDocument>();
            saveSystem = new SaveSystem();

            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            Time.timeScale = 1f;

            GameSettings.ApplyAudio();
        }

        void OnEnable()
        {
            GameSettings.OnTextScaleChanged += HandleTextScaleChanged;
        }

        void OnDisable()
        {
            GameSettings.OnTextScaleChanged -= HandleTextScaleChanged;
        }

        void Start()
        {
            GameSettings.ApplyMixer(mainMixer);
            BuildRootLayers();
            RebuildMenuScreen();

            if (fadeOverlay != null)
            {
                fadeOverlay.style.opacity = 1f;
                fadeOverlay.pickingMode = PickingMode.Ignore;
                StartCoroutine(FadeOverlay(0f, GameSettings.ReduceMotion ? 0f : 0.3f));
            }
        }

        void BuildRootLayers()
        {
            SelaFigmaUiRuntime.ClearFontCache();
            root = uiDocument.rootVisualElement;
            root.Clear();
            if (globalStyleSheet != null && !root.styleSheets.Contains(globalStyleSheet))
                root.styleSheets.Add(globalStyleSheet);

            menuLayer = new VisualElement { name = "MenuLayer" };
            menuLayer.style.position = Position.Absolute;
            menuLayer.style.left = 0; menuLayer.style.top = 0; menuLayer.style.right = 0; menuLayer.style.bottom = 0;
            root.Add(menuLayer);

            modalLayer = new VisualElement { name = "ModalLayer" };
            modalLayer.style.position = Position.Absolute;
            modalLayer.style.left = 0; modalLayer.style.top = 0; modalLayer.style.right = 0; modalLayer.style.bottom = 0;
            modalLayer.pickingMode = PickingMode.Ignore;
            root.Add(modalLayer);

            toastLabel = new Label();
            toastLabel.AddToClassList("sela-toast-bar");
            toastLabel.style.display = DisplayStyle.None;
            toastLabel.pickingMode = PickingMode.Ignore;
            root.Add(toastLabel);

            fadeOverlay = new VisualElement { name = "FadeOverlay" };
            fadeOverlay.AddToClassList("sela-fade-overlay");
            fadeOverlay.pickingMode = PickingMode.Ignore;
            root.Add(fadeOverlay);

            modalLayer.RegisterCallback<PointerEnterEvent>(evt =>
            {
                if (evt.target is Button) PlayHover();
            }, TrickleDown.TrickleDown);

            loadView = new SelaSaveLoadToolkitView(
                modalLayer,
                loadSaveUxml,
                null,
                confirmSlotUxml,
                saveSystem,
                currentStateProvider: null,
                onLoadSlot: slot =>
                {
                    loadView.CloseImmediate();
                    GameSettings.PendingLoadSlotIndex = slot;
                    StartGameplay(BootLoadMode.LoadManualSlot);
                },
                onSaveSlot: null,
                onDeleteSlot: slot =>
                {
                    ShowToast($"Slot {slot:00} dihapus.");
                    RebuildMenuScreen();
                },
                onClosed: RebuildMenuScreen,
                playClick: PlayClick);

            settingsCreditsView = new SelaSettingsCreditsToolkitView(
                modalLayer,
                settingsUxml,
                creditsUxml,
                mainMixer,
                onClosed: () => { },
                onToast: ShowToast,
                playClick: PlayClick);
        }

        public void RebuildMenuScreen()
        {
            if (menuLayer == null) return;
            menuLayer.Clear();
            navItems.Clear();

            bool hasSave = saveSystem.HasAnyManualSave();
            var asset = hasSave ? mainMenuWithSaveUxml : mainMenuNoSaveUxml;
            if (asset == null) asset = mainMenuWithSaveUxml ?? mainMenuNoSaveUxml;
            if (asset == null) return;

            var inst = SelaFigmaUiRuntime.InstantiateScreen(asset, menuLayer, stripMockupRoom: true, keepDimOverlay: false);
            var screen = SelaFigmaUiRuntime.GetScreenRoot(inst);

            // Space out key hints cleanly at bottom right
            var hints = screen.Q(className: hasSave ? "keyhints-vars" : "keyhints-vars-2");
            if (hints != null) SelaFigmaUiRuntime.ApplyGap(hints, 8f, isRow: true);

            // Find poster card & bind nav rows
            var posterCard = screen.Q(className: hasSave ? "mainmenupostercard-vars" : "mainmenupostercard-vars-2");
            if (posterCard != null && posterCard.childCount >= 2)
            {
                // Header block [0]: S E L A + terracotta bar
                SelaFigmaUiRuntime.ApplyGap(posterCard[0], 10f, isRow: false);
                posterCard[1].style.marginTop = 28;
                SelaFigmaUiRuntime.ApplyGap(posterCard[1], 8f, isRow: false);

                var navList = posterCard[1];
                var topSlot = saveSystem.GetTopManualSlot();
                int saveCount = saveSystem.GetManualSaveCount();

                for (int i = 0; i < navList.childCount; i++)
                {
                    var row = navList[i];
                    var lbl = row.Q<Label>();
                    if (lbl == null) continue;
                    string labelText = lbl.text ?? string.Empty;

                    System.Action act = null;
                    if (labelText == "Lanjutkan")
                    {
                        lbl.style.fontSize = 16;
                        lbl.style.flexGrow = 1;
                        lbl.style.flexShrink = 0;
                        lbl.style.minWidth = 96;
                        lbl.style.whiteSpace = WhiteSpace.NoWrap;
                        var badge = row.Q<Label>("text-0");
                        if (badge != null && topSlot.HasSave)
                        {
                            // Keep badge compact so "Lanjutkan" never gets clipped even at 125%/150% text scale
                            badge.text = $"S{topSlot.SlotIndex:00} · H{topSlot.Day} · {topSlot.FormattedTime}";
                            badge.style.fontSize = 10;
                            badge.style.whiteSpace = WhiteSpace.NoWrap;
                        }
                        act = OnContinueClicked;
                    }
                    else if (labelText == "Muat Simpanan")
                    {
                        lbl.style.whiteSpace = WhiteSpace.NoWrap;
                        var badge = row.Q<Label>("text-0");
                        if (badge != null) badge.text = $"{saveCount} SLOT";
                        act = OnOpenLoadClicked;
                    }
                    else if (labelText == "Mulai Baru") { lbl.style.whiteSpace = WhiteSpace.NoWrap; act = OnNewGameClicked; }
                    else if (labelText == "Pengaturan") { lbl.style.whiteSpace = WhiteSpace.NoWrap; act = () => settingsCreditsView.OpenSettings(); }
                    else if (labelText == "Kredit") { lbl.style.whiteSpace = WhiteSpace.NoWrap; act = () => settingsCreditsView.OpenCredits(); }
                    else if (labelText == "Keluar") { lbl.style.whiteSpace = WhiteSpace.NoWrap; act = OnQuitClicked; }

                    if (act != null)
                    {
                        SelaFigmaUiRuntime.ApplyGap(row, 8f, isRow: true);
                        row.AddToClassList("sela-nav-item");
                        int captureIdx = navItems.Count;
                        row.RegisterCallback<PointerEnterEvent>(_ =>
                        {
                            if (selectedNavIndex != captureIdx) PlayHover();
                            SetSelectedNav(captureIdx);
                        });
                        SelaFigmaUiRuntime.BindClick(row, act, PlayClick);
                        navItems.Add((row, act));
                    }
                }
            }

            selectedNavIndex = 0;
            ApplyNavHighlight();
            SelaFigmaUiRuntime.ApplyTextScale(menuLayer, GameSettings.TextScaleMultiplier);
        }

        void SetSelectedNav(int idx)
        {
            if (navItems.Count == 0) return;
            selectedNavIndex = ((idx % navItems.Count) + navItems.Count) % navItems.Count;
            ApplyNavHighlight();
        }

        void ApplyNavHighlight()
        {
            for (int i = 0; i < navItems.Count; i++)
            {
                var row = navItems[i].row;
                bool active = i == selectedNavIndex;
                row.style.backgroundColor = active ? SelaFigmaUiRuntime.AmberSoft : Color.clear;
                row.style.borderTopWidth = active ? 2 : 0;
                row.style.borderRightWidth = active ? 2 : 0;
                row.style.borderBottomWidth = active ? 2 : 0;
                row.style.borderLeftWidth = active ? 2 : 0;
                row.style.borderTopColor = active ? SelaFigmaUiRuntime.FocusBlue : Color.clear;
                row.style.borderRightColor = active ? SelaFigmaUiRuntime.FocusBlue : Color.clear;
                row.style.borderBottomColor = active ? SelaFigmaUiRuntime.FocusBlue : Color.clear;
                row.style.borderLeftColor = active ? SelaFigmaUiRuntime.FocusBlue : Color.clear;
            }
        }

        void Update()
        {
            if (isTransitioning) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (loadView != null && loadView.HandleEscape()) return;
                if (settingsCreditsView != null && settingsCreditsView.HandleEscape()) return;
                if (IsNoticeOpen())
                {
                    PlayClick();
                    CloseNotice();
                    return;
                }
            }

            if (HasAnyModalOpen()) return;

            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame)
            {
                PlayClick();
                SetSelectedNav(selectedNavIndex + 1);
            }
            else if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame)
            {
                PlayClick();
                SetSelectedNav(selectedNavIndex - 1);
            }
            else if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame)
            {
                if (selectedNavIndex >= 0 && selectedNavIndex < navItems.Count)
                {
                    PlayClick();
                    navItems[selectedNavIndex].action?.Invoke();
                }
            }
        }

        bool HasAnyModalOpen()
        {
            return (loadView != null && loadView.IsOpen) ||
                   (settingsCreditsView != null && settingsCreditsView.IsOpen) ||
                   IsNoticeOpen();
        }

        bool IsNoticeOpen() => noticeContainer != null && noticeContainer.style.display != DisplayStyle.None;

        void OnContinueClicked()
        {
            int topSlot = saveSystem.GetTopManualSlotIndex();
            if (topSlot < 1)
            {
                RebuildMenuScreen();
                ShowToast("Belum ada simpanan manual.");
                return;
            }
            GameSettings.PendingLoadSlotIndex = topSlot;
            StartGameplay(BootLoadMode.LoadManualSlot);
        }

        void OnOpenLoadClicked()
        {
            loadView?.Open(SelaSaveLoadToolkitView.Mode.Load);
        }

        void OnNewGameClicked()
        {
            if (!GameSettings.HasSeenContentNotice && contentNoticeUxml != null)
            {
                OpenContentNotice();
                return;
            }
            StartGameplay(BootLoadMode.NewGame);
        }

        void OpenContentNotice()
        {
            if (noticeContainer == null && contentNoticeUxml != null)
            {
                noticeContainer = SelaFigmaUiRuntime.InstantiateScreen(contentNoticeUxml, modalLayer, stripMockupRoom: true, keepDimOverlay: true);
                var card = noticeContainer.Q(className: "compactcontentnotice-vars");
                if (card != null)
                {
                    card.style.overflow = Overflow.Visible;
                    SelaFigmaUiRuntime.ApplyGap(card, 14f, isRow: false);
                    var scaleTile = card.Q(className: "ukuran-teks-vars");
                    var motionTile = card.Q(className: "gerak-kamera-vars");
                    var atmoTile = card.Q(className: "atmosfer-vars");

                    if (scaleTile != null && scaleTile.parent != null)
                        SelaFigmaUiRuntime.ApplyGap(scaleTile.parent, 12f, isRow: true);

                    noticeScaleVal = scaleTile?.Q<Label>(className: "_100-vars");
                    noticeMotionVal = motionTile?.Q<Label>(className: "normal-vars");
                    noticeAtmoVal = atmoTile?.Q<Label>(className: "normal-vars-2");

                    SelaFigmaUiRuntime.BindClick(scaleTile, () =>
                    {
                        GameSettings.TextScaleIndex = (GameSettings.TextScaleIndex + 1) % 3;
                        RefreshNoticeLabels();
                    }, PlayClick);

                    SelaFigmaUiRuntime.BindClick(motionTile, () =>
                    {
                        GameSettings.ReduceMotion = !GameSettings.ReduceMotion;
                        RefreshNoticeLabels();
                    }, PlayClick);

                    SelaFigmaUiRuntime.BindClick(atmoTile, () =>
                    {
                        GameSettings.LowAtmosphere = !GameSettings.LowAtmosphere;
                        RefreshNoticeLabels();
                    }, PlayClick);

                    var backBtn = SelaFigmaUiRuntime.FindButtonContaining(card, "Kembali");
                    var startBtn = SelaFigmaUiRuntime.FindButtonContaining(card, "Mulai");
                    if (backBtn != null && backBtn.parent != null)
                        SelaFigmaUiRuntime.ApplyGap(backBtn.parent, 12f, isRow: true);

                    SelaFigmaUiRuntime.BindButton(backBtn, CloseNotice, PlayClick);
                    SelaFigmaUiRuntime.BindButton(startBtn, () =>
                    {
                        GameSettings.HasSeenContentNotice = true;
                        GameSettings.Save();
                        CloseNotice();
                        StartGameplay(BootLoadMode.NewGame);
                    }, PlayClick);
                }
            }

            if (noticeContainer != null)
            {
                noticeContainer.style.display = DisplayStyle.Flex;
                RefreshNoticeLabels();
                SelaFigmaUiRuntime.ApplyTextScale(noticeContainer, GameSettings.TextScaleMultiplier);
            }
        }

        void CloseNotice()
        {
            if (noticeContainer != null)
                noticeContainer.style.display = DisplayStyle.None;
        }

        void RefreshNoticeLabels()
        {
            if (noticeScaleVal != null)
                noticeScaleVal.text = $"{Mathf.RoundToInt(GameSettings.TextScaleMultiplier * 100f)}%";
            if (noticeMotionVal != null)
                noticeMotionVal.text = GameSettings.ReduceMotion ? "Kurangi" : "Normal";
            if (noticeAtmoVal != null)
                noticeAtmoVal.text = GameSettings.LowAtmosphere ? "Tenang" : "Normal";
        }

        void OnQuitClicked()
        {
            GameSettings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

#if UNITY_EDITOR
        public void EditorVerifyOpenLoad() { CloseNotice(); settingsCreditsView?.Close(); loadView?.Open(SelaSaveLoadToolkitView.Mode.Load); }
        public void EditorVerifyShowDeleteConfirm()
        {
            CloseNotice();
            settingsCreditsView?.Close();
            loadView?.Open(SelaSaveLoadToolkitView.Mode.Load);
            var top = saveSystem.GetTopManualSlot();
            if (top.HasSave) loadView?.ShowConfirm(top, isDelete: true);
        }
        public void EditorVerifyOpenSettings() { CloseNotice(); loadView?.CloseImmediate(); settingsCreditsView?.OpenSettings(); }
        public void EditorVerifyOpenCredits() { CloseNotice(); loadView?.CloseImmediate(); settingsCreditsView?.OpenCredits(); }
        public void EditorVerifyOpenNotice() { loadView?.CloseImmediate(); settingsCreditsView?.Close(); OpenContentNotice(); }
        public void EditorVerifyCloseAll() { CloseNotice(); loadView?.CloseImmediate(); settingsCreditsView?.Close(); RebuildMenuScreen(); }
#endif

        void HandleTextScaleChanged()
        {
            if (root != null)
                SelaFigmaUiRuntime.ApplyTextScale(root, GameSettings.TextScaleMultiplier);
        }

        void ShowToast(string msg)
        {
            if (toastLabel == null) return;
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

        void PlayClick()
        {
            if (uiAudioSource == null || clickClip == null) return;
            uiAudioSource.pitch = 1f;
            uiAudioSource.volume = GameSettings.EffectsVolume;
            uiAudioSource.clip = clickClip;
            uiAudioSource.time = (skipAwalClick > 0f && skipAwalClick < clickClip.length) ? skipAwalClick : 0f;
            uiAudioSource.Play();
        }

        void PlayHover()
        {
            if (uiAudioSource == null) return;
            AudioClip klip = hoverClip != null ? hoverClip : clickClip;
            if (klip == null) return;

            uiAudioSource.pitch = hoverClip != null ? 1f : 1.25f;
            uiAudioSource.volume = GameSettings.EffectsVolume * (hoverClip != null ? 1f : 0.4f);
            uiAudioSource.clip = klip;
            uiAudioSource.time = (klip == clickClip && skipAwalClick > 0f && skipAwalClick < klip.length) ? skipAwalClick : 0f;
            uiAudioSource.Play();
        }


        void StartGameplay(BootLoadMode mode)
        {
            if (isTransitioning) return;
            if (!Application.CanStreamedLevelBeLoaded(gameplaySceneName))
            {
                ShowToast($"Scene '{gameplaySceneName}' belum ada di Build Settings.");
                return;
            }
            isTransitioning = true;
            GameSettings.PendingBootMode = mode;
            StartCoroutine(TransitionAndLoad());
        }

        IEnumerator TransitionAndLoad()
        {
            if (fadeOverlay != null)
            {
                fadeOverlay.pickingMode = PickingMode.Position;
                yield return FadeOverlay(1f, GameSettings.ReduceMotion ? 0f : 0.3f);
            }
            SceneManager.LoadScene(gameplaySceneName);
        }

        IEnumerator FadeOverlay(float target, float duration)
        {
            if (fadeOverlay == null) yield break;
            if (duration <= 0f)
            {
                fadeOverlay.style.opacity = target;
                yield break;
            }
            float start = fadeOverlay.resolvedStyle.opacity;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.unscaledDeltaTime / duration;
                fadeOverlay.style.opacity = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }
            fadeOverlay.style.opacity = target;
        }
    }
}
