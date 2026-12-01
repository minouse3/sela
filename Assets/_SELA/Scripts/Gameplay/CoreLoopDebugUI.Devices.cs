using UnityEngine;
using SELA.Core;
using SELA.Narrative;

public partial class CoreLoopDebugUI
{
    static readonly Color DevicePaper = new Color32(242, 232, 209, 255);
    static readonly Color DeviceLight = new Color32(250, 240, 219, 255);
    static readonly Color DeviceChassis = new Color32(48, 62, 56, 255);
    static readonly Color DeviceShadow = new Color32(27, 36, 33, 120);
    static readonly Color DesktopBlue = new Color32(89, 108, 128, 255);
    static readonly Color DesktopBar = new Color32(48, 65, 81, 255);
    static readonly Color DesktopTile = new Color32(59, 77, 94, 255);
    static readonly Color DesktopTileHover = new Color32(73, 93, 110, 255);
    static readonly Color DesktopGold = new Color32(194, 162, 98, 255);
    static readonly Color PhoneClay = new Color32(174, 116, 98, 255);
    static readonly Color PhoneOlive = new Color32(67, 84, 70, 255);
    static readonly Color PhoneSage = new Color32(190, 199, 171, 255);
    static readonly Color PhoneBlush = new Color32(225, 200, 180, 255);

    GUIStyle deviceLightLabel;
    GUIStyle deviceCenteredLabel;
    GUIStyle deviceClockStyle;
    GUIStyle deviceMessageStyle;
    GUIStyle calendarHeaderSubStyle;
    GUIStyle calendarPillStyle;
    readonly GUIContent deviceMeasureContent = new GUIContent();
    int deviceClockHour = -1;
    string deviceClockText;
    public static bool HasUnreadPhoneMessages(GameState state)
    {
        return PhoneChatContent.GetUnreadCount(state) > 0;
    }

    static bool HasUnreadMessages(GameState state, PhoneContact contact)
    {
        return state != null && !state.IsPhoneMessageRead(contact, state.day);
    }

    void DrawLaptopDevice(GameLoopEngine engine, GameState state, float width, float height)
    {
        EnsureDeviceStyles();
        EnsureJobPortalStyles();
        var shell = new Rect(0f, 0f, width, height);
        var screen = new Rect(8f, 10f, width - 16f, height - 20f);
        var desktop = new Rect(screen.x, screen.y, screen.width, screen.height - 42f);
        var taskbar = new Rect(screen.x, desktop.yMax, screen.width, 42f);
        var page = laptopPage;
        bool inDialogue = dialogue != null;
        bool confirming = pendingRequest.HasValue;
        bool appOpen = page != LaptopPage.Home || inDialogue || confirming;
        string appName = page != LaptopPage.Home ? DesktopAppName(page) : inDialogue ? "Percakapan" : "Konfirmasi";

        DeviceFill(shell, DeviceChassis);
        DeviceFill(new Rect(shell.center.x - 2f, 3f, 4f, 4f), DesktopBlue, 2f);
        DrawLaptopWallpaper(desktop);

        if (appOpen)
            DrawLaptopWindow(engine, state, desktop, page, appName, inDialogue, confirming);
        else
            DrawLaptopLauncher(desktop, state);

        // Figma v2: KAMAR 07 OS Taskbar with quick-switch tabs
        DeviceFill(taskbar, DeviceChassis);
        var osPill = new Rect(taskbar.x + 14f, taskbar.y + 8f, 108f, 26f);
        DeviceFill(osPill, new Color32(113, 133, 121, 255), 4f);
        GUI.Label(osPill, "KAMAR 07 OS", deviceLightLabel);

        float tabX = osPill.xMax + 10f;
        DrawTaskbarTab(ref tabX, taskbar.y + 8f, "Desktop", !appOpen, () => SetLaptopPage(LaptopPage.Home));
        DrawTaskbarTab(ref tabX, taskbar.y + 8f, "KerjaLokal", page == LaptopPage.Applications, () => SetLaptopPage(LaptopPage.Applications));
        DrawTaskbarTab(ref tabX, taskbar.y + 8f, "CV Builder", page == LaptopPage.CvBuilder, () => SetLaptopPage(LaptopPage.CvBuilder));
        DrawTaskbarTab(ref tabX, taskbar.y + 8f, "Email", page == LaptopPage.WorkMessages, () => SetLaptopPage(LaptopPage.WorkMessages));

        float closeW = 112f;
        var closeRect = new Rect(taskbar.xMax - closeW - 14f, taskbar.y + 7f, closeW, 28f);
        GUI.Label(new Rect(closeRect.x - 130f, taskbar.y, 120f, taskbar.height), $"Hari {state.day} · {DeviceTime(state)}", deviceLightLabel);
        if (PanelButton(closeRect, appOpen ? "Kembali [Esc]" : "Tutup [Esc]", buttonStyle))
        {
            if (appOpen) BackOrClose();
            else ClosePanel();
        }
    }

