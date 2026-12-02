using System;
using UnityEngine;
using UnityEngine.UIElements;
using SELA.Core;
using SELA.Narrative;

namespace SELA.UI.Toolkit
{
    /// <summary>
    /// Drives Figma Room Station Screens:
    /// 11 (Papan Bukti), 12 (Kalender 7 Hari), 13 (Catatan Raka [Tab]), 14 (Map Tawaran).
    /// </summary>
    public class SelaStationsToolkitView
    {
        readonly VisualElement host;
        readonly VisualTreeAsset boardUxml;
        readonly VisualTreeAsset calendarUxml;
        readonly VisualTreeAsset notesUxml;
        readonly VisualTreeAsset offerFolderUxml;
        readonly Action playClick;

        VisualElement activeContainer;
        string activeKind;

        public SelaStationsToolkitView(
            VisualElement host,
            VisualTreeAsset boardUxml,
            VisualTreeAsset calendarUxml,
            VisualTreeAsset notesUxml,
            VisualTreeAsset offerFolderUxml,
            Action playClick)
        {
            this.host = host;
            this.boardUxml = boardUxml;
            this.calendarUxml = calendarUxml;
            this.notesUxml = notesUxml;
            this.offerFolderUxml = offerFolderUxml;
            this.playClick = playClick;
        }

        public void Hide()
        {
            if (activeContainer != null)
            {
                activeContainer.RemoveFromHierarchy();
                activeContainer = null;
            }
            activeKind = null;
        }

        public void Sync(string section, CoreLoopDebugUI ui, GameLoopEngine engine, GameState state)
        {
            if (string.IsNullOrEmpty(section) || state == null || engine == null)
            {
                Hide();
                return;
            }

            string kind = NormalizeStation(section);
            if (kind == null)
            {
                Hide();
                return;
            }

            if (activeKind != kind || activeContainer == null)
            {
                Hide();
                activeKind = kind;
                VisualTreeAsset asset = kind == "Board" ? boardUxml
                    : kind == "Calendar" ? calendarUxml
                    : kind == "Notes" ? notesUxml
                    : offerFolderUxml;

                if (asset == null) return;
                activeContainer = SelaFigmaUiRuntime.InstantiateScreen(asset, host, stripMockupRoom: false, keepDimOverlay: false);
                var sr = SelaFigmaUiRuntime.GetScreenRoot(activeContainer);
                sr.style.backgroundColor = SelaFigmaUiRuntime.BackdropDim;

                var closeBtn = SelaFigmaUiRuntime.FindButtonContaining(activeContainer, "Tutup");
                SelaFigmaUiRuntime.BindButton(closeBtn, () => ui.ToolkitClosePanel(), playClick);
            }

            if (kind == "Board") BindBoard(activeContainer, ui, engine, state);
            else if (kind == "Calendar") BindCalendar(activeContainer, state);
            else if (kind == "Notes") BindNotes(activeContainer, state);
            else if (kind == "Offers") BindOfferFolder(activeContainer, ui, engine, state);

            SelaFigmaUiRuntime.ApplyTextScale(activeContainer, GameSettings.TextScaleMultiplier);
        }

        static string NormalizeStation(string section)
        {
            if (section == "EvidenceBoard") return "Board";
            if (section == "Calendar") return "Calendar";
            if (section == "Notes" || section == "Overview") return "Notes";
            if (section == "BagAndOffers") return "Offers";
            return null;
        }

