using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using SELA.Core;
using SELA.Narrative;

namespace SELA.UI.Toolkit
{
    /// <summary>
    /// Drives standalone Figma v3 Ending Flow Screens:
    /// 20 (Keputusan Akhir), 20B (Modal Risiko Akses Prima),
    /// 21 (Epilog Hari 8 — Surat Pagi with ScrollView),
    /// 22 (Refleksi & Penutup with Disclaimer + Support text).
    /// </summary>
    public class SelaEndingToolkitView
    {
        readonly VisualElement host;
        readonly VisualTreeAsset decisionUxml;
        readonly VisualTreeAsset riskModalUxml;
        readonly VisualTreeAsset epilogueUxml;
        readonly VisualTreeAsset reflectionUxml;
        readonly Action playClick;
        readonly Action<OfferChoice, EndingType, string> onDecisionConfirmed;
        readonly Action onStartNewGame;
        readonly Action onReturnToMainMenu;

        VisualElement activeContainer;
        VisualElement riskModalContainer;
        string activeKind;
        string lastSyncSig;
        bool showingReflection;
        bool showingRiskModal;

        public bool IsShowingRiskModal => showingRiskModal;
        public void SetShowingReflection(bool value) { showingReflection = value; lastSyncSig = null; }
        public void SetShowingRiskModal(bool value) { showingRiskModal = value; lastSyncSig = null; }

        public SelaEndingToolkitView(
            VisualElement host,
            VisualTreeAsset decisionUxml,
            VisualTreeAsset riskModalUxml,
            VisualTreeAsset epilogueUxml,
            VisualTreeAsset reflectionUxml,
            Action playClick,
            Action<OfferChoice, EndingType, string> onDecisionConfirmed = null,
            Action onStartNewGame = null,
            Action onReturnToMainMenu = null)
        {
            this.host = host;
            this.decisionUxml = decisionUxml;
            this.riskModalUxml = riskModalUxml;
            this.epilogueUxml = epilogueUxml;
            this.reflectionUxml = reflectionUxml;
            this.playClick = playClick;
            this.onDecisionConfirmed = onDecisionConfirmed;
            this.onStartNewGame = onStartNewGame;
            this.onReturnToMainMenu = onReturnToMainMenu;
        }

        public void Hide()
        {
            HideRiskModal();
            if (activeContainer != null)
            {
                activeContainer.RemoveFromHierarchy();
                activeContainer = null;
            }
            activeKind = null;
            lastSyncSig = null;
            showingRiskModal = false;
        }

        void HideRiskModal()
        {
            if (riskModalContainer != null)
            {
                riskModalContainer.RemoveFromHierarchy();
                riskModalContainer = null;
            }
        }

        public bool HandleEscape(GameLoopEngine engine, GameState state)
        {
            if (activeContainer == null) return false;
            if (showingRiskModal)
            {
                playClick?.Invoke();
                showingRiskModal = false;
                HideRiskModal();
                return true;
            }
            if (state != null && state.phase == GamePhase.FinalDecision)
            {
                playClick?.Invoke();
                engine?.ReturnFromFinalDecision();
                return true;
            }
            return false;
        }

        public void Sync(GameLoopEngine engine, GameState state)
        {
            if (engine == null || state == null ||
                (state.phase != GamePhase.FinalDecision && state.phase != GamePhase.Epilogue))
            {
                showingReflection = false;
                Hide();
                return;
            }

            string desired = state.phase == GamePhase.FinalDecision
                ? "Decision"
                : (showingReflection ? "Reflection" : "Epilogue");

            string sig = $"{desired}|{(int)state.offerChoice}|{(int)state.decisionNote}|{(int)state.ending}|{state.day}|{showingRiskModal}|{showingReflection}";
            if (activeKind == desired && activeContainer != null && sig == lastSyncSig)
                return;
            lastSyncSig = sig;

            if (activeKind != desired || activeContainer == null)
            {
                Hide();
                activeKind = desired;
                lastSyncSig = sig;
                var asset = desired == "Decision" ? decisionUxml
                    : desired == "Epilogue" ? epilogueUxml
                    : reflectionUxml;
                if (asset == null) return;
                activeContainer = SelaFigmaUiRuntime.InstantiateScreen(asset, host, stripMockupRoom: false, keepDimOverlay: false);
            }

            if (desired == "Decision") BindDecision(activeContainer, engine, state);
            else if (desired == "Epilogue") BindEpilogue(activeContainer, state);
            else BindReflection(activeContainer, engine, state);

            SelaFigmaUiRuntime.ApplyTextScale(activeContainer, GameSettings.TextScaleMultiplier);
        }