    void DrawTaskbarTab(ref float x, float y, string label, bool active, System.Action onClick)
    {
        float w = Mathf.Max(74f, label.Length * 8.2f + 18f);
        var r = new Rect(x, y, w, 26f);
        DeviceFill(r, active ? DevicePaper : new Color32(59, 75, 68, 255), 4f);
        GUI.Label(r, label, active ? portalBadgeStyle : deviceLightLabel);
        if (PanelButton(r, GUIContent.none, GUIStyle.none))
            onClick?.Invoke();
        x += w + 8f;
    }

    void DrawLaptopLauncher(Rect desktop, GameState state)
    {
        // Figma v2 Screen 16: Top header bar + Left 2x2 Tactile App Cards + Right Taped Amber Sticky Note
        GUI.Label(new Rect(desktop.x + 36f, desktop.y + 24f, 340f, 28f), "LAPTOP RAKA  ·  KAMAR 07", deviceLightLabel);

        var cvPill = new Rect(desktop.xMax - 226f, desktop.y + 22f, 190f, 28f);
        DeviceFill(cvPill, DeviceChassis, 4f);
        GUI.Label(cvPill, $"CV Terpasang: {state.EvidenceSummary}", deviceLightLabel);

        float leftX = desktop.x + 36f;
        float gridY = desktop.y + 76f;
        float gap = 18f;
        float leftAreaW = Mathf.Min(desktop.width * 0.54f, 580f);
        float cardW = (leftAreaW - gap) * 0.5f;
        float cardH = Mathf.Min(164f, (desktop.height - 120f - gap) * 0.5f);

        bool hasInterviewToday = state.HasScheduledInterviewOn(state.day, out _);
        string klBadge = hasInterviewToday ? "INTERVIEW 13:00" : "3 LOWONGAN";
        string emailBadge = state.HasOffer(CompanyId.AksesPrima) || hasInterviewToday ? "BARU" : "KOTAK MASUK";
        string cvBadge = state.cvDraft.HasExaggeratedClaim ? "CEK KLAIM" : "SIAP KIRIM";

        if (DrawFigmaDesktopCard(new Rect(leftX, gridY, cardW, cardH), LaptopPage.Applications,
            "KerjaLokal.id", "3 lowongan · Verifikasi kontrak", klBadge, hasInterviewToday ? PortalAmberBg : PortalSafeBg, true))
            SetLaptopPage(LaptopPage.Applications);

        if (DrawFigmaDesktopCard(new Rect(leftX + cardW + gap, gridY, cardW, cardH), LaptopPage.WorkMessages,
            "Email Kerja", "Undangan Nara & Akses Prima", emailBadge, PortalWarnBg, false))
            SetLaptopPage(LaptopPage.WorkMessages);

        if (DrawFigmaDesktopCard(new Rect(leftX, gridY + cardH + gap, cardW, cardH), LaptopPage.CvBuilder,
            "CV Builder", $"Lampiran {state.EvidenceSummary}", cvBadge, PortalSafeBg, false))
            SetLaptopPage(LaptopPage.CvBuilder);

        if (DrawFigmaDesktopCard(new Rect(leftX + cardW + gap, gridY + cardH + gap, cardW, cardH), LaptopPage.Notes,
            "Catatan & Jadwal", "Ringkasan target & bukti", $"HARI {state.day}", PortalBadgeBg, false))
            SetLaptopPage(LaptopPage.Notes);

        // Right Taped Amber Sticky Note ("PENGINGAT MEJA KERJA")
        float noteX = leftX + leftAreaW + 28f;
        float noteW = Mathf.Max(260f, desktop.xMax - noteX - 36f);
        float noteH = cardH * 2f + gap;
        var noteRect = new Rect(noteX, gridY, noteW, noteH);

        DeviceFill(new Rect(noteRect.x + 4f, noteRect.y + 5f, noteRect.width, noteRect.height), DeviceShadow, 5f);
        DeviceFill(new Rect(noteRect.x - 1.5f, noteRect.y - 1.5f, noteRect.width + 3f, noteRect.height + 3f), DesktopGold, 5f);
        DeviceFill(noteRect, PortalAmberBg, 4f);

        var tape = SELA.UI.SelaUiTheme.GetFigmaTexture("craft_tape");
        if (tape != null)
            GUI.DrawTexture(new Rect(noteRect.center.x - 42f, noteRect.y - 11f, 84f, 24f), tape, ScaleMode.ScaleToFit);

        GUILayout.BeginArea(new Rect(noteRect.x + 20f, noteRect.y + 20f, noteRect.width - 40f, noteRect.height - 36f));
        GUILayout.Label("PENGINGAT MEJA KERJA", portalSmallStyle);
        GUILayout.Label("Jadwal & Batas Lamaran", headerStyle);
        GUILayout.Space(8);
        DrawDesktopMemoRow("Studio Lajur", "Tutup H3 · 22:00");
        GUILayout.Space(6);
        DrawDesktopMemoRow("Koperasi Pijar", "Buka H3 – H5");
        GUILayout.Space(6);
        DrawDesktopMemoRow("Batas Akhir Sewa", "Hari 7 · 22:00");
        GUILayout.FlexibleSpace();
        if (PanelButton("Buka KerjaLokal.id  ->", portalPrimaryBtnStyle, GUILayout.Height(40)))
            SetLaptopPage(LaptopPage.Applications);
        GUILayout.EndArea();
    }