        // --- Screen 11: Papan Bukti ---
        void BindBoard(VisualElement root, CoreLoopDebugUI ui, GameLoopEngine engine, GameState state)
        {
            var headerSlip = root.Q(className: "boardlabelslip-vars");
            if (headerSlip != null)
            {
                SelaFigmaUiRuntime.ApplyGap(headerSlip, 12f, isRow: true);
                var cvBadge = headerSlip.Q<Label>("text-0");
                if (cvBadge != null) cvBadge.text = $"CV: {state.EvidenceSummary.Replace(", ", " · ")}";
            }

            // E0 card (grindable 2 stages, attachable to CV once complete)
            var cardE0 = root.Q(className: "card-e0-vars");
            if (cardE0 != null)
            {
                cardE0.style.height = StyleKeyword.Auto;
                SelaFigmaUiRuntime.ApplyGap(cardE0, 6f, isRow: false);
                var stamp0 = cardE0.Q(className: "sela-craft-inkstamp-safe")?.Q<Label>("text-0") ?? cardE0.Q<Label>("text-0");
                var desc0 = cardE0.Q<Label>(className: "perbaikan-formulir-pendaftaran-kampus-backend-dibantu-arman-vars");
                var chip0 = cardE0.Q(className: "sela-chip-statdelta-energyup")?.Q<Label>("text-0");
                var btn0 = cardE0.Q<Button>();

                if (state.hasE0)
                {
                    if (stamp0 != null) stamp0.text = state.cvDraft.attachE0 ? "DI CV" : "SELESAI";
                    if (chip0 != null) chip0.text = "E0 SIAP (2/2)";
                    if (desc0 != null) desc0.text = "Dokumentasi formulir pendaftaran kampus sudah rapi dan siap dilampirkan.";
                    if (btn0 != null)
                    {
                        btn0.RemoveFromClassList("sela-button-subtle");
                        btn0.RemoveFromClassList("sela-button-disabled");
                        btn0.RemoveFromClassList("sela-button-primary");
                        btn0.RemoveFromClassList("sela-button-secondary");
                        btn0.AddToClassList(state.cvDraft.attachE0 ? "sela-button-secondary" : "sela-button-primary");
                        btn0.SetEnabled(true);
                        btn0.text = state.cvDraft.attachE0 ? "Lepas dari CV" : "Pasang di CV";
                        SelaFigmaUiRuntime.BindButton(btn0, () =>
                        {
                            engine.UpdateCvDraft(state.cvDraft.claim1, state.cvDraft.claim2, !state.cvDraft.attachE0, state.cvDraft.attachE1, state.cvDraft.attachE2);
                        }, playClick);
                    }
                }
                else
                {
                    var req0 = new ActivityRequest(ActivityType.PrepareCollegeProject);
                    var prev0 = engine.GetPreview(req0);
                    if (stamp0 != null) stamp0.text = state.e0Progress == 0 ? "BELUM SELESAI" : "1 DARI 2";
                    if (chip0 != null) chip0.text = "2 JAM · -1 TENAGA · +1 TEKANAN";
                    if (desc0 != null)
                        desc0.text = prev0.Availability.IsAvailable
                            ? "Kumpulkan & susun dokumentasi formulir proyek kuliah bersama Arman."
                            : prev0.Availability.Reason;
                    if (btn0 != null)
                    {
                        btn0.RemoveFromClassList("sela-button-subtle");
                        btn0.RemoveFromClassList("sela-button-disabled");
                        btn0.RemoveFromClassList("sela-button-primary");
                        btn0.RemoveFromClassList("sela-button-secondary");
                        btn0.AddToClassList(prev0.Availability.IsAvailable ? "sela-button-primary" : "sela-button-disabled");
                        btn0.SetEnabled(prev0.Availability.IsAvailable);
                        btn0.text = prev0.Availability.IsAvailable
                            ? (state.e0Progress == 0 ? "Mulai Susun (2 jam)" : "Selesaikan (2 jam)")
                            : "Belum Tersedia";
                        SelaFigmaUiRuntime.BindButton(btn0, () => ui.ToolkitRequestActivity(req0), playClick);
                    }
                }
            }

            // E1 card
            var cardE1 = root.Q(className: "card-e1-vars");
            if (cardE1 != null)
            {
                cardE1.style.height = StyleKeyword.Auto;
                SelaFigmaUiRuntime.ApplyGap(cardE1, 6f, isRow: false);
                var stamp = cardE1.Q<Label>("text-0");
                var desc = cardE1.Q<Label>(className: "tahap-2-2-uji-pesan-error-rapikan-label-sebelum-sesudah-vars");
                var btn1 = cardE1.Q<Button>();

                if (state.hasE1)
                {
                    if (stamp != null) stamp.text = state.cvDraft.attachE1 ? "DI CV" : "SELESAI";
                    if (desc != null) desc.text = "Contoh perbandingan label dan pesan error sudah rapi.";
                    if (btn1 != null)
                    {
                        btn1.SetEnabled(true);
                        btn1.text = state.cvDraft.attachE1 ? "Lepas dari CV" : "Pasang di CV";
                        SelaFigmaUiRuntime.BindButton(btn1, () =>
                        {
                            engine.UpdateCvDraft(state.cvDraft.claim1, state.cvDraft.claim2, !state.cvDraft.attachE1, state.cvDraft.attachE2);
                        }, playClick);
                    }
                }
                else
                {
                    var req = new ActivityRequest(ActivityType.ImproveUiExample);
                    var prev = engine.GetPreview(req);
                    if (stamp != null) stamp.text = state.e1Progress == 0 ? "BELUM SELESAI" : "1 DARI 2";
                    if (desc != null)
                        desc.text = prev.Availability.IsAvailable
                            ? "Rapikan label formulir dan contoh pesan error sebelum-sesudah."
                            : prev.Availability.Reason;
                    if (btn1 != null)
                    {
                        btn1.SetEnabled(prev.Availability.IsAvailable);
                        btn1.text = prev.Availability.IsAvailable
                            ? (state.e1Progress == 0 ? "Mulai Rapikan (2 jam)" : "Selesaikan (2 jam)")
                            : "Belum Tersedia";
                        SelaFigmaUiRuntime.BindButton(btn1, () => ui.ToolkitRequestActivity(req), playClick);
                    }
                }
            }

            // E2 card
            var cardE2 = root.Q(className: "card-e2-vars");
            if (cardE2 != null)
            {
                SelaFigmaUiRuntime.ApplyGap(cardE2, 10f, isRow: false);
                var desc = cardE2.Q<Label>(className: "_3-kasus-uji-kolom-kosong-format-salah-dan-data-valid-vars");
                var chip = cardE2.Q<Label>("text-0");
                var btn2 = cardE2.Q<Button>();

                if (state.hasE2)
                {
                    if (chip != null) chip.text = state.cvDraft.attachE2 ? "DI CV" : "SELESAI";
                    if (desc != null) desc.text = "Catatan 3 kasus uji manual sudah lengkap dan siap dilampirkan.";
                    if (btn2 != null)
                    {
                        btn2.RemoveFromClassList("sela-button-disabled");
                        btn2.AddToClassList(state.cvDraft.attachE2 ? "sela-button-secondary" : "sela-button-primary");
                        btn2.SetEnabled(true);
                        btn2.text = state.cvDraft.attachE2 ? "Lepas dari CV" : "Pasang di CV";
                        SelaFigmaUiRuntime.BindButton(btn2, () =>
                        {
                            engine.UpdateCvDraft(state.cvDraft.claim1, state.cvDraft.claim2, state.cvDraft.attachE1, !state.cvDraft.attachE2);
                        }, playClick);
                    }
                }
                else
                {
                    var req = new ActivityRequest(ActivityType.CompleteTestNotes);
                    var prev = engine.GetPreview(req);
                    if (chip != null) chip.text = state.day < 2 ? "HARI 2+" : (state.e2Progress == 0 ? "BELUM SELESAI" : "1 DARI 2");
                    if (desc != null)
                        desc.text = prev.Availability.IsAvailable
                            ? "Catat 3 kasus uji formulir: kolom kosong, format salah, dan data valid."
                            : prev.Availability.Reason;
                    if (btn2 != null)
                    {
                        btn2.SetEnabled(prev.Availability.IsAvailable);
                        btn2.RemoveFromClassList("sela-button-disabled");
                        btn2.RemoveFromClassList("sela-button-primary");
                        btn2.AddToClassList(prev.Availability.IsAvailable ? "sela-button-primary" : "sela-button-disabled");
                        btn2.text = prev.Availability.IsAvailable
                            ? (state.e2Progress == 0 ? "Mulai Catat (2 jam)" : "Selesaikan (2 jam)")
                            : (state.day < 2 ? "Tersedia Hari 2" : "Belum Tersedia");
                        SelaFigmaUiRuntime.BindButton(btn2, () => ui.ToolkitRequestActivity(req), playClick);
                    }
                }
            }
        }