        void BindDecision(VisualElement root, GameLoopEngine engine, GameState state)
        {
            var sr = SelaFigmaUiRuntime.GetScreenRoot(root);
            // v3 Screen 20 children: [0]=sunbeam deco, [1]=folder tab, [2]=centered decision sheet (690px)
            if (sr == null || sr.childCount < 3) return;
            var tab = sr[1];
            var sheet = sr[2];

            var tabLbl = tab.Q<Label>();
            if (tabLbl != null) tabLbl.text = $"KEPUTUSAN AKHIR · HARI {state.day}";

            FitRoomPlate(sheet);

            bool hasLajur = state.HasOffer(CompanyId.StudioLajur);
            bool hasPijar = state.HasOffer(CompanyId.KoperasiPijar);
            bool hasPrima = state.HasOffer(CompanyId.AksesPrima);

            if (sheet.childCount >= 4)
            {
                var optionsList = sheet[1];
                SelaFigmaUiRuntime.ApplyGap(optionsList, 10f, isRow: false);
                if (optionsList.childCount >= 4)
                {
                    BindDecisionOption(
                        optionsList[0], hasLajur, state.offerChoice == OfferChoice.StudioLajur, false,
                        hasLajur ? "Rp 4,8 jt · Hybrid 6 bln · Kontrak Aman" : "Belum ada tawaran masuk",
                        hasLajur ? (state.offerChoice == OfferChoice.StudioLajur ? "✓ DIPILIH" : "TERSEDIA") : "BELUM TERSEDIA",
                        () => { showingRiskModal = false; engine.SetOfferChoice(OfferChoice.StudioLajur); });

                    BindDecisionOption(
                        optionsList[1], hasPijar, state.offerChoice == OfferChoice.KoperasiPijar, false,
                        hasPijar ? "Rp 4,1 jt · Onsite 3 bln · Kontrak Aman" : "Belum ada tawaran masuk",
                        hasPijar ? (state.offerChoice == OfferChoice.KoperasiPijar ? "✓ DIPILIH" : "DITERIMA") : "BELUM TERSEDIA",
                        () => { showingRiskModal = false; engine.SetOfferChoice(OfferChoice.KoperasiPijar); });

                    BindDecisionOption(
                        optionsList[2], true, state.offerChoice == OfferChoice.None, false,
                        "Tiket bus pagi sudah dibeli Ibu · Selalu tersedia",
                        state.offerChoice == OfferChoice.None ? "✓ DIPILIH" : "BUS TGL 08 · PAGI",
                        () => { showingRiskModal = false; engine.WithdrawOfferChoice(); });

                    BindDecisionOption(
                        optionsList[3], hasPrima, state.offerChoice == OfferChoice.AksesPrima, true,
                        hasPrima ? "Hingga Rp 7,5 jt · Tanpa interview · Penalti < 12 bln" : "Belum ada tawaran masuk",
                        hasPrima ? (state.offerChoice == OfferChoice.AksesPrima ? "✓ DIPILIH" : "TAHAN IJAZAH") : "BELUM TERSEDIA",
                        () => engine.SetOfferChoice(OfferChoice.AksesPrima));
                }

                var notesRow = sheet[2];
                SelaFigmaUiRuntime.ApplyGap(notesRow, 10f, isRow: true);
                bool isSafeWork = state.offerChoice == OfferChoice.StudioLajur || state.offerChoice == OfferChoice.KoperasiPijar;
                bool isRisky = state.offerChoice == OfferChoice.AksesPrima;

                notesRow.style.display = isRisky ? DisplayStyle.None : DisplayStyle.Flex;
                if (!isRisky && notesRow.childCount >= 3)
                {
                    var n1 = notesRow[1] as Label;
                    var n2 = notesRow[2] as Label;
                    var t1 = isSafeWork ? DecisionNoteType.WorkMentoringAndScope : DecisionNoteType.HomeOrganizeEvidence;
                    var t2 = isSafeWork ? DecisionNoteType.WorkOvertimeApproval : DecisionNoteType.HomeLimitedSchedule;

                    if (n1 != null)
                    {
                        bool sel1 = state.decisionNote == t1;
                        n1.text = (sel1 ? "✓ " : "○ ") +
                                  (isSafeWork ? "Lingkup & pendampingan" : "Rapikan ulang bukti");
                        n1.style.fontSize = 12;
                        n1.style.flexShrink = 1;
                        n1.style.unityFontStyleAndWeight = sel1 ? FontStyle.Bold : FontStyle.Normal;
                        n1.style.color = sel1 ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.InkDark;
                        SelaFigmaUiRuntime.BindClick(n1, () => engine.SetDecisionNote(t1), playClick);
                    }
                    if (n2 != null)
                    {
                        bool sel2 = state.decisionNote == t2;
                        n2.text = (sel2 ? "✓ " : "○ ") +
                                  (isSafeWork ? "Jam & lembur tertulis" : "Jadwal melamar bertahap");
                        n2.style.fontSize = 12;
                        n2.style.flexShrink = 1;
                        n2.style.unityFontStyleAndWeight = sel2 ? FontStyle.Bold : FontStyle.Normal;
                        n2.style.color = sel2 ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.InkDark;
                        SelaFigmaUiRuntime.BindClick(n2, () => engine.SetDecisionNote(t2), playClick);
                    }
                }

                var footerBtns = SelaFigmaUiRuntime.FindAllButtons(sheet[3]);
                var backBtn = footerBtns.Count >= 1 ? footerBtns[0] : SelaFigmaUiRuntime.FindButtonContaining(sheet, "Kembali");
                var lockBtn = footerBtns.Count >= 2 ? footerBtns[1] : SelaFigmaUiRuntime.FindButtonContaining(sheet, "Kunci");
                if (backBtn != null) backBtn.text = "← Kembali ke Kamar";
                SelaFigmaUiRuntime.BindButton(backBtn, () => engine.ReturnFromFinalDecision(), playClick);

                bool ready = isRisky || state.decisionNote != DecisionNoteType.None;
                if (lockBtn != null)
                {
                    lockBtn.SetEnabled(ready);
                    lockBtn.text = ready ? "Kunci Pilihan Akhir →" : "Pilih 1 Catatan Dulu";
                    SelaFigmaUiRuntime.BindButton(lockBtn, () =>
                    {
                        if (state.offerChoice == OfferChoice.AksesPrima)
                        {
                            showingRiskModal = true;
                        }
                        else
                        {
                            CommitDecisionWithTransition(engine, state);
                        }
                    }, playClick);
                }
            }

            // Standalone 20B Modal Risiko Akses Prima
            if (showingRiskModal && riskModalUxml != null)
            {
                if (riskModalContainer == null)
                {
                    riskModalContainer = SelaFigmaUiRuntime.InstantiateScreen(riskModalUxml, host, stripMockupRoom: false, keepDimOverlay: false);
                    var rsr = SelaFigmaUiRuntime.GetScreenRoot(riskModalContainer);
                    if (rsr != null) rsr.style.backgroundColor = SelaFigmaUiRuntime.BackdropDim;

                    var modalCancel = SelaFigmaUiRuntime.FindButtonExact(riskModalContainer, "Batal");
                    var modalConfirm = SelaFigmaUiRuntime.FindButtonContaining(riskModalContainer, "Saya Paham");
                    if (modalCancel != null && modalCancel.parent != null)
                        SelaFigmaUiRuntime.ApplyGap(modalCancel.parent, 12f, isRow: true);
                    SelaFigmaUiRuntime.BindButton(modalCancel, () =>
                    {
                        showingRiskModal = false;
                        HideRiskModal();
                    }, playClick);
                    SelaFigmaUiRuntime.BindButton(modalConfirm, () =>
                    {
                        showingRiskModal = false;
                        HideRiskModal();
                        engine.SetDecisionNote(DecisionNoteType.RiskyOfferAcknowledged);
                        CommitDecisionWithTransition(engine, state);
                    }, playClick);

                    // Space out warning header + 3 numbered warning rows cleanly
                    var card = rsr != null && rsr.childCount > 0 ? rsr[0] : null;
                    if (card != null && card.childCount >= 2)
                    {
                        if (card[0].childCount > 0 && card[0][0].childCount > 0)
                            SelaFigmaUiRuntime.ApplyGap(card[0][0][0], 8f, isRow: true);
                        SelaFigmaUiRuntime.ApplyGap(card[1], 8f, isRow: false);
                        for (int r = 0; r < card[1].childCount; r++)
                            SelaFigmaUiRuntime.ApplyGap(card[1][r], 10f, isRow: true);
                    }

                    SelaFigmaUiRuntime.ApplyTextScale(riskModalContainer, GameSettings.TextScaleMultiplier);
                }
                riskModalContainer.BringToFront();
            }
            else
            {
                HideRiskModal();
            }
        }