    void DrawDesktopMemoRow(string leftText, string rightBadge)
    {
        GUILayout.BeginHorizontal(cardStyle);
        GUILayout.Label(leftText, bodyStyle);
        GUILayout.FlexibleSpace();
        GUILayout.Label(rightBadge, portalSmallStyle);
        GUILayout.EndHorizontal();
    }

    bool DrawFigmaDesktopCard(Rect rect, LaptopPage page, string title, string subtitle, string badge, Color badgeBg, bool highlight)
    {
        bool hover = rect.Contains(Event.current.mousePosition);
        Color border = (hover || highlight) ? new Color32(42, 117, 194, 255) : new Color32(189, 178, 155, 255);
        DeviceFill(new Rect(rect.x + 3f, rect.y + 4f, rect.width, rect.height), DeviceShadow, 8f);
        DeviceFill(new Rect(rect.x - 2f, rect.y - 2f, rect.width + 4f, rect.height + 4f), border, 8f);
        DeviceFill(rect, DeviceLight, 6f);

        // Top row: icon box + badge pill
        DrawDesktopIcon(new Rect(rect.x + 16f, rect.y + 16f, 40f, 40f), page);
        float bw = Mathf.Clamp(badge.Length * 7.5f + 16f, 68f, 132f);
        var bRect = new Rect(rect.xMax - bw - 16f, rect.y + 22f, bw, 24f);
        DeviceFill(bRect, badgeBg, 4f);
        GUI.Label(bRect, badge, portalBadgeStyle);

        // Bottom text
        GUI.Label(new Rect(rect.x + 16f, rect.yMax - 64f, rect.width - 32f, 26f), title, headerStyle);
        GUI.Label(new Rect(rect.x + 16f, rect.yMax - 36f, rect.width - 32f, 24f), subtitle, portalSmallStyle);

        return PanelButton(rect, GUIContent.none, GUIStyle.none);
    }

    void DrawLaptopWindow(GameLoopEngine engine, GameState state, Rect desktop, LaptopPage page, string appName, bool inDialogue, bool confirming)
    {
        var window = new Rect(desktop.x + 8f, desktop.y + 8f, desktop.width - 16f, desktop.height - 16f);
        DeviceFill(new Rect(window.x + 3f, window.y + 3f, window.width, window.height), DeviceShadow, 5f);
        DeviceFill(window, DevicePaper, 5f);
        DeviceFill(new Rect(window.x, window.y, window.width, 38f), DesktopTile, 4f);
        if (page != LaptopPage.Home)
            DrawDesktopIcon(new Rect(window.x + 10f, window.y + 6f, 26f, 26f), page);
        GUI.Label(new Rect(window.x + 44f, window.y, window.width - 210f, 38f), appName, deviceLightLabel);
        string backLabel = inDialogue ? "Batal [Esc]" : confirming ? "Kembali [Esc]" : "Desktop [Esc]";
        bool back = PanelButton(new Rect(window.xMax - 152f, window.y + 5f, 144f, 28f), backLabel, buttonStyle);

        GUILayout.BeginArea(new Rect(window.x + 16f, window.y + 48f, window.width - 32f, window.height - 58f));
        scrollPos = GUILayout.BeginScrollView(scrollPos);
        if (inDialogue)
            DrawDialogue(state);
        else if (confirming)
            DrawConfirmationView(engine, state, pendingRequest.Value);
        else
            DrawLaptopApp(engine, state);
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        if (back) BackOrClose();
    }

    static string DesktopAppName(LaptopPage page)
    {
        switch (page)
        {
            case LaptopPage.Applications: return "Lamaran";
            case LaptopPage.CvBuilder: return "CV Builder";
            case LaptopPage.WorkMessages: return "Email";
            case LaptopPage.Notes: return "Catatan";
            default: return "Desktop";
        }
    }