        // --- Screen 12: Kalender 7 Hari ---
        void BindCalendar(VisualElement root, GameState state)
        {
            var sub = root.Q<Label>(className: "hari-2-11-00-pagi-vars");
            if (sub != null) sub.text = $"Hari {state.day} · {state.FormattedTime} ({state.session})";

            var cal = root.Q(className: "wallcalendar-vars");
            if (cal != null && cal.childCount >= 3)
            {
                var gridWrap = cal[2];
                SelaFigmaUiRuntime.ApplyGap(gridWrap, 12f, isRow: false);
                for (int r = 0; r < gridWrap.childCount; r++)
                    SelaFigmaUiRuntime.ApplyGap(gridWrap[r], 12f, isRow: true);
            }

            string[] classes = { "hari_01-vars", "hari_02-vars", "hari_03-vars", "hari_04-vars", "hari_05-vars", "hari_06-vars", "hari_07-vars" };
            for (int d = 1; d <= 7; d++)
            {
                var cell = root.Q(className: classes[d - 1]);
                if (cell == null) continue;
                SelaFigmaUiRuntime.ApplyGap(cell, 8f, isRow: false);

                bool isToday = d == state.day;
                bool isPast = d < state.day;
                cell.style.borderTopWidth = isToday ? 2.5f : 1f;
                cell.style.borderRightWidth = isToday ? 2.5f : 1f;
                cell.style.borderBottomWidth = isToday ? 2.5f : 1f;
                cell.style.borderLeftWidth = isToday ? 2.5f : 1f;
                cell.style.borderTopColor = isToday ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
                cell.style.borderRightColor = isToday ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
                cell.style.borderBottomColor = isToday ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
                cell.style.borderLeftColor = isToday ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
                cell.style.backgroundColor = isToday ? SelaFigmaUiRuntime.AmberSoft : (isPast ? SelaFigmaUiRuntime.PaperFold : SelaFigmaUiRuntime.CardPaper);

                var badge = cell.Q<Label>("text-0");
                if (badge != null)
                {
                    if (isToday) badge.text = "HARI INI";
                    else if (isPast) badge.text = "SELESAI";
                    else if (state.HasScheduledInterviewOn(d, out _)) badge.text = "INTERVIEW";
                    else if (d == 3) badge.text = "BUKA";
                    else if (d == 4) badge.text = "FINAL";
                    else if (d == 5) badge.text = "TUTUP";
                    else if (d == 7) badge.text = "AKHIR";
                    else badge.text = "SEWA";
                }

                // Update day description dynamically so Day 1/2 never show fake unscheduled interviews
                var cellLabels = cell.Query<Label>().ToList();
                Label descLbl = cellLabels.Count > 0 ? cellLabels[cellLabels.Count - 1] : null;
                if (descLbl != null && descLbl != badge)
                {
                    descLbl.style.whiteSpace = WhiteSpace.Normal;
                    if (state.HasScheduledInterviewOn(d, out CompanyId ivCo))
                    {
                        string ivName = ivCo == CompanyId.StudioLajur ? "Nara (Studio Lajur)" : "Bagas (Koperasi Pijar)";
                        descLbl.text = $"13:00 · Interview {ivName}";
                    }
                    else
                    {
                        descLbl.text = d switch
                        {
                            1 => state.hasE1 ? "E1 selesai · Siap melamar Studio Lajur" : "Mulai rapikan E1 & cek pesan Ibu",
                            2 => state.applicationA.status == ApplicationStatus.Offered ? "Tawaran Studio Lajur masuk"
                                 : "E2 mulai terbuka · Siapkan portofolio",
                            3 => "Koperasi Pijar buka · Studio Lajur tutup 22:00",
                            4 => "Map Tawaran aktif · Akses Prima masuk",
                            5 => "Koperasi Pijar tutup 22:00 · Pesan Ibu",
                            6 => "Sisa 2 hari di Kamar 07 · Cek tawaran",
                            7 => "Hari terakhir sewa kamar kos",
                            _ => descLbl.text
                        };
                    }
                }
            }
        }

