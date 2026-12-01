using UnityEngine;
using SELA.Core;
using SELA.Narrative;

public partial class CoreLoopDebugUI
{
    void DrawOfferFolderView(GameLoopEngine engine, GameState state, float width, float height)
    {
        EnsureDeviceStyles();
        EnsureJobPortalStyles();

        float w = Mathf.Min(980f, width - 48f);
        float h = Mathf.Min(570f, height - 48f);
        var panel = new Rect((width - w) * 0.5f, (height - h) * 0.5f, w, h);

        // Warm manila-folder frame
        DeviceFill(new Rect(panel.x + 5f, panel.y + 6f, panel.width, panel.height), DeviceShadow, 5f);
        DeviceFill(new Rect(panel.x - 3f, panel.y - 3f, panel.width + 6f, panel.height + 6f), DeviceChassis, 5f);
        DeviceFill(panel, DevicePaper, 3f);

        var headerBar = new Rect(panel.x, panel.y, panel.width, 64f);
        DeviceFill(headerBar, DeviceChassis);
        DeviceFill(new Rect(panel.x, headerBar.yMax - 3f, panel.width, 3f), DesktopGold);

        bool confirming = pendingRequest.HasValue;
        GUI.Label(new Rect(panel.x + 20f, panel.y + 8f, panel.width - 190f, 24f),
            confirming ? "MAP TAWARAN  ·  KONFIRMASI" : "MAP TAWARAN & TAS  ·  PERBANDINGAN PILIHAN", deviceLightLabel);
        GUI.Label(new Rect(panel.x + 20f, panel.y + 34f, panel.width - 190f, 24f),
            "Bandingkan tawaran yang masuk dengan tiket pulang sebelum mengunci keputusan.", calendarHeaderSubStyle);

        string backText = confirming ? "Kembali [Esc]" : "Tutup [Esc]";
        bool close = PanelButton(new Rect(panel.xMax - 146f, panel.y + 16f, 128f, 30f), backText, buttonStyle);

        var bodyRect = new Rect(panel.x + 18f, panel.y + 74f, panel.width - 36f, panel.height - 88f);
        if (confirming)
        {
            GUILayout.BeginArea(bodyRect);
            scrollPos = GUILayout.BeginScrollView(scrollPos);
            GUILayout.BeginVertical(cardStyle);
            DrawConfirmationView(engine, state, pendingRequest.Value);
            GUILayout.EndVertical();
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }
        else
        {
            var content = new Rect(0f, 0f, bodyRect.width - 18f, Mathf.Max(bodyRect.height, 410f));
            scrollPos = GUI.BeginScrollView(bodyRect, scrollPos, content);
            DrawOfferComparisonGrid(engine, state, content);
            GUI.EndScrollView();
        }

        if (close) BackOrClose();
    }