    static void DrawDesktopIcon(Rect rect, LaptopPage page)
    {
        var center = rect.center;
        string figmaIcon = null;
        switch (page)
        {
            case LaptopPage.Applications: figmaIcon = "ic_briefcase"; break;
            case LaptopPage.CvBuilder: figmaIcon = "ic_note"; break;
            case LaptopPage.WorkMessages: figmaIcon = "ic_mail"; break;
            case LaptopPage.Notes: figmaIcon = "ic_ticket"; break;
        }
        var figTex = SELA.UI.SelaUiTheme.GetFigmaTexture(figmaIcon);
        if (figTex != null)
        {
            DeviceFill(rect, DevicePaper, 6f);
            GUI.DrawTexture(new Rect(center.x - 11f, center.y - 11f, 22f, 22f), figTex, ScaleMode.ScaleToFit);
            return;
        }

        switch (page)
        {
            case LaptopPage.Applications:
                DeviceFill(rect, DesktopGold, 4f);
                DeviceFill(new Rect(center.x - 10f, center.y - 8f, 9f, 6f), DesktopBar, 1f);
                DeviceFill(new Rect(center.x - 10f, center.y - 4f, 20f, 12f), DesktopBar, 2f);
                DeviceFill(new Rect(center.x - 8f, center.y - 1f, 16f, 7f), DevicePaper, 1f);
                break;
            case LaptopPage.CvBuilder:
                DeviceFill(rect, PhoneBlush, 4f);
                DeviceFill(new Rect(center.x - 8f, center.y - 10f, 16f, 20f), DeviceLight, 2f);
                DeviceFill(new Rect(center.x - 6f, center.y - 7f, 6f, 5f), DesktopBar, 1f);
                DeviceFill(new Rect(center.x + 2f, center.y - 6f, 4f, 2f), DesktopBlue);
                DeviceFill(new Rect(center.x - 6f, center.y + 1f, 12f, 2f), DesktopBar);
                DeviceFill(new Rect(center.x - 6f, center.y + 5f, 9f, 2f), DesktopBlue);
                break;
            case LaptopPage.WorkMessages:
                DeviceFill(rect, DevicePaper, 4f);
                DeviceFill(new Rect(center.x - 10f, center.y - 7f, 20f, 14f), DesktopTile, 2f);
                DeviceLine(new Vector2(center.x - 8f, center.y - 5f), new Vector2(center.x, center.y + 1f), DevicePaper);
                DeviceLine(new Vector2(center.x, center.y + 1f), new Vector2(center.x + 8f, center.y - 5f), DevicePaper);
                break;
            case LaptopPage.Notes:
                DeviceFill(rect, PhoneSage, 4f);
                DeviceFill(new Rect(center.x - 7f, center.y - 9f, 15f, 19f), DesktopBar, 1f);
                DeviceFill(new Rect(center.x - 4f, center.y - 9f, 12f, 18f), DevicePaper, 1f);
                DeviceFill(new Rect(center.x + 3f, center.y - 9f, 5f, 5f), DesktopGold);
                DeviceFill(new Rect(center.x - 2f, center.y, 7f, 1f), DesktopBlue);
                DeviceFill(new Rect(center.x - 2f, center.y + 4f, 7f, 1f), DesktopBlue);
                break;
        }
    }

    static void DrawLaptopWallpaper(Rect rect)
    {
        if (Event.current.type != EventType.Repaint) return;
        // Figma v2: Cozy Hijau Meja (#718579) wallpaper with warm morning light patches
        var tableGreen = new Color32(113, 133, 121, 255);
        var lightWash = new Color(0.914f, 0.867f, 0.769f, 0.14f);
        var amberWash = new Color(0.957f, 0.910f, 0.776f, 0.12f);
        DeviceFill(rect, tableGreen);
        DeviceFill(new Rect(rect.x + rect.width * 0.52f, rect.y, rect.width * 0.48f, rect.height * 0.62f), lightWash);
        DeviceFill(new Rect(rect.x + rect.width * 0.64f, rect.y + rect.height * 0.44f, rect.width * 0.36f, rect.height * 0.56f), amberWash);
    }

