using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;
using SELA.Core;
using SELA.Narrative;

namespace SELA.UI
{
    public class EndingFlowController : MonoBehaviour
    {
        public static EndingFlowController Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.isShowing;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Instance = null;
        }

        [Header("Navigation")]
        [SerializeField] string mainMenuSceneName = "MainMenu";

        Canvas rootCanvas;
        CanvasGroup rootGroup;
        GameObject rootOverlay;

        // Pages
        GameObject decisionPage;
        CanvasGroup decisionControls;
        GameObject riskModal;
        GameObject epiloguePage;
        GameObject reflectionPage;

        // Decision controls
        TMP_Text decisionSubtitle;
        TMP_Text decisionStatusText;
        Button btnOfferLajur;
        Button btnOfferPijar;
        Button btnOfferHome;
        Button btnOfferPrima;
        TMP_Text lblOfferLajur;
        TMP_Text lblOfferPijar;
        TMP_Text lblOfferHome;
        TMP_Text lblOfferPrima;

        TMP_Text noteSectionHeader;
        Button btnNote1;
        Button btnNote2;
        TMP_Text lblNote1;
        TMP_Text lblNote2;
        GameObject riskyWarningBox;
        Button btnConfirmDecision;
        Button btnReviewAgain;

        // Epilogue controls
        TMP_Text epilogueTitle;
        TMP_Text epilogueMeta;
        TMP_Text epilogueBody;

        // Reflection controls
        TMP_Text reflectionSummary;
        TMP_Text reflectionDisclaimerText;
        TMP_Text reflectionSupportText;