        // --- Screen 13: Catatan Raka [Tab] ---
        void BindNotes(VisualElement root, GameState state)
        {
            var book = root.Q(className: "opennotebook-vars");
            if (book != null && book.childCount >= 3)
            {
                SelaFigmaUiRuntime.ApplyGap(book[0], 12f, isRow: false);
                SelaFigmaUiRuntime.ApplyGap(book[2], 12f, isRow: false);
            }

            var headerLbl = root.Q<Label>(className: "catatan-raka-hari-2-11-00-vars");
            if (headerLbl != null) headerLbl.text = $"CATATAN RAKA  ·  HARI {state.day} ({state.FormattedTime})";

            var objLbl = root.Q<Label>(className: "hadiri-interview-studio-lajur-pukul-13-00-di-laptop-vars");
            if (objLbl != null) objLbl.text = ComputeCurrentObjective(state);

            var e0Row = root.Q(className: "e0-proyek-kuliah-dasar-vars");
            if (e0Row != null)
            {
                var b = e0Row.Q<Label>("text-0");
                if (b != null) b.text = state.hasE0 ? (state.cvDraft.attachE0 ? "Terpasang" : "Selesai") : $"{state.e0Progress}/2";
            }
            var e1Row = root.Q(className: "e1-perbandingan-antarmuka-vars");
            if (e1Row != null)
            {
                var b = e1Row.Q<Label>("text-0");
                if (b != null) b.text = state.hasE1 ? (state.cvDraft.attachE1 ? "Terpasang" : "Selesai") : $"{state.e1Progress}/2";
            }
            var e2Row = root.Q(className: "e2-catatan-pengujian-manual-vars");
            if (e2Row != null)
            {
                var b = e2Row.Q<Label>("text-0");
                if (b != null) b.text = state.hasE2 ? (state.cvDraft.attachE2 ? "Terpasang" : "Selesai") : $"{state.e2Progress}/2 · Hari 2+";
            }

            UpdateCompanyNoteRow(root.Q(className: "studio-lajur-vars"), state, CompanyId.StudioLajur);
            UpdateCompanyNoteRow(root.Q(className: "koperasi-pijar-vars"), state, CompanyId.KoperasiPijar);
            UpdateCompanyNoteRow(root.Q(className: "akses-prima-vars"), state, CompanyId.AksesPrima);
        }