    void DrawPhoneDevice(GameState state, float width, float height)
    {
        EnsureDeviceStyles();
        float h = Mathf.Min(510f, height - 44f);
        float w = Mathf.Min(h * 0.62f, width - 48f);
        float x = Mathf.Min(width * 0.63f - w * 0.5f, width - w - 24f);
        var shell = new Rect(x, (height - h) * 0.5f, w, h);
        var screen = new Rect(shell.x + 7f, shell.y + 16f, w - 14f, h - 28f);
        var page = phonePage;
        bool home = page == PhonePage.Home;

        DeviceFill(new Rect(shell.x + 4f, shell.y + 6f, w, h), DeviceShadow, 26f);
        DeviceFill(shell, PhoneClay, 24f);
        DeviceFill(new Rect(shell.xMax - 1f, shell.y + 67f, 3f, 24f), PhoneClay, 1f);
        DeviceFill(new Rect(shell.x + 3f, shell.y + 3f, w - 6f, h - 6f), DeviceChassis, 21f);
        DeviceFill(new Rect(shell.center.x - 14f, shell.y + 8f, 28f, 3f), DesktopBlue, 2f);
        DeviceFill(screen, home ? PhoneOlive : DevicePaper, 15f);

        DeviceFill(new Rect(screen.xMax - 35f, screen.y + 11f, 19f, 10f), home ? DevicePaper : PhoneOlive, 2f);
        DeviceFill(new Rect(screen.xMax - 33f, screen.y + 13f, 15f, 6f), home ? PhoneOlive : DevicePaper, 1f);
        DeviceFill(new Rect(screen.xMax - 15f, screen.y + 14f, 2f, 4f), home ? DevicePaper : PhoneOlive, 1f);
        if (!home)
            GUI.Label(new Rect(screen.x + 13f, screen.y + 3f, 64f, 26f), DeviceTime(state), bodyStyle);

        var content = new Rect(screen.x + 13f, screen.y + 35f, screen.width - 26f, screen.height - 81f);
        switch (page)
        {
            case PhonePage.Home:
                DrawPhoneLauncher(content, DeviceTime(state), HasUnreadPhoneMessages(state));
                break;
            case PhonePage.Inbox:
                DrawPhoneInbox(content, state);
                break;
            case PhonePage.Mother:
            case PhonePage.Dita:
                DrawPhoneThread(content, page, state);
                break;
        }

        string backLabel = home ? "Tutup [Esc]" : page == PhonePage.Inbox ? "Beranda [Esc]" : "Kotak masuk [Esc]";
        if (PanelButton(new Rect(screen.x + 13f, screen.yMax - 36f, screen.width - 26f, 27f), backLabel, buttonStyle))
        {
            if (home) ClosePanel();
            else BackOrClose();
        }
    }

    void DrawPhoneLauncher(Rect content, string time, bool hasUnread)
    {
        GUI.Label(new Rect(content.x + 4f, content.y + 8f, content.width - 8f, 49f), time, deviceClockStyle);
        DeviceFill(new Rect(content.x + 4f, content.y + 67f, content.width - 8f, 1f), PhoneSage);
        var tile = new Rect(content.x + 4f, content.y + 83f, 82f, 71f);
        DeviceFill(tile, tile.Contains(Event.current.mousePosition) ? DeviceLight : PhoneSage, 9f);
        float x = tile.center.x - 13f;
        float y = tile.y + 14f;
        DeviceFill(new Rect(x, y, 26f, 18f), PhoneOlive, 5f);
        DeviceFill(new Rect(x + 5f, y + 14f, 5f, 7f), PhoneOlive, 2f);
        DeviceFill(new Rect(x + 6f, y + 6f, 14f, 2f), DevicePaper, 1f);
        DeviceFill(new Rect(x + 6f, y + 11f, 10f, 2f), DevicePaper, 1f);
        if (hasUnread)
        {
            var dot = new Rect(tile.xMax - 36f, tile.y - 6f, 40f, 17f);
            DeviceFill(dot, PhoneClay, 8f);
            GUI.Label(dot, "BARU", deviceLightLabel);
        }
        GUI.Label(new Rect(tile.x, tile.y + 39f, tile.width, 25f), "Pesan", deviceCenteredLabel);
        if (PanelButton(tile, GUIContent.none, GUIStyle.none))
            SetPhonePage(PhonePage.Inbox);
    }

    void DrawPhoneInbox(Rect content, GameState state)
    {
        GUI.Label(new Rect(content.x, content.y, content.width, 26f), "Kotak masuk", headerStyle);
        if (DrawPhoneInboxRow(new Rect(content.x, content.y + 34f, content.width, 53f), "I", NarrativeContent.MotherGreeting.Speaker, PhoneBlush, HasUnreadMessages(state, PhoneContact.Mother)))
            SetPhonePage(PhonePage.Mother);
        if (DrawPhoneInboxRow(new Rect(content.x, content.y + 94f, content.width, 53f), "D", NarrativeContent.DitaMessage.Speaker, PhoneSage, HasUnreadMessages(state, PhoneContact.Dita)))
            SetPhonePage(PhonePage.Dita);
    }