        void CommitDecisionWithTransition(GameLoopEngine engine, GameState state)
        {
            if (engine == null || state == null) return;
            if (engine.ConfirmFinalDecision())
                onDecisionConfirmed?.Invoke(state.offerChoice, state.ending, NarrativeContent.GetEpilogueTitle(state));
        }

        void BindDecisionOption(VisualElement row, bool available, bool selected, bool isRisky, string subtitleText, string badgeText, Action onSelect)
        {
            if (row == null) return;
            row.style.opacity = available ? 1f : 0.5f;

            // Left column: [0]=Title, [1]=Subtitle
            if (row.childCount >= 1)
            {
                row[0].style.flexShrink = 1;
                row[0].style.marginRight = 10;
                var leftLabels = row[0].Query<Label>().ToList();
                if (leftLabels.Count >= 1)
                {
                    leftLabels[0].style.fontSize = 15.5f;
                    leftLabels[0].style.whiteSpace = WhiteSpace.Normal;
                }
                if (leftLabels.Count >= 2 && !string.IsNullOrEmpty(subtitleText))
                {
                    leftLabels[1].style.fontSize = 12.5f;
                    leftLabels[1].style.whiteSpace = WhiteSpace.Normal;
                    leftLabels[1].text = subtitleText;
                }
            }

            // Right column: InkStamp + StatusBadge
            if (row.childCount >= 2)
            {
                row[1].style.flexShrink = 0;
                SelaFigmaUiRuntime.ApplyGap(row[1], 6f, isRow: true);
                var safeStamp = row[1].Q(className: "sela-craft-inkstamp-safe");
                if (safeStamp != null) safeStamp.style.display = available ? DisplayStyle.Flex : DisplayStyle.None;
                var riskyStamp = row[1].Q(className: "sela-craft-inkstamp-risky");
                if (riskyStamp != null) riskyStamp.style.display = available ? DisplayStyle.Flex : DisplayStyle.None;

                // Update last label inside right column (the status badge, NOT the inkstamp)
                var rightLabels = row[1].Query<Label>().ToList();
                if (rightLabels.Count > 0 && !string.IsNullOrEmpty(badgeText))
                    rightLabels[rightLabels.Count - 1].text = badgeText;
            }

            row.style.borderTopWidth = selected ? 2.5f : 1.2f;
            row.style.borderRightWidth = selected ? 2.5f : 1.2f;
            row.style.borderBottomWidth = selected ? 2.5f : 1.2f;
            row.style.borderLeftWidth = selected ? 2.5f : 1.2f;
            row.style.borderTopColor = selected ? SelaFigmaUiRuntime.FocusBlue : (isRisky ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.PaperBorder);
            row.style.borderRightColor = selected ? SelaFigmaUiRuntime.FocusBlue : (isRisky ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.PaperBorder);
            row.style.borderBottomColor = selected ? SelaFigmaUiRuntime.FocusBlue : (isRisky ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.PaperBorder);
            row.style.borderLeftColor = selected ? SelaFigmaUiRuntime.FocusBlue : (isRisky ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.PaperBorder);
            row.style.backgroundColor = selected ? SelaFigmaUiRuntime.SageSoft : (isRisky ? SelaFigmaUiRuntime.RiskSoft : SelaFigmaUiRuntime.CardPaper);

            SelaFigmaUiRuntime.BindClick(row, available ? onSelect : null, playClick);
        }