        static void UpdateCompanyNoteRow(VisualElement row, GameState state, CompanyId company)
        {
            if (row == null) return;
            var badge = row.Q<Label>("text-0");
            var verif = state.GetVerification(company);
            string verifLabel = verif != null && verif.isVerified
                ? (company == CompanyId.AksesPrima ? "Verifikasi: Berisiko" : "Verifikasi: Selesai")
                : "Verifikasi: Belum dicek";

            // Update subtitle row dynamically (avoid hardcoded "Verifikasi: Aman" before verifying!)
            var rowLabels = row.Query<Label>().ToList();
            for (int i = 0; i < rowLabels.Count; i++)
            {
                var l = rowLabels[i];
                if (l == badge || l.text == null) continue;
                if (l.text.Contains("Tutup Hari") || l.text.Contains("Buka Hari") || l.text.Contains("Masuk Hari"))
                {
                    l.text = company switch
                    {
                        CompanyId.StudioLajur => $"Tutup Hari 3, 22:00 · {verifLabel}",
                        CompanyId.KoperasiPijar => $"Buka H3 – H5, 22:00 · {verifLabel}",
                        _ => state.day >= 4 ? $"Tanpa interview · {verifLabel}" : "Masuk Hari 4 · Tanpa interview"
                    };
                    break;
                }
            }

            if (badge == null) return;

            if (company == CompanyId.AksesPrima)
            {
                badge.text = state.HasOffer(CompanyId.AksesPrima) ? "Tawaran Masuk" : "Masuk Hari 4";
                return;
            }
            var app = state.GetApplication(company);
            badge.text = app.status switch
            {
                ApplicationStatus.Offered => "Diterima",
                ApplicationStatus.Scheduled => $"Interview H{app.interviewDay} · 13:00",
                ApplicationStatus.Rejected => "Ditolak",
                _ => company == CompanyId.KoperasiPijar && state.day < 3 ? "Buka Hari 3" : "Terbuka"
            };
        }

