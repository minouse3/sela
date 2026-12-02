using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using SELA.Core;
using SELA.Narrative;
using SELA.UI;

public partial class CoreLoopDebugUI : MonoBehaviour
{
    public static bool IsPanelOpen { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        IsPanelOpen = false;
    }

    [SerializeField] bool startPanelOpen = false;

    bool panelOpen;
    string activeSection = "Overview";
    Vector2 scrollPos;
    Vector2 logScroll;

    ActivityRequest? pendingRequest;
    LaptopInteraction laptop;
    PlayerCarry phoneOwner;
    DitaConversationShot ditaShot;
    NPCRoutine ditaRoutine;
    bool ditaPanelActive;
    bool ditaIsQuickChat;
    ActivityPreview ditaPreview;
    enum LaptopPage { Home, Applications, CvBuilder, WorkMessages, Notes }
    enum PhonePage { Home, Inbox, Mother, Dita, Arman, Landlord }
    PhonePage phonePage;
    LaptopPage laptopPage;
    CompanyId interviewCompany;
    DialogueSession dialogue;
    Action finishDialogue;
    int dialogueChoice = -1;
    DialogueLine thought;
    GameState thoughtLogDestination;
    float thoughtTime;
    bool initialThoughtChecked;

    static readonly ActivityRequest DitaRequest = new ActivityRequest(ActivityType.CallDita);
    static readonly string[] GeneralTabs = { "Overview", "EvidenceBoard", "Bathroom", "Bed", "BagAndOffers", "Save" };

    Texture2D paperTex;
    Texture2D borderTex;
    Texture2D cardTex;
    Texture2D btnNormalTex;
    Texture2D btnHoverTex;
    Texture2D btnActiveTex;
    Texture2D noticeTex;
    Texture2D warnTex;

    GUIStyle panelStyle;
    GUIStyle cardStyle;
    GUIStyle noticeStyle;
    GUIStyle warnStyle;
    GUIStyle headerStyle;
    GUIStyle subStyle;
    GUIStyle bodyStyle;
    GUIStyle mutedStyle;
    GUIStyle buttonStyle;
    GUIStyle dialogueChoiceStyle;
    GUIStyle selectedChoiceStyle;
    GUIStyle toggleStyle;

    static readonly Color InkColor = new Color(0.176f, 0.227f, 0.204f, 1f);
    static readonly Color MutedInk = new Color(0.353f, 0.400f, 0.376f, 1f);

    void Start()
    {
        panelOpen = startPanelOpen;
        if (GameLoopController.Instance is GameLoopController loop)
        {
            loop.OnWorldFocusRequested += OpenStation;
            loop.Engine.OnActivityResolved += OnActivityResolved;
            loop.Engine.OnDayStarted += OnDayStarted;
        }
        SyncCursorAndBlock();
    }

    void OnDestroy()
    {
        if (GameLoopController.Instance is GameLoopController loop)
        {
            loop.OnWorldFocusRequested -= OpenStation;
            loop.Engine.OnActivityResolved -= OnActivityResolved;
            loop.Engine.OnDayStarted -= OnDayStarted;
        }
        ReleaseLaptop();
        ReleaseDitaShot();
        DestroyTextures();
        IsPanelOpen = false;
        PlayerInteractor.Blocked = false;
    }

    void DestroyTextures()
    {
        if (paperTex != null) Destroy(paperTex);
        if (borderTex != null) Destroy(borderTex);
        if (cardTex != null) Destroy(cardTex);
        if (btnNormalTex != null) Destroy(btnNormalTex);
        if (btnHoverTex != null) Destroy(btnHoverTex);
        if (btnActiveTex != null) Destroy(btnActiveTex);
        if (noticeTex != null) Destroy(noticeTex);
        if (warnTex != null) Destroy(warnTex);
        DestroyJobPortalTextures();
    }

    void Update()
    {
        if (PauseMenuController.Instance?.IsLogOpen == true)
        {
            ReadPanelNavigation(Keyboard.current, readingLog: true);
            return;
        }
        if (PauseMenuController.IsPaused || SleepMenuController.IsOpen || SleepMenuController.IsSleeping) return;

        var ctrl = GameLoopController.Instance;
        var state = ctrl != null ? ctrl.State : null;
        if (state == null) return;

        bool inDedicatedRift = state.phase == GamePhase.InRift && (ctrl.IsInRiftScene || ctrl.IsLoadingRiftScene);
        bool handledByEndingUi = (state.phase == GamePhase.FinalDecision || state.phase == GamePhase.Epilogue) &&
                                 EndingFlowController.Instance != null;
        if (inDedicatedRift || handledByEndingUi)
        {
            if (panelOpen || IsDedicatedStation)
                ClosePanel();
        }
        else if (state.phase != GamePhase.FreeRoam && (IsDedicatedStation || !panelOpen))
        {
            ReleaseLaptop();
            ReleaseDitaShot();
            ResetPage();
            panelOpen = true;
            SyncCursorAndBlock();
        }
        else if (phoneOwner != null && !phoneOwner.HasPhoneInHand)
        {
            ClosePanel();
        }

        if (!initialThoughtChecked)
        {
            initialThoughtChecked = true;
            if (!ctrl.IsInRiftScene && state.currentHour == GameState.StartHour)
                ShowMorningThoughtForState(state);
        }
        if (CanShowThought) thoughtTime -= Time.unscaledDeltaTime;

        var kb = Keyboard.current;
        if (kb == null) return;
        if (dialogue != null)
        {
            if (!kb.escapeKey.wasPressedThisFrame) ReadDialogueInput(kb);
        }
        else if (panelOpen)
        {
            ReadPanelNavigation(kb);
        }
        else if (state.phase == GamePhase.FreeRoam && laptop == null && !IsDedicatedStation &&
                 !kb.escapeKey.wasPressedThisFrame)
        {
            if (kb.tabKey.wasPressedThisFrame && !PlayerInteractor.Blocked)
                OpenStation("Notes");
        }
    }