        bool isShowing;
        bool showingReflection;
        bool subscribed;
        GamePhase lastShownPhase = GamePhase.FreeRoam;
        GameObject lastFocusedControl;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildUiHierarchy();
            rootOverlay.SetActive(false);
        }

        void OnEnable()
        {
            TrySubscribe();
        }

        void Start()
        {
            GameSettings.OnTextScaleChanged += HandleTextScaleChanged;
            HandleTextScaleChanged();
            TrySubscribe();
        }

        void OnDestroy()
        {
            GameSettings.OnTextScaleChanged -= HandleTextScaleChanged;
            if (subscribed && GameLoopController.Instance != null && GameLoopController.Instance.Engine != null)
                GameLoopController.Instance.Engine.OnStateChanged -= HandleStateChanged;
            if (Instance == this)
                Instance = null;
        }

        void HandleTextScaleChanged()
        {
            if (rootOverlay != null)
                SelaUiTheme.ApplyTextScaleToHierarchy(rootOverlay.transform);
        }

        void Update()
        {
            if (!subscribed)
                TrySubscribe();

            var ctrl = GameLoopController.Instance;
            if (ctrl != null && ctrl.State != null && ctrl.State.phase != lastShownPhase)
                HandleStateChanged(ctrl.State);

            if (!isShowing) return;

            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected != lastFocusedControl)
            {
                lastFocusedControl = selected;
                if (selected != null && selected.TryGetComponent<Selectable>(out var control))
                    SelaUiTheme.RevealControl(control);
            }

            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                if (riskModal != null && riskModal.activeSelf)
                {
                    PlayClick();
                    ShowRiskModal(false);
                }
                else if (lastShownPhase == GamePhase.FinalDecision)
                {
                    OnReviewAgainClicked();
                }
            }
        }

        void TrySubscribe()
        {
            var ctrl = GameLoopController.Instance;
            if (ctrl == null || ctrl.Engine == null) return;
            ctrl.Engine.OnStateChanged -= HandleStateChanged;
            ctrl.Engine.OnStateChanged += HandleStateChanged;
            subscribed = true;
            HandleStateChanged(ctrl.State);
        }

        void HandleStateChanged(GameState state)
        {
            if (state == null) return;

            if (state.phase == GamePhase.FinalDecision)
            {
                bool newlyEntered = !isShowing || lastShownPhase != GamePhase.FinalDecision;
                lastShownPhase = GamePhase.FinalDecision;
                showingReflection = false;
                OpenOverlay(fadeIn: newlyEntered);
                ShowSubPage(decisionPage);
                ShowRiskModal(false);
                RefreshDecisionUi(state);
                EnsurePageFocus(decisionPage);
            }
            else if (state.phase == GamePhase.Epilogue)
            {
                bool newlyEntered = !isShowing || lastShownPhase != GamePhase.Epilogue;
                lastShownPhase = GamePhase.Epilogue;
                if (newlyEntered) showingReflection = false;
                OpenOverlay(fadeIn: newlyEntered);
                ShowSubPage(showingReflection ? reflectionPage : epiloguePage);
                RefreshEpilogueAndReflectionUi(state);
                EnsurePageFocus(showingReflection ? reflectionPage : epiloguePage);
            }
            else if (isShowing)
            {
                lastShownPhase = state.phase;
                CloseOverlay();
            }
        }

        void OpenOverlay(bool fadeIn)
        {
            isShowing = true;
            rootOverlay.SetActive(true);
            PlayerInteractor.Blocked = true;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (fadeIn && rootGroup != null)
            {
                StopAllCoroutines();
                StartCoroutine(FadeCanvasGroup(rootGroup, 0f, 1f, GameSettings.ReduceMotion ? 0.06f : 0.4f));
            }
            else if (rootGroup != null)
            {
                rootGroup.alpha = 1f;
            }
        }

        void CloseOverlay()
        {
            isShowing = false;
            showingReflection = false;
            ShowRiskModal(false);
            if (rootOverlay != null) rootOverlay.SetActive(false);
            SelaUiTheme.FocusControl(null);

            if (!PauseMenuController.IsPaused && !SleepMenuController.IsOpen && !CoreLoopDebugUI.IsPanelOpen)
            {
                PlayerInteractor.Blocked = false;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void ShowSubPage(GameObject activePage)
        {
            if (decisionPage != null) decisionPage.SetActive(activePage == decisionPage);
            if (epiloguePage != null) epiloguePage.SetActive(activePage == epiloguePage);
            if (reflectionPage != null) reflectionPage.SetActive(activePage == reflectionPage);
        }

        void EnsurePageFocus(GameObject page)
        {
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected != null && selected.transform.IsChildOf(page.transform) &&
                selected.TryGetComponent<Selectable>(out var control) && control.IsInteractable()) return;

            SelaUiTheme.FocusControl(null, page.transform);
        }

        void ShowRiskModal(bool open)
        {
            if (riskModal == null || riskModal.activeSelf == open) return;

            decisionControls.interactable = !open;
            decisionControls.blocksRaycasts = !open;
            riskModal.SetActive(open);
            if (open) SelaUiTheme.FocusControl(null, riskModal.transform);
            else SelaUiTheme.FocusControl(btnConfirmDecision, decisionPage.transform);
        }

        IEnumerator FadeCanvasGroup(CanvasGroup cg, float from, float to, float duration)
        {
            if (cg == null) yield break;
            float t = 0f;
            cg.alpha = from;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                cg.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / duration)));
                yield return null;
            }
            cg.alpha = to;
        }

        void RefreshDecisionUi(GameState state)
        {
            if (decisionSubtitle != null)
                decisionSubtitle.text = $"Hari {state.day}  ·  {state.FormattedTime}  ·  Pilih langkahmu dan tulis satu catatan batas.";

            bool hasLajur = state.HasOffer(CompanyId.StudioLajur);
            bool hasPijar = state.HasOffer(CompanyId.KoperasiPijar);
            bool hasPrima = state.HasOffer(CompanyId.AksesPrima);

            StyleChoiceButton(btnOfferLajur, lblOfferLajur,
                hasLajur ? "Studio Lajur — Junior UI Assistant (Rp 4,8 jt · 6 bln)" : "Studio Lajur (Belum ada tawaran)",
                state.offerChoice == OfferChoice.StudioLajur, hasLajur, false);

            StyleChoiceButton(btnOfferPijar, lblOfferPijar,
                hasPijar ? "Koperasi Pijar — Web Support & QA (Rp 4,1 jt · 3 bln)" : "Koperasi Pijar (Belum ada tawaran)",
                state.offerChoice == OfferChoice.KoperasiPijar, hasPijar, false);

            StyleChoiceButton(btnOfferHome, lblOfferHome,
                "Pulang ke Rumah — Tiket Bus Tanggal 8 (Lanjut dari rumah)",
                state.offerChoice == OfferChoice.None, true, false);

            StyleChoiceButton(btnOfferPrima, lblOfferPrima,
                hasPrima ? "Akses Prima — Tawaran Langsung (Berisiko: Tahan Ijazah)" : "Akses Prima (Belum tersedia)",
                state.offerChoice == OfferChoice.AksesPrima, hasPrima, true);

            bool isSafeWork = state.offerChoice == OfferChoice.StudioLajur || state.offerChoice == OfferChoice.KoperasiPijar;
            bool isHome = state.offerChoice == OfferChoice.None;
            bool isRisky = state.offerChoice == OfferChoice.AksesPrima;

            if (riskyWarningBox != null) riskyWarningBox.SetActive(isRisky);

            if (isSafeWork)
            {
                if (noteSectionHeader != null) noteSectionHeader.text = "PILIH SATU CATATAN BATAS KERJA (WAJIB)";
                btnNote1.gameObject.SetActive(true);
                btnNote2.gameObject.SetActive(true);
                StyleNoteButton(btnNote1, lblNote1, "Minta kejelasan lingkup tugas & pendampingan untuk bagian baru", state.decisionNote == DecisionNoteType.WorkMentoringAndScope);
                StyleNoteButton(btnNote2, lblNote2, "Minta persetujuan tertulis bila ada lembur di luar jam kerja", state.decisionNote == DecisionNoteType.WorkOvertimeApproval);
            }
            else if (isHome)
            {
                if (noteSectionHeader != null) noteSectionHeader.text = "PILIH RENCANA SETELAH PULANG (WAJIB)";
                btnNote1.gameObject.SetActive(true);
                btnNote2.gameObject.SetActive(true);
                StyleNoteButton(btnNote1, lblNote1, "Pulang dulu, rapikan ulang bukti proyek E0/E1/E2 dengan tenang", state.decisionNote == DecisionNoteType.HomeOrganizeEvidence);
                StyleNoteButton(btnNote2, lblNote2, "Pulang dulu, atur jadwal melamar pelan-pelan tanpa terburu-buru", state.decisionNote == DecisionNoteType.HomeLimitedSchedule);
            }
            else
            {
                if (noteSectionHeader != null) noteSectionHeader.text = "PERINGATAN SYARAT KONTRAK";
                btnNote1.gameObject.SetActive(false);
                btnNote2.gameObject.SetActive(false);
            }

            bool readyToConfirm = isRisky || state.decisionNote != DecisionNoteType.None;
            if (btnConfirmDecision != null) btnConfirmDecision.interactable = readyToConfirm;

            if (decisionStatusText != null)
            {
                if (GameLoopController.Instance?.Engine.HasSaveFailure == true)
                    decisionStatusText.text = SelaUiTheme.SaveWarningText;
                else if (isRisky)
                    decisionStatusText.text = "Menekan 'Kunci Keputusan' akan membuka konfirmasi risiko Akses Prima.";
                else if (readyToConfirm)
                    decisionStatusText.text = "Pilihan dan catatan batas siap dikunci.";
                else
                    decisionStatusText.text = "Pilih satu catatan di atas terlebih dahulu sebelum mengunci keputusan.";
            }
        }

        void RefreshEpilogueAndReflectionUi(GameState state)
        {
            if (epilogueTitle != null) epilogueTitle.text = NarrativeContent.GetEpilogueTitle(state);
            if (epilogueMeta != null)
                epilogueMeta.text = $"Selesai pada Hari {state.day} ({state.FormattedTime})  ·  Bukti: E0 {(state.hasE0 ? "(Ada)" : "(-)")}  ·  E1 {(state.hasE1 ? "(Ada)" : "(-)")}  ·  E2 {(state.hasE2 ? "(Ada)" : "(-)")}";
            if (epilogueBody != null) epilogueBody.text = NarrativeContent.GetEpilogueBody(state);

            int verifiedCount = (state.GetVerification(CompanyId.StudioLajur).isVerified ? 1 : 0) +
                                (state.GetVerification(CompanyId.KoperasiPijar).isVerified ? 1 : 0) +
                                (state.GetVerification(CompanyId.AksesPrima).isVerified ? 1 : 0);
            int riftCount = (state.IsRiftSolved(1) ? 1 : 0) + (state.IsRiftSolved(2) ? 1 : 0) + (state.IsRiftSolved(3) ? 1 : 0);
            int evidenceCount = (state.hasE0 ? 1 : 0) + (state.hasE1 ? 1 : 0) + (state.hasE2 ? 1 : 0);

            if (reflectionSummary != null)
            {
                reflectionSummary.text =
                    $"• Jalur penutup: {NarrativeContent.GetEpilogueTitle(state)}\n" +
                    $"• Waktu di Kamar 07: {state.day} hari\n" +
                    $"• Bukti kerja yang disusun: {evidenceCount}/3 (E0{(state.hasE1 ? ", E1" : "")}{(state.hasE2 ? ", E2" : "")})\n" +
                    $"• Perusahaan yang diverifikasi: {verifiedCount}/3\n" +
                    $"• Adegan Retakan yang dilalui: {riftCount}/3";
            }

            if (reflectionDisclaimerText != null) reflectionDisclaimerText.text = NarrativeContent.ReflectionDisclaimer;
            if (reflectionSupportText != null) reflectionSupportText.text = NarrativeContent.ReflectionSupport;
        }

        static void StyleChoiceButton(Button btn, TMP_Text lbl, string text, bool selected, bool interactable, bool isRisky)
        {
            if (btn == null || lbl == null) return;
            btn.interactable = interactable;
            lbl.text = selected ? $"●  {text}" : $"○  {text}";
            var img = btn.GetComponent<Image>();
            if (img != null)
            {
                if (!interactable) img.color = new Color32(228, 222, 210, 220);
                else if (selected) img.color = isRisky ? SelaUiTheme.WarningSoft : SelaUiTheme.SageSoft;
                else img.color = SelaUiTheme.PaperCream;
            }
            lbl.color = !interactable ? SelaUiTheme.MutedInk : (isRisky && selected ? SelaUiTheme.WarningBrick : SelaUiTheme.InkDark);
        }

        static void StyleNoteButton(Button btn, TMP_Text lbl, string text, bool selected)
        {
            if (btn == null || lbl == null) return;
            lbl.text = selected ? $"[x]  {text}" : $"[ ]  {text}";
            var img = btn.GetComponent<Image>();
            if (img != null)
                img.color = selected ? SelaUiTheme.SageSoft : SelaUiTheme.PaperCream;
            lbl.color = SelaUiTheme.InkDark;
        }

        // --- Button Callbacks ---

        void SelectOffer(OfferChoice choice)
        {
            PlayClick();
            var engine = GameLoopController.Instance != null ? GameLoopController.Instance.Engine : null;
            if (engine == null) return;
            if (choice == OfferChoice.None) engine.WithdrawOfferChoice();
            else engine.SetOfferChoice(choice);
        }

        void SelectNoteSlot(int slot)
        {
            PlayClick();
            var ctrl = GameLoopController.Instance;
            if (ctrl == null || ctrl.Engine == null || ctrl.State == null) return;

            var choice = ctrl.State.offerChoice;
            if (choice == OfferChoice.StudioLajur || choice == OfferChoice.KoperasiPijar)
                ctrl.Engine.SetDecisionNote(slot == 0 ? DecisionNoteType.WorkMentoringAndScope : DecisionNoteType.WorkOvertimeApproval);
            else if (choice == OfferChoice.None)
                ctrl.Engine.SetDecisionNote(slot == 0 ? DecisionNoteType.HomeOrganizeEvidence : DecisionNoteType.HomeLimitedSchedule);
        }

        void OnConfirmDecisionClicked()
        {
            PlayClick();
            var ctrl = GameLoopController.Instance;
            if (ctrl == null || ctrl.Engine == null || ctrl.State == null) return;

            if (ctrl.State.offerChoice == OfferChoice.AksesPrima)
            {
                ShowRiskModal(true);
                return;
            }
            ctrl.Engine.ConfirmFinalDecision();
        }

        void OnConfirmRiskyModalClicked()
        {
            PlayClick();
            var ctrl = GameLoopController.Instance;
            if (ctrl == null || ctrl.Engine == null) return;
            ShowRiskModal(false);
            ctrl.Engine.SetDecisionNote(DecisionNoteType.RiskyOfferAcknowledged);
            ctrl.Engine.ConfirmFinalDecision();
        }

        void OnReviewAgainClicked()
        {
            PlayClick();
            var ctrl = GameLoopController.Instance;
            if (ctrl != null && ctrl.Engine != null)
                ctrl.Engine.ReturnFromFinalDecision();
        }

        void OnOpenReflectionClicked()
        {
            PlayClick();
            showingReflection = true;
            ShowSubPage(reflectionPage);
            if (GameLoopController.Instance != null && GameLoopController.Instance.State != null)
                RefreshEpilogueAndReflectionUi(GameLoopController.Instance.State);
            EnsurePageFocus(reflectionPage);
            if (rootGroup != null)
            {
                StopAllCoroutines();
                StartCoroutine(FadeCanvasGroup(rootGroup, 0.35f, 1f, GameSettings.ReduceMotion ? 0.05f : 0.25f));
            }
        }

        void OnBackToEpilogueClicked()
        {
            PlayClick();
            showingReflection = false;
            ShowSubPage(epiloguePage);
            EnsurePageFocus(epiloguePage);
        }

        void OnReloadBeforeDecisionClicked()
        {
            PlayClick();
            var ctrl = GameLoopController.Instance;
            if (ctrl != null && ctrl.Engine != null)
                ctrl.Engine.ReviewPreviousDecision();
        }

        void OnRestartNewGameClicked()
        {
            PlayClick();
            var ctrl = GameLoopController.Instance;
            if (ctrl != null && ctrl.Engine != null)
                ctrl.Engine.StartNewGame(true);
        }

        void OnReturnMainMenuClicked()
        {
            PlayClick();
            GameSettings.Save();
            isShowing = false;
            Time.timeScale = 1f;
            PlayerInteractor.Blocked = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
                SceneManager.LoadScene(mainMenuSceneName);
        }

        void PlayClick()
        {
            if (SFXManager.instance != null)
                SFXManager.instance.PlayUIClick();
        }

        // --- Procedural uGUI Construction (Cat Poster Kos) ---

        void BuildUiHierarchy()
        {
            rootCanvas = GetComponent<Canvas>();
            if (rootCanvas == null) rootCanvas = gameObject.AddComponent<Canvas>();
            rootCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rootCanvas.sortingOrder = 40;

            var scaler = GetComponent<CanvasScaler>();
            if (scaler == null) scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            var backdrop = SelaUiTheme.CreatePanel("EndingOverlay", transform, SelaUiTheme.BackdropDark, withGrain: false);
            SelaUiTheme.Stretch(backdrop.rectTransform);
            rootOverlay = backdrop.gameObject;
            rootGroup = rootOverlay.AddComponent<CanvasGroup>();

            BuildDecisionPage(rootOverlay.transform);
            BuildRiskModal(rootOverlay.transform);
            BuildEpiloguePage(rootOverlay.transform);
            BuildReflectionPage(rootOverlay.transform);
        }

        RectTransform CreateCenteredLetterCard(string name, Transform parent, float width, float maxHeight)
        {
            var card = SelaUiTheme.CreatePanel(name, parent, SelaUiTheme.CardPaper, withGrain: true);
            var rt = card.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(width, maxHeight);

            var outline = card.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.18f, 0.23f, 0.20f, 0.35f);
            outline.effectDistance = new Vector2(2f, -2f);

            var topBar = SelaUiTheme.CreatePanel("TopStripe", card.transform, SelaUiTheme.SlateDark, withGrain: false);
            var topLe = topBar.gameObject.AddComponent<LayoutElement>();
            topLe.ignoreLayout = true;
            topBar.rectTransform.anchorMin = new Vector2(0f, 1f);
            topBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            topBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            topBar.rectTransform.anchoredPosition = Vector2.zero;
            topBar.rectTransform.sizeDelta = new Vector2(0f, 8f);

            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(40, 40, 34, 30);
            vlg.spacing = 12f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            return rt;
        }

        Transform CreateScrollBody(Transform parent)
        {
            var scrollGo = SelaUiTheme.CreateUIObject("ScrollArea", parent);
            var scrollLe = scrollGo.AddComponent<LayoutElement>();
            scrollLe.flexibleHeight = 1f;
            scrollLe.minHeight = 200f;

            var sr = scrollGo.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 28f;

            var viewport = SelaUiTheme.CreateUIObject("Viewport", scrollGo.transform);
            SelaUiTheme.Stretch(viewport.GetComponent<RectTransform>());
            viewport.AddComponent<RectMask2D>();
            var vpImg = viewport.AddComponent<Image>();
            vpImg.color = new Color(1f, 1f, 1f, 0.001f);

            var content = SelaUiTheme.CreateUIObject("Content", viewport.transform);
            var cRt = content.GetComponent<RectTransform>();
            cRt.anchorMin = new Vector2(0f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(0.5f, 1f);
            cRt.anchoredPosition = Vector2.zero;
            cRt.sizeDelta = Vector2.zero;

            var vlg = content.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(4, 10, 4, 8);
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var fitter = content.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            sr.viewport = viewport.GetComponent<RectTransform>();
            sr.content = cRt;
            return content.transform;
        }

        void BuildDecisionPage(Transform parent)
        {
            var cardRt = CreateCenteredLetterCard("FinalDecisionCard", parent, 940f, 760f);
            decisionPage = cardRt.gameObject;
            decisionControls = decisionPage.AddComponent<CanvasGroup>();

            SelaUiTheme.CreateText("Tag", cardRt, "KEPUTUSAN AKHIR  ·  KAMAR 07", 14f, SelaUiTheme.Terracotta, FontStyles.Bold);
            SelaUiTheme.CreateText("Title", cardRt, "Tentukan Langkahmu Selanjutnya", 28f, SelaUiTheme.InkDark, FontStyles.Bold);
            decisionSubtitle = SelaUiTheme.CreateText("Subtitle", cardRt, "Pilih langkahmu dan tulis satu catatan batas.", 16f, SelaUiTheme.MutedInk);

            var content = CreateScrollBody(cardRt);

            SelaUiTheme.CreateText("OfferHeader", content, "PILIHAN TAWARAN / PULANG", 14f, SelaUiTheme.SlateAccent, FontStyles.Bold);
            btnOfferLajur = SelaUiTheme.CreateButton("BtnStudioLajur", content, "Studio Lajur", SelaUiTheme.PaperCream, SelaUiTheme.InkDark, 16f, 48f);
            lblOfferLajur = btnOfferLajur.GetComponentInChildren<TMP_Text>(true);
            lblOfferLajur.alignment = TextAlignmentOptions.MidlineLeft;
            btnOfferLajur.onClick.AddListener(() => SelectOffer(OfferChoice.StudioLajur));

            btnOfferPijar = SelaUiTheme.CreateButton("BtnKoperasiPijar", content, "Koperasi Pijar", SelaUiTheme.PaperCream, SelaUiTheme.InkDark, 16f, 48f);
            lblOfferPijar = btnOfferPijar.GetComponentInChildren<TMP_Text>(true);
            lblOfferPijar.alignment = TextAlignmentOptions.MidlineLeft;
            btnOfferPijar.onClick.AddListener(() => SelectOffer(OfferChoice.KoperasiPijar));

            btnOfferHome = SelaUiTheme.CreateButton("BtnPulang", content, "Pulang ke Rumah", SelaUiTheme.PaperCream, SelaUiTheme.InkDark, 16f, 48f);
            lblOfferHome = btnOfferHome.GetComponentInChildren<TMP_Text>(true);
            lblOfferHome.alignment = TextAlignmentOptions.MidlineLeft;
            btnOfferHome.onClick.AddListener(() => SelectOffer(OfferChoice.None));

            btnOfferPrima = SelaUiTheme.CreateButton("BtnAksesPrima", content, "Akses Prima", SelaUiTheme.PaperCream, SelaUiTheme.InkDark, 16f, 48f);
            lblOfferPrima = btnOfferPrima.GetComponentInChildren<TMP_Text>(true);
            lblOfferPrima.alignment = TextAlignmentOptions.MidlineLeft;
            btnOfferPrima.onClick.AddListener(() => SelectOffer(OfferChoice.AksesPrima));

            noteSectionHeader = SelaUiTheme.CreateText("NoteHeader", content, "PILIH SATU CATATAN", 14f, SelaUiTheme.SlateAccent, FontStyles.Bold);

            btnNote1 = SelaUiTheme.CreateButton("BtnNote1", content, "Catatan 1", SelaUiTheme.PaperCream, SelaUiTheme.InkDark, 15f, 46f);
            lblNote1 = btnNote1.GetComponentInChildren<TMP_Text>(true);
            lblNote1.alignment = TextAlignmentOptions.MidlineLeft;
            btnNote1.onClick.AddListener(() => SelectNoteSlot(0));

            btnNote2 = SelaUiTheme.CreateButton("BtnNote2", content, "Catatan 2", SelaUiTheme.PaperCream, SelaUiTheme.InkDark, 15f, 46f);
            lblNote2 = btnNote2.GetComponentInChildren<TMP_Text>(true);
            lblNote2.alignment = TextAlignmentOptions.MidlineLeft;
            btnNote2.onClick.AddListener(() => SelectNoteSlot(1));

            var warnImg = SelaUiTheme.CreatePanel("RiskyWarnBox", content, SelaUiTheme.WarningSoft, withGrain: false);
            riskyWarningBox = warnImg.gameObject;
            var wVlg = riskyWarningBox.AddComponent<VerticalLayoutGroup>();
            wVlg.padding = new RectOffset(16, 16, 12, 12);
            SelaUiTheme.CreateText("WarnText", riskyWarningBox.transform,
                "PERINGATAN: Akses Prima meminta ijazah asli sebagai jaminan dan mengenakan penalti jika mengundurkan diri sebelum 12 bulan.",
                15f, SelaUiTheme.WarningBrick, FontStyles.Bold);
            riskyWarningBox.SetActive(false);

            decisionStatusText = SelaUiTheme.CreateText("StatusText", cardRt, "", 15f, SelaUiTheme.MutedInk);

            var footer = SelaUiTheme.CreateUIObject("FooterButtons", cardRt);
            var footerLe = footer.AddComponent<LayoutElement>();
            footerLe.minHeight = 52f;
            footerLe.preferredHeight = 54f;
            footerLe.flexibleHeight = 0f;
            var hlg = footer.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 14f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            btnReviewAgain = SelaUiTheme.CreateButton("BtnReview", footer.transform, "Tinjau Lagi [Esc]", SelaUiTheme.PaperCream, SelaUiTheme.InkDark, 17f, 52f);
            btnReviewAgain.onClick.AddListener(OnReviewAgainClicked);

            btnConfirmDecision = SelaUiTheme.CreateButton("BtnConfirm", footer.transform, "Kunci Keputusan", SelaUiTheme.SlateAccent, SelaUiTheme.CardPaper, 17f, 52f);
            btnConfirmDecision.onClick.AddListener(OnConfirmDecisionClicked);
        }

        void BuildRiskModal(Transform parent)
        {
            var modalBg = SelaUiTheme.CreatePanel("RiskConfirmModal", parent, new Color(0.04f, 0.05f, 0.05f, 0.85f), withGrain: false);
            SelaUiTheme.Stretch(modalBg.rectTransform);
            riskModal = modalBg.gameObject;

            var card = SelaUiTheme.CreatePanel("RiskModalCard", modalBg.transform, SelaUiTheme.CardPaper, withGrain: true);
            var rt = card.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(680f, 0f);

            var vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(34, 34, 28, 28);
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;

            var fitter = card.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            SelaUiTheme.CreateText("Tag", card.transform, "KONFIRMASI RISIKO KONTRAK", 14f, SelaUiTheme.WarningBrick, FontStyles.Bold);
            SelaUiTheme.CreateText("Title", card.transform, "Yakin Menerima Tawaran Akses Prima?", 24f, SelaUiTheme.InkDark, FontStyles.Bold);
            SelaUiTheme.CreateText("Body", card.transform,
                "Tawaran ini tidak melalui wawancara, mewajibkan penyerahan ijazah asli, tidak mencantumkan gaji pokok tertulis, dan memberlakukan penalti jika mengundurkan diri sebelum 12 bulan.\n\nKamu masih bisa memilih kembali dan mempertimbangkan tawaran lain atau pulang ke rumah.",
                16f, SelaUiTheme.InkDark);

            var row = SelaUiTheme.CreateUIObject("ModalActions", card.transform);
            var hlg = row.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;

            var cancelBtn = SelaUiTheme.CreateButton("CancelRiskBtn", row.transform, "Batal, Tinjau Lagi", SelaUiTheme.PaperCream, SelaUiTheme.InkDark, 16f, 48f);
            cancelBtn.onClick.AddListener(() => { PlayClick(); ShowRiskModal(false); });

            var okBtn = SelaUiTheme.CreateButton("ConfirmRiskBtn", row.transform, "Saya Paham, Kunci", SelaUiTheme.WarningBrick, SelaUiTheme.CardPaper, 16f, 52f);
            okBtn.onClick.AddListener(OnConfirmRiskyModalClicked);

            riskModal.SetActive(false);
        }

        void BuildEpiloguePage(Transform parent)
        {
            var cardRt = CreateCenteredLetterCard("EpilogueCard", parent, 920f, 660f);
            epiloguePage = cardRt.gameObject;

            SelaUiTheme.CreateText("Tag", cardRt, "EPILOG  ·  HARI 8", 14f, SelaUiTheme.Terracotta, FontStyles.Bold);
            epilogueTitle = SelaUiTheme.CreateText("Title", cardRt, "Epilog", 28f, SelaUiTheme.InkDark, FontStyles.Bold);
            epilogueMeta = SelaUiTheme.CreateText("Meta", cardRt, "", 15f, SelaUiTheme.MutedInk);

            var content = CreateScrollBody(cardRt);
            var letterBox = SelaUiTheme.CreatePanel("LetterSurface", content, SelaUiTheme.PaperCream, withGrain: true);
            var lVlg = letterBox.gameObject.AddComponent<VerticalLayoutGroup>();
            lVlg.padding = new RectOffset(28, 28, 24, 24);
            epilogueBody = SelaUiTheme.CreateText("EpilogueBody", letterBox.transform, "", 19f, SelaUiTheme.InkDark);

            var nextBtn = SelaUiTheme.CreateButton("NextToReflectionBtn", cardRt, "Lanjut ke Refleksi & Catatan  >", SelaUiTheme.SlateAccent, SelaUiTheme.CardPaper, 18f, 54f);
            nextBtn.onClick.AddListener(OnOpenReflectionClicked);
        }

        void BuildReflectionPage(Transform parent)
        {
            var cardRt = CreateCenteredLetterCard("ReflectionCard", parent, 920f, 680f);
            reflectionPage = cardRt.gameObject;

            SelaUiTheme.CreateText("Tag", cardRt, "REFLEKSI & BANTUAN  ·  SELA", 14f, SelaUiTheme.SageGreen, FontStyles.Bold);
            SelaUiTheme.CreateText("Title", cardRt, "Ringkasan Perjalananmu", 28f, SelaUiTheme.InkDark, FontStyles.Bold);

            var content = CreateScrollBody(cardRt);

            var sumBox = SelaUiTheme.CreatePanel("SummaryBox", content, SelaUiTheme.PaperCream, withGrain: true);
            var sVlg = sumBox.gameObject.AddComponent<VerticalLayoutGroup>();
            sVlg.padding = new RectOffset(22, 22, 18, 18);
            sVlg.spacing = 6f;
            SelaUiTheme.CreateText("SumTitle", sumBox.transform, "JEJAK 7 HARI DI KAMAR 07", 14f, SelaUiTheme.SlateAccent, FontStyles.Bold);
            reflectionSummary = SelaUiTheme.CreateText("SumBody", sumBox.transform, "", 16f, SelaUiTheme.InkDark);

            var helpBox = SelaUiTheme.CreatePanel("SupportBox", content, SelaUiTheme.SageSoft, withGrain: false);
            var hVlg = helpBox.gameObject.AddComponent<VerticalLayoutGroup>();
            hVlg.padding = new RectOffset(22, 22, 18, 18);
            hVlg.spacing = 8f;
            SelaUiTheme.CreateText("HelpTitle", helpBox.transform, "CATATAN PENUTUP", 14f, SelaUiTheme.InkDark, FontStyles.Bold);
            reflectionDisclaimerText = SelaUiTheme.CreateText("Disclaimer", helpBox.transform, "", 15f, SelaUiTheme.MutedInk);
            reflectionSupportText = SelaUiTheme.CreateText("Support", helpBox.transform, "", 16f, SelaUiTheme.InkDark);

            var footer = SelaUiTheme.CreateUIObject("ReflectionActions", cardRt);
            var footerLe = footer.AddComponent<LayoutElement>();
            footerLe.minHeight = 74f;
            footerLe.preferredHeight = 74f;
            footerLe.flexibleHeight = 0f;
            var hlg = footer.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 12f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var backBtn = SelaUiTheme.CreateButton("BackEpilogueBtn", footer.transform, "< Baca Epilog", SelaUiTheme.PaperCream, SelaUiTheme.InkDark, 15f, 50f);
            backBtn.onClick.AddListener(OnBackToEpilogueClicked);

            var reviewBtn = SelaUiTheme.CreateButton("ReloadLastBtn", footer.transform, "Tinjau Keputusan Terakhir", SelaUiTheme.PaperCream, SelaUiTheme.InkDark, 15f, 50f);
            reviewBtn.GetComponent<LayoutElement>().minWidth = 245f;
            reviewBtn.onClick.AddListener(OnReloadBeforeDecisionClicked);

            var restartBtn = SelaUiTheme.CreateButton("NewGameBtn", footer.transform, "Mulai Baru", SelaUiTheme.Terracotta, SelaUiTheme.CardPaper, 15f, 50f);
            restartBtn.onClick.AddListener(OnRestartNewGameClicked);

            var menuBtn = SelaUiTheme.CreateButton("MainMenuBtn", footer.transform, "Menu Utama", SelaUiTheme.SlateAccent, SelaUiTheme.CardPaper, 15f, 50f);
            menuBtn.onClick.AddListener(OnReturnMainMenuClicked);
        }
    }
}