        void BindEpilogue(VisualElement root, GameState state)
        {
            var sr = SelaFigmaUiRuntime.GetScreenRoot(root);
            var card = sr != null && sr.childCount >= 4 ? sr[3] : null;
            if (card != null)
            {
                SelaFigmaUiRuntime.ApplyGap(card, 18f, isRow: false);
                if (card.childCount > 0) SelaFigmaUiRuntime.ApplyGap(card[0], 10f, isRow: false);
            }

            var title = SelaFigmaUiRuntime.FindLabelContaining(root, "Langkah Pertama")
                        ?? (card != null && card.childCount > 0 && card[0].childCount >= 2 ? card[0][1] as Label : null);
            if (title != null) title.text = NarrativeContent.GetEpilogueTitle(state);

            var badges = root.Query<Label>("text-0").ToList();
            if (badges.Count >= 4)
            {
                string choiceBadge = state.offerChoice switch
                {
                    OfferChoice.StudioLajur => "STUDIO LAJUR · DITERIMA",
                    OfferChoice.KoperasiPijar => "KOPERASI PIJAR · DITERIMA",
                    OfferChoice.AksesPrima => "AKSES PRIMA · BERISIKO",
                    _ => "PULANG · TIKET BUS TGL 08"
                };
                badges[1].text = choiceBadge;
                badges[2].text = $"BUKTI CV: {state.EvidenceSummary.Replace(", ", " · ")}";
                badges[3].text = state.ending == EndingType.KontrakYangMengunci ? "KONTRAK BERISIKO" : "KEPUTUSAN SADAR";
            }

            // Populate scrollable letter body inside EpilogueBodyScroll's figma-content
            var scrollContent = SelaFigmaUiRuntime.FindScrollContent(root);
            if (scrollContent != null)
            {
                scrollContent.Clear();
                string fullBody = NarrativeContent.GetEpilogueBody(state);
                string[] paragraphs = fullBody.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < paragraphs.Length; i++)
                {
                    var p = new Label(paragraphs[i].Trim());
                    p.style.width = 756;
                    p.style.fontSize = 18;
                    p.style.whiteSpace = WhiteSpace.Normal;
                    p.style.color = i == 0 ? SelaFigmaUiRuntime.InkDark : SelaFigmaUiRuntime.MutedInk;
                    if (i > 0) p.style.marginTop = 16;
                    scrollContent.Add(p);
                }
            }

