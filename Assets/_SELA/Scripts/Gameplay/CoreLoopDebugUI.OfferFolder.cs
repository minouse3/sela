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

        // Figma v2: Warm Manila Folder with protruding top-left tab & brass clip
        Color manila = new Color32(233, 221, 196, 255);
        Color manilaTab = new Color32(213, 199, 172, 255);

        DeviceFill(new Rect(panel.x + 16f, panel.y - 26f, 232f, 30f), manilaTab, 5f);
        GUI.Label(new Rect(panel.x + 28f, panel.y - 22f, 210f, 22f), "MAP TAWARAN  ·  KAMAR 07", portalSmallStyle);

        DeviceFill(new Rect(panel.x + 5f, panel.y + 6f, panel.width, panel.height), DeviceShadow, 6f);
        DeviceFill(new Rect(panel.x - 2f, panel.y - 2f, panel.width + 4f, panel.height + 4f), new Color32(189, 178, 155, 255), 6f);
        DeviceFill(panel, manila, 5f);
        var folderClip = SELA.UI.SelaUiTheme.GetFigmaTexture("craft_clip");
        if (folderClip != null) GUI.DrawTexture(new Rect(panel.xMax - 82f, panel.y - 16f, 34f, 34f), folderClip, ScaleMode.ScaleToFit);
        else DeviceFill(new Rect(panel.xMax - 82f, panel.y - 8f, 34f, 16f), DesktopGold, 3f);

        bool confirming = pendingRequest.HasValue;
        GUI.Label(new Rect(panel.x + 22f, panel.y + 18f, panel.width - 190f, 32f),
            confirming ? "Konfirmasi Aktivitas" : "Bandingkan Pilihanmu", headerStyle);

        string backText = confirming ? "Kembali [Esc]" : "Tutup [Esc]";
        bool close = PanelButton(new Rect(panel.xMax - 148f, panel.y + 16f, 128f, 34f), backText, buttonStyle);

        var bodyRect = new Rect(panel.x + 18f, panel.y + 62f, panel.width - 36f, panel.height - 76f);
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

        // Figma v2: Perforated Bus Ticket Stub ("TGL 08 PAGI") on right edge
        float stubW = 86f;
        var stubRect = new Rect(rect.xMax - stubW, rect.y + 1f, stubW - 1f, rect.height - 2f);
        DeviceFill(stubRect, PortalSafeBg, 3f);
        for (float dy = rect.y + 6f; dy < rect.yMax - 8f; dy += 10f)
            DeviceFill(new Rect(stubRect.x - 1f, dy, 2f, 5f), PortalSage);
        GUI.Label(new Rect(stubRect.x, stubRect.y + 22f, stubW, 20f), "TGL", portalBadgeStyle);
        GUI.Label(new Rect(stubRect.x, stubRect.y + 42f, stubW, 34f), "08", headerStyle);
        GUI.Label(new Rect(stubRect.x, stubRect.y + 78f, stubW, 20f), "PAGI", portalBadgeStyle);

        GUILayout.BeginArea(new Rect(rect.x + 12f, rect.y + 8f, rect.width - stubW - 22f, rect.height - 16f));
        GUILayout.BeginHorizontal();
        var ticTex = SELA.UI.SelaUiTheme.GetFigmaTexture("ic_ticket");
        if (ticTex != null) GUILayout.Label(ticTex, GUILayout.Width(20), GUILayout.Height(20));
        GUILayout.Label("Pulang ke Rumah", subStyle);
        GUILayout.EndHorizontal();
        GUILayout.Label("Tiket Bus Pagi · Sudah dibeli Ibu", portalSmallStyle);
        GUILayout.Space(4);
        GUILayout.Label("Selalu tersedia kapan pun kamu memilih pulang dengan tenang.", bodyStyle);
        GUILayout.FlexibleSpace();

        string btnText = isPicked ? "[x] Dipilih Sementara" : "Pilih Pulang";
        if (PanelButton(btnText, isPicked ? selectedChoiceStyle : buttonStyle, GUILayout.Height(28)))
            engine.WithdrawOfferChoice();
        GUILayout.EndArea();
    }

    void DrawNotesSurfaceView(GameState state, float width, float height)
    {
        EnsureDeviceStyles();
        EnsureJobPortalStyles();

        float w = Mathf.Min(920f, width - 48f);
        float h = Mathf.Min(540f, height - 48f);
        var panel = new Rect((width - w) * 0.5f, (height - h) * 0.5f, w, h);

        // Figma v2: Open 2-Page Spiral Notebook
        DeviceFill(new Rect(panel.x + 5f, panel.y + 6f, panel.width, panel.height), DeviceShadow, 6f);
        DeviceFill(new Rect(panel.x - 2f, panel.y - 2f, panel.width + 4f, panel.height + 4f), new Color32(189, 178, 155, 255), 6f);
        DeviceFill(panel, DeviceLight, 5f);

        // Center spine gutter + spiral binding rings
        float midX = panel.x + panel.width * 0.5f;
        DeviceFill(new Rect(midX - 10f, panel.y, 20f, panel.height), new Color32(213, 199, 172, 255));
        for (float ry = panel.y + 42f; ry < panel.yMax - 36f; ry += 54f)
            DeviceFill(new Rect(midX - 9f, ry, 18f, 6f), DeviceChassis, 3f);

        // Left page header
        GUI.Label(new Rect(panel.x + 24f, panel.y + 18f, panel.width * 0.5f - 50f, 18f),
            $"CATATAN RAKA  ·  HARI {state.day} ({state.FormattedTime})", portalSmallStyle);
        GUI.Label(new Rect(panel.x + 24f, panel.y + 38f, panel.width * 0.5f - 50f, 30f),
            "Tujuan & Bukti", headerStyle);

        // Right page header + close button
        GUI.Label(new Rect(midX + 24f, panel.y + 38f, panel.width * 0.5f - 180f, 30f),
            "Jadwal & Verifikasi", headerStyle);
        bool close = PanelButton(new Rect(panel.xMax - 144f, panel.y + 28f, 122f, 34f), "Tutup [Esc]", buttonStyle);

        // Left page content: Taped amber focus note + E0/E1/E2 status rows
        var leftArea = new Rect(panel.x + 24f, panel.y + 82f, panel.width * 0.5f - 48f, panel.height - 104f);
        GUILayout.BeginArea(leftArea);
        GUILayout.BeginVertical(noticeStyle);
        GUILayout.Label("FOKUS HARI INI", portalSmallStyle);
        GUILayout.Label(ActivitySystem.GetObjectiveHint(state), subStyle);
        GUILayout.EndVertical();
        GUILayout.Space(12);
        GUILayout.Label("PORTOFOLIO BUKTI", portalSmallStyle);
        GUILayout.Space(4);
        GUILayout.Box($"E0 · Proyek Kuliah Dasar          [Terpasang]", portalSafeBoxStyle);
        GUILayout.Space(4);
        GUILayout.Box($"E1 · Perbandingan Antarmuka      [{(state.hasE1 ? "Selesai" : $"{state.GetEvidenceProgress(EvidenceId.E1)}/2")}]",
            state.hasE1 ? portalSafeBoxStyle : cardStyle);
        GUILayout.Space(4);
        GUILayout.Box($"E2 · Catatan Pengujian Manual    [{(state.hasE2 ? "Selesai" : $"{state.GetEvidenceProgress(EvidenceId.E2)}/2 · Hari 2+")}]",
            state.hasE2 ? portalSafeBoxStyle : cardStyle);
        GUILayout.FlexibleSpace();
        GUILayout.Label($"Tenaga {state.energy}/4  ·  Tekanan {state.pressure}/6  ·  Pilihan: {OfferChoiceLabel(state.offerChoice)}", portalSmallStyle);
        GUILayout.EndArea();

        // Right page content: 3 Companies status + Bus ticket reminder
        var rightArea = new Rect(midX + 24f, panel.y + 82f, panel.width * 0.5f - 48f, panel.height - 104f);
        GUILayout.BeginArea(rightArea);
        scrollPos = GUILayout.BeginScrollView(scrollPos);
        DrawCompanyNoteCard(state, CompanyId.StudioLajur, "Tutup Hari 3, 22:00");
        GUILayout.Space(6);
        DrawCompanyNoteCard(state, CompanyId.KoperasiPijar, "Buka Hari 3 – Hari 5, 22:00");
        GUILayout.Space(6);
        DrawCompanyNoteCard(state, CompanyId.AksesPrima, "Masuk Hari 4 · Tanpa interview");
        GUILayout.Space(10);
        GUILayout.Box("Tiket Bus Tanggal 8 tersimpan aman di Map Tawaran.", cardStyle);
        GUILayout.EndScrollView();
        GUILayout.EndArea();

        if (close) ClosePanel();
    }

    void DrawCompanyNoteCard(GameState state, CompanyId company, string scheduleHint)
    {
        var app = state.GetApplication(company);
        var ver = state.GetVerification(company);
        string status = state.HasOffer(company)
            ? (company == CompanyId.AksesPrima ? "BERISIKO" : "DITERIMA")
            : (app != null && app.status == ApplicationStatus.Scheduled ? $"Interview H{app.interviewDay} · {app.interviewHour:00}:00" :
               app != null && app.status == ApplicationStatus.Rejected ? "Tidak Lanjut" : "Belum Lamar");
        string verStr = ver != null && ver.isVerified ? " · Terverifikasi" : "";
        GUILayout.BeginVertical(company == CompanyId.AksesPrima ? warnStyle : cardStyle);
        GUILayout.BeginHorizontal();
        GUILayout.Label(ActivitySystem.GetCompanyName(company), subStyle);
        GUILayout.FlexibleSpace();
        GUILayout.Label(status, portalSmallStyle);
        GUILayout.EndHorizontal();
        GUILayout.Label(scheduleHint + verStr, portalSmallStyle);
        GUILayout.EndVertical();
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