    void DrawOfferComparisonGrid(GameLoopEngine engine, GameState state, Rect area)
    {
        float footerH = 88f;
        float gridH = Mathf.Max(260f, area.height - footerH - 12f);
        float gap = 12f;
        float colW = (area.width - gap) * 0.5f;
        float rowH = (gridH - gap) * 0.5f;

        var c1 = new Rect(area.x, area.y, colW, rowH);
        var c2 = new Rect(area.x + colW + gap, area.y, colW, rowH);
        var c3 = new Rect(area.x, area.y + rowH + gap, colW, rowH);
        var c4 = new Rect(area.x + colW + gap, area.y + rowH + gap, colW, rowH);

        DrawCompanyOfferCard(engine, state, c1, CompanyId.StudioLajur, OfferChoice.StudioLajur,
            "Junior UI Assistant · Rp 4,8 jt/bln · Kontrak 6 bln",
            "Gaji pokok jelas, hybrid, jam kerja 09:00–17:30, kontrak tanpa tahan ijazah.");

        DrawCompanyOfferCard(engine, state, c2, CompanyId.KoperasiPijar, OfferChoice.KoperasiPijar,
            "Staf Web Support & QA · Rp 4,1 jt/bln · Kontrak 3 bln",
            "Gaji pokok jelas, onsite, jam kerja 08:30–17:00, evaluasi transparan.");

        DrawCompanyOfferCard(engine, state, c3, CompanyId.AksesPrima, OfferChoice.AksesPrima,
            "Koordinator Operasional · Hingga Rp 7,5 jt (target)",
            "Tanpa interview. Menahan ijazah asli dan ada penalti pengunduran diri.");

        DrawGoHomeOfferCard(engine, state, c4);

        // Footer bar: active choice + FinalPrep button
        var footerRect = new Rect(area.x, area.y + gridH + 12f, area.width, footerH);
        DeviceFill(footerRect, DeviceLight, 4f);
        DeviceFill(new Rect(footerRect.x, footerRect.y, 4f, footerRect.height), DesktopGold, 2f);

        GUILayout.BeginArea(new Rect(footerRect.x + 14f, footerRect.y + 8f, footerRect.width - 28f, footerRect.height - 16f));
        GUILayout.BeginHorizontal();

        GUILayout.BeginVertical(GUILayout.ExpandWidth(true));
        GUILayout.Label($"Pilihan sementara: {OfferChoiceLabel(state.offerChoice)}", subStyle);
        var prepReq = new ActivityRequest(ActivityType.FinalPrep);
        var prepPrev = engine.GetPreview(prepReq);
        string prepInfo = prepPrev.Availability.IsAvailable
            ? $"Kemas barang & putuskan ({prepPrev.StartHour:00}:00 → {prepPrev.EndHour:00}:00) untuk membuka Layar Keputusan Akhir."
            : prepPrev.Availability.Reason;
        GUILayout.Label(prepInfo, portalSmallStyle);
        GUILayout.EndVertical();

        GUILayout.Space(12);
        GUI.enabled = prepPrev.Availability.IsAvailable;
        if (PanelButton($"Kemas & Putuskan ({prepPrev.DurationHours} jam)", portalPrimaryBtnStyle, GUILayout.Width(220), GUILayout.Height(46)))
        {
            pendingRequest = prepReq;
            scrollPos = Vector2.zero;
        }
        GUI.enabled = true;

        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    void DrawCompanyOfferCard(
        GameLoopEngine engine,
        GameState state,
        Rect rect,
        CompanyId company,
        OfferChoice choice,
        string subtitle,
        string summary)
    {
        bool hasOffer = state.HasOffer(company);
        bool isPicked = state.offerChoice == choice;
        bool isRisky = company == CompanyId.AksesPrima;
        var app = state.GetApplication(company);
        var ver = state.GetVerification(company);

        Color border = isPicked ? (isRisky ? PhoneClay : PortalAccent) : new Color32(176, 165, 142, 255);
        Color bg = isPicked ? DeviceLight : PortalSurface;
        DeviceFill(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), border, 5f);
        DeviceFill(rect, bg, 4f);

        string statusLabel;
        Color badgeBg;
        if (hasOffer)
        {
            statusLabel = isRisky ? "Tawaran Berisiko" : "Tawaran Masuk ✓";
            badgeBg = isRisky ? PortalWarnBg : PortalSafeBg;
        }
        else if (app != null && app.status == ApplicationStatus.Scheduled)
        {
            statusLabel = $"Interview H{app.interviewDay} · {app.interviewHour:00}:00";
            badgeBg = PortalAmberBg;
        }
        else if (app != null && app.status == ApplicationStatus.Rejected)
        {
            statusLabel = "Tidak Lanjut";
            badgeBg = PortalWarnBg;
        }
        else
        {
            statusLabel = company == CompanyId.AksesPrima ? "Masuk Hari 4" : "Belum Ada Tawaran";
            badgeBg = PortalBadgeBg;
        }

        GUILayout.BeginArea(new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, rect.height - 16f));
        bool prevSubWrap = subStyle.wordWrap;
        bool prevBadgeWrap = portalSmallStyle.wordWrap;
        subStyle.wordWrap = false;
        portalSmallStyle.wordWrap = false;
        GUILayout.BeginHorizontal();
        GUILayout.Label(ActivitySystem.GetCompanyName(company), subStyle, GUILayout.ExpandWidth(false));
        GUILayout.FlexibleSpace();
        GUILayout.Label(statusLabel, portalSmallStyle, GUILayout.ExpandWidth(false));
        GUILayout.EndHorizontal();
        subStyle.wordWrap = prevSubWrap;
        portalSmallStyle.wordWrap = prevBadgeWrap;

        GUILayout.Label(subtitle, portalSmallStyle);
        GUILayout.Space(4);
        string verNote = ver != null && ver.isVerified
            ? (isRisky ? "Verifikasi: Berisiko (tahan ijazah & denda resign)." : "Verifikasi 4 aspek: Sudah dicek.")
            : "Belum diverifikasi di Laptop → KerjaLokal.id.";
        GUILayout.Label(summary, bodyStyle);
        GUILayout.Label(verNote, portalSmallStyle);
        GUILayout.FlexibleSpace();

