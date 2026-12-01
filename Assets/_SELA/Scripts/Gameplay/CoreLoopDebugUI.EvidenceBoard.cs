using UnityEngine;
using SELA.Core;

public partial class CoreLoopDebugUI
{
    void DrawEvidenceBoardView(GameLoopEngine engine, GameState state, float width, float height)
    {
        EnsureDeviceStyles();
        EnsureJobPortalStyles();

        float w = Mathf.Min(980f, width - 48f);
        float h = Mathf.Min(560f, height - 48f);
        var panel = new Rect((width - w) * 0.5f, (height - h) * 0.5f, w, h);

        // Figma v2: Wooden-framed Corkboard (Papan Gabus Kamar 07)
        Color woodFrame = new Color32(74, 57, 44, 255);
        Color corkSurface = new Color32(154, 128, 96, 255);
        Color tapeStrip = new Color32(228, 217, 191, 215);

        DeviceFill(new Rect(panel.x + 6f, panel.y + 8f, panel.width, panel.height), DeviceShadow, 8f);
        DeviceFill(new Rect(panel.x - 8f, panel.y - 8f, panel.width + 16f, panel.height + 16f), woodFrame, 8f);
        DeviceFill(panel, corkSurface, 4f);

        bool confirming = pendingRequest.HasValue;
        // Taped cream header slip at top-left using real Figma craft_tape.png
        var labelSlip = new Rect(panel.x + 22f, panel.y + 18f, 340f, 44f);
        DeviceFill(new Rect(labelSlip.x + 2f, labelSlip.y + 3f, labelSlip.width, labelSlip.height), DeviceShadow, 3f);
        DeviceFill(labelSlip, DeviceLight, 3f);
        var tapeTex = SELA.UI.SelaUiTheme.GetFigmaTexture("craft_tape");
        if (tapeTex != null) GUI.DrawTexture(new Rect(labelSlip.x + 126f, labelSlip.y - 9f, 82f, 22f), tapeTex, ScaleMode.ScaleToFit);
        else DeviceFill(new Rect(labelSlip.x + 128f, labelSlip.y - 6f, 76f, 14f), tapeStrip, 2f);
        GUI.Label(new Rect(labelSlip.x + 16f, labelSlip.y + 10f, labelSlip.width - 32f, 24f),
            confirming ? "PAPAN BUKTI  ·  KONFIRMASI" : $"PAPAN BUKTI   ·   CV: {state.EvidenceSummary}", subStyle);

        string backText = confirming ? "Kembali [Esc]" : "Tutup [Esc]";
        bool close = PanelButton(new Rect(panel.xMax - 150f, panel.y + 22f, 128f, 34f), backText, buttonStyle);

        var bodyRect = new Rect(panel.x + 18f, panel.y + 78f, panel.width - 36f, panel.height - 94f);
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
            var content = new Rect(0f, 0f, bodyRect.width - 18f, Mathf.Max(bodyRect.height, 415f));
            scrollPos = GUI.BeginScrollView(bodyRect, scrollPos, content);
            DrawEvidenceBoardCards(engine, state, content);
            GUI.EndScrollView();
        }