    void LateUpdate()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame && !PauseMenuController.IsPaused)
            BackOrClose();
    }

    void BackOrClose()
    {
        if (dialogue != null)
        {
            if (ditaShot != null || ditaPanelActive) ClosePanel();
            else CancelDialogue();
        }
        else if (pendingRequest.HasValue) BackFromConfirmation();
        else if (laptop != null && laptopPage != LaptopPage.Home) SetLaptopPage(LaptopPage.Home);
        else if (phoneOwner != null && phonePage != PhonePage.Home)
            SetPhonePage(phonePage == PhonePage.Inbox ? PhonePage.Home : PhonePage.Inbox);
        else if ((panelOpen || laptop != null) && GameLoopController.Instance?.State.phase == GamePhase.FreeRoam)
            ClosePanel();
    }

    bool CanOpenStation()
    {
        return isActiveAndEnabled && !panelOpen && !PlayerInteractor.Blocked && !PauseMenuController.IsPaused &&
               GameLoopController.Instance?.State.phase == GamePhase.FreeRoam;
    }

    void OpenStation(string station)
    {
        if (!CanOpenStation()) return;
        ResetPage();
        activeSection = station;
        panelOpen = true;
        SyncCursorAndBlock();

        var loop = GameLoopController.Instance;
        if (station == "EvidenceBoard" && loop != null && loop.Engine != null)
        {
            bool newlyInspected = loop.Engine.MarkEvidenceBoardInspected();
            if (newlyInspected && loop.State != null && loop.State.day == 1 && !loop.State.openedLaptopOnce)
                ShowThought(new DialogueLine("Raka", "Formulir kampus kemarin masih bisa dirapikan jadi contoh. Coba buka laptop dulu, lihat lowongan yang buka minggu ini."));
        }
    }

    bool IsDedicatedStation => laptop != null || phoneOwner != null || ditaShot != null || ditaPanelActive;
    bool CanShowThought => thoughtTime > 0 && !panelOpen && !PlayerInteractor.Blocked;

    internal bool OpenPhone(PlayerCarry owner)
    {
        if (owner == null || !owner.HasPhoneInHand || !CanOpenStation()) return false;
        ResetPage();
        phoneOwner = owner;
        panelOpen = true;
        SyncCursorAndBlock();
        return true;
    }

    internal void OpenDita(Transform dita)
    {
        if (!CanOpenStation() || SeatInteraction.Current != null) return;
        var player = FindFirstObjectByType<FirstPersonController>();
        if (!player || !player.TryGetComponent<PlayerInteractor>(out var interactor)) return;

        ditaRoutine = dita.GetComponentInParent<NPCRoutine>();
        if (ditaRoutine != null) ditaRoutine.SetNgobrol(true, player.transform);

        DitaConversationShot.TryBegin(dita, player, interactor.cam, out var shot);

        ResetPage();
        ditaShot = shot;
        ditaPanelActive = true;
        var engine = GameLoopController.Instance.Engine;
        ditaPreview = engine.GetPreview(DitaRequest);
        if (ditaPreview.Availability.IsAvailable)
        {
            ditaIsQuickChat = false;
            StartDialogue(DitaExtendedDialogue.StartConversation(engine.State), () => FinishDita(engine));
        }
        else if (engine.State.ditaCalledToday && engine.State.currentHour < GameState.DitaCutoffHour)
        {
            ditaIsQuickChat = true;
            StartDialogue(DitaExtendedDialogue.StartQuickChat(engine.State), () => ClosePanel());
        }
        else
        {
            ditaIsQuickChat = false;
        }
        panelOpen = true;
        SyncCursorAndBlock();
    }

    void FinishDita(GameLoopEngine engine)
    {
        engine.ExecuteActivity(DitaRequest);
        if (engine.State.phase == GamePhase.FreeRoam) ClosePanel();
        else
        {
            ReleaseDitaShot();
            ResetPage();
        }
    }

    void SetLaptopPage(LaptopPage page)
    {
        laptopPage = page;
        scrollPos = Vector2.zero;
        ResetPanelNavigation();
    }

    void SetPhonePage(PhonePage page)
    {
        phonePage = page;
        scrollPos = Vector2.zero;
        ResetPanelNavigation();

        PhoneContact? contact = page switch
        {
            PhonePage.Mother => PhoneContact.Mother,
            PhonePage.Dita => PhoneContact.Dita,
            PhonePage.Arman => PhoneContact.Arman,
            PhonePage.Landlord => PhoneContact.Landlord,
            _ => null
        };
        if (!contact.HasValue) return;

        var engine = GameLoopController.Instance.Engine;
        bool hadReadOpening = engine.State.readOpeningMotherMessage;
        engine.MarkPhoneThreadRead(contact.Value);
        if (!hadReadOpening && engine.State.readOpeningMotherMessage && engine.State.day == 1 &&
            !engine.State.inspectedEvidenceBoard)
            ShowThought(new DialogueLine("Raka", "Ibu sudah beli tiket pulang. Sebelum buka lowongan, cek dulu kartu proyek di papan."));
    }

    internal bool BeginLaptop(LaptopInteraction source)
    {
        if (panelOpen || laptop != null) return false;
        laptop = source;
        return true;
    }

    internal void ShowLaptop(LaptopInteraction source)
    {
        if (laptop != source) return;
        ResetPage();
        panelOpen = true;
        SyncCursorAndBlock();

        if (SFXManager.instance != null)
            SFXManager.instance.PlaySFX(SFXManager.instance.keyboard);

        var loop = GameLoopController.Instance;
        if (loop != null && loop.Engine != null)
        {
            bool newlyOpened = loop.Engine.MarkLaptopOpened();
            if (newlyOpened && loop.State != null && loop.State.day == 1 && !loop.State.hasE1)
                ShowThought(new DialogueLine("Raka", "Studio Lajur tutup Hari 3 malam. Kalau mau melamar, rapikan E1 dulu. Atau mampir ke Kamar 06, Dita biasanya sudah bangun."));
        }
    }

    internal void OnLaptopClosed(LaptopInteraction source)
    {
        if (laptop != source) return;
        laptop = null;
        ClosePanel();
    }

    void ReleaseLaptop()
    {
        var source = laptop;
        laptop = null;
        if (source != null) source.Close();
    }

    void ReleaseDitaShot()
    {
        if (ditaRoutine != null)
        {
            ditaRoutine.SetNgobrol(false);
            ditaRoutine = null;
        }
        ditaPanelActive = false;
        ditaShot?.Restore();
        ditaShot = null;
    }


    void ClosePanel()
    {
        panelOpen = false;
        ReleaseLaptop();
        ReleaseDitaShot();
        ResetPage();
        SyncCursorAndBlock();
    }

    void ResetPage()
    {
        ResetPanelNavigation();
        activeSection = "Overview";
        phoneOwner = null;
        ditaIsQuickChat = false;
        laptopPage = LaptopPage.Home;
        phonePage = PhonePage.Home;
        pendingRequest = null;
        ClearDialogue();
        scrollPos = Vector2.zero;
    }

    public void ShowNoticeThought(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        ShowThought(new DialogueLine("Raka", text));
    }

    public void ShowAmbientCaption(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        ShowThought(new DialogueLine("", text));
    }

    public void RequestConfirmation(ActivityRequest req)
    {
        if (!CanOpenStation()) return;
        ResetPage();
        pendingRequest = req;
        panelOpen = true;
        SyncCursorAndBlock();
    }

    void BackFromConfirmation()
    {
        pendingRequest = null;
        scrollPos = Vector2.zero;
        if (!IsDedicatedStation && activeSection == "Overview")
            ClosePanel();
    }

    void StartDialogue(DialogueSession session, Action onComplete)
    {
        pendingRequest = null;
        dialogue = session;
        dialogue.RecordTo(GameLoopController.Instance.State.dialogueLog);
        finishDialogue = onComplete;
        dialogueChoice = -1;
        scrollPos = Vector2.zero;
    }

    void CancelDialogue()
    {
        ClearDialogue();
        scrollPos = Vector2.zero;
    }

    void ClearDialogue()
    {
        dialogue = null;
        finishDialogue = null;
        dialogueChoice = -1;
    }

    void AdvanceDialogue(int choice = -1)
    {
        if (!dialogue.Advance(choice)) return;
        dialogueChoice = -1;
        scrollPos = Vector2.zero;
        if (!dialogue.IsComplete) return;
        var onComplete = finishDialogue;
        ClearDialogue();
        onComplete();
    }

    void ReadDialogueInput(Keyboard kb)
    {
        int count = dialogue.Current.ChoiceCount;
        if (count > 0)
        {
            if (kb.digit1Key.wasPressedThisFrame) { AdvanceDialogue(0); return; }
            if (kb.digit2Key.wasPressedThisFrame) { AdvanceDialogue(1); return; }
            if (kb.digit3Key.wasPressedThisFrame) { AdvanceDialogue(2); return; }
            if (kb.downArrowKey.wasPressedThisFrame) dialogueChoice = (dialogueChoice + 1) % count;
            if (kb.upArrowKey.wasPressedThisFrame) dialogueChoice = dialogueChoice <= 0 ? count - 1 : dialogueChoice - 1;
        }

        if (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
            AdvanceDialogue(dialogueChoice);
    }

    void OnDayStarted(int day, GameState state)
    {
        var ctrl = GameLoopController.Instance;
        if (ctrl != null && ctrl.IsInRiftScene) return;
        ShowMorningThoughtForState(state);
    }

    void ShowMorningThoughtForState(GameState state)
    {
        if (state == null) return;
        if (state.HasScheduledInterviewOn(state.day, out CompanyId scheduled))
        {
            string interviewer = scheduled == CompanyId.StudioLajur ? "Nara dari Studio Lajur" : "Bagas dari Koperasi Pijar";
            ShowThought(new DialogueLine("Raka", $"Jam satu siang nanti wawancara dengan {interviewer}. Jangan sampai kelewat."));
            return;
        }

        string text;
        switch (state.day)
        {
            case 1:
                text = !state.readOpeningMotherMessage
                    ? "Kamar tinggal tujuh hari lagi. HP bunyi di meja, sepertinya dari Ibu."
                    : NarrativeContent.MorningThought.Text;
                break;
            case 2: text = "Enam hari lagi. Kalau kemarin belum sempat merapikan E1, hari ini masih cukup waktunya."; break;
            case 3: text = "Hari ketiga. Malam ini batas lamaran Studio Lajur, dan lowongan Koperasi Pijar baru dibuka."; break;
            case 4: text = "Setengah minggu lewat. Ada email baru masuk dari Akses Prima, katanya tanpa wawancara."; break;
            case 5: text = "Tiga hari tersisa. Ibu kirim pesan lagi soal tiket. Malam ini lowongan Koperasi Pijar ditutup."; break;
            case 6: text = "Besok hari terakhir di kamar ini. Saatnya melihat lagi tawaran yang ada di meja, bukan cuma menebak."; break;
            default: text = "Hari ketujuh. Besok pagi bus berangkat. Kapan pun sudah siap, kemas barang dan kirim jawaban ke Ibu."; break;
        }
        ShowThought(new DialogueLine("Raka", text));
    }

    void OnActivityResolved(ActivityRequest request, ActivityExecutionResult result)
    {
        if (!result.Executed) return;
        var state = GameLoopController.Instance != null ? GameLoopController.Instance.State : null;
        if (state == null) return;

        if (request.Type == ActivityType.AttendInterview)
        {
            var app = state.GetApplication(request.Company);
            string who = request.Company == CompanyId.StudioLajur ? "Nara" : "Bagas";
            if (app != null && app.status == ApplicationStatus.Offered)
                ShowThought(new DialogueLine("Raka", $"{who} mengangguk cukup lega di akhir panggilan tadi. Katanya surat penawaran langsung masuk ke Email Kerja."));
            else if (app != null && app.HasUncorrectedExaggeration)
                ShowThought(new DialogueLine("Raka", $"{who} sempat menanyakan klaim di CV yang tidak cocok dengan buktiku. Hasilnya sudah masuk di Email Kerja."));
            else
                ShowThought(new DialogueLine("Raka", $"Panggilan dengan {who} baru saja selesai. Rasanya mereka butuh contoh kerja yang lebih konkret — coba cek Email Kerja."));
            return;
        }

        if (request.Type == ActivityType.PrepareCollegeProject && state.hasE0)
            ShowThought(new DialogueLine("Raka", "Dokumentasi proyek kuliah E0 akhirnya rapi dan sudah terpasang di CV."));
        else if (request.Type == ActivityType.ImproveUiExample && state.hasE1)
            ShowThought(new DialogueLine("Raka", "Contoh sebelum dan sesudah formulirnya sudah rapi. Tinggal lampirkan di CV Builder."));
        else if (request.Type == ActivityType.CompleteTestNotes && state.hasE2)
            ShowThought(new DialogueLine("Raka", "Catatan uji manualnya sudah masuk semua. Paling tidak sekarang ada yang bisa kutunjukkan ke Koperasi Pijar."));
        else if (state.phase == GamePhase.FreeRoam && state.pressure >= 4)
            ShowThought(new DialogueLine("Raka", "Kepalaku mulai terasa penuh. Sebaiknya mandi sebentar, duduk di jendela, atau ketuk kamar Dita dulu sebelum lanjut."));
        else if (state.phase == GamePhase.FreeRoam && state.energy <= 1)
            ShowThought(new DialogueLine("Raka", "Tenagaku tinggal sedikit. Kalau dipaksa kerja terus, pikiran bisa makin sesak."));
    }

    void ShowThought(DialogueLine line)
    {
        thought = line;
        thoughtLogDestination = GameLoopController.Instance.State;
        thoughtTime = 5f;
    }

    void SyncCursorAndBlock()
    {
        IsPanelOpen = panelOpen;
        if (EndingFlowController.IsOpen || GameLoopController.Instance?.IsLoadingRiftScene == true)
            return;

        PlayerInteractor.Blocked = panelOpen;
        Cursor.lockState = panelOpen ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = panelOpen;
    }

    void EnsureStyles()
    {
        if (paperTex == null)
        {
            paperTex = MakeTex(new Color(0.949f, 0.906f, 0.812f, 0.98f));
            borderTex = MakeTex(new Color(0.176f, 0.227f, 0.204f, 1f));
            cardTex = MakeTex(new Color(0.914f, 0.867f, 0.769f, 1f));
            btnNormalTex = MakeTex(new Color(0.980f, 0.953f, 0.890f, 1f));
            btnHoverTex = MakeTex(new Color(0.902f, 0.835f, 0.706f, 1f));
            btnActiveTex = MakeTex(new Color(0.835f, 0.745f, 0.584f, 1f));
            noticeTex = MakeTex(new Color(0.878f, 0.827f, 0.718f, 1f));
            warnTex = MakeTex(new Color(0.937f, 0.808f, 0.753f, 1f));
        }

        if (panelStyle == null)
        {
            Color warnInk = new Color(0.45f, 0.14f, 0.08f, 1f);

            panelStyle = LockTextColor(new GUIStyle(GUI.skin.box)
            {
                normal = { background = paperTex },
                padding = new RectOffset(16, 16, 14, 14)
            }, InkColor);
            cardStyle = LockTextColor(new GUIStyle(GUI.skin.box)
            {
                normal = { background = cardTex },
                padding = new RectOffset(10, 10, 8, 8)
            }, InkColor);
            noticeStyle = LockTextColor(new GUIStyle(GUI.skin.box)
            {
                normal = { background = noticeTex },
                wordWrap = true,
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(10, 10, 6, 6)
            }, InkColor);
            warnStyle = LockTextColor(new GUIStyle(GUI.skin.box)
            {
                normal = { background = warnTex },
                wordWrap = true,
                fontSize = 13,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(10, 10, 6, 6)
            }, warnInk);
            headerStyle = LockTextColor(new GUIStyle(GUI.skin.label)
            {
                richText = true,
                fontSize = 17,
                fontStyle = FontStyle.Bold
            }, InkColor);
            subStyle = LockTextColor(new GUIStyle(GUI.skin.label)
            {
                richText = true,
                fontSize = 14,
                fontStyle = FontStyle.Bold
            }, InkColor);
            bodyStyle = LockTextColor(new GUIStyle(GUI.skin.label)
            {
                richText = true,
                fontSize = 13,
                wordWrap = true
            }, InkColor);
            mutedStyle = LockTextColor(new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                wordWrap = true
            }, MutedInk);
            buttonStyle = LockTextColor(new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                padding = new RectOffset(10, 10, 6, 6),
                normal = { background = btnNormalTex },
                hover = { background = btnHoverTex },
                active = { background = btnActiveTex },
                focused = { background = btnNormalTex },
                onNormal = { background = btnHoverTex },
                onHover = { background = btnHoverTex },
                onActive = { background = btnActiveTex },
                onFocused = { background = btnHoverTex }
            }, InkColor);
            dialogueChoiceStyle = LockTextColor(new GUIStyle(buttonStyle) { wordWrap = true, alignment = TextAnchor.MiddleLeft }, InkColor);
            selectedChoiceStyle = LockTextColor(new GUIStyle(dialogueChoiceStyle), InkColor);
            selectedChoiceStyle.normal.background = btnHoverTex;
            selectedChoiceStyle.focused.background = btnHoverTex;
            toggleStyle = LockTextColor(new GUIStyle(GUI.skin.toggle)
            {
                fontSize = 13,
                wordWrap = true
            }, InkColor);
        }
    }

    static GUIStyle LockTextColor(GUIStyle style, Color color)
    {
        style.normal.textColor = color;
        style.hover.textColor = color;
        style.active.textColor = color;
        style.focused.textColor = color;
        style.onNormal.textColor = color;
        style.onHover.textColor = color;
        style.onActive.textColor = color;
        style.onFocused.textColor = color;
        return style;
    }

    static Texture2D MakeTex(Color c)
    {
        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, c);
        tex.Apply();
        return tex;
    }

    void OnGUI()
    {
        if (GameSettings.UseFigmaToolkitUI) return;
        var pause = PauseMenuController.Instance;
        bool showLog = pause != null && pause.IsLogOpen;
        if (!showLog && (!panelOpen && !CanShowThought || PauseMenuController.IsPaused)) return;
        if (SleepMenuController.IsOpen || SleepMenuController.IsSleeping) return;

        var ctrl = GameLoopController.Instance;
        if (ctrl == null || ctrl.Engine == null || ctrl.State == null) return;

        EnsureStyles();

        float baseScale = Mathf.Min(Screen.width / 1152f, Screen.height / 648f);
        float uiScale = Mathf.Clamp(baseScale * GameSettings.TextScaleMultiplier, 0.75f, 2.8f);
        float vWidth = Screen.width / uiScale;
        float vHeight = Screen.height / uiScale;

        Matrix4x4 prevMatrix = GUI.matrix;
        GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(uiScale, uiScale, 1f));
        int prevHot = GUIUtility.hotControl;
        bool navigating = Event.current.type == EventType.Repaint && (showLog || panelOpen) && dialogue == null;
        if (navigating || IsPanelSubmit(Event.current)) controlsDrawn = 0;
        if (showLog)
        {
            DrawDialogueLog(pause, ctrl.State, vWidth, vHeight);
        }
        else if (!panelOpen)
        {
            DrawThought(vWidth, vHeight);
            if (Event.current.type == EventType.Repaint && ReferenceEquals(thoughtLogDestination, ctrl.State))
            {
                ctrl.State.dialogueLog.Add(new DialogueLogEntry(thought.Speaker, thought.Text));
                thoughtLogDestination = null;
            }
        }
        else if (!DrawFocusedSurface(ctrl.Engine, ctrl.State, vWidth, vHeight))
        {
            DrawGeneralPanel(ctrl.Engine, ctrl.State, vWidth, vHeight);
        }
        
        if (navigating)
        {
            controlCount = controlsDrawn;
            if (controlCount > 0) focusedControl = Mathf.Min(focusedControl, controlCount - 1);
        }

        if (GUIUtility.hotControl != 0 && GUIUtility.hotControl != prevHot)
        {
            if (SFXManager.instance != null)
                SFXManager.instance.PlayUIClick();
        }

        GUI.matrix = prevMatrix;
    }

    void DrawDialogueLog(PauseMenuController pause, GameState state, float width, float height)
    {
        float w = Mathf.Min(width - 48f, 620f);
        float h = Mathf.Min(height - 64f, 450f);
        var panel = new Rect((width - w) * 0.5f, (height - h) * 0.5f, w, h);
        GUI.DrawTexture(new Rect(panel.x - 2f, panel.y - 2f, panel.width + 4f, panel.height + 4f), borderTex);
        GUI.Box(panel, "", panelStyle);
        GUILayout.BeginArea(new Rect(panel.x + 16f, panel.y + 12f, panel.width - 32f, panel.height - 24f));
        GUILayout.BeginHorizontal();
        GUILayout.Label("Log", headerStyle);
        GUILayout.FlexibleSpace();
        bool back = PanelButton("Kembali [Esc]", buttonStyle);
        GUILayout.EndHorizontal();
        GUILayout.Space(8);

        var entries = state.dialogueLog;
        if (entries.Count == 0)
        {
            GUILayout.Label("Belum ada dialog.", mutedStyle);
        }
        else
        {
            logScroll = GUILayout.BeginScrollView(logScroll);
            foreach (var entry in entries)
            {
                GUILayout.BeginVertical(cardStyle);
                GUILayout.Label(entry.speaker, subStyle);
                GUILayout.Label(entry.text, bodyStyle);
                GUILayout.EndVertical();
                GUILayout.Space(4);
            }
            GUILayout.EndScrollView();
        }
        GUILayout.EndArea();
        if (back) pause.CloseLog();
    }

    bool DrawFocusedSurface(GameLoopEngine engine, GameState state, float width, float height)
    {
        if (state.phase != GamePhase.FreeRoam) return false;
        if (laptop != null) DrawLaptopDevice(engine, state, width, height);
        else if (phoneOwner != null) DrawPhoneDevice(state, width, height);
        else if (ditaShot != null || ditaPanelActive) DrawDitaScene(width, height);
        else if (activeSection == "Calendar") DrawCalendarView(state, width, height);
        else if (activeSection == "EvidenceBoard") DrawEvidenceBoardView(engine, state, width, height);
        else if (activeSection == "BagAndOffers") DrawOfferFolderView(engine, state, width, height);
        else if (activeSection == "Notes") DrawNotesSurfaceView(state, width, height);
        else return false;
        return true;
    }

    void DrawGeneralPanel(GameLoopEngine engine, GameState state, float vWidth, float vHeight)
    {
        float w = Mathf.Min(760f, vWidth - 48f);
        float h = Mathf.Min(520f, vHeight - 64f);
        Rect panelRect = new Rect((vWidth - w) * 0.5f, (vHeight - h) * 0.5f, w, h);

        GUI.DrawTexture(new Rect(panelRect.x + 5f, panelRect.y + 5f, panelRect.width, panelRect.height), borderTex);
        GUI.DrawTexture(new Rect(panelRect.x - 2f, panelRect.y - 2f, panelRect.width + 4f, panelRect.height + 4f), borderTex);
        GUI.Box(panelRect, "", panelStyle);

        GUILayout.BeginArea(new Rect(panelRect.x + 18f, panelRect.y + 14f, panelRect.width - 36f, panelRect.height - 28f));

        GUILayout.BeginHorizontal();
        bool notesOpen = state.phase == GamePhase.FreeRoam && activeSection == "Notes";
        GUILayout.Label(notesOpen ? "Catatan" : $"Hari {state.day}  ·  {state.FormattedTime}  ·  {state.session}", headerStyle);
        GUILayout.FlexibleSpace();
        bool canClose = state.phase == GamePhase.FreeRoam || dialogue != null;
        bool closeClicked = canClose && PanelButton(dialogue != null ? "Batal [Esc]" : "Tutup [Esc]", buttonStyle, GUILayout.Width(110));
        GUILayout.EndHorizontal();

        if (!notesOpen && state.phase == GamePhase.FreeRoam) GUILayout.Label(SectionLabel(activeSection), mutedStyle);
        GUILayout.Space(6);

        if (!notesOpen && !string.IsNullOrEmpty(engine.LastStatusMessage))
        {
            GUILayout.Box(engine.LastStatusMessage, noticeStyle);
            GUILayout.Space(6);
        }
        if (engine.HasSaveFailure)
            GUILayout.Box(SelaUiTheme.SaveWarningText, warnStyle);

        scrollPos = GUILayout.BeginScrollView(scrollPos);

        DrawPanelContents(engine, state);
        GUILayout.EndScrollView();
        GUILayout.EndArea();
        if (closeClicked) BackOrClose();
    }

    void DrawPanelContents(GameLoopEngine engine, GameState state)
    {
        switch (state.phase)
        {
            case GamePhase.AwaitingJeda:
                DrawJedaView(engine);
                break;
            case GamePhase.InRift:
                DrawRiftView(engine, state);
                break;
            case GamePhase.FinalDecision:
                DrawFinalDecisionView(engine, state);
                break;
            case GamePhase.Epilogue:
                DrawEpilogueView(engine, state);
                break;
            default:
                if (pendingRequest.HasValue)
                    DrawConfirmationView(engine, state, pendingRequest.Value);
                else if (activeSection == "Notes") DrawNotes(state);
                else DrawFreeRoamControlPanel(engine, state);
                break;
        }
    }

    void DrawDitaScene(float width, float height)
    {
        var line = dialogue?.Current;
        float w = Mathf.Min(width - 40f, 860f);
        float h = Mathf.Min(height * 0.42f, line != null && line.ChoiceCount > 0 ? 248f : 168f);
        var box = new Rect((width - w) * 0.5f, height - h - 14f, w, h);
        GUI.DrawTexture(new Rect(box.x - 2f, box.y - 2f, box.width + 4f, box.height + 4f), borderTex);
        GUI.Box(box, "", panelStyle);
        GUILayout.BeginArea(new Rect(box.x + 16f, box.y + 8f, box.width - 32f, box.height - 16f));
        GUILayout.BeginHorizontal();
        GUILayout.Label(line?.Speaker ?? "Dita", headerStyle);
        GUILayout.FlexibleSpace();
        if (line != null && !ditaPreview.Availability.WillMissScheduledInterview)
            GUILayout.Label($"{ditaPreview.DurationHours} jam jika selesai", mutedStyle, GUILayout.Height(26));
        bool close = PanelButton(line != null ? "Batal [Esc]" : "Tutup [Esc]", buttonStyle);
        GUILayout.EndHorizontal();
        if (line != null && ditaPreview.Availability.WillMissScheduledInterview)
            GUILayout.Label("Jika selesai, interview pukul 13:00 akan terlewat.", warnStyle);

        scrollPos = GUILayout.BeginScrollView(scrollPos);
        int? advance = null;
        if (line == null)
        {
            GUILayout.Label(ditaPreview.Availability.Reason, bodyStyle);
        }
        else
        {
            GUILayout.Label(line.Text, bodyStyle);
            GUILayout.Space(4);
            advance = DrawDialogueOptions(line, "[Enter] Lanjut", "[Enter] Selesai");
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
        if (close) ClosePanel();
        else if (advance.HasValue) AdvanceDialogue(advance.Value);
    }

    void DrawThought(float width, float height)
    {
        float w = Mathf.Min(width - 48f, 540f);
        var text = new GUIContent($"{thought.Speaker}: {thought.Text}");
        float h = noticeStyle.CalcHeight(text, w);
        GUI.Box(new Rect((width - w) * 0.5f, height - 104f - h, w, h), text, noticeStyle);
    }

    void DrawDialogue(GameState state)
    {
        var line = dialogue.Current;
        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label(line.Speaker, subStyle);
        GUILayout.Label(line.Text, bodyStyle);
        GUILayout.EndVertical();
        GUILayout.Space(8);

        int? advance = DrawDialogueOptions(line, "Lanjut [Enter]", "Akhiri panggilan [Enter]");
        var app = state.GetApplication(interviewCompany);
        GUILayout.Space(10);
        GUILayout.Label("Bukti pada lamaran terkirim", subStyle);
        if (app.snapshotHasE1) GUILayout.Label(EvidenceE1, bodyStyle);
        if (app.snapshotHasE2) GUILayout.Label(EvidenceE2, bodyStyle);
        if (!app.snapshotHasE1 && !app.snapshotHasE2) GUILayout.Label("Tidak ada lampiran E1 atau E2.", mutedStyle);
        if (advance.HasValue) AdvanceDialogue(advance.Value);
    }

    int? DrawDialogueOptions(DialogueLine line, string nextLabel, string finishLabel)
    {
        if (line.ChoiceCount == 0)
        {
            bool isLast = dialogue.WillFinishOnAdvance;
            return PanelButton(isLast ? finishLabel : nextLabel, buttonStyle, GUILayout.Height(34)) ? -1 : (int?)null;
        }

        int? choice = null;
        for (int i = 0; i < line.ChoiceCount; i++)
        {
            bool selected = dialogueChoice == i;
            var style = selected ? selectedChoiceStyle : dialogueChoiceStyle;
            string prefix = selected ? $"► [{i + 1}] " : $"[{i + 1}] ";
            if (PanelButton($"{prefix}{line.ChoiceAt(i).Text}", style, GUILayout.MinHeight(36)))
                choice = i;
            GUILayout.Space(4);
        }
        return choice;
    }

    static string SectionLabel(string section)
    {
        switch (section)
        {
            case "Overview": return "Ringkasan";
            case "EvidenceBoard": return "Papan Bukti";
            case "Bathroom": return "Kamar Mandi";
            case "Bed": return "Kasur";
            case "BagAndOffers": return "Map Tawaran";
            case "Save": return "Simpanan";
            default: return section;
        }
    }

    void DrawFreeRoamControlPanel(GameLoopEngine engine, GameState state)
    {
        GUILayout.BeginHorizontal();
        foreach (string tab in GeneralTabs)
        {
            GUI.enabled = activeSection != tab;
            if (PanelButton(SectionLabel(tab), buttonStyle)) activeSection = tab;
            GUI.enabled = true;
        }
        GUILayout.EndHorizontal();
        GUILayout.Space(8);

        if (activeSection == "Overview" || activeSection == "Calendar" || activeSection == "Desk" || activeSection == "WindowChair")
        {
            GUILayout.Label("Portofolio", subStyle);
            DrawActivityButton(engine, new ActivityRequest(ActivityType.ImproveUiExample));
            DrawActivityButton(engine, new ActivityRequest(ActivityType.CompleteTestNotes));

            GUILayout.Space(8);
            GUILayout.Label("Istirahat & Pemulihan", subStyle);
            DrawActivityButton(engine, new ActivityRequest(ActivityType.Rest));
            DrawActivityButton(engine, new ActivityRequest(ActivityType.Shower));
            DrawActivityButton(engine, new ActivityRequest(ActivityType.SitWithoutScreen));
            DrawActivityButton(engine, new ActivityRequest(ActivityType.TidyDesk));

            GUILayout.Space(8);
            GUILayout.Label("Akhir Hari", subStyle);
            DrawActivityButton(engine, new ActivityRequest(ActivityType.FinalPrep));
            DrawSleepSection(engine);
        }
        else if (activeSection == "Bed")
        {
            DrawActivityButton(engine, new ActivityRequest(ActivityType.Rest));
            GUILayout.Space(8);
            DrawSleepSection(engine);
        }
        else if (activeSection == "Bathroom")
        {
            DrawActivityButton(engine, new ActivityRequest(ActivityType.Shower));
        }
        else if (activeSection == "EvidenceBoard")
        {
            GUILayout.Label($"Bukti: E0 {(state.hasE0 ? "✓" : "–")}   ·   E1 {(state.hasE1 ? "✓" : "–")}   ·   E2 {(state.hasE2 ? "✓" : "–")}", bodyStyle);
            DrawActivityButton(engine, new ActivityRequest(ActivityType.ImproveUiExample));
            DrawActivityButton(engine, new ActivityRequest(ActivityType.CompleteTestNotes));
            GUILayout.Space(8);
            DrawCvDraftEditor(engine, state);
        }
        else if (activeSection == "BagAndOffers")
        {
            DrawOfferChoiceSection(engine, state);
            GUILayout.Space(8);
            GUILayout.Label("Keputusan Akhir (mulai Hari 4)", subStyle);
            DrawActivityButton(engine, new ActivityRequest(ActivityType.FinalPrep));
        }
        else if (activeSection == "Save")
        {
            GUILayout.Label($"Autosave: {(engine.Save.HasAutosave() ? "Tersedia" : "Kosong")}", bodyStyle);
            GUILayout.Label($"Awal Hari: {(engine.Save.HasDayStartCheckpoint() ? "Tersedia" : "Kosong")}", bodyStyle);
            GUILayout.Space(6);
            GUILayout.BeginHorizontal();
            if (PanelButton("Muat Autosave", buttonStyle)) engine.LoadAutosave(true);
            if (PanelButton("Ulangi Awal Hari", buttonStyle)) engine.LoadDayStartCheckpoint();
            if (PanelButton("Mulai Baru", buttonStyle)) engine.StartNewGame(true);
            GUILayout.EndHorizontal();
        }
    }

    const string EvidenceE1 = "E1 · Perbandingan label dan pesan kesalahan formulir sebelum dan sesudah diperbaiki.";
    const string EvidenceE2 = "E2 · Catatan untuk kolom kosong, format salah, dan data valid. Kesimpulan terbatas pada tiga kasus itu.";

    void DrawLaptopApp(GameLoopEngine engine, GameState state)
    {
        switch (laptopPage)
        {
            case LaptopPage.Applications:
                DrawJobPortalApp(engine, state);
                break;
            case LaptopPage.CvBuilder:
                DrawCvBuilderApp(engine, state);
                break;
            case LaptopPage.WorkMessages:
                GUILayout.Label("Kotak Masuk", headerStyle);
                GUILayout.Space(6);
                var emails = NarrativeContent.GetWorkEmails(state);
                if (emails.Count == 0)
                {
                    GUILayout.Label("Belum ada email masuk.", mutedStyle);
                }
                else
                {
                    for (int i = 0; i < emails.Count; i++)
                    {
                        var mail = emails[i];
                        GUILayout.BeginVertical(mail.IsWarning ? warnStyle : cardStyle);
                        GUILayout.Label($"{mail.Sender}  ·  {mail.Subject}", subStyle);
                        GUILayout.Space(2);
                        GUILayout.Label(mail.Body, bodyStyle);
                        if (mail.ActionCompany.HasValue)
                        {
                            var app = state.GetApplication(mail.ActionCompany.Value);
                            if (app.status == ApplicationStatus.Scheduled)
                            {
                                GUILayout.Space(4);
                                DrawActivityButton(engine, new ActivityRequest(ActivityType.AttendInterview, app.company));
                            }
                        }
                        GUILayout.EndVertical();
                        GUILayout.Space(6);
                    }
                }
                if (state.HasOffer(CompanyId.StudioLajur) || state.HasOffer(CompanyId.KoperasiPijar) || state.day >= 4)
                    DrawOfferChoiceSection(engine, state);
                break;
            case LaptopPage.Notes:
                DrawNotes(state);
                break;
        }
    }

    void DrawNotes(GameState state)
    {
        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label("Tujuan Saat Ini", subStyle);
        GUILayout.Label(ActivitySystem.GetObjectiveHint(state), bodyStyle);
        GUILayout.EndVertical();
        GUILayout.Space(8);

        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label("Jadwal & Tenggat Minggu Ini", subStyle);
        if (state.HasScheduledInterviewOn(state.day, out CompanyId todayCompany))
            GUILayout.Label($"• Hari ini jam 13:00 — Interview {ActivitySystem.GetCompanyName(todayCompany)}", bodyStyle);
        GUILayout.Label($"• Studio Lajur: Tutup Hari 3, 22:00 ({ApplicationLabel(state.applicationA.status)})", bodyStyle);
        GUILayout.Label($"• Koperasi Pijar: Buka Hari 3 – Tutup Hari 5, 22:00 ({ApplicationLabel(state.applicationB.status)})", bodyStyle);
        GUILayout.Label($"• Sewa Kamar 07 berakhir Hari 7 malam  ·  Tiket bus pulang: Tanggal 8 pagi", mutedStyle);
        GUILayout.EndVertical();
        GUILayout.Space(8);

        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label("Portofolio Bukti", subStyle);
        GUILayout.Label($"• E0 {(state.hasE0 ? "[✓]" : "[  ]")} — Contoh antarmuka proyek kuliah bersama tim.", bodyStyle);
        GUILayout.Label($"• E1 {(state.hasE1 ? "[✓]" : $"[{state.GetEvidenceProgress(EvidenceId.E1)}/{GameState.EvidenceStepsRequired}]")} — {EvidenceE1}", bodyStyle);
        GUILayout.Label($"• E2 {(state.hasE2 ? "[✓]" : $"[{state.GetEvidenceProgress(EvidenceId.E2)}/{GameState.EvidenceStepsRequired}]")} — {EvidenceE2}", bodyStyle);
        GUILayout.EndVertical();
        GUILayout.Space(8);

        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label("Ringkasan Verifikasi Perusahaan", subStyle);
        DrawVerificationSummaryLine(state, CompanyId.StudioLajur);
        DrawVerificationSummaryLine(state, CompanyId.KoperasiPijar);
        DrawVerificationSummaryLine(state, CompanyId.AksesPrima);
        GUILayout.EndVertical();
    }

    void DrawVerificationSummaryLine(GameState state, CompanyId company)
    {
        var ver = state.GetVerification(company);
        string status = ver != null && ver.isVerified
            ? (company == CompanyId.AksesPrima ? "Sudah dicek (Berisiko: tahan ijazah & penalti)" : "Sudah dicek (4 aspek jelas)")
            : "Belum dicek";
        GUILayout.Label($"• {ActivitySystem.GetCompanyName(company)}: {status}", bodyStyle);
    }

    void DrawActivityButton(GameLoopEngine engine, ActivityRequest req)
    {
        var preview = engine.GetPreview(req);
        GUILayout.BeginHorizontal();
        GUI.enabled = preview.Availability.IsAvailable;
        string warn = preview.Availability.WillMissScheduledInterview ? " [LEWAT INTERVIEW]" : "";
        if (preview.WillTriggerRift > 0) warn += $" [RETAKAN {preview.WillTriggerRift}]";
        string title = preview.Title;
        if (PanelButton($"{title} ({preview.DurationHours}j){warn}", buttonStyle, GUILayout.MinWidth(230), GUILayout.ExpandWidth(false), GUILayout.Height(30)))
        {
            pendingRequest = req;
            scrollPos = Vector2.zero;
        }
        GUI.enabled = true;

        GUILayout.Space(8);
        string info = preview.Availability.IsAvailable
            ? $"{preview.StartHour:00}:00 → {preview.EndHour:00}:00  ·  Tenaga {preview.EnergyBefore}→{preview.EnergyAfter}  ·  Tekanan {preview.PressureBefore}→{preview.PressureAfter}"
            : preview.Availability.Reason;
        GUILayout.Label(info, preview.Availability.IsAvailable ? bodyStyle : mutedStyle, GUILayout.ExpandWidth(true));
        GUILayout.EndHorizontal();
    }

    void DrawSleepSection(GameLoopEngine engine)
    {
        GUILayout.Label("Tidur", subStyle);
        DrawSleepOptionButton(engine, SleepTarget.UntilNoon);
        DrawSleepOptionButton(engine, SleepTarget.UntilNight);
        DrawSleepOptionButton(engine, SleepTarget.UntilMorning);
    }

    void DrawSleepOptionButton(GameLoopEngine engine, SleepTarget target)
    {
        var p = engine.GetSleepPreview(target);
        GUILayout.BeginHorizontal();
        GUI.enabled = p.IsAvailable;
        string warn = p.WillMissScheduledInterview ? " [LEWAT INTERVIEW]" : "";
        if (PanelButton($"{p.Label}{warn}", buttonStyle, GUILayout.Width(285)))
            engine.SleepUntil(target);
        GUI.enabled = true;

        string info = p.IsAvailable
            ? (p.OpensFinalDecision
                ? "Buka Keputusan Akhir"
                : $"Tenaga {p.EnergyBefore}→{p.EnergyAfter}  ·  Tekanan {p.PressureBefore}→{p.PressureAfter}")
            : p.UnavailableReason;
        GUILayout.Label(info, p.IsAvailable ? bodyStyle : mutedStyle);
        GUILayout.EndHorizontal();
    }

    void DrawCvDraftEditor(GameLoopEngine engine, GameState state)
    {
        GUILayout.Label("Draf CV (tanpa menghabiskan waktu)", subStyle);
        var d = state.cvDraft;
        bool c1Exag = PanelToggle(d.claim1 == ClaimChoice.Exaggerated, "Klaim 1 berlebihan: pernah pimpin sistem produksi", toggleStyle);
        bool c2Exag = PanelToggle(d.claim2 == ClaimChoice.Exaggerated, "Klaim 2 berlebihan: proyek bebas bug sepenuhnya", toggleStyle);

        GUI.enabled = state.hasE1;
        bool attE1 = PanelToggle(d.attachE1, "Lampirkan Bukti E1 (contoh antarmuka)", toggleStyle);
        GUI.enabled = state.hasE2;
        bool attE2 = PanelToggle(d.attachE2, "Lampirkan Bukti E2 (catatan pengujian)", toggleStyle);
        GUI.enabled = true;

        ClaimChoice nextC1 = c1Exag ? ClaimChoice.Exaggerated : ClaimChoice.Honest;
        ClaimChoice nextC2 = c2Exag ? ClaimChoice.Exaggerated : ClaimChoice.Honest;
        if (nextC1 != d.claim1 || nextC2 != d.claim2 || attE1 != d.attachE1 || attE2 != d.attachE2)
            engine.UpdateCvDraft(nextC1, nextC2, attE1, attE2);
    }

    void DrawCompanyBlock(GameLoopEngine engine, GameState state, CompanyId company)
    {
        var ver = state.GetVerification(company);
        var app = state.GetApplication(company);
        string status = app != null ? ApplicationLabel(app.status) : (state.day >= 4 ? "Tawaran langsung" : "Masuk Hari 4");
        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label($"{ActivitySystem.GetCompanyName(company)}  ·  {status}  ·  Cek: {(ver.isVerified ? "Sudah" : "Belum")}", subStyle);
        DrawActivityButton(engine, new ActivityRequest(ActivityType.VerifyCompany, company));
        if (app != null)
        {
            DrawActivityButton(engine, new ActivityRequest(ActivityType.SubmitApplication, company));
        }
        GUILayout.EndVertical();
        GUILayout.Space(4);
    }

    static string ApplicationLabel(ApplicationStatus status)
    {
        switch (status)
        {
            case ApplicationStatus.Scheduled: return "Interview terjadwal";
            case ApplicationStatus.Rejected: return "Tidak dilanjutkan";
            case ApplicationStatus.Offered: return "Ada tawaran";
            default: return "Belum dikirim";
        }
    }

    void DrawOfferChoiceSection(GameLoopEngine engine, GameState state)
    {
        GUILayout.Label($"Pilihan sementara: {state.offerChoice}", subStyle);
        GUILayout.BeginHorizontal();
        if (PanelButton("Pulang", buttonStyle)) engine.WithdrawOfferChoice();
        GUI.enabled = state.HasOffer(CompanyId.StudioLajur);
        if (PanelButton("Studio Lajur", buttonStyle)) engine.SetOfferChoice(OfferChoice.StudioLajur);
        GUI.enabled = state.HasOffer(CompanyId.KoperasiPijar);
        if (PanelButton("Koperasi Pijar", buttonStyle)) engine.SetOfferChoice(OfferChoice.KoperasiPijar);
        GUI.enabled = state.HasOffer(CompanyId.AksesPrima);
        if (PanelButton("Akses Prima (Berisiko)", buttonStyle)) engine.SetOfferChoice(OfferChoice.AksesPrima);
        GUI.enabled = true;
        GUILayout.EndHorizontal();
    }

    void DrawConfirmationView(GameLoopEngine engine, GameState state, ActivityRequest req)
    {
        var preview = engine.GetPreview(req);
        string title = preview.Title;
        GUILayout.Label($"{title} ({preview.DurationHours} jam)", headerStyle);
        GUILayout.Label($"{preview.Location}  ·  {preview.StartHour:00}:00 → {preview.EndHour:00}:00 ({preview.NextSession})", mutedStyle);
        GUILayout.Label($"Tenaga {preview.EnergyBefore} → {preview.EnergyAfter}   ·   Tekanan {preview.PressureBefore} → {preview.PressureAfter}", bodyStyle);

        if (!string.IsNullOrEmpty(preview.PressureNote))
            GUILayout.Box(preview.PressureNote, warnStyle);

        if (preview.WillTriggerRift > 0)
            GUILayout.Box($"Tekanan naik ke batas Retakan {preview.WillTriggerRift}.", warnStyle);
        else if (preview.WillTriggerJeda)
            GUILayout.Box("Tekanan mencapai puncak — perlu ambil Jeda.", warnStyle);

        if (preview.Availability.WillMissScheduledInterview)
            GUILayout.Box($"Melewati interview {ActivitySystem.GetCompanyName(preview.Availability.MissedInterviewCompany)} jam 13:00 (lamaran gugur, +1 Tekanan).", warnStyle);

        if (!preview.Availability.IsAvailable)
            GUILayout.Box(preview.Availability.Reason, warnStyle);

        GUILayout.Space(8);
        GUILayout.BeginHorizontal();
        GUI.enabled = preview.Availability.IsAvailable;
        string confirm = req.Type == ActivityType.AttendInterview ? "Sambungkan" : "Jalankan";
        if (PanelButton(confirm, buttonStyle, GUILayout.Height(32)))
            StartActivity(engine, state, req);
        GUI.enabled = true;
        if (PanelButton("Batal", buttonStyle, GUILayout.Height(32)))
            BackFromConfirmation();
        GUILayout.EndHorizontal();
    }

    void StartActivity(GameLoopEngine engine, GameState state, ActivityRequest request)
    {
        pendingRequest = null;
        switch (request.Type)
        {
            case ActivityType.AttendInterview:
                interviewCompany = request.Company;
                var interview = NarrativeContent.StartInterview(state.GetApplication(request.Company));
                StartDialogue(interview.Session, () =>
                {
                    if (interview.TryGetAnswers(out var answers))
                        engine.ExecuteActivity(request, answers);
                });
                break;
            default:
                engine.ExecuteActivity(request);
                break;
        }
    }

    void DrawJedaView(GameLoopEngine engine)
    {
        GUILayout.Label("Tarik napas dulu.", headerStyle);
        GUILayout.Label("Tekanan memuncak. Ambil jeda sebentar (Tekanan turun ke 4, waktu tidak maju).", bodyStyle);
        GUILayout.Space(8);
        if (PanelButton("Duduk sebentar", buttonStyle, GUILayout.Height(34)))
            engine.ResolveJeda();
    }

    void DrawRiftView(GameLoopEngine engine, GameState state)
    {
        string riftTitle = state.activeRiftIndex == 1 ? "Retakan 1: Meja yang Menjauh"
            : state.activeRiftIndex == 2 ? "Retakan 2: Pintu 07"
            : "Retakan 3: Kursi Kosong";

        GUILayout.Label(riftTitle, headerStyle);
        GUILayout.Label("Kamar terasa menjauh. Pegang benda jangkar untuk tenang lagi (Tekanan turun ke 3).", bodyStyle);
        GUILayout.Space(8);
        var ctrl = GameLoopController.Instance;
        string riftScene = GameLoopController.GetRiftSceneName(state.activeRiftIndex);
        if (ctrl != null && !ctrl.IsInRiftScene && !string.IsNullOrEmpty(riftScene) && Application.CanStreamedLevelBeLoaded(riftScene))
        {
            if (PanelButton("Masuk ke Ruang Retakan", buttonStyle, GUILayout.Height(34)))
                ctrl.TryLaunchRiftScene(state.activeRiftIndex);
        }
        if (PanelButton("Selesaikan Retakan", buttonStyle, GUILayout.Height(34)))
            engine.ResolveRift(skippedViaHelp: false);
        if (PanelButton("Lewati adegan ini", buttonStyle, GUILayout.Height(30)))
            engine.ResolveRift(skippedViaHelp: true);
    }

    void DrawFinalDecisionView(GameLoopEngine engine, GameState state)
    {
        GUILayout.Label($"Hari {state.day}  ·  Keputusan Akhir", headerStyle);
        DrawOfferChoiceSection(engine, state);
        GUILayout.Space(8);

        GUILayout.Label("Catatan keputusan:", subStyle);
        if (state.offerChoice == OfferChoice.StudioLajur || state.offerChoice == OfferChoice.KoperasiPijar)
        {
            if (PanelButton("Minta batas tugas dan pendampingan jelas", buttonStyle))
                engine.SetDecisionNote(DecisionNoteType.WorkMentoringAndScope);
            if (PanelButton("Minta persetujuan tertulis untuk lembur", buttonStyle))
                engine.SetDecisionNote(DecisionNoteType.WorkOvertimeApproval);
        }
        else if (state.offerChoice == OfferChoice.None)
        {
            if (PanelButton("Pulang dulu, rapikan bukti proyek", buttonStyle))
                engine.SetDecisionNote(DecisionNoteType.HomeOrganizeEvidence);
            if (PanelButton("Pulang dulu, atur jadwal lamaran pelan-pelan", buttonStyle))
                engine.SetDecisionNote(DecisionNoteType.HomeLimitedSchedule);
        }
        else if (state.offerChoice == OfferChoice.AksesPrima)
        {
            GUILayout.Box("Akses Prima menahan ijazah asli dan membatasi pengunduran diri.", warnStyle);
            if (PanelButton("Saya paham risikonya", buttonStyle))
                engine.SetDecisionNote(DecisionNoteType.RiskyOfferAcknowledged);
        }

        GUILayout.Space(10);
        GUILayout.BeginHorizontal();
        if (PanelButton("Kunci Keputusan", buttonStyle, GUILayout.Height(34)))
            engine.ConfirmFinalDecision();
        if (PanelButton("Tinjau Lagi", buttonStyle, GUILayout.Height(34)))
            engine.ReturnFromFinalDecision();
        GUILayout.EndHorizontal();
    }

    void DrawEpilogueView(GameLoopEngine engine, GameState state)
    {
        GUILayout.Label(NarrativeContent.GetEpilogueTitle(state), headerStyle);
        GUILayout.Label($"Hari {state.day} · {state.FormattedTime}  |  Bukti: E0 {(state.hasE0 ? "✓" : "–")}, E1 {(state.hasE1 ? "✓" : "–")}, E2 {(state.hasE2 ? "✓" : "–")}", mutedStyle);
        GUILayout.Space(8);

        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label(NarrativeContent.GetEpilogueBody(state), bodyStyle);
        GUILayout.EndVertical();
        GUILayout.Space(8);

        GUILayout.BeginVertical(noticeStyle);
        GUILayout.Label(NarrativeContent.ReflectionDisclaimer, mutedStyle);
        GUILayout.Space(4);
        GUILayout.Label(NarrativeContent.ReflectionSupport, bodyStyle);
        GUILayout.EndVertical();
        GUILayout.Space(10);

        GUILayout.BeginHorizontal();
        if (PanelButton("Tinjau Keputusan Terakhir", buttonStyle, GUILayout.Height(32)))
            engine.ReviewPreviousDecision();
        if (PanelButton("Mulai Baru", buttonStyle, GUILayout.Height(32)))
            engine.StartNewGame(true);
        if (Application.CanStreamedLevelBeLoaded("MainMenu") && PanelButton("Menu Utama", buttonStyle, GUILayout.Height(32)))
        {
            IsPanelOpen = false;
            PlayerInteractor.Blocked = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene("MainMenu");
        }
        GUILayout.EndHorizontal();
    }
}