        GUI.enabled = hasOffer;
        string btnText = isPicked ? "[✓] Dipilih Sementara" : (hasOffer ? "Pilih Sementara" : "Belum Tersedia");
        if (PanelButton(btnText, isPicked ? selectedChoiceStyle : buttonStyle, GUILayout.Height(28)))
        {
            if (isPicked) engine.WithdrawOfferChoice();
            else engine.SetOfferChoice(choice);
        }
        GUI.enabled = true;
        GUILayout.EndArea();

        // Subtle status stripe on left edge
        DeviceFill(new Rect(rect.x, rect.y + 3f, 4f, rect.height - 6f), badgeBg, 2f);
    }

    void DrawGoHomeOfferCard(GameLoopEngine engine, GameState state, Rect rect)
    {
        bool isPicked = state.offerChoice == OfferChoice.None;
        Color border = isPicked ? PortalSage : new Color32(176, 165, 142, 255);
        DeviceFill(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), border, 5f);
        DeviceFill(rect, isPicked ? DeviceLight : PortalSurface, 4f);
        DeviceFill(new Rect(rect.x, rect.y + 3f, 4f, rect.height - 6f), PortalSafeBg, 2f);

        GUILayout.BeginArea(new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, rect.height - 16f));
        GUILayout.BeginHorizontal();
        GUILayout.Label("Pulang ke Rumah", subStyle);
        GUILayout.FlexibleSpace();
        GUILayout.Label("Selalu Tersedia ✓", portalSmallStyle);
        GUILayout.EndHorizontal();

        GUILayout.Label("Tiket Bus Pagi Tanggal 8 (sudah dibeli Ibu)", portalSmallStyle);
        GUILayout.Space(4);
        GUILayout.Label("Pulang dengan kepala tenang membawa bukti proyek yang sudah dirapikan, lalu lanjut melamar dari rumah.", bodyStyle);
        GUILayout.FlexibleSpace();

        string btnText = isPicked ? "[✓] Dipilih Sementara" : "Pilih Pulang ke Rumah";
        if (PanelButton(btnText, isPicked ? selectedChoiceStyle : buttonStyle, GUILayout.Height(28)))
            engine.WithdrawOfferChoice();
        GUILayout.EndArea();
    }

    void DrawNotesSurfaceView(GameState state, float width, float height)
    {
        EnsureDeviceStyles();
        EnsureJobPortalStyles();

        float w = Mathf.Min(880f, width - 48f);
        float h = Mathf.Min(520f, height - 48f);
        var panel = new Rect((width - w) * 0.5f, (height - h) * 0.5f, w, h);

        DeviceFill(new Rect(panel.x + 5f, panel.y + 6f, panel.width, panel.height), DeviceShadow, 5f);
        DeviceFill(new Rect(panel.x - 3f, panel.y - 3f, panel.width + 6f, panel.height + 6f), DeviceChassis, 5f);
        DeviceFill(panel, DevicePaper, 3f);

        var headerBar = new Rect(panel.x, panel.y, panel.width, 62f);
        DeviceFill(headerBar, DeviceChassis);
        DeviceFill(new Rect(panel.x, headerBar.yMax - 3f, panel.width, 3f), PhoneSage);

        GUI.Label(new Rect(panel.x + 20f, panel.y + 8f, panel.width - 170f, 24f),
            $"CATATAN RAKA  ·  HARI {state.day} ({state.FormattedTime})", deviceLightLabel);
        GUI.Label(new Rect(panel.x + 20f, panel.y + 33f, panel.width - 170f, 24f),
            $"Tenaga {state.energy}/4  ·  Tekanan {state.pressure}/6  ·  Pilihan sementara: {OfferChoiceLabel(state.offerChoice)}",
            calendarHeaderSubStyle);

        bool close = PanelButton(new Rect(panel.xMax - 138f, panel.y + 15f, 120f, 30f), "Tutup [Esc]", buttonStyle);

        var bodyRect = new Rect(panel.x + 18f, panel.y + 72f, panel.width - 36f, panel.height - 86f);
        GUILayout.BeginArea(bodyRect);
        scrollPos = GUILayout.BeginScrollView(scrollPos);
        DrawNotes(state);
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        if (close) ClosePanel();
    }

    static string OfferChoiceLabel(OfferChoice choice)
    {
        switch (choice)
        {
            case OfferChoice.StudioLajur: return "Studio Lajur";
            case OfferChoice.KoperasiPijar: return "Koperasi Pijar";
            case OfferChoice.AksesPrima: return "Akses Prima (Berisiko)";
            default: return "Pulang ke Rumah";
        }
    }
}