            FitRoomPlate(root);

            var nextBtn = SelaFigmaUiRuntime.FindButtonContaining(root, "Refleksi");
            if (nextBtn != null) nextBtn.text = "Lanjut ke Refleksi →";
            SelaFigmaUiRuntime.BindButton(nextBtn, () => showingReflection = true, playClick);
        }

        static void FitRoomPlate(VisualElement root)
        {
            var plate = root?.Q(className: "sela-motif-room07plate");
            if (plate == null) return;
            var lbl = plate.Q<Label>("text-0") ?? plate.Q<Label>();
            if (lbl != null)
            {
                lbl.style.fontSize = 9.5f;
                lbl.style.letterSpacing = 0.2f;
            }
        }

        void BindReflection(VisualElement root, GameLoopEngine engine, GameState state)
        {
            int rifts = (state.IsRiftSolved(1) ? 1 : 0) + (state.IsRiftSolved(2) ? 1 : 0) + (state.IsRiftSolved(3) ? 1 : 0);
            int evCount = (state.hasE0 ? 1 : 0) + (state.hasE1 ? 1 : 0) + (state.hasE2 ? 1 : 0);

            var sr = SelaFigmaUiRuntime.GetScreenRoot(root);
            var mainSheet = sr != null && sr.childCount > 0 ? sr[0] : null;
            var cardsRow = mainSheet != null && mainSheet.childCount >= 2 ? mainSheet[1] : null;
            if (cardsRow != null && cardsRow.childCount >= 3)
            {
                SelaFigmaUiRuntime.ApplyGap(cardsRow, 25f, isRow: true);

                var c0Labels = cardsRow[0].Query<Label>().ToList();
                var c0Badge = cardsRow[0].Q<Label>("text-0");
                if (c0Badge != null)
                {
                    c0Badge.text = state.offerChoice switch
                    {
                        OfferChoice.StudioLajur => "STUDIO LAJUR",
                        OfferChoice.KoperasiPijar => "KOPERASI PIJAR",
                        OfferChoice.AksesPrima => "AKSES PRIMA",
                        _ => "PULANG"
                    };
                }
                if (c0Labels.Count >= 3) c0Labels[2].text = $"{state.day} HARI";

                var c1Labels = cardsRow[1].Query<Label>().ToList();
                var c1Badge = cardsRow[1].Q<Label>("text-0");
                if (c1Badge != null) c1Badge.text = evCount > 0 ? state.EvidenceSummary.Replace(", ", " · ") + " AKTIF" : "BELUM ADA BUKTI";
                if (c1Labels.Count >= 3) c1Labels[2].text = $"{evCount} / 3";

                var c2Labels = cardsRow[2].Query<Label>().ToList();
                var c2Badge = cardsRow[2].Q<Label>("text-0");
                if (c2Badge != null) c2Badge.text = rifts == 0 ? "TENANG" : "TERJAGA";
                if (c2Labels.Count >= 3) c2Labels[2].text = $"{rifts} / 3";
            }

            // Populate both DisclaimerText & SupportText in the footer reflection strip
            var noteBox = mainSheet != null && mainSheet.childCount >= 3 ? mainSheet[2] : null;
            if (noteBox != null && noteBox.childCount >= 2)
            {
                var notesCol = noteBox[0];
                SelaFigmaUiRuntime.ApplyGap(notesCol, 4f, isRow: false);
                var noteLabels = notesCol.Query<Label>().ToList();
                if (noteLabels.Count >= 1) noteLabels[0].text = NarrativeContent.ReflectionDisclaimer;
                if (noteLabels.Count >= 2) noteLabels[1].text = NarrativeContent.ReflectionSupport;

                var endBadge = noteBox[1].Q<Label>("text-0");
                if (endBadge != null)
                {
                    endBadge.text = state.ending switch
                    {
                        EndingType.MulaiDenganBatas => "AKHIR AMAN",
                        EndingType.KontrakYangMengunci => "AKHIR BERISIKO",
                        _ => "PULANG SEMENTARA"
                    };
                }
            }

            FitRoomPlate(root);

            var btnEpilog = SelaFigmaUiRuntime.FindButtonContaining(root, "Epilog");
            var btnReview = SelaFigmaUiRuntime.FindButtonContaining(root, "Tinjau");
            var btnNew = SelaFigmaUiRuntime.FindButtonContaining(root, "Mulai Baru");
            var btnMenu = SelaFigmaUiRuntime.FindButtonContaining(root, "Menu Utama");

            // Hide "Epilog" and "Tinjau Keputusan" on Reflection screen; center remaining actions cleanly
            if (btnEpilog != null) btnEpilog.style.display = DisplayStyle.None;
            if (btnReview != null) btnReview.style.display = DisplayStyle.None;
            if (btnEpilog != null && btnEpilog.parent != null)
                btnEpilog.parent.style.display = DisplayStyle.None;

            if (btnNew != null && btnNew.parent != null)
            {
                SelaFigmaUiRuntime.ApplyGap(btnNew.parent, 14f, isRow: true);
                if (btnNew.parent.parent != null)
                    btnNew.parent.parent.style.justifyContent = Justify.Center;
            }

            SelaFigmaUiRuntime.BindButton(btnNew, () =>
            {
                if (onStartNewGame != null)
                {
                    onStartNewGame.Invoke();
                    return;
                }
                showingReflection = false;
                GameSettings.PendingBootMode = BootLoadMode.NewGame;
                SceneManager.LoadScene(GameLoopController.MainGameplaySceneName);
            }, playClick);

            SelaFigmaUiRuntime.BindButton(btnMenu, () =>
            {
                if (onReturnToMainMenu != null)
                {
                    onReturnToMainMenu.Invoke();
                    return;
                }
                showingReflection = false;
                Time.timeScale = 1f;
                PlayerInteractor.Blocked = false;
                UnityEngine.Cursor.lockState = CursorLockMode.None;
                UnityEngine.Cursor.visible = true;
                SceneManager.LoadScene("MainMenu");
            }, playClick);
        }
    }
}