    bool DrawPhoneInboxRow(Rect rect, string initial, string sender, Color accent, bool unread)
    {
        DeviceFill(rect, rect.Contains(Event.current.mousePosition) ? accent : DeviceLight, 8f);
        var avatar = new Rect(rect.x + 9f, rect.y + 11f, 31f, 31f);
        DeviceFill(avatar, accent, 15f);
        GUI.Label(avatar, initial, deviceCenteredLabel);
        GUI.Label(new Rect(rect.x + 49f, rect.y + 15f, rect.width - 118f, 24f), sender, subStyle);
        if (unread)
        {
            var pill = new Rect(rect.xMax - 68f, rect.y + 16f, 42f, 20f);
            DeviceFill(pill, PhoneClay, 6f);
            GUI.Label(pill, "Baru", deviceLightLabel);
        }
        GUI.Label(new Rect(rect.xMax - 24f, rect.y, 20f, rect.height), "›", deviceCenteredLabel);
        return PanelButton(rect, GUIContent.none, GUIStyle.none);
    }

    void DrawPhoneThread(Rect content, PhonePage page, GameState state)
    {
        bool mother = page == PhonePage.Mother;
        string headerName = mother ? "Ibu" : "Dita";
        GUI.Label(new Rect(content.x, content.y, content.width, 25f), headerName, headerStyle);
        DeviceFill(new Rect(content.x, content.y + 31f, content.width, 1f), mother ? PhoneBlush : PhoneSage);
        var view = new Rect(content.x, content.y + 40f, content.width, content.height - 40f);
        float scrollGutter = GUI.skin.verticalScrollbar.fixedWidth + GUI.skin.verticalScrollbar.margin.left;
        float bubbleWidth = Mathf.Max(120f, view.width - scrollGutter - 12f);

        var messages = mother
            ? NarrativeContent.GetMotherMessages(state)
            : NarrativeContent.GetDitaMessages(state);

        float totalHeight = 4f;
        float[] heights = new float[messages.Count];
        for (int i = 0; i < messages.Count; i++)
        {
            deviceMeasureContent.text = messages[i].Text;
            heights[i] = deviceMessageStyle.CalcHeight(deviceMeasureContent, bubbleWidth - 20f) + 18f;
            totalHeight += 23f + heights[i] + 10f;
        }

        scrollPos = GUI.BeginScrollView(view, scrollPos, new Rect(0f, 0f, view.width - scrollGutter, totalHeight));
        Color bubble = mother ? PhoneBlush : PhoneSage;
        float y = 2f;
        for (int i = 0; i < messages.Count; i++)
        {
            GUI.Label(new Rect(6f, y, bubbleWidth, 20f), $"Hari {messages[i].Day} · 08:00", mutedStyle);
            y += 23f;
            DrawPhoneBubble(new Rect(5f, y, bubbleWidth, heights[i]), messages[i].Text, bubble);
            y += heights[i] + 10f;
        }
        GUI.EndScrollView();
    }

    void DrawPhoneBubble(Rect rect, string text, Color color)
    {
        DeviceFill(rect, color, 9f);
        DeviceFill(new Rect(rect.x - 4f, rect.y + 12f, 9f, 6f), color, 3f);
        GUI.Label(new Rect(rect.x + 10f, rect.y + 8f, rect.width - 20f, rect.height - 16f), text, deviceMessageStyle);
    }