        // --- Screen 14: Map Tawaran ---
        void BindOfferFolder(VisualElement root, CoreLoopDebugUI ui, GameLoopEngine engine, GameState state)
        {
            var body = root.Q(className: "manilafolderbody-vars");
            if (body != null)
            {
                SelaFigmaUiRuntime.ApplyGap(body, 14f, isRow: false);
                if (body.childCount >= 4)
                {
                    SelaFigmaUiRuntime.ApplyGap(body[2], 14f, isRow: true);
                    SelaFigmaUiRuntime.ApplyGap(body[3], 14f, isRow: true);
                }
            }

            BindOfferCard(root.Q(className: "studio-lajur-vars-3"), state, engine, OfferChoice.StudioLajur, state.HasOffer(CompanyId.StudioLajur), false);
            BindOfferCard(root.Q(className: "koperasi-pijar-vars-3"), state, engine, OfferChoice.KoperasiPijar, state.HasOffer(CompanyId.KoperasiPijar), false);
            BindOfferCard(root.Q(className: "akses-prima-vars-3"), state, engine, OfferChoice.AksesPrima, state.HasOffer(CompanyId.AksesPrima), true);

            // Bus Ticket Stub (Pulang ke Rumah)
            var busCard = root.Q(className: "busticketstub-vars");
            if (busCard != null)
            {
                bool selected = state.offerChoice == OfferChoice.None;
                busCard.style.borderTopColor = selected ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.InkDark;
                busCard.style.borderRightColor = selected ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.InkDark;
                busCard.style.borderBottomColor = selected ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.InkDark;
                busCard.style.borderLeftColor = selected ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.InkDark;
                var btn = busCard.Q<Button>();
                if (btn != null)
                {
                    btn.text = selected ? "✓ Dipilih" : "Pilih Pulang";
                    btn.RemoveFromClassList("sela-button-primary");
                    btn.RemoveFromClassList("sela-button-secondary");
                    btn.AddToClassList(selected ? "sela-button-primary" : "sela-button-secondary");
                    SelaFigmaUiRuntime.BindButton(btn, () => engine.WithdrawOfferChoice(), playClick);
                }
            }

            // Footer: active choice + FinalPrep button
            var footer = root.Q(className: "folderfooter-vars");
            if (footer != null)
            {
                var choiceLbl = footer.Q<Label>(className: "pilihan-sementara-studio-lajur-vars");
                if (choiceLbl != null)
                {
                    if (choiceLbl.parent != null) SelaFigmaUiRuntime.ApplyGap(choiceLbl.parent, 12f, isRow: true);
                    string name = state.offerChoice switch
                    {
                        OfferChoice.StudioLajur => "Studio Lajur",
                        OfferChoice.KoperasiPijar => "Koperasi Pijar",
                        OfferChoice.AksesPrima => "Akses Prima (Berisiko)",
                        _ => "Pulang ke Rumah (Tiket Bus Tgl 8)"
                    };
                    choiceLbl.text = $"Pilihan sementara: {name}";
                }

                var prepReq = new ActivityRequest(ActivityType.FinalPrep);
                var prepPrev = engine.GetPreview(prepReq);
                var timeChip = footer.Q<Label>("text-0");
                if (timeChip != null)
                    timeChip.text = prepPrev.Availability.IsAvailable ? $"{prepPrev.StartHour:00}:00 → {prepPrev.EndHour:00}:00" : "HARI 4+";

                var prepBtn = footer.Q<Button>();
                if (prepBtn != null)
                {
                    prepBtn.SetEnabled(prepPrev.Availability.IsAvailable);
                    prepBtn.text = prepPrev.Availability.IsAvailable ? "Kemas & Putuskan (2 jam)" : "Tersedia Hari 4+";
                    SelaFigmaUiRuntime.BindButton(prepBtn, () => ui.ToolkitRequestActivity(prepReq), playClick);
                }
            }
        }