        if (close) BackOrClose();
    }

    void DrawEvidenceBoardCards(GameLoopEngine engine, GameState state, Rect area)
    {
        float gap = 14f;
        float footerH = 74f;
        float cardsH = Mathf.Max(260f, area.height - footerH - 12f);
        float cardW = (area.width - gap * 2f) / 3f;

        var r0 = new Rect(area.x, area.y, cardW, cardsH);
        var r1 = new Rect(area.x + cardW + gap, area.y, cardW, cardsH);
        var r2 = new Rect(area.x + (cardW + gap) * 2f, area.y, cardW, cardsH);

        int e1Step = state.GetEvidenceProgress(EvidenceId.E1);
        int e2Step = state.GetEvidenceProgress(EvidenceId.E2);

        DrawEvidenceSlotCard(
            engine, state, r0,
            code: "BUKTI E0",
            title: "Proyek Kuliah Dasar",
            description: "Catatan proyek tugas akhir saat Raka memperbaiki formulir pendaftaran kampus. Bagian server dibantu Arman.",
            requirementHint: "Terpasang sejak awal dan otomatis dilampirkan di setiap CV.",
            isDone: state.hasE0,
            progressSteps: GameState.EvidenceStepsRequired,
            isAttached: true,
            canToggleAttach: false,
            activity: null,
            onToggleAttach: null);

        DrawEvidenceSlotCard(
            engine, state, r1,
            code: "BUKTI E1",
            title: "Perbandingan Antarmuka",
            description: e1Step == 0
                ? "Tahap 1/2: Bedah label formulir lama dan pesan error yang membingungkan."
                : "Tahap 2/2: Susun perbandingan sebelum dan sesudah lengkap dengan alasan perubahan.",
            requirementHint: "Wajib dilampirkan untuk lamaran Studio Lajur & Koperasi Pijar.",
            isDone: state.hasE1,
            progressSteps: e1Step,
            isAttached: state.cvDraft.attachE1,
            canToggleAttach: state.hasE1,
            activity: new ActivityRequest(ActivityType.ImproveUiExample),
            onToggleAttach: () => engine.UpdateCvDraft(state.cvDraft.claim1, state.cvDraft.claim2, !state.cvDraft.attachE1, state.cvDraft.attachE2));

        DrawEvidenceSlotCard(
            engine, state, r2,
            code: "BUKTI E2",
            title: "Catatan Pengujian Manual",
            description: e2Step == 0
                ? "Tahap 1/2: Uji kolom wajib kosong serta format tanggal dan email yang salah."
                : "Tahap 2/2: Rekap tabel hasil uji manual beserta langkah mengulang temuan.",
            requirementHint: "Terbuka mulai Hari 2. Wajib dilampirkan untuk Koperasi Pijar.",
            isDone: state.hasE2,
            progressSteps: e2Step,
            isAttached: state.cvDraft.attachE2,
            canToggleAttach: state.hasE2,
            activity: new ActivityRequest(ActivityType.CompleteTestNotes),
            onToggleAttach: () => engine.UpdateCvDraft(state.cvDraft.claim1, state.cvDraft.claim2, state.cvDraft.attachE1, !state.cvDraft.attachE2));

        // Footer bar: CV draft status summary
        var footerRect = new Rect(area.x, area.y + cardsH + 12f, area.width, footerH);
        var d = state.cvDraft;
        bool hasExag = d.claim1 == ClaimChoice.Exaggerated || d.claim2 == ClaimChoice.Exaggerated;
        DeviceFill(footerRect, hasExag ? PortalWarnBg : PortalSafeBg, 4f);
        GUILayout.BeginArea(new Rect(footerRect.x + 12f, footerRect.y + 8f, footerRect.width - 24f, footerRect.height - 16f));
        GUILayout.Label(
            $"Lampiran CV aktif:  E0 ✓   ·   E1 {(d.attachE1 ? "✓" : "–")}   ·   E2 {(d.attachE2 ? "✓" : "–")}",
            subStyle);
        GUILayout.Space(2);
        GUILayout.Label(
            hasExag
                ? "Ada klaim di CV yang melebihi bukti. Periksa di Laptop → CV Builder."
                : "Klaim CV sesuai bukti. Edit draf lengkap di Laptop → CV Builder.",
            portalSmallStyle);
        GUILayout.EndArea();
    }

    void DrawEvidenceSlotCard(
        GameLoopEngine engine,
        GameState state,
        Rect rect,
        string code,
        string title,
        string description,
        string requirementHint,
        bool isDone,
        int progressSteps,
        bool isAttached,
        bool canToggleAttach,
        ActivityRequest? activity,
        System.Action onToggleAttach)
    {
        Color borderCol = isDone ? PortalSage : new Color32(189, 178, 155, 255);
        Color bodyBg = DeviceLight;
        Color tapeStrip = new Color32(228, 217, 191, 218);

        DeviceFill(new Rect(rect.x + 3f, rect.y + 4f, rect.width, rect.height), DeviceShadow, 4f);
        DeviceFill(new Rect(rect.x - 1.5f, rect.y - 1.5f, rect.width + 3f, rect.height + 3f), borderCol, 4f);
        DeviceFill(rect, bodyBg, 3f);

        // Top real Figma masking tape or brass clip holding card to corkboard
        if (code.Contains("E1"))
        {
            var clipTex = SELA.UI.SelaUiTheme.GetFigmaTexture("craft_clip");
            if (clipTex != null) GUI.DrawTexture(new Rect(rect.center.x - 16f, rect.y - 16f, 32f, 32f), clipTex, ScaleMode.ScaleToFit);
            else DeviceFill(new Rect(rect.center.x - 16f, rect.y - 7f, 32f, 15f), DesktopGold, 3f);
        }
        else
        {
            var cardTape = SELA.UI.SelaUiTheme.GetFigmaTexture("craft_tape");
            if (cardTape != null) GUI.DrawTexture(new Rect(rect.center.x - 40f, rect.y - 9f, 80f, 22f), cardTape, ScaleMode.ScaleToFit);
            else DeviceFill(new Rect(rect.center.x - 34f, rect.y - 6f, 68f, 14f), tapeStrip, 2f);
        }

        // Code tag (dark pill) + status stamp pill
        DeviceFill(new Rect(rect.x + 14f, rect.y + 14f, 68f, 22f), DeviceChassis, 3f);
        GUI.Label(new Rect(rect.x + 14f, rect.y + 14f, 68f, 22f), code.Replace("BUKTI ", ""), deviceLightLabel);

        string badgeText = isDone ? "TERPASANG" : $"TAHAP {progressSteps}/{GameState.EvidenceStepsRequired}";
        var badgeRect = new Rect(rect.xMax - 108f, rect.y + 14f, 94f, 22f);
        DeviceFill(badgeRect, isDone ? PortalSafeBg : PortalAmberBg, 3f);
        GUI.Label(badgeRect, badgeText, portalBadgeStyle);

        // Mini tactile wireframe preview box (Figma v2 visual card identity)
        var previewBox = new Rect(rect.x + 14f, rect.y + 44f, rect.width - 28f, 54f);
        DeviceFill(previewBox, DevicePaper, 3f);
        if (code.Contains("E0"))
        {
            DeviceFill(new Rect(previewBox.x + 10f, previewBox.y + 10f, 68f, 7f), PortalAccent, 2f);
            DeviceFill(new Rect(previewBox.x + 10f, previewBox.y + 22f, previewBox.width - 20f, 10f), DeviceLight, 2f);
            DeviceFill(new Rect(previewBox.x + 10f, previewBox.y + 36f, previewBox.width - 64f, 10f), DeviceLight, 2f);
            DeviceFill(new Rect(previewBox.xMax - 48f, previewBox.y + 36f, 38f, 10f), PortalSage, 2f);
        }
        else if (code.Contains("E1"))
        {
            float half = (previewBox.width - 26f) * 0.5f;
            DeviceFill(new Rect(previewBox.x + 10f, previewBox.y + 8f, half, 38f), PortalWarnBg, 2f);
            DeviceFill(new Rect(previewBox.x + 16f + half, previewBox.y + 8f, half, 38f), PortalSafeBg, 2f);
        }
        else
        {
            for (int r = 0; r < 3; r++)
            {
                float ry = previewBox.y + 9f + r * 14f;
                DeviceFill(new Rect(previewBox.x + 12f, ry, 10f, 10f), DeviceLight, 2f);
                DeviceFill(new Rect(previewBox.x + 28f, ry + 2f, previewBox.width - 52f - r * 14f, 6f), new Color32(189, 178, 155, 255), 2f);
            }
        }

        // Card inner content using top-level GUILayout.BeginArea (zero nesting, zero overlap)
        var inner = new Rect(rect.x + 14f, rect.y + 106f, rect.width - 28f, rect.height - 116f);
        GUILayout.BeginArea(inner);
        GUILayout.Label(title, portalRoleStyle);
        GUILayout.Space(6);
        GUILayout.Label(description, bodyStyle);
        GUILayout.Space(6);
        GUILayout.Label(requirementHint, portalSmallStyle);
        GUILayout.FlexibleSpace();

        if (isDone)
        {
            if (canToggleAttach && onToggleAttach != null)
            {
                string toggleText = isAttached ? "[✓] Terlampir di CV  (Lepas)" : "[  ] Lampirkan ke CV";
                if (PanelButton(toggleText, isAttached ? selectedChoiceStyle : buttonStyle, GUILayout.Height(34)))
                    onToggleAttach();
            }
            else
            {
                GUILayout.Box("Otomatis terlampir di CV", portalSafeBoxStyle);
            }
        }
        else if (activity.HasValue)
        {
            var prev = engine.GetPreview(activity.Value);
            string info = prev.Availability.IsAvailable
                ? $"{prev.StartHour:00}:00 → {prev.EndHour:00}:00  ·  Tenaga {prev.EnergyBefore}→{prev.EnergyAfter}  ·  Tekanan {prev.PressureBefore}→{prev.PressureAfter}"
                : prev.Availability.Reason;
            GUILayout.Label(info, portalSmallStyle);
            GUILayout.Space(4);

            GUI.enabled = prev.Availability.IsAvailable;
            string shortAction = activity.Value.Type == ActivityType.ImproveUiExample
                ? (progressSteps == 0 ? "Bedah Formulir (1/2)" : "Susun Perbandingan (2/2)")
                : (progressSteps == 0 ? "Catat Kasus Uji (1/2)" : "Rekap Laporan Uji (2/2)");
            string btnLabel = $"{shortAction} · {prev.DurationHours} jam";
            if (PanelButton(btnLabel, portalPrimaryBtnStyle, GUILayout.Height(36)))
            {
                pendingRequest = activity.Value;
                scrollPos = Vector2.zero;
            }
            GUI.enabled = true;
        }
        GUILayout.EndArea();
    }
}