    void DrawCalendarView(GameState state, float width, float height)
    {
        EnsureDeviceStyles();
        EnsureJobPortalStyles();

        float w = Mathf.Min(1040f, width - 36f);
        float h = Mathf.Min(580f, height - 36f);
        var panel = new Rect((width - w) * 0.5f, (height - h) * 0.5f, w, h);

        // Figma v2: Wall Calendar with top brass wire spiral rings & terracotta header
        DeviceFill(new Rect(panel.x + 5f, panel.y + 6f, panel.width, panel.height), DeviceShadow, 5f);
        DeviceFill(new Rect(panel.x - 2f, panel.y - 2f, panel.width + 4f, panel.height + 4f), new Color32(189, 178, 155, 255), 5f);
        DeviceFill(panel, DeviceLight, 4f);

        // Top brass spiral wire loops
        for (int r = 0; r < 9; r++)
        {
            float rx = panel.x + 80f + r * ((panel.width - 160f) / 8f);
            DeviceFill(new Rect(rx - 5f, panel.y - 12f, 10f, 22f), DeviceChassis, 4f);
            DeviceFill(new Rect(rx - 3f, panel.y - 10f, 6f, 16f), DesktopGold, 3f);
        }

        // Warm terracotta calendar header
        var headerBar = new Rect(panel.x, panel.y, panel.width, 64f);
        DeviceFill(headerBar, PhoneClay);

        GUI.Label(new Rect(panel.x + 22f, panel.y + 10f, panel.width - 180f, 24f),
            "KAMAR 07  ·  SEWA 7 HARI TERAKHIR", deviceLightLabel);
        GUI.Label(new Rect(panel.x + 22f, panel.y + 34f, panel.width - 180f, 24f),
            $"Hari {state.day}  ·  {state.FormattedTime} ({state.session})",
            calendarHeaderSubStyle);

        bool close = PanelButton(new Rect(panel.xMax - 144f, panel.y + 16f, 124f, 32f), "Tutup [Esc]", buttonStyle);

        // 4 x 2 Grid (Days 1-7 + Today's Summary Card)
        float padX = 16f;
        float padTop = 74f;
        float gap = 10f;
        float gridW = panel.width - padX * 2f;
        float gridH = panel.height - padTop - 16f;
        float cellW = (gridW - gap * 3f) / 4f;
        float cellH = (gridH - gap) / 2f;

        for (int day = 1; day <= GameState.MaxDay; day++)
        {
            int idx = day - 1;
            int col = idx % 4;
            int row = idx / 4;
            var cell = new Rect(panel.x + padX + col * (cellW + gap), panel.y + padTop + row * (cellH + gap), cellW, cellH);
            DrawCalendarDayCard(cell, state, day);
        }

        // 8th slot (bottom-right): Summary & Focus Card
        var summaryCell = new Rect(panel.x + padX + 3f * (cellW + gap), panel.y + padTop + (cellH + gap), cellW, cellH);
        DrawCalendarSummaryCard(summaryCell, state);

        if (close) ClosePanel();
    }

    void DrawCalendarDayCard(Rect rect, GameState state, int day)
    {
        bool isPast = day < state.day;
        bool isToday = day == state.day;
        bool isDeadline = day == GameState.MaxDay;

        Color borderCol = isToday ? PhoneClay : isDeadline ? DesktopGold : new Color32(180, 170, 148, 255);
        Color bgCol = isToday ? DeviceLight : isPast ? new Color32(230, 221, 200, 255) : PortalSurface;
        Color topCol = isToday ? PhoneClay : isPast ? new Color32(158, 152, 138, 255) : isDeadline ? DesktopBar : DesktopTile;

        DeviceFill(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), borderCol, 4f);
        DeviceFill(rect, bgCol, 3f);
        DeviceFill(new Rect(rect.x, rect.y, rect.width, 30f), topCol, 2f);

        GUI.Label(new Rect(rect.x + 10f, rect.y, 76f, 30f), $"HARI {day}", deviceLightLabel);

        string tag = isToday ? "HARI INI" : isPast ? "Selesai" : isDeadline ? "Batas Kos" : "";
        if (!string.IsNullOrEmpty(tag))
        {
            var tagRect = new Rect(rect.xMax - 84f, rect.y + 5f, 76f, 20f);
            DeviceFill(tagRect, isToday ? DeviceLight : isDeadline ? DesktopGold : DevicePaper, 3f);
            GUI.Label(tagRect, tag, portalBadgeStyle);
        }