        void BindOfferCard(VisualElement card, GameState state, GameLoopEngine engine, OfferChoice choice, bool available, bool isRisky)
        {
            if (card == null) return;
            SelaFigmaUiRuntime.ApplyGap(card, 8f, isRow: false);
            bool selected = available && state.offerChoice == choice;
            card.style.borderTopWidth = selected ? 2.5f : 1.5f;
            card.style.borderRightWidth = selected ? 2.5f : 1.5f;
            card.style.borderBottomWidth = selected ? 2.5f : 1.5f;
            card.style.borderLeftWidth = selected ? 2.5f : 1.5f;
            card.style.borderTopColor = selected ? SelaFigmaUiRuntime.FocusBlue : (isRisky ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.PaperBorder);
            card.style.borderRightColor = selected ? SelaFigmaUiRuntime.FocusBlue : (isRisky ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.PaperBorder);
            card.style.borderBottomColor = selected ? SelaFigmaUiRuntime.FocusBlue : (isRisky ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.PaperBorder);
            card.style.borderLeftColor = selected ? SelaFigmaUiRuntime.FocusBlue : (isRisky ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.PaperBorder);

            var offeredStamp = card.Q(className: "sela-craft-inkstamp-offered");
            if (offeredStamp != null) offeredStamp.style.display = available ? DisplayStyle.Flex : DisplayStyle.None;
            var riskyStamp = card.Q(className: "sela-craft-inkstamp-risky");
            if (riskyStamp != null) riskyStamp.style.display = available ? DisplayStyle.Flex : DisplayStyle.None;

            var btn = card.Q<Button>();
            if (btn != null)
            {
                btn.SetEnabled(available);
                btn.RemoveFromClassList("sela-button-primary");
                btn.RemoveFromClassList("sela-button-secondary");
                btn.RemoveFromClassList("sela-button-danger");
                btn.RemoveFromClassList("sela-button-disabled");

                if (!available)
                {
                    btn.text = "Belum Ada Tawaran";
                    btn.AddToClassList("sela-button-disabled");
                }
                else if (selected)
                {
                    btn.text = "✓ Dipilih";
                    btn.AddToClassList(isRisky ? "sela-button-danger" : "sela-button-primary");
                }
                else
                {
                    btn.text = isRisky ? "Pilih (Berisiko)" : "Pilih Tawaran Ini";
                    btn.AddToClassList(isRisky ? "sela-button-danger" : "sela-button-secondary");
                }
                SelaFigmaUiRuntime.BindButton(btn, () => engine.SetOfferChoice(choice), playClick);
            }
        }

        public static string ComputeCurrentObjective(GameState state)
        {
            if (state == null) return "Cek pesan Ibu di Ponsel.";
            if (state.phase == GamePhase.InRift) return "Cari benda jangkar untuk menenangkan pikiran.";
            if (state.HasScheduledInterviewOn(state.day, out CompanyId scheduled))
                return $"Hadiri interview {ActivitySystem.GetCompanyName(scheduled)} jam 13:00 di Laptop.";
            if (state.day == 1 && !state.readOpeningMotherMessage)
                return "Cek pesan Ibu di Ponsel.";
            if (state.day == 1 && !state.inspectedEvidenceBoard)
                return "Periksa kartu proyek di Papan Bukti.";
            if (state.day == 1 && !state.openedLaptopOnce)
                return "Buka Laptop di meja untuk melihat lowongan.";
            if (!state.hasE0)
                return $"Susun bukti E0 di Papan Bukti ({state.e0Progress}/2).";
            if (!state.hasE1)
                return $"Rapikan bukti E1 di Papan Bukti ({state.e1Progress}/2).";
            if (state.day >= 4 && state.day < 7)
                return "Bandingkan tawaran di Map Tawaran atau selesaikan lamaran.";
            if (state.day >= 7)
                return "Hari terakhir: buka Map Tawaran & tentukan keputusan akhir.";
            return "Lamar lowongan di Laptop, verifikasi kontrak, atau istirahat.";
        }
    }
}