        // Auto-flowing GUILayout body prevents any overlap or vertical clipping
        var inner = new Rect(rect.x + 10f, rect.y + 36f, rect.width - 20f, rect.height - 44f);
        GUILayout.BeginArea(inner);
        DrawCalendarInterviewBadge(state.applicationA, day);
        DrawCalendarInterviewBadge(state.applicationB, day);
        GUILayout.Label(GetCalendarDayNote(day), isPast ? portalSmallStyle : deviceMessageStyle);
        GUILayout.EndArea();
    }

    void DrawCalendarInterviewBadge(ApplicationRecord app, int day)
    {
        if (app == null || app.status != ApplicationStatus.Scheduled || app.interviewDay != day)
            return;

        string label = $"{app.interviewHour:00}:00  Interview\n{ActivitySystem.GetCompanyName(app.company)}";
        var pill = GUILayoutUtility.GetRect(new GUIContent(label), calendarPillStyle, GUILayout.ExpandWidth(true));
        DeviceFill(pill, DesktopGold, 4f);
        GUI.Label(pill, label, calendarPillStyle);
        GUILayout.Space(6);
    }

    static string GetCalendarDayNote(int day)
    {
        switch (day)
        {
            case 1: return "• Awal pekan di Kamar 07\n• Studio Lajur dibuka\n• Rapikan bukti E1 di papan";
            case 2: return "• Studio Lajur masih dibuka\n• Cek syarat kontrak di laptop";
            case 3: return "• Koperasi Pijar & E2 dibuka\n• Tutup Studio Lajur (22:00)";
            case 4: return "• Tawaran langsung masuk\n• Keputusan akhir terbuka";
            case 5: return "• Tutup Koperasi Pijar (22:00)\n• Pesan lanjutan dari Ibu";
            case 6: return "• Persiapan terakhir sebelum batas kos";
            case 7: return "• Batas sewa kos & tiket pulang\n• Kunci keputusan akhir";
            default: return "";
        }
    }

    void DrawCalendarSummaryCard(Rect rect, GameState state)
    {
        // Figma v2: 8th slot — "08 BUS PULANG" in Soft Sage
        DeviceFill(new Rect(rect.x - 1.5f, rect.y - 1.5f, rect.width + 3f, rect.height + 3f), PortalSage, 4f);
        DeviceFill(rect, PortalSafeBg, 3f);
        DeviceFill(new Rect(rect.x, rect.y, rect.width, 30f), PortalSage, 2f);
        GUI.Label(new Rect(rect.x + 10f, rect.y, rect.width - 20f, 30f), "08  ·  BUS PULANG", deviceLightLabel);

        int daysLeft = Mathf.Max(0, GameState.MaxDay - state.day);
        string countdown = daysLeft == 0 ? "Hari terakhir di Kamar 07." : $"Sisa {daysLeft} hari di Kamar 07.";
        string offerLabel = FormatOfferChoiceLabel(state.offerChoice);

        var inner = new Rect(rect.x + 10f, rect.y + 36f, rect.width - 20f, rect.height - 44f);
        GUILayout.BeginArea(inner);
        GUILayout.Label("Tiket bus pagi sudah dibeli Ibu.", subStyle);
        GUILayout.Space(4);
        GUILayout.Label(countdown, deviceMessageStyle);
        GUILayout.FlexibleSpace();
        string footerText = $"Pilihan: {offerLabel}";
        var footerRect = GUILayoutUtility.GetRect(new GUIContent(footerText), calendarPillStyle, GUILayout.ExpandWidth(true));
        DeviceFill(footerRect, DeviceLight, 3f);
        GUI.Label(footerRect, footerText, calendarPillStyle);
        GUILayout.EndArea();
    }

    static string FormatOfferChoiceLabel(OfferChoice choice)
    {
        switch (choice)
        {
            case OfferChoice.StudioLajur: return "Studio Lajur";
            case OfferChoice.KoperasiPijar: return "Koperasi Pijar";
            case OfferChoice.AksesPrima: return "Akses Prima";
            default: return "Pulang";
        }
    }

    void EnsureDeviceStyles()
    {
        if (deviceLightLabel != null) return;
        deviceLightLabel = LockTextColor(new GUIStyle(subStyle)
        {
            alignment = TextAnchor.MiddleLeft
        }, DeviceLight);
        deviceCenteredLabel = LockTextColor(new GUIStyle(subStyle) { alignment = TextAnchor.MiddleCenter }, InkColor);
        deviceClockStyle = LockTextColor(new GUIStyle(deviceLightLabel) { fontSize = 36 }, DeviceLight);
        deviceMessageStyle = LockTextColor(new GUIStyle(bodyStyle)
        {
            alignment = TextAnchor.UpperLeft,
            padding = new RectOffset(),
            richText = false
        }, InkColor);
        calendarHeaderSubStyle = LockTextColor(new GUIStyle(mutedStyle), DevicePaper);
        calendarPillStyle = LockTextColor(new GUIStyle(GUI.skin.label)
        {
            fontSize = 11,
            fontStyle = FontStyle.Bold,
            wordWrap = true,
            alignment = TextAnchor.MiddleCenter,
            padding = new RectOffset(6, 6, 4, 4)
        }, InkColor);
    }

    string DeviceTime(GameState state)
    {
        if (deviceClockHour != state.currentHour)
        {
            deviceClockHour = state.currentHour;
            deviceClockText = state.FormattedTime;
        }
        return deviceClockText;
    }

    static void DeviceFill(Rect rect, Color color, float radius = 0f)
    {
        if (Event.current.type == EventType.Repaint)
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
    }

    static void DeviceLine(Vector2 start, Vector2 end, Color color)
    {
        if (Event.current.type != EventType.Repaint) return;
        var prior = GUI.matrix;
        var delta = end - start;
        var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
        GUI.matrix = prior * Matrix4x4.TRS(start, Quaternion.Euler(0f, 0f, angle), Vector3.one);
        DeviceFill(new Rect(0f, 0f, delta.magnitude, 1.5f), color);
        GUI.matrix = prior;
    }
}
