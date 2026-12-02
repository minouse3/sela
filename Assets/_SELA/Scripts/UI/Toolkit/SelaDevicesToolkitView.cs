using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using SELA.Core;
using SELA.Narrative;

namespace SELA.UI.Toolkit
{
    /// <summary>
    /// Drives standalone Figma v3 Device Screens:
    /// 15A (Ponsel Beranda), 15B (Ponsel Kotak Masuk), 15C (Ponsel Ruang Chat),
    /// 16 (Laptop Desktop Home), 17 (Laptop KerjaLokal.id & Verifikasi 4 Aspek + Penandaan Risiko),
    /// 18A (Laptop CV Builder + Live A4 Preview),
    /// 18B (Laptop Email Kerja using SELA---Item---WorkEmail template),
    /// 19 (Laptop Wawancara Video Call — Nara & Bagas).
    /// </summary>
    public class SelaDevicesToolkitView
    {
        readonly VisualElement host;
        readonly VisualTreeAsset phoneHomeUxml;
        readonly VisualTreeAsset phoneInboxUxml;
        readonly VisualTreeAsset phoneChatUxml;
        readonly VisualTreeAsset laptopHomeUxml;
        readonly VisualTreeAsset laptopJobsUxml;
        readonly VisualTreeAsset laptopCvUxml;
        readonly VisualTreeAsset laptopEmailUxml;
        readonly VisualTreeAsset workEmailItemUxml;
        readonly VisualTreeAsset laptopInterviewUxml;
        readonly Action playClick;

        VisualElement activeContainer;
        string activeScreenKey;
        PhoneContact? pendingTypingContact;
        PhoneQuickReplyOption pendingReplyOption;
        float typingEndTime;
        int phoneViewVersion;

        public bool IsPhoneTyping => pendingTypingContact.HasValue;
        public int PhoneViewVersion => phoneViewVersion;

        public bool TickPhoneTyping(CoreLoopDebugUI ui)
        {
            if (!pendingTypingContact.HasValue) return false;
            if (Time.unscaledTime < typingEndTime) return false;

            var contact = pendingTypingContact.Value;
            var opt = pendingReplyOption;
            pendingTypingContact = null;
            pendingReplyOption = default;
            ui?.ToolkitSendPhoneReply(contact, opt);
            phoneViewVersion++;
            return true;
        }

        public SelaDevicesToolkitView(
            VisualElement host,
            VisualTreeAsset phoneHomeUxml,
            VisualTreeAsset phoneInboxUxml,
            VisualTreeAsset phoneChatUxml,
            VisualTreeAsset laptopHomeUxml,
            VisualTreeAsset laptopJobsUxml,
            VisualTreeAsset laptopCvUxml,
            VisualTreeAsset laptopEmailUxml,
            VisualTreeAsset workEmailItemUxml,
            VisualTreeAsset laptopInterviewUxml,
            Action playClick)
        {
            this.host = host;
            this.phoneHomeUxml = phoneHomeUxml;
            this.phoneInboxUxml = phoneInboxUxml;
            this.phoneChatUxml = phoneChatUxml;
            this.laptopHomeUxml = laptopHomeUxml;
            this.laptopJobsUxml = laptopJobsUxml;
            this.laptopCvUxml = laptopCvUxml;
            this.laptopEmailUxml = laptopEmailUxml;
            this.workEmailItemUxml = workEmailItemUxml;
            this.laptopInterviewUxml = laptopInterviewUxml;
            this.playClick = playClick;
        }

        public void Hide()
        {
            if (pendingTypingContact.HasValue)
            {
                // If player closes phone mid-typing, commit reply cleanly on reopen or discard pending visual state
                pendingTypingContact = null;
                pendingReplyOption = default;
            }
            if (activeContainer != null)
            {
                activeContainer.RemoveFromHierarchy();
                activeContainer = null;
            }
            activeScreenKey = null;
        }

        static string GetAttachedCvSummary(GameState state)
        {
            if (state == null || state.cvDraft == null) return "E0";
            string s = "E0";
            if (state.hasE1 && state.cvDraft.attachE1) s += " · E1";
            if (state.hasE2 && state.cvDraft.attachE2) s += " · E2";
            return s;
        }

        // ==================== PHONE (15A, 15B, 15C) ====================
        public void SyncPhone(CoreLoopDebugUI ui, GameState state)
        {
            if (state == null) { Hide(); return; }

            int page = ui.ToolkitPhonePageIndex; // 0=Home, 1=Inbox, 2=Mother, 3=Dita, 4=Arman, 5=Landlord
            string desiredKey = page == 0 ? "PhoneHome" : page == 1 ? "PhoneInbox" : "PhoneChat";
            VisualTreeAsset asset = page == 0 ? phoneHomeUxml : page == 1 ? phoneInboxUxml : phoneChatUxml;
            if (asset == null) { Hide(); return; }

            if (activeScreenKey != desiredKey || activeContainer == null)
            {
                Hide();
                activeScreenKey = desiredKey;
                activeContainer = SelaFigmaUiRuntime.InstantiateScreen(asset, host, stripMockupRoom: false, keepDimOverlay: false);
                var sr = SelaFigmaUiRuntime.GetScreenRoot(activeContainer);
                if (sr != null) sr.style.backgroundColor = SelaFigmaUiRuntime.BackdropDim;

                var closeBtn = SelaFigmaUiRuntime.FindButtonContaining(activeContainer, "Tutup");
                SelaFigmaUiRuntime.BindButton(closeBtn, () => ui.ToolkitClosePanel(), playClick);
            }

            int unreadCount = PhoneChatContent.GetUnreadCount(state);

            string clock = state.FormattedTime;
            string statusMeta = $"H{state.day} · 4G · 82%";
            var allLabels = activeContainer.Query<Label>().ToList();
            for (int i = 0; i < allLabels.Count; i++)
            {
                var l = allLabels[i];
                if (l.text == "09:30" && l.style.fontSize.value.value < 30f) l.text = clock;
                else if (l.text != null && l.text.Contains("4G")) l.text = statusMeta;
            }

            if (page == 0) BindPhoneHome(activeContainer, ui, state, clock, unreadCount);
            else if (page == 1) BindPhoneInbox(activeContainer, ui, state, unreadCount);
            else
            {
                PhoneContact contact = page switch
                {
                    2 => PhoneContact.Mother,
                    3 => PhoneContact.Dita,
                    4 => PhoneContact.Arman,
                    _ => PhoneContact.Landlord
                };
                BindPhoneChat(activeContainer, ui, state, contact);
            }

            SelaFigmaUiRuntime.ApplyTextScale(activeContainer, GameSettings.TextScaleMultiplier);
        }

        void BindPhoneHome(VisualElement root, CoreLoopDebugUI ui, GameState state, string clock, int unreadCount)
        {
            var labels = root.Query<Label>().ToList();
            for (int i = 0; i < labels.Count; i++)
            {
                var lbl = labels[i];
                if (lbl.style.fontSize.value.value >= 36f || lbl.resolvedStyle.fontSize >= 36f)
                    lbl.text = clock;
                else if (lbl.text != null && lbl.text.Contains("Kamar 07"))
                    lbl.text = $"Hari {state.day} · {state.session} · Kamar 07";
                else if (lbl.text != null && (lbl.text.Contains("Interview Studio") || lbl.text.Contains("Cek pesan") || lbl.text.Contains("Periksa kartu") || lbl.text.Contains("Duduk di meja") || lbl.text.Contains("Rapikan bukti") || lbl.text.Contains("Lamar lowongan") || lbl.text.Contains("Bandingkan") || lbl.text.Contains("Hari terakhir")))
                {
                    // Ensure agenda text wraps cleanly inside the yellow card (never clips right edge!)
                    lbl.style.whiteSpace = WhiteSpace.Normal;
                    lbl.style.maxWidth = 256;
                    lbl.style.fontSize = 13;
                    lbl.text = state.HasScheduledInterviewOn(state.day, out CompanyId co)
                        ? $"13:00 · Interview {ActivitySystem.GetCompanyName(co)}"
                        : SelaStationsToolkitView.ComputeCurrentObjective(state);
                }
            }

            var badge = root.Q<Label>("text-0");
            if (badge != null)
            {
                badge.text = unreadCount.ToString();
                if (badge.parent != null)
                    badge.parent.style.display = unreadCount > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }

            BindPhoneTileByLabel(root, "Pesan", () => ui.ToolkitSetPhonePage(1));
            BindPhoneTileByLabel(root, "Jadwal", () => ui.ToolkitOpenStation("Calendar"));
            BindPhoneTileByLabel(root, "Catatan", () => ui.ToolkitOpenStation("Notes"));
            BindPhoneTileByLabel(root, "Lowongan", () =>
            {
                ui.ShowNoticeThought("Buka Laptop di meja kerja untuk melihat lowongan KerjaLokal.id.");
                ui.ToolkitClosePanel();
            });

            var openInboxBar = SelaFigmaUiRuntime.FindLabelContaining(root, "Buka Pesan")?.parent;
            if (openInboxBar != null)
            {
                SelaFigmaUiRuntime.PopulateRichKeybindRow(openInboxBar, "Buka Pesan  [Enter]", SelaFigmaUiRuntime.CardPaper, 12f, true, compactKeyCap: true);
                openInboxBar.style.justifyContent = Justify.Center;
                SelaFigmaUiRuntime.BindClick(openInboxBar, () => ui.ToolkitSetPhonePage(1), playClick);
            }
        }

        void BindPhoneInbox(VisualElement root, CoreLoopDebugUI ui, GameState state, int unreadCount)
        {
            var badge = root.Q<Label>("text-0");
            if (badge != null)
                badge.text = unreadCount > 0 ? $"{unreadCount} BARU" : "TERBACA";

            var ibuRow = BindInboxContactRow(root, "Ibu", true, PhoneContact.Mother, 2, ui, state);
            BindInboxContactRow(root, "Dita", false, PhoneContact.Dita, 3, ui, state);
            BindInboxContactRow(root, "Arman", true, PhoneContact.Arman, 4, ui, state);
            BindInboxContactRow(root, "Pak Hendi", false, PhoneContact.Landlord, 5, ui, state);

            if (ibuRow != null && ibuRow.parent != null)
                SelaFigmaUiRuntime.ApplyGap(ibuRow.parent, 8f, isRow: false);
        }

        VisualElement BindInboxContactRow(
            VisualElement root,
            string labelMatch,
            bool exactMatch,
            PhoneContact contact,
            int pageIndex,
            CoreLoopDebugUI ui,
            GameState state)
        {
            var nameLbl = exactMatch
                ? SelaFigmaUiRuntime.FindLabelExact(root, labelMatch)
                : SelaFigmaUiRuntime.FindLabelContaining(root, labelMatch);
            var row = nameLbl?.parent?.parent;
            if (row == null) return null;

            bool unread = PhoneChatContent.HasUnread(state, contact);
            int latestDay = PhoneChatContent.GetLatestDayForContact(state, contact);
            var timeline = PhoneChatContent.GetTimeline(state, contact);

            SelaFigmaUiRuntime.BindClick(row, () => ui.ToolkitSetPhonePage(pageIndex), playClick);

            var preview = row.childCount >= 2 ? row[1] as Label : null;
            if (preview != null && timeline.Count > 0)
            {
                var last = timeline[timeline.Count - 1];
                string prefix = last.IsRaka ? "Kamu: " : "";
                preview.text = TruncateText(prefix + last.Text, 86);
                preview.style.whiteSpace = WhiteSpace.Normal;
            }

            if (row.childCount >= 1 && row[0].childCount >= 2)
                UpdateInboxTimestamp(row[0][1], $"H{latestDay}");

            // Show existing BARU badge if present, or synthesize a crisp BARU pill for Arman / Pak Hendi when unread
            var existingBadge = row.Q<Label>("text-0");
            if (existingBadge != null && existingBadge.parent != null)
            {
                existingBadge.parent.style.display = unread ? DisplayStyle.Flex : DisplayStyle.None;
            }
            else if (row.childCount >= 1 && row[0].childCount >= 2)
            {
                var rightGroup = row[0][1];
                var dynBadge = rightGroup.Q("sela-dyn-unread-badge");
                if (unread)
                {
                    if (dynBadge == null)
                    {
                        dynBadge = new VisualElement { name = "sela-dyn-unread-badge" };
                        dynBadge.style.paddingLeft = 6;
                        dynBadge.style.paddingRight = 6;
                        dynBadge.style.paddingTop = 2;
                        dynBadge.style.paddingBottom = 2;
                        dynBadge.style.marginRight = 6;
                        dynBadge.style.borderTopLeftRadius = 4;
                        dynBadge.style.borderTopRightRadius = 4;
                        dynBadge.style.borderBottomLeftRadius = 4;
                        dynBadge.style.borderBottomRightRadius = 4;
                        dynBadge.style.backgroundColor = SelaFigmaUiRuntime.RiskSoft;
                        dynBadge.style.borderTopWidth = 1;
                        dynBadge.style.borderRightWidth = 1;
                        dynBadge.style.borderBottomWidth = 1;
                        dynBadge.style.borderLeftWidth = 1;
                        dynBadge.style.borderTopColor = SelaFigmaUiRuntime.RiskBrick;
                        dynBadge.style.borderRightColor = SelaFigmaUiRuntime.RiskBrick;
                        dynBadge.style.borderBottomColor = SelaFigmaUiRuntime.RiskBrick;
                        dynBadge.style.borderLeftColor = SelaFigmaUiRuntime.RiskBrick;
                        var bl = new Label("BARU");
                        bl.style.fontSize = 9;
                        bl.style.unityFontStyleAndWeight = FontStyle.Bold;
                        bl.style.color = SelaFigmaUiRuntime.RiskBrick;
                        dynBadge.Add(bl);
                        rightGroup.Insert(0, dynBadge);
                    }
                    dynBadge.style.display = DisplayStyle.Flex;
                }
                else if (dynBadge != null)
                {
                    dynBadge.style.display = DisplayStyle.None;
                }
            }

            StyleInboxRow(row, unread);
            return row;
        }

        static void UpdateInboxTimestamp(VisualElement rightHeaderGroup, string dayTag)
        {
            if (rightHeaderGroup == null) return;
            var labels = rightHeaderGroup.Query<Label>().ToList();
            if (labels.Count > 0)
            {
                var timeLbl = labels[labels.Count - 1];
                if (timeLbl.text != "BARU")
                    timeLbl.text = dayTag;
            }
        }

        static void StyleInboxRow(VisualElement row, bool unread)
        {
            row.style.borderTopWidth = unread ? 2f : 1f;
            row.style.borderRightWidth = unread ? 2f : 1f;
            row.style.borderBottomWidth = unread ? 2f : 1f;
            row.style.borderLeftWidth = unread ? 2f : 1f;
            Color bd = unread ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
            row.style.borderTopColor = bd;
            row.style.borderRightColor = bd;
            row.style.borderBottomColor = bd;
            row.style.borderLeftColor = bd;
            row.style.backgroundColor = unread ? SelaFigmaUiRuntime.AmberSoft : SelaFigmaUiRuntime.CardPaper;
        }

        static string TruncateText(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxChars) return text ?? "";
            return text.Substring(0, maxChars - 1).TrimEnd() + "…";
        }

        void BindPhoneChat(VisualElement root, CoreLoopDebugUI ui, GameState state, PhoneContact contact)
        {
            bool isTypingThis = pendingTypingContact.HasValue && pendingTypingContact.Value == contact;
            var timeline = PhoneChatContent.GetTimeline(state, contact);

            var backLbl = SelaFigmaUiRuntime.FindLabelContaining(root, "<");
            if (backLbl != null)
            {
                string headerName = PhoneChatContent.GetContactDisplayName(contact);
                backLbl.text = $"< {headerName}";
                backLbl.style.fontSize = headerName.Length > 10 ? 15.5f : 19f;
                SelaFigmaUiRuntime.BindClick(backLbl, () =>
                {
                    if (pendingTypingContact.HasValue)
                    {
                        var c = pendingTypingContact.Value;
                        var opt = pendingReplyOption;
                        pendingTypingContact = null;
                        ui.ToolkitSendPhoneReply(c, opt);
                    }
                    ui.ToolkitSetPhonePage(1);
                }, playClick);

                // Update right status label ("Aktif pagi ini" / "sedang mengetik...")
                if (backLbl.parent != null && backLbl.parent.childCount >= 2 && backLbl.parent[1] is Label statusLbl)
                {
                    statusLbl.text = PhoneChatContent.GetContactStatusText(state, contact, isTypingThis);
                    statusLbl.style.color = isTypingThis ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.SageGreen;
                    statusLbl.style.fontSize = 10.5f;
                }
            }

            var scrollView = root.Q<ScrollView>();
            if (scrollView != null)
            {
                scrollView.style.flexGrow = 1;
                scrollView.style.flexShrink = 1;
                scrollView.style.marginBottom = 8;
            }
            var scrollContent = SelaFigmaUiRuntime.FindScrollContent(root);
            if (scrollContent != null)
            {
                scrollContent.style.minHeight = StyleKeyword.Auto;
                scrollContent.Clear();
                for (int i = 0; i < timeline.Count; i++)
                    AddChatBubble(scrollContent, timeline[i].Text, timeline[i].TimeLabel, timeline[i].IsRaka);

                // While contact is typing, show Raka's just-sent message + animated typing bubble
                if (isTypingThis)
                {
                    AddChatBubble(scrollContent, pendingReplyOption.RakaText, $"H{state.day} · {state.FormattedTime} ✓", isRaka: true);
                    AddChatBubble(scrollContent, $"{PhoneChatContent.GetContactShortName(contact)} sedang mengetik...", "•••", isRaka: false, isTyping: true);
                }

                // Auto-scroll cleanly only when content actually overflows viewport
                if (scrollView != null)
                {
                    scrollView.schedule.Execute(() =>
                    {
                        float maxScroll = Mathf.Max(0f, scrollView.verticalScroller.highValue);
                        scrollView.scrollOffset = new Vector2(0f, maxScroll);
                    }).StartingIn(20);
                }
            }

            var quickReplyLabel = SelaFigmaUiRuntime.FindLabelContaining(root, "BALAS CEPAT")
                                  ?? SelaFigmaUiRuntime.FindLabelContaining(root, "Sudah dibalas")
                                  ?? SelaFigmaUiRuntime.FindLabelContaining(root, "Mengirim balasan");
            var quickBox = quickReplyLabel?.parent;
            if (quickBox != null)
            {
                SelaFigmaUiRuntime.ApplyGap(quickBox, 6f, isRow: false);
                var replyBtns = SelaFigmaUiRuntime.FindAllButtons(quickBox);
                var options = isTypingThis ? new List<PhoneQuickReplyOption>() : PhoneChatContent.GetQuickReplies(state, contact);

                if (isTypingThis)
                {
                    if (quickReplyLabel != null)
                    {
                        quickReplyLabel.text = "Mengirim balasan...";
                        quickReplyLabel.style.color = SelaFigmaUiRuntime.FocusBlue;
                    }
                    for (int i = 0; i < replyBtns.Count; i++)
                        replyBtns[i].style.display = DisplayStyle.None;
                }
                else if (options.Count == 0)
                {
                    if (quickReplyLabel != null)
                    {
                        quickReplyLabel.text = "✓ Sudah dibalas untuk pesan hari ini.";
                        quickReplyLabel.style.color = SelaFigmaUiRuntime.SageGreen;
                    }
                    for (int i = 0; i < replyBtns.Count; i++)
                        replyBtns[i].style.display = DisplayStyle.None;
                }
                else
                {
                    if (quickReplyLabel != null)
                    {
                        quickReplyLabel.text = "BALAS CEPAT";
                        quickReplyLabel.style.color = SelaFigmaUiRuntime.MutedInk;
                    }
                    for (int i = 0; i < replyBtns.Count; i++)
                    {
                        if (i < options.Count)
                        {
                            var opt = options[i];
                            replyBtns[i].style.display = DisplayStyle.Flex;
                            replyBtns[i].style.whiteSpace = WhiteSpace.Normal;
                            replyBtns[i].style.height = StyleKeyword.Auto;
                            replyBtns[i].style.minHeight = 36;
                            replyBtns[i].style.paddingTop = 6;
                            replyBtns[i].style.paddingBottom = 6;
                            replyBtns[i].text = opt.RakaText;
                            SelaFigmaUiRuntime.BindButton(replyBtns[i], () =>
                            {
                                if (GameSettings.ReduceMotion)
                                {
                                    ui.ToolkitSendPhoneReply(contact, opt);
                                    phoneViewVersion++;
                                }
                                else
                                {
                                    pendingTypingContact = contact;
                                    pendingReplyOption = opt;
                                    typingEndTime = Time.unscaledTime + 0.75f;
                                    phoneViewVersion++;
                                }
                            }, playClick);
                        }
                        else
                        {
                            replyBtns[i].style.display = DisplayStyle.None;
                        }
                    }
                }
            }
        }

        static void AddChatBubble(VisualElement parent, string bodyText, string timeLabel, bool isRaka, bool isTyping = false)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.justifyContent = isRaka ? Justify.FlexEnd : Justify.FlexStart;
            row.style.width = 288;
            row.style.marginBottom = 8;

            var bubble = new VisualElement();
            bubble.style.width = isTyping ? 188 : 238;
            bubble.style.paddingLeft = 10; bubble.style.paddingRight = 10;
            bubble.style.paddingTop = 8; bubble.style.paddingBottom = 7;
            bubble.style.borderTopLeftRadius = isRaka ? 10 : 4;
            bubble.style.borderTopRightRadius = isRaka ? 4 : 10;
            bubble.style.borderBottomLeftRadius = 10;
            bubble.style.borderBottomRightRadius = 10;
            bubble.style.borderTopWidth = 1; bubble.style.borderRightWidth = 1;
            bubble.style.borderBottomWidth = 1; bubble.style.borderLeftWidth = 1;
            Color bd = isRaka ? SelaFigmaUiRuntime.SageGreen : SelaFigmaUiRuntime.PaperBorder;
            bubble.style.borderTopColor = bd;
            bubble.style.borderRightColor = bd;
            bubble.style.borderBottomColor = bd;
            bubble.style.borderLeftColor = bd;
            bubble.style.backgroundColor = isRaka ? SelaFigmaUiRuntime.SageSoft : SelaFigmaUiRuntime.KertasBeras;

            var txt = new Label(bodyText);
            txt.style.width = isTyping ? 166 : 216;
            txt.style.whiteSpace = WhiteSpace.Normal;
            txt.style.fontSize = isTyping ? 11.5f : 12.5f;
            txt.style.unityFontStyleAndWeight = isTyping ? FontStyle.Italic : FontStyle.Normal;
            txt.style.color = isTyping ? SelaFigmaUiRuntime.MutedInk : SelaFigmaUiRuntime.InkDark;
            bubble.Add(txt);

            var meta = new Label(timeLabel);
            meta.style.marginTop = 4;
            meta.style.fontSize = 10;
            meta.style.unityFontStyleAndWeight = FontStyle.Bold;
            meta.style.color = SelaFigmaUiRuntime.MutedInk;
            meta.style.alignSelf = isRaka ? Align.FlexEnd : Align.FlexStart;
            bubble.Add(meta);

            row.Add(bubble);
            parent.Add(row);
        }

        void BindPhoneTileByLabel(VisualElement parent, string labelText, Action onClick)
        {
            var lbl = SelaFigmaUiRuntime.FindLabelExact(parent, labelText);
            if (lbl != null && lbl.parent != null)
            {
                if (lbl.parent.parent != null)
                {
                    SelaFigmaUiRuntime.ApplyGap(lbl.parent.parent, 10f, isRow: true);
                    if (lbl.parent.parent.parent != null)
                        SelaFigmaUiRuntime.ApplyGap(lbl.parent.parent.parent, 10f, isRow: false);
                }
                SelaFigmaUiRuntime.BindClick(lbl.parent, onClick, playClick);
            }
        }

        // ==================== LAPTOP OS (16, 17, 18A, 18B, 19) ====================
        public void SyncLaptop(CoreLoopDebugUI ui, GameLoopEngine engine, GameState state)
        {
            if (state == null || engine == null) { Hide(); return; }

            bool inInterview = ui.ToolkitDialogue != null;
            int page = ui.ToolkitLaptopPageIndex; // 0=Home, 1=Applications, 2=CvBuilder, 3=WorkMessages

            string desiredKey = inInterview ? "LaptopInterview"
                : page == 1 ? "LaptopJobs"
                : page == 2 ? "LaptopCv"
                : page == 3 ? "LaptopEmail"
                : "LaptopHome";

            if (activeScreenKey != desiredKey || activeContainer == null)
            {
                Hide();
                activeScreenKey = desiredKey;
                var asset = desiredKey == "LaptopInterview" ? laptopInterviewUxml
                    : desiredKey == "LaptopJobs" ? laptopJobsUxml
                    : desiredKey == "LaptopCv" ? laptopCvUxml
                    : desiredKey == "LaptopEmail" ? laptopEmailUxml
                    : laptopHomeUxml;
                if (asset == null) return;

                activeContainer = SelaFigmaUiRuntime.InstantiateScreen(asset, host, stripMockupRoom: false, keepDimOverlay: false);
                var sr = SelaFigmaUiRuntime.GetScreenRoot(activeContainer);
                if (sr != null) sr.style.backgroundColor = SelaFigmaUiRuntime.BackdropDim;
            }

            BindLaptopTaskbar(activeContainer, ui, state, desiredKey);

            if (desiredKey == "LaptopHome") BindLaptopHome(activeContainer, ui, engine, state);
            else if (desiredKey == "LaptopJobs") BindLaptopJobs(activeContainer, ui, engine, state);
            else if (desiredKey == "LaptopCv") BindLaptopCvBuilder(activeContainer, ui, engine, state);
            else if (desiredKey == "LaptopEmail") BindLaptopWorkEmail(activeContainer, ui, engine, state);
            else if (desiredKey == "LaptopInterview") BindLaptopInterview(activeContainer, ui, state);

            SelaFigmaUiRuntime.ApplyTextScale(activeContainer, GameSettings.TextScaleMultiplier);
        }

        void BindLaptopTaskbar(VisualElement root, CoreLoopDebugUI ui, GameState state, string activeKey)
        {
            var deskLbl = SelaFigmaUiRuntime.FindLabelExact(root, "Desktop");
            var klLbl = SelaFigmaUiRuntime.FindLabelExact(root, "KerjaLokal");
            var cvLbl = SelaFigmaUiRuntime.FindLabelExact(root, "CV Builder");
            var emailLbl = SelaFigmaUiRuntime.FindLabelContaining(root, "Email");
            var closeLbl = SelaFigmaUiRuntime.FindLabelContaining(root, "Tutup");

            var deskTab = deskLbl?.parent;
            var klTab = klLbl?.parent;
            var cvTab = cvLbl?.parent;
            var emailTab = emailLbl?.parent;
            var closeTab = closeLbl?.parent;

            // Consistent live Email count across ALL 5 Laptop screens!
            int emailCount = NarrativeContent.GetWorkEmails(state).Count;
            if (emailLbl != null)
                emailLbl.text = emailCount > 0 ? $"Email ({emailCount})" : "Email";

            // Consistent active-tab visual styling across all 5 screens
            StyleTaskbarTab(deskTab, deskLbl, activeKey == "LaptopHome", ui.ToolkitDialogue != null);
            StyleTaskbarTab(klTab, klLbl, activeKey == "LaptopJobs" || activeKey == "LaptopInterview", ui.ToolkitDialogue != null);
            StyleTaskbarTab(cvTab, cvLbl, activeKey == "LaptopCv", ui.ToolkitDialogue != null);
            StyleTaskbarTab(emailTab, emailLbl, activeKey == "LaptopEmail", ui.ToolkitDialogue != null);

            if (deskTab != null && deskTab.parent != null)
                SelaFigmaUiRuntime.ApplyGap(deskTab.parent, 8f, isRow: true);

            // Replace raw "Tutup [Esc]" text with real SELA KeyCap badge
            if (closeTab != null)
            {
                if (closeTab.parent != null) SelaFigmaUiRuntime.ApplyGap(closeTab.parent, 12f, isRow: true);
                SelaFigmaUiRuntime.PopulateRichKeybindRow(
                    closeTab,
                    ui.ToolkitDialogue != null ? "Selesaikan dulu" : "Tutup [Esc]",
                    SelaFigmaUiRuntime.CardPaper,
                    11f,
                    boldText: true,
                    compactKeyCap: true);
                closeTab.style.paddingTop = 3;
                closeTab.style.paddingBottom = 3;
            }

            var clockLbl = SelaFigmaUiRuntime.FindLabelContaining(root, "Hari ")
                           ?? root.Q<Label>(className: "taskbarclock-vars")
                           ?? root.Q<Label>(className: "taskbarclock-vars-2");
            if (clockLbl != null && clockLbl.text != null && clockLbl.text.Contains("·"))
                clockLbl.text = $"Hari {state.day} · {state.FormattedTime}";

            if (ui.ToolkitDialogue == null)
            {
                SelaFigmaUiRuntime.BindClick(deskTab, () => ui.ToolkitSetLaptopPage(0), playClick);
                SelaFigmaUiRuntime.BindClick(klTab, () => ui.ToolkitSetLaptopPage(1), playClick);
                SelaFigmaUiRuntime.BindClick(cvTab, () => ui.ToolkitSetLaptopPage(2), playClick);
                SelaFigmaUiRuntime.BindClick(emailTab, () => ui.ToolkitSetLaptopPage(3), playClick);
                SelaFigmaUiRuntime.BindClick(closeTab, () => ui.ToolkitClosePanel(), playClick);
            }
            else
            {
                SelaFigmaUiRuntime.BindClick(deskTab, null, null);
                SelaFigmaUiRuntime.BindClick(klTab, null, null);
                SelaFigmaUiRuntime.BindClick(cvTab, null, null);
                SelaFigmaUiRuntime.BindClick(emailTab, null, null);
                SelaFigmaUiRuntime.BindClick(closeTab, null, null);
            }
        }

        static void StyleTaskbarTab(VisualElement tab, Label lbl, bool active, bool lockedByInterview)
        {
            if (tab == null) return;
            tab.style.backgroundColor = active ? SelaFigmaUiRuntime.KertasBeras : new Color(0.231f, 0.294f, 0.267f, 1f);
            tab.style.opacity = lockedByInterview && !active ? 0.5f : 1f;
            if (lbl != null)
                lbl.style.color = active ? SelaFigmaUiRuntime.InkDark : new Color(0.973f, 0.945f, 0.890f, 0.88f);
        }

        // ==================== 16: LAPTOP DESKTOP HOME (100% LIVE DATA) ====================
        void BindLaptopHome(VisualElement root, CoreLoopDebugUI ui, GameLoopEngine engine, GameState state)
        {
            string attachedCv = GetAttachedCvSummary(state);
            var cvPill = SelaFigmaUiRuntime.FindLabelContaining(root, "CV Terpasang")
                         ?? SelaFigmaUiRuntime.FindLabelContaining(root, "CV:");
            if (cvPill != null)
                cvPill.text = $"CV Terpasang: {attachedCv}";

            bool hasInterviewToday = state.HasScheduledInterviewOn(state.day, out CompanyId interviewCo);
            var emails = NarrativeContent.GetWorkEmails(state);

            // Count open/scheduled jobs live
            int openJobs = 0;
            if (state.applicationA.status == ApplicationStatus.NotSent && state.day <= 3) openJobs++;
            if (state.applicationB.status == ApplicationStatus.NotSent && state.day >= 3 && state.day <= 5) openJobs++;
            int scheduledCount = (state.applicationA.status == ApplicationStatus.Scheduled ? 1 : 0) +
                                 (state.applicationB.status == ApplicationStatus.Scheduled ? 1 : 0);
            int offerCount = (state.HasOffer(CompanyId.StudioLajur) ? 1 : 0) +
                             (state.HasOffer(CompanyId.KoperasiPijar) ? 1 : 0) +
                             (state.HasOffer(CompanyId.AksesPrima) ? 1 : 0);

            string jobsBadge = scheduledCount > 0 ? $"{scheduledCount} Terjadwal"
                : offerCount > 0 ? $"{offerCount} Tawaran"
                : $"{openJobs} Terbuka";
            string jobsSub = state.day < 3
                ? "Studio Lajur sedang buka"
                : state.day < 4
                    ? "Studio Lajur & Koperasi Pijar"
                    : "Bandingkan syarat lowongan";

            BindAppCard(root, "KerjaLokal.id", jobsBadge, jobsSub, scheduledCount > 0 || openJobs > 0, () => ui.ToolkitSetLaptopPage(1));

            string emailBadge = $"{emails.Count} Pesan";
            string emailSub = emails.Count > 0 ? TruncateText(emails[0].Sender, 34) : "Kotak masuk kosong";
            BindAppCard(root, "Email Kerja", emailBadge, emailSub, false, () => ui.ToolkitSetLaptopPage(3));

            string cvBadge = state.cvDraft.HasExaggeratedClaim ? "Perlu Cek" : "Siap Kirim";
            string cvSub = $"Lampiran {attachedCv}";
            BindAppCard(root, "CV Builder", cvBadge, cvSub, false, () => ui.ToolkitSetLaptopPage(2));

            string ivBadge;
            string ivSub;
            if (hasInterviewToday)
            {
                ivBadge = state.currentHour <= GameState.InterviewHour ? "Hari Ini 13:00" : "Terlewat";
                ivSub = ActivitySystem.GetCompanyName(interviewCo);
            }
            else if (state.applicationA.status == ApplicationStatus.Scheduled)
            {
                ivBadge = $"Hari {state.applicationA.interviewDay}";
                ivSub = $"Studio Lajur · 13:00";
            }
            else if (state.applicationB.status == ApplicationStatus.Scheduled)
            {
                ivBadge = $"Hari {state.applicationB.interviewDay}";
                ivSub = $"Koperasi Pijar · 13:00";
            }
            else
            {
                ivBadge = "Belum Ada";
                ivSub = "Menunggu undangan";
            }

            Action openInterview = () =>
            {
                if (hasInterviewToday)
                {
                    var req = new ActivityRequest(ActivityType.AttendInterview, interviewCo);
                    var prev = engine.GetPreview(req);
                    if (prev.Availability.IsAvailable) ui.ToolkitRequestActivity(req);
                    else ui.ShowNoticeThought(prev.Availability.Reason);
                }
                else
                {
                    ui.ShowNoticeThought("Belum ada jadwal wawancara hari ini (pukul 13:00).");
                }
            };
            BindAppCard(root, "Wawancara Video", ivBadge, ivSub, hasInterviewToday, openInterview);

            // Update right Sticky Note ("PENGINGAT MEJA KERJA") with 100% live status rows!
            var stickyKicker = SelaFigmaUiRuntime.FindLabelContaining(root, "PENGINGAT MEJA KERJA");
            var stickyNote = stickyKicker?.parent;
            if (stickyNote != null)
            {
                SelaFigmaUiRuntime.ApplyGap(stickyNote, 10f, isRow: false);
                // Children: [0]=kicker, [1]=title, [2]=row1(Studio Lajur), [3]=row2(Koperasi Pijar), [4]=row3(Batas Sewa), [5]=button
                if (stickyNote.childCount >= 5)
                {
                    UpdateStickyReminderRow(stickyNote[2],
                        "Studio Lajur",
                        GetCompactCompanyStatus(state, CompanyId.StudioLajur));
                    UpdateStickyReminderRow(stickyNote[3],
                        "Koperasi Pijar",
                        GetCompactCompanyStatus(state, CompanyId.KoperasiPijar));
                    int daysLeft = Mathf.Max(0, GameState.MaxDay - state.day);
                    UpdateStickyReminderRow(stickyNote[4],
                        "Batas Akhir Sewa",
                        daysLeft == 0 ? "HARI INI · 22:00" : $"H7 · SISA {daysLeft} HARI");
                }
            }

            var enterInterviewBtn = SelaFigmaUiRuntime.FindButtonContaining(root, "Wawancara");
            if (enterInterviewBtn != null)
            {
                enterInterviewBtn.SetEnabled(hasInterviewToday);
                enterInterviewBtn.text = hasInterviewToday
                    ? $"Masuk Wawancara {ActivitySystem.GetCompanyName(interviewCo)} →"
                    : "Belum Ada Wawancara Hari Ini";
                SelaFigmaUiRuntime.BindButton(enterInterviewBtn, openInterview, playClick);
            }
        }

        static string GetCompactCompanyStatus(GameState state, CompanyId co)
        {
            if (co == CompanyId.AksesPrima)
                return state.HasOffer(CompanyId.AksesPrima) ? "TAWARAN H4+" : "MASUK H4";

            var app = state.GetApplication(co);
            return app.status switch
            {
                ApplicationStatus.Scheduled => $"H{app.interviewDay} · 13:00",
                ApplicationStatus.Offered => "DITERIMA",
                ApplicationStatus.Rejected => "DITOLAK",
                _ => co == CompanyId.StudioLajur
                    ? (state.day <= 3 ? "BUKA · s/d H3" : "TUTUP")
                    : (state.day < 3 ? "BUKA H3" : state.day <= 5 ? "BUKA · s/d H5" : "TUTUP")
            };
        }

        static void UpdateStickyReminderRow(VisualElement row, string leftText, string rightBadge)
        {
            if (row == null || row.childCount < 2) return;
            if (row[0] is Label l) l.text = leftText;
            var badge = row[1].Q<Label>("text-0");
            if (badge != null) badge.text = rightBadge;
        }

        void BindAppCard(VisualElement root, string title, string badgeText, string subtitleText, bool highlight, Action onClick)
        {
            // Match the large card title (>= 16px) so we never accidentally hit the 11px taskbar tab!
            Label lbl = null;
            root.Query<Label>().ForEach(l =>
            {
                if (lbl != null) return;
                if (string.Equals(l.text, title, StringComparison.Ordinal) &&
                    (l.style.fontSize.value.value >= 16f || l.resolvedStyle.fontSize >= 16f))
                    lbl = l;
            });
            lbl ??= SelaFigmaUiRuntime.FindLabelExact(root, title);
            var card = lbl?.parent?.parent;
            if (card == null) return;
            if (card.parent != null) SelaFigmaUiRuntime.ApplyGap(card.parent, 16f, isRow: true);
            if (card.parent?.parent != null) SelaFigmaUiRuntime.ApplyGap(card.parent.parent, 16f, isRow: false);

            var badge = card.Q<Label>("text-0");
            if (badge != null) badge.text = badgeText;

            var textCol = lbl.parent;
            if (textCol != null && textCol.childCount >= 2 && textCol[1] is Label sub)
                sub.text = subtitleText;

            card.style.borderTopWidth = highlight ? 2.5f : 1.5f;
            card.style.borderRightWidth = highlight ? 2.5f : 1.5f;
            card.style.borderBottomWidth = highlight ? 2.5f : 1.5f;
            card.style.borderLeftWidth = highlight ? 2.5f : 1.5f;
            Color bd = highlight ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
            card.style.borderTopColor = bd;
            card.style.borderRightColor = bd;
            card.style.borderBottomColor = bd;
            card.style.borderLeftColor = bd;

            SelaFigmaUiRuntime.BindClick(card, onClick, playClick);
        }

        // ==================== 17: KERJALOKAL.ID + LIVE DETAILS + INTERACTIVE 4-ASPECT MARKING ====================
        void BindLaptopJobs(VisualElement root, CoreLoopDebugUI ui, GameLoopEngine engine, GameState state)
        {
            var urlLbl = SelaFigmaUiRuntime.FindLabelContaining(root, "kerjalokal.id/");
            if (urlLbl != null) urlLbl.text = $"kerjalokal.id/lowongan/hari-{state.day}";

            var cvBadge = SelaFigmaUiRuntime.FindLabelContaining(root, "CV:");
            if (cvBadge != null) cvBadge.text = $"CV: {GetAttachedCvSummary(state)}";

            CompanyId selected = ui.ToolkitSelectedJobCompany;

            var leftLajur = SelaFigmaUiRuntime.FindLabelExact(root, "Studio Lajur")?.parent?.parent;
            var leftPijar = SelaFigmaUiRuntime.FindLabelExact(root, "Koperasi Pijar")?.parent?.parent;
            var leftPrima = SelaFigmaUiRuntime.FindLabelExact(root, "Akses Prima")?.parent?.parent;
            if (leftLajur != null && leftLajur.parent != null)
            {
                SelaFigmaUiRuntime.ApplyGap(leftLajur.parent, 12f, isRow: false);
                if (leftLajur.parent.parent != null) SelaFigmaUiRuntime.ApplyGap(leftLajur.parent.parent, 20f, isRow: true);
            }

            StyleJobListCard(leftLajur, state, CompanyId.StudioLajur, selected == CompanyId.StudioLajur,
                () => ui.ToolkitSelectedJobCompany = CompanyId.StudioLajur);
            StyleJobListCard(leftPijar, state, CompanyId.KoperasiPijar, selected == CompanyId.KoperasiPijar,
                () => ui.ToolkitSelectedJobCompany = CompanyId.KoperasiPijar);
            StyleJobListCard(leftPrima, state, CompanyId.AksesPrima, selected == CompanyId.AksesPrima,
                () => ui.ToolkitSelectedJobCompany = CompanyId.AksesPrima);

            var detailPane = leftLajur?.parent?.parent?.childCount >= 2 ? leftLajur.parent.parent[1] : null;
            if (detailPane == null || detailPane.childCount < 3) return;

            // --- TOP HEADER BLOCK [0] ---
            var headerBlock = detailPane[0];
            SelaFigmaUiRuntime.ApplyGap(headerBlock, 10f, isRow: false);
            if (headerBlock.childCount >= 2)
            {
                var topRow = headerBlock[0];
                if (topRow.childCount >= 2)
                {
                    var titleCol = topRow[0];
                    if (titleCol.childCount >= 2)
                    {
                        if (titleCol[0] is Label companyTitle)
                            companyTitle.text = ActivitySystem.GetCompanyName(selected);
                        if (titleCol[1] is Label roleSub)
                        {
                            roleSub.text = selected switch
                            {
                                CompanyId.StudioLajur => "Junior UI Assistant · Tutup Hari 3, 22:00",
                                CompanyId.KoperasiPijar => "Staf Web Support & QA · Buka Hari 3 – Hari 5, 22:00",
                                _ => state.day >= 4
                                    ? "Koordinator Operasional · Tawaran Langsung Tanpa Interview"
                                    : "Koordinator Operasional · Belum Ada Pesan (Masuk Hari 4)"
                            };
                        }
                    }

                    // Dynamic Top-Right InkStamp
                    var stampWrap = topRow[1];
                    var stampLbl = stampWrap.Q<Label>("text-0");
                    if (stampLbl != null)
                        stampLbl.text = GetCompanyDetailStamp(state, selected);
                }

                // Dynamic 3 Metadata Chips (Salary, Work Mode, Requirement)
                var metaRow = headerBlock[1];
                SelaFigmaUiRuntime.ApplyGap(metaRow, 8f, isRow: true);
                if (metaRow.childCount >= 3)
                {
                    SetChipText(metaRow[0], selected switch
                    {
                        CompanyId.StudioLajur => "Rp 4,8 JT / BLN",
                        CompanyId.KoperasiPijar => "Rp 4,1 JT / BLN",
                        _ => "HINGGA Rp 7,5 JT"
                    });
                    SetChipText(metaRow[1], selected switch
                    {
                        CompanyId.StudioLajur => "HYBRID · 6 BULAN",
                        CompanyId.KoperasiPijar => "ONSITE · 3 BULAN",
                        _ => "IKATAN DINAS 12 BLN"
                    });
                    SetChipText(metaRow[2], selected switch
                    {
                        CompanyId.StudioLajur => state.hasE1 ? "BUKTI SIAP: E1" : "SYARAT: E1",
                        CompanyId.KoperasiPijar => (state.hasE1 && state.hasE2) ? "BUKTI SIAP: E1 + E2" : "SYARAT: E1 + E2",
                        _ => "TANPA INTERVIEW"
                    });
                }
            }

            // --- MIDDLE: VERIFIKASI 4 ASPEK + INTERACTIVE PLAYER TAGGING (GDD 3.6) ---
            var aspects = NarrativeContent.GetVerificationAspects(selected);
            var verif = state.GetVerification(selected);
            var aspectEnums = new[]
            {
                VerificationAspect.Tasks,
                VerificationAspect.Compensation,
                VerificationAspect.WorkHoursAndRest,
                VerificationAspect.PersonalDocuments
            };

            // Directly bind the verification header row: [0]=left title, [1]=right status hint
            if (detailPane.childCount >= 2 && detailPane[1].childCount > 0 && detailPane[1][0].childCount >= 2)
            {
                if (detailPane[1][0][0] is Label leftHdr)
                    leftHdr.text = "SYARAT & KETENTUAN";
                if (detailPane[1][0][1] is Label rightHdr)
                    rightHdr.text = verif.isVerified ? "Sudah diverifikasi" : "Belum diverifikasi";
            }

            string[] listingSnippets = GetPreVerificationSnippets(selected, state.day);
            var cardPrefixes = new[] { "1 ·", "2 ·", "3 ·", "4 ·" };
            for (int i = 0; i < 4 && i < aspects.Length; i++)
            {
                var lbl = SelaFigmaUiRuntime.FindLabelContaining(detailPane, cardPrefixes[i]);
                var aCard = lbl?.parent?.parent;
                if (aCard == null) continue;
                if (aCard.parent != null) SelaFigmaUiRuntime.ApplyGap(aCard.parent, 12f, isRow: true);
                if (aCard.parent?.parent != null) SelaFigmaUiRuntime.ApplyGap(aCard.parent.parent, 10f, isRow: false);

                lbl.text = $"{i + 1} · {aspects[i].Label}";
                var aspEnum = aspectEnums[i];
                RiskTag playerTag = verif.GetTag(aspEnum);

                var badgeLbl = aCard.Q<Label>("text-0");
                var badgeBox = badgeLbl?.parent;
                if (badgeLbl != null)
                {
                    if (verif.isVerified)
                    {
                        string official = aspects[i].StatusTag;
                        badgeLbl.text = official;
                        ApplyAspectBadgeColor(badgeBox, badgeLbl, aspects[i].IsRisky ? RiskTag.Risky
                            : (aspects[i].StatusTag.IndexOf("tanya", StringComparison.OrdinalIgnoreCase) >= 0 ? RiskTag.NeedsClarification : RiskTag.Clear));
                    }
                    else
                    {
                        badgeLbl.text = playerTag == RiskTag.Unmarked ? "—" : FormatRiskTagShort(playerTag);
                        ApplyAspectBadgeColor(badgeBox, badgeLbl, playerTag);
                    }
                }

                aCard.style.paddingTop = 8;
                aCard.style.paddingBottom = 8;
                var desc = aCard.childCount >= 2 ? aCard[1] as Label : null;
                if (desc != null)
                {
                    desc.style.whiteSpace = WhiteSpace.Normal;
                    desc.style.fontSize = verif.isVerified ? 11.5f : 12.5f;
                    desc.text = verif.isVerified ? aspects[i].Detail : listingSnippets[i];
                }

                // Clicking a card quietly lets Raka mark his personal impression (clear / question / risky)
                SelaFigmaUiRuntime.BindClick(aCard, () =>
                {
                    RiskTag next = playerTag switch
                    {
                        RiskTag.Unmarked => RiskTag.Clear,
                        RiskTag.Clear => RiskTag.NeedsClarification,
                        RiskTag.NeedsClarification => RiskTag.Risky,
                        _ => RiskTag.Unmarked
                    };
                    engine.SetRiskTag(selected, aspEnum, next);
                }, playClick);
            }

            // --- BOTTOM BAR [2]: LIVE COST CHIPS + ACTION BUTTONS ---
            var footerBar = detailPane[2];
            var btns = SelaFigmaUiRuntime.FindAllButtons(footerBar);

            // Determine primary action preview to show accurate time & energy chips!
            ActivityRequest? primaryPreviewReq = null;
            if (selected != CompanyId.AksesPrima)
            {
                var app = state.GetApplication(selected);
                if (app.status == ApplicationStatus.Scheduled)
                    primaryPreviewReq = new ActivityRequest(ActivityType.AttendInterview, selected);
                else if (app.status == ApplicationStatus.NotSent)
                    primaryPreviewReq = new ActivityRequest(ActivityType.SubmitApplication, selected);
            }
            if (!primaryPreviewReq.HasValue && !verif.isVerified)
                primaryPreviewReq = new ActivityRequest(ActivityType.VerifyCompany, selected);

            if (footerBar.childCount >= 2)
            {
                var chipsRow = footerBar[0];
                SelaFigmaUiRuntime.ApplyGap(chipsRow, 8f, isRow: true);
                if (primaryPreviewReq.HasValue)
                {
                    var p = engine.GetPreview(primaryPreviewReq.Value);
                    chipsRow.style.display = DisplayStyle.Flex;
                    if (chipsRow.childCount >= 1) SetChipText(chipsRow[0], $"{p.DurationHours} JAM");
                    if (chipsRow.childCount >= 2)
                    {
                        int eDelta = p.EnergyAfter - p.EnergyBefore;
                        SetChipText(chipsRow[1], eDelta < 0 ? $"{eDelta} TENAGA" : "0 TENAGA");
                    }
                }
                else
                {
                    chipsRow.style.display = DisplayStyle.None;
                }
            }

            if (btns.Count >= 2)
            {
                SelaFigmaUiRuntime.ApplyGap(btns[0].parent, 10f, isRow: true);

                var verReq = new ActivityRequest(ActivityType.VerifyCompany, selected);
                var verPrev = engine.GetPreview(verReq);
                btns[0].text = verif.isVerified ? "Terverifikasi" : "Verifikasi (2 jam)";
                btns[0].SetEnabled(!verif.isVerified && verPrev.Availability.IsAvailable);
                SelaFigmaUiRuntime.BindButton(btns[0], () => ui.ToolkitRequestActivity(verReq), playClick);

                if (selected == CompanyId.AksesPrima)
                {
                    btns[1].text = state.HasOffer(CompanyId.AksesPrima) ? "Lihat di Map Tawaran" : "Masuk Hari 4";
                    btns[1].SetEnabled(state.HasOffer(CompanyId.AksesPrima));
                    SelaFigmaUiRuntime.BindButton(btns[1], () => ui.ToolkitOpenStation("BagAndOffers"), playClick);
                }
                else
                {
                    var app = state.GetApplication(selected);
                    if (app.status == ApplicationStatus.Scheduled)
                    {
                        var intReq = new ActivityRequest(ActivityType.AttendInterview, selected);
                        var intPrev = engine.GetPreview(intReq);
                        btns[1].text = intPrev.Availability.IsAvailable ? "Ikuti Wawancara" : $"Interview H{app.interviewDay} · 13:00";
                        btns[1].SetEnabled(intPrev.Availability.IsAvailable);
                        SelaFigmaUiRuntime.BindButton(btns[1], () => ui.ToolkitRequestActivity(intReq), playClick);
                    }
                    else if (app.status == ApplicationStatus.Offered)
                    {
                        btns[1].text = "Diterima · Buka Map";
                        btns[1].SetEnabled(true);
                        SelaFigmaUiRuntime.BindButton(btns[1], () => ui.ToolkitOpenStation("BagAndOffers"), playClick);
                    }
                    else if (app.status == ApplicationStatus.Rejected)
                    {
                        btns[1].text = "Lamaran Ditolak";
                        btns[1].SetEnabled(false);
                    }
                    else
                    {
                        var subReq = new ActivityRequest(ActivityType.SubmitApplication, selected);
                        var subPrev = engine.GetPreview(subReq);
                        btns[1].text = subPrev.Availability.IsAvailable ? "Kirim Lamaran (2j)"
                            : (selected == CompanyId.KoperasiPijar && state.day < 3 ? "Buka Hari 3" : "Belum Tersedia");
                        btns[1].SetEnabled(subPrev.Availability.IsAvailable);
                        SelaFigmaUiRuntime.BindButton(btns[1], () => ui.ToolkitRequestActivity(subReq), playClick);
                    }
                }
            }
        }

        static string GetCompanyDetailStamp(GameState state, CompanyId company)
        {
            if (company == CompanyId.AksesPrima)
            {
                if (state.day < 4) return "MASUK H4";
                return state.GetVerification(CompanyId.AksesPrima).isVerified ? "BERISIKO" : "TAWARAN LANGSUNG";
            }
            var app = state.GetApplication(company);
            return app.status switch
            {
                ApplicationStatus.Scheduled => $"INTERVIEW H{app.interviewDay} · 13:00",
                ApplicationStatus.Offered => "DITERIMA",
                ApplicationStatus.Rejected => "DITOLAK",
                _ => company == CompanyId.KoperasiPijar && state.day < 3 ? "BUKA H3"
                     : ((company == CompanyId.StudioLajur && state.day > 3) || (company == CompanyId.KoperasiPijar && state.day > 5))
                       ? "DITUTUP" : "TERBUKA"
            };
        }

        static string[] GetPreVerificationSnippets(CompanyId company, int day)
        {
            switch (company)
            {
                case CompanyId.StudioLajur:
                    return new[]
                    {
                        "Membantu antarmuka formulir klien dan pesan error.",
                        "Tertulis Rp 4,8 jt/bulan untuk kontrak 6 bulan.",
                        "Jam kerja normal, tapi detail lembur belum dirinci di iklan.",
                        "Rincian dokumen yang diminta belum tercantum penuh."
                    };
                case CompanyId.KoperasiPijar:
                    return new[]
                    {
                        "Membantu pengecekan web dan pencatatan uji formulir.",
                        "Tertulis Rp 4,1 jt/bulan, kontrak awal 3 bulan.",
                        "Mengikuti jam operasional koperasi di hari kerja.",
                        "Belum ada rincian berkas administrasi di pengumuman."
                    };
                default:
                    if (day < 4)
                    {
                        return new[]
                        {
                            "Belum ada detail posisi masuk.",
                            "Belum ada rincian gaji.",
                            "Belum ada rincian jam kerja.",
                            "Belum ada informasi syarat berkas."
                        };
                    }
                    return new[]
                    {
                        "Menyebut operasional digital, tapi belum merinci tugas harian.",
                        "Menjanjikan potensi hingga Rp 7,5 jt/bulan tanpa rincian pokok.",
                        "Meminta kesiapan dihubungi sewaktu-waktu.",
                        "Menyebut syarat ikatan dinas 12 bulan dan ijazah asli."
                    };
            }
        }

        static string FormatRiskTagShort(RiskTag tag) => tag switch
        {
            RiskTag.Clear => "Jelas",
            RiskTag.NeedsClarification => "Tanyakan",
            RiskTag.Risky => "Berisiko",
            _ => "—"
        };

        static void ApplyAspectBadgeColor(VisualElement badgeBox, Label badgeLbl, RiskTag tag)
        {
            if (badgeBox == null || badgeLbl == null) return;
            Color bg, bd, fg;
            switch (tag)
            {
                case RiskTag.Clear:
                    bg = SelaFigmaUiRuntime.SageSoft;
                    bd = SelaFigmaUiRuntime.SageGreen;
                    fg = SelaFigmaUiRuntime.InkDark;
                    break;
                case RiskTag.NeedsClarification:
                    bg = SelaFigmaUiRuntime.AmberSoft;
                    bd = SelaFigmaUiRuntime.GoldAccent;
                    fg = SelaFigmaUiRuntime.InkDark;
                    break;
                case RiskTag.Risky:
                    bg = SelaFigmaUiRuntime.RiskSoft;
                    bd = SelaFigmaUiRuntime.RiskBrick;
                    fg = SelaFigmaUiRuntime.RiskBrick;
                    break;
                default:
                    bg = SelaFigmaUiRuntime.PaperCream;
                    bd = SelaFigmaUiRuntime.PaperBorder;
                    fg = SelaFigmaUiRuntime.MutedInk;
                    break;
            }
            badgeBox.style.backgroundColor = bg;
            badgeBox.style.borderTopColor = bd;
            badgeBox.style.borderRightColor = bd;
            badgeBox.style.borderBottomColor = bd;
            badgeBox.style.borderLeftColor = bd;
            badgeLbl.style.color = fg;
        }

        static void SetChipText(VisualElement chipHost, string text)
        {
            if (chipHost == null) return;
            var lbl = chipHost.Q<Label>("text-0") ?? chipHost.Q<Label>();
            if (lbl != null) lbl.text = text;
        }

        void StyleJobListCard(VisualElement card, GameState state, CompanyId company, bool selected, Action onClick)
        {
            if (card == null) return;
            bool isRiskyVisual = company == CompanyId.AksesPrima && state.day >= 4;
            bool isLocked = (company == CompanyId.KoperasiPijar && state.day < 3) ||
                            (company == CompanyId.AksesPrima && state.day < 4);

            card.style.opacity = isLocked && !selected ? 0.72f : 1f;
            card.style.borderTopWidth = selected ? 2.5f : 1.2f;
            card.style.borderRightWidth = selected ? 2.5f : 1.2f;
            card.style.borderBottomWidth = selected ? 2.5f : 1.2f;
            card.style.borderLeftWidth = selected ? 2.5f : 1.2f;
            card.style.borderTopColor = selected ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
            card.style.borderRightColor = selected ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
            card.style.borderBottomColor = selected ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
            card.style.borderLeftColor = selected ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
            card.style.backgroundColor = selected ? SelaFigmaUiRuntime.SageSoft : (isRiskyVisual ? SelaFigmaUiRuntime.RiskSoft : SelaFigmaUiRuntime.CardPaper);

            // Live InkStamp text on sidebar card
            var stampLbl = card.Q<Label>("text-0");
            if (stampLbl != null)
            {
                stampLbl.text = company switch
                {
                    CompanyId.AksesPrima => state.day < 4 ? "MASUK H4" : (state.GetVerification(CompanyId.AksesPrima).isVerified ? "BERISIKO" : "TAWARAN"),
                    _ => state.GetApplication(company).status switch
                    {
                        ApplicationStatus.Scheduled => "TERJADWAL",
                        ApplicationStatus.Offered => "DITERIMA",
                        ApplicationStatus.Rejected => "DITOLAK",
                        _ => company == CompanyId.KoperasiPijar && state.day < 3 ? "BUKA H3" : "TERBUKA"
                    }
                };
            }

            SelaFigmaUiRuntime.BindClick(card, onClick, playClick);
        }

        // ==================== 18A: FULL CV BUILDER + LIVE A4 PREVIEW ====================
        void BindLaptopCvBuilder(VisualElement root, CoreLoopDebugUI ui, GameLoopEngine engine, GameState state)
        {
            var d = state.cvDraft;

            var editorPane = root.Q(className: "cveditorpane-vars");
            var previewSheet = root.Q(className: "cvpreviewsheet-vars");
            if (editorPane != null)
            {
                if (editorPane.parent != null) SelaFigmaUiRuntime.ApplyGap(editorPane.parent, 20f, isRow: true);
                editorPane.style.paddingTop = 12;
                editorPane.style.paddingBottom = 12;
                SelaFigmaUiRuntime.ApplyGap(editorPane, 5f, isRow: false);
            }
            if (previewSheet != null)
                SelaFigmaUiRuntime.ApplyGap(previewSheet, 10f, isRow: false);

            var editorHeader = editorPane != null ? SelaFigmaUiRuntime.FindLabelContaining(editorPane, "CV BUILDER") : null;
            if (editorHeader != null) editorHeader.text = "DRAF CV RAKA";

            var syncNote = SelaFigmaUiRuntime.FindLabelContaining(root, "Otomatis tersinkron");
            if (syncNote != null) syncNote.text = "Draf ini dipakai saat kamu melamar.";

            var statusBadge = root.Q<Label>("text-0");
            if (statusBadge != null)
                statusBadge.text = d.HasExaggeratedClaim ? "Ada Klaim Berlebih" : "Siap Kirim";

            // Claim 1 (UI)
            var c1Box = root.Q(className: "claim1box-vars");
            if (c1Box != null) SelaFigmaUiRuntime.ApplyGap(c1Box, 5f, isRow: false);
            var c1Honest = root.Q(className: "claim1box_honest-vars");
            var c1Exag = root.Q(className: "claim1box_exag-vars");
            var c1HonestTxt = root.Q<Label>(className: "claim1box_honesttext-vars");
            var c1ExagTxt = root.Q<Label>(className: "claim1box_exagtext-vars");

            bool c1IsHonest = d.claim1 == ClaimChoice.Honest;
            StyleCvClaimOption(c1Honest, c1HonestTxt, c1IsHonest, false,
                $"{(c1IsHonest ? "✓" : "○")}  Merapikan antarmuka formulir pada proyek kuliah bersama tim.",
                () => engine.UpdateCvDraft(ClaimChoice.Honest, d.claim2, d.attachE1, d.attachE2));
            StyleCvClaimOption(c1Exag, c1ExagTxt, !c1IsHonest, true,
                $"{(!c1IsHonest ? "✓" : "○")}  Memimpin perancangan sistem produksi berskala besar.",
                () => engine.UpdateCvDraft(ClaimChoice.Exaggerated, d.claim2, d.attachE1, d.attachE2));

            // Claim 2 (QA)
            var c2Box = root.Q(className: "claim2box-vars");
            if (c2Box != null) SelaFigmaUiRuntime.ApplyGap(c2Box, 5f, isRow: false);
            var c2Honest = root.Q(className: "claim2box_honest-vars");
            var c2Exag = root.Q(className: "claim2box_exag-vars");
            var c2HonestTxt = root.Q<Label>(className: "claim2box_honesttext-vars");
            var c2ExagTxt = root.Q<Label>(className: "claim2box_exagtext-vars");

            bool c2IsHonest = d.claim2 == ClaimChoice.Honest;
            StyleCvClaimOption(c2Honest, c2HonestTxt, c2IsHonest, false,
                $"{(c2IsHonest ? "✓" : "○")}  Menguji formulir secara manual (kosong, format salah, valid).",
                () => engine.UpdateCvDraft(d.claim1, ClaimChoice.Honest, d.attachE1, d.attachE2));
            StyleCvClaimOption(c2Exag, c2ExagTxt, !c2IsHonest, true,
                $"{(!c2IsHonest ? "✓" : "○")}  Menjamin seluruh aplikasi bebas bug di semua kondisi.",
                () => engine.UpdateCvDraft(d.claim1, ClaimChoice.Exaggerated, d.attachE1, d.attachE2));

            // Attachments E0, E1, E2
            var tog0 = root.Q(className: "togglee0-vars");
            var tog1 = root.Q(className: "togglee1-vars");
            var tog2 = root.Q(className: "togglee2-vars");
            if (tog0 != null && tog0.parent != null) SelaFigmaUiRuntime.ApplyGap(tog0.parent, 8f, isRow: true);

            StyleEvidenceChip(tog0, root.Q<Label>(className: "togglee0_label-vars"), state.hasE0, state.hasE0 && d.attachE0,
                state.hasE0 ? $"{(d.attachE0 ? "✓" : "○")} E0 · Kuliah" : $"E0 ({state.e0Progress}/2)",
                state.hasE0 ? (Action)(() => engine.UpdateCvDraft(d.claim1, d.claim2, !d.attachE0, d.attachE1, d.attachE2)) : null);
            StyleEvidenceChip(tog1, root.Q<Label>(className: "togglee1_label-vars"), state.hasE1, state.hasE1 && d.attachE1,
                state.hasE1 ? $"{(d.attachE1 ? "✓" : "○")} E1 · UI" : $"E1 ({state.e1Progress}/2)",
                state.hasE1 ? (Action)(() => engine.UpdateCvDraft(d.claim1, d.claim2, !d.attachE1, d.attachE2)) : null);
            StyleEvidenceChip(tog2, root.Q<Label>(className: "togglee2_label-vars"), state.hasE2, state.hasE2 && d.attachE2,
                state.hasE2 ? $"{(d.attachE2 ? "✓" : "○")} E2 · QA" : (state.day < 2 ? "E2 (Hari 2)" : $"E2 ({state.e2Progress}/2)"),
                state.hasE2 ? (Action)(() => engine.UpdateCvDraft(d.claim1, d.claim2, d.attachE1, !d.attachE2)) : null);

            // Warning / integrity banner
            var warnBanner = root.Q(className: "cvwarningbanner-vars");
            var warnText = root.Q<Label>(className: "cvwarningtext-vars");
            if (warnBanner != null)
            {
                SelaFigmaUiRuntime.ApplyGap(warnBanner, 8f, isRow: true);
                warnBanner.style.backgroundColor = d.HasExaggeratedClaim ? SelaFigmaUiRuntime.RiskSoft : SelaFigmaUiRuntime.SageSoft;
                Color bCol = d.HasExaggeratedClaim ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.SageGreen;
                warnBanner.style.borderTopColor = bCol;
                warnBanner.style.borderRightColor = bCol;
                warnBanner.style.borderBottomColor = bCol;
                warnBanner.style.borderLeftColor = bCol;

                if (warnBanner.childCount >= 2)
                    warnBanner[0].style.display = d.HasExaggeratedClaim ? DisplayStyle.Flex : DisplayStyle.None;
            }
            if (warnText != null)
            {
                bool anySent = state.applicationA.status != ApplicationStatus.NotSent || state.applicationB.status != ApplicationStatus.NotSent;
                warnText.text = d.HasExaggeratedClaim
                    ? "Ada klaim melebihi bukti — pewawancara bisa menanyakannya langsung."
                    : (anySent
                        ? "Draf jujur. Lamaran yang sudah dikirim tetap memakai versi saat dikirim."
                        : "Klaim sesuai bukti kerjamu sendiri.");
                warnText.style.color = d.HasExaggeratedClaim ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.InkDark;
            }

            var goJobsBtn = SelaFigmaUiRuntime.FindButtonContaining(root, "KerjaLokal");
            if (goJobsBtn != null) goJobsBtn.text = "Buka KerjaLokal →";
            SelaFigmaUiRuntime.BindButton(goJobsBtn, () => ui.ToolkitSetLaptopPage(1), playClick);

            // Live A4 Paper Preview Sheet
            var pClaim1 = root.Q<Label>(className: "previewclaim1-vars");
            var pClaim2 = root.Q<Label>(className: "previewclaim2-vars");
            var pEvList = root.Q<Label>(className: "previewevidencelist-vars");
            var pIntBox = root.Q(className: "previewintegritybox-vars");
            var pIntTxt = root.Q<Label>(className: "previewintegritytext-vars");

            if (pClaim1 != null)
                pClaim1.text = c1IsHonest
                    ? "• Merapikan antarmuka formulir pada proyek kuliah bersama tim."
                    : "• Memimpin perancangan sistem produksi berskala besar. [Berlebih]";
            if (pClaim2 != null)
                pClaim2.text = c2IsHonest
                    ? "• Menguji formulir secara manual (kosong, format salah, valid)."
                    : "• Menjamin seluruh aplikasi bebas bug di semua kondisi. [Berlebih]";

            if (pEvList != null)
            {
                var lines = new List<string>();
                if (state.hasE0 && d.attachE0) lines.Add("✓ E0 · Proyek Kuliah Dasar (Formulir Kampus)");
                if (state.hasE1 && d.attachE1) lines.Add("✓ E1 · Perbandingan Antarmuka (Label & Pesan Error)");
                if (state.hasE2 && d.attachE2) lines.Add("✓ E2 · Catatan Pengujian Manual (3 Kasus Uji)");
                if (lines.Count == 0) lines.Add("○ Belum ada bukti terlampir — susun E0/E1/E2 di Papan Bukti.");
                pEvList.text = string.Join("\n", lines);
            }

            if (pIntBox != null)
                pIntBox.style.backgroundColor = d.HasExaggeratedClaim ? SelaFigmaUiRuntime.RiskSoft : SelaFigmaUiRuntime.SageSoft;
            if (pIntTxt != null)
            {
                pIntTxt.text = d.HasExaggeratedClaim
                    ? "Status Klaim: Mengandung klaim berlebih — siap-siap koreksi jujur saat ditanya."
                    : "Status Klaim: Jujur sesuai bukti yang dikerjakan sendiri.";
                pIntTxt.style.color = d.HasExaggeratedClaim ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.InkDark;
            }
        }

        void StyleCvClaimOption(VisualElement box, Label lbl, bool selected, bool isExaggerated, string text, Action onClick)
        {
            if (box == null) return;
            if (lbl != null)
            {
                lbl.text = text;
                lbl.style.unityFontStyleAndWeight = selected ? FontStyle.Bold : FontStyle.Normal;
                lbl.style.color = selected && isExaggerated ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.InkDark;
            }
            Color bg = selected ? (isExaggerated ? SelaFigmaUiRuntime.RiskSoft : SelaFigmaUiRuntime.SageSoft) : SelaFigmaUiRuntime.CardPaper;
            Color bd = selected ? (isExaggerated ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.FocusBlue) : SelaFigmaUiRuntime.PaperBorder;
            box.style.backgroundColor = bg;
            box.style.borderTopWidth = selected ? 1.5f : 1f;
            box.style.borderRightWidth = selected ? 1.5f : 1f;
            box.style.borderBottomWidth = selected ? 1.5f : 1f;
            box.style.borderLeftWidth = selected ? 1.5f : 1f;
            box.style.borderTopColor = bd;
            box.style.borderRightColor = bd;
            box.style.borderBottomColor = bd;
            box.style.borderLeftColor = bd;
            SelaFigmaUiRuntime.BindClick(box, onClick, playClick);
        }

        void StyleEvidenceChip(VisualElement chip, Label lbl, bool unlocked, bool attached, string text, Action onClick)
        {
            if (chip == null) return;
            chip.style.paddingLeft = 8;
            chip.style.paddingRight = 8;
            if (lbl != null)
            {
                lbl.text = text;
                lbl.style.fontSize = 12;
                lbl.style.color = unlocked ? SelaFigmaUiRuntime.InkDark : SelaFigmaUiRuntime.MutedInk;
            }
            chip.style.opacity = unlocked ? 1f : 0.6f;
            chip.style.backgroundColor = attached ? SelaFigmaUiRuntime.SageSoft : SelaFigmaUiRuntime.PaperCream;
            Color bd = attached ? SelaFigmaUiRuntime.SageGreen : SelaFigmaUiRuntime.PaperBorder;
            chip.style.borderTopColor = bd;
            chip.style.borderRightColor = bd;
            chip.style.borderBottomColor = bd;
            chip.style.borderLeftColor = bd;
            if (onClick != null)
                SelaFigmaUiRuntime.BindClick(chip, onClick, playClick);
        }

        // ==================== 18B: FULL EMAIL KERJA (DYNAMIC ITEM TEMPLATE) ====================
        void BindLaptopWorkEmail(VisualElement root, CoreLoopDebugUI ui, GameLoopEngine engine, GameState state)
        {
            var workspace = root.Q(className: "emailworkspace-vars");
            if (workspace != null)
            {
                SelaFigmaUiRuntime.ApplyGap(workspace, 12f, isRow: false);
                if (workspace.childCount > 0 && workspace[0].childCount > 0)
                    SelaFigmaUiRuntime.ApplyGap(workspace[0][0], 10f, isRow: true);
            }

            var emails = NarrativeContent.GetWorkEmails(state);
            var countBadge = root.Q<Label>("text-0");
            if (countBadge != null)
                countBadge.text = $"{emails.Count} PESAN MASUK";

            var scrollContent = SelaFigmaUiRuntime.FindScrollContent(root);
            if (scrollContent == null) return;
            scrollContent.Clear();

            if (emails.Count == 0)
            {
                var empty = new Label("Belum ada email masuk. Lamar lowongan di KerjaLokal.id terlebih dahulu.");
                empty.style.fontSize = 15;
                empty.style.color = SelaFigmaUiRuntime.MutedInk;
                empty.style.marginTop = 16;
                scrollContent.Add(empty);
                return;
            }

            for (int i = 0; i < emails.Count; i++)
            {
                var em = emails[i];
                VisualElement itemRoot = workEmailItemUxml != null ? workEmailItemUxml.Instantiate() : null;
                if (itemRoot != null)
                {
                    itemRoot.style.alignSelf = Align.Stretch;
                    if (i > 0) itemRoot.style.marginTop = 12;

                    var card = itemRoot.Q(className: "sela-item-workemail") ?? itemRoot;
                    SelaFigmaUiRuntime.ApplyGap(card, 6f, isRow: false);
                    bool isArchive = !em.ActionCompany.HasValue;
                    if (em.IsWarning)
                    {
                        card.style.backgroundColor = SelaFigmaUiRuntime.RiskSoft;
                        card.style.borderTopColor = SelaFigmaUiRuntime.RiskBrick;
                        card.style.borderRightColor = SelaFigmaUiRuntime.RiskBrick;
                        card.style.borderBottomColor = SelaFigmaUiRuntime.RiskBrick;
                        card.style.borderLeftColor = SelaFigmaUiRuntime.RiskBrick;
                    }
                    else if (isArchive)
                    {
                        card.style.backgroundColor = SelaFigmaUiRuntime.PaperCream;
                    }

                    var senderLbl = itemRoot.Q<Label>("text-0");
                    if (senderLbl != null) senderLbl.text = em.Sender;

                    var dayBadge = itemRoot.Q("instance-0")?.Q<Label>("text-0");
                    if (dayBadge != null)
                        dayBadge.text = em.IsWarning ? "PERINGATAN" : (isArchive ? "ARSIP" : $"HARI {state.day}");

                    var subjLbl = itemRoot.Q<Label>("text-2");
                    if (subjLbl != null) subjLbl.text = em.Subject;

                    var bodyLbl = itemRoot.Q<Label>("text-3");
                    if (bodyLbl != null)
                    {
                        bodyLbl.text = em.Body;
                        bodyLbl.style.whiteSpace = WhiteSpace.Normal;
                    }

                    var timeChip = itemRoot.Q("instance-1");
                    var actionBtn = itemRoot.Q<Button>("text-5") ?? itemRoot.Q<Button>();

                    BindWorkEmailAction(em, state, engine, ui, timeChip, actionBtn);
                    scrollContent.Add(itemRoot);
                }
            }
        }

        void BindWorkEmailAction(WorkEmailEntry em, GameState state, GameLoopEngine engine, CoreLoopDebugUI ui, VisualElement timeChip, Button actionBtn)
        {
            if (actionBtn == null) return;

            // Hide action bar on old pre-game rejection archive emails so inbox feels authentic
            if (!em.ActionCompany.HasValue)
            {
                if (timeChip != null) timeChip.style.display = DisplayStyle.None;
                actionBtn.style.display = DisplayStyle.None;
                return;
            }

            actionBtn.style.display = DisplayStyle.Flex;
            var co = em.ActionCompany.Value;
            if (co == CompanyId.AksesPrima)
            {
                if (timeChip != null) timeChip.style.display = DisplayStyle.None;
                actionBtn.text = "Cek di Map Tawaran";
                actionBtn.RemoveFromClassList("sela-button-primary");
                actionBtn.AddToClassList("sela-button-secondary");
                SelaFigmaUiRuntime.BindButton(actionBtn, () => ui.ToolkitOpenStation("BagAndOffers"), playClick);
                return;
            }

            var app = state.GetApplication(co);
            if (app.status == ApplicationStatus.Scheduled)
            {
                var req = new ActivityRequest(ActivityType.AttendInterview, co);
                var prev = engine.GetPreview(req);
                if (timeChip != null)
                {
                    timeChip.style.display = DisplayStyle.Flex;
                    var tLbl = timeChip.Q<Label>("text-0");
                    if (tLbl != null) tLbl.text = "2 JAM";
                }
                actionBtn.text = prev.Availability.IsAvailable ? "Masuk Wawancara →" : $"Interview H{app.interviewDay} · 13:00";
                actionBtn.SetEnabled(prev.Availability.IsAvailable);
                SelaFigmaUiRuntime.BindButton(actionBtn, () => ui.ToolkitRequestActivity(req), playClick);
                return;
            }

            if (app.status == ApplicationStatus.Offered)
            {
                if (timeChip != null) timeChip.style.display = DisplayStyle.None;
                actionBtn.text = "Buka Map Tawaran →";
                SelaFigmaUiRuntime.BindButton(actionBtn, () => ui.ToolkitOpenStation("BagAndOffers"), playClick);
                return;
            }

            if (timeChip != null) timeChip.style.display = DisplayStyle.None;
            actionBtn.text = $"Lihat {ActivitySystem.GetCompanyName(co)}";
            actionBtn.RemoveFromClassList("sela-button-primary");
            actionBtn.AddToClassList("sela-button-secondary");
            SelaFigmaUiRuntime.BindButton(actionBtn, () =>
            {
                ui.ToolkitSelectedJobCompany = co;
                ui.ToolkitSetLaptopPage(1);
            }, playClick);
        }

        // ==================== 19: WAWANCARA VIDEO CALL (NARA & BAGAS — 100% DYNAMIC) ====================
        void BindLaptopInterview(VisualElement root, CoreLoopDebugUI ui, GameState state)
        {
            var dlg = ui.ToolkitDialogue;
            if (dlg == null || dlg.IsComplete) return;

            var node = dlg.Current;
            CompanyId co = ui.ToolkitInterviewCompany;
            bool isBagas = co == CompanyId.KoperasiPijar;
            string compName = ActivitySystem.GetCompanyName(co).ToUpperInvariant();

            var topTitle = SelaFigmaUiRuntime.FindLabelContaining(root, "TEMUVIDEO");
            if (topTitle != null)
            {
                topTitle.text = $"TEMUVIDEO · {compName}";
                if (topTitle.parent != null)
                {
                    SelaFigmaUiRuntime.ApplyGap(topTitle.parent, 12f, isRow: true);
                    // Dynamic progress badge (PEMBUKA / KOREKSI KLAIM / PERTANYAAN 1/2 / PERTANYAAN 2/2)
                    var progressBadge = topTitle.parent.Q<Label>("text-0");
                    if (progressBadge != null)
                    {
                        bool hasCorrection = dlg.LineCount >= 4;
                        int idx = dlg.CurrentIndex;
                        if (idx == 0) progressBadge.text = "PEMBUKA";
                        else if (hasCorrection && idx == 1) progressBadge.text = "KOREKSI KLAIM CV";
                        else
                        {
                            int qNum = hasCorrection ? (idx - 1) : idx;
                            progressBadge.text = $"PERTANYAAN {Mathf.Clamp(qNum, 1, 2)} / 2";
                        }
                    }
                }
            }

            // Dynamic top-right speaker role (Nara vs Bagas!)
            var roleLbl = SelaFigmaUiRuntime.FindLabelContaining(root, "Lead UI Designer")
                          ?? SelaFigmaUiRuntime.FindLabelContaining(root, "Koordinator Web");
            if (roleLbl != null)
                roleLbl.text = isBagas ? "Bagas · Koordinator Web Support" : "Nara · Lead UI Designer";

            var speakerPill = SelaFigmaUiRuntime.FindLabelContaining(root, "• ");
            if (speakerPill != null) speakerPill.text = $"• {node.Speaker.ToUpperInvariant()} · {compName}";

            // Give Bagas a distinct warm office backdrop & olive shirt vs Nara's slate-blue blazer
            if (speakerPill != null && speakerPill.parent?.parent != null)
            {
                var videoBox = speakerPill.parent.parent;
                if (videoBox.childCount >= 5)
                {
                    // [1] left accent wall, [4] torso/shirt silhouette
                    videoBox[1].style.backgroundColor = isBagas
                        ? new Color(0.420f, 0.541f, 0.447f, 0.85f)   // Sage wall for Koperasi Pijar
                        : new Color(0.682f, 0.455f, 0.384f, 0.82f);  // Terracotta wall for Studio Lajur
                    videoBox[4].style.backgroundColor = isBagas
                        ? SelaFigmaUiRuntime.Terracotta               // Warm shirt for Bagas
                        : SelaFigmaUiRuntime.SlateAccent;             // Slate blazer for Nara
                }
            }

            // Question subtitle label inside interview feed
            var questionLbl = SelaFigmaUiRuntime.FindLabelContaining(root, "Di lampiran")
                              ?? SelaFigmaUiRuntime.FindLabelContaining(root, "\"");
            if (questionLbl != null)
            {
                questionLbl.text = $"\"{node.Text}\"";
                questionLbl.style.whiteSpace = WhiteSpace.Normal;
            }

            // Clean sticky note header (remove robotic "(NON-PUBLIK)" tag)
            var nonPub = SelaFigmaUiRuntime.FindLabelContaining(root, "NON-PUBLIK");
            if (nonPub != null) nonPub.text = "CATATAN PRIBADI RAKA";

            // Dynamic right sticky note ("Fakta yang Terlampir di CV") reflecting ACTUAL frozen snapshot!
            var stickyHeader = SelaFigmaUiRuntime.FindLabelContaining(root, "Fakta yang Terlampir di CV");
            var stickyBox = stickyHeader?.parent;
            if (stickyBox != null && stickyBox.childCount >= 4)
            {
                SelaFigmaUiRuntime.ApplyGap(stickyBox, 8f, isRow: false);
                var app = state.GetApplication(co);
                bool snapE1 = app != null && app.status != ApplicationStatus.NotSent ? app.snapshotHasE1 : (state.hasE1 && state.cvDraft.attachE1);
                bool snapE2 = app != null && app.status != ApplicationStatus.NotSent ? app.snapshotHasE2 : (state.hasE2 && state.cvDraft.attachE2);
                bool snapExag = app != null && app.status != ApplicationStatus.NotSent ? app.SnapshotHasExaggeration : state.cvDraft.HasExaggeratedClaim;

                // Card 1: Primary relevant evidence (E2 for Bagas, E1 for Nara)
                var card1 = stickyBox[2];
                if (card1.childCount >= 2 && card1[0] is Label c1Title && card1[1] is Label c1Body)
                {
                    if (isBagas)
                    {
                        c1Title.text = snapE2 ? "E2 · CATATAN UJI MANUAL (TERLAMPIR)" : "E2 · BELUM TERLAMPIR DI CV";
                        c1Title.style.color = snapE2 ? SelaFigmaUiRuntime.SageGreen : SelaFigmaUiRuntime.RiskBrick;
                        c1Body.text = snapE2
                            ? "3 kasus uji dicatat: kolom kosong, format salah, dan data valid."
                            : "Catatan uji manual E2 belum terlampir pada lamaran ini.";
                    }
                    else
                    {
                        c1Title.text = snapE1 ? "E1 · PERBANDINGAN ANTARMUKA (TERLAMPIR)" : "E1 · BELUM TERLAMPIR DI CV";
                        c1Title.style.color = snapE1 ? SelaFigmaUiRuntime.SageGreen : SelaFigmaUiRuntime.RiskBrick;
                        c1Body.text = snapE1
                            ? "Rapikan label formulir & uji pesan error sebelum-sesudah."
                            : "Contoh perbaikan antarmuka E1 belum terlampir pada lamaran ini.";
                    }
                }

                // Card 2: E0 collaboration fact OR exaggerated claim alert
                var card2 = stickyBox[3];
                if (card2.childCount >= 2 && card2[0] is Label c2Title && card2[1] is Label c2Body)
                {
                    if (snapExag)
                    {
                        c2Title.text = "PERINGATAN · KLAIM BERLEBIH DI CV";
                        c2Title.style.color = SelaFigmaUiRuntime.RiskBrick;
                        c2Body.text = "CV terkirim memuat klaim berlebih. Luruskan secara jujur bila ditanya.";
                    }
                    else
                    {
                        c2Title.text = "E0 · PROYEK KULIAH (KOLABORASI)";
                        c2Title.style.color = SelaFigmaUiRuntime.SageGreen;
                        c2Body.text = "Antarmuka dikerjakan Raka; backend dibantu Arman.";
                    }
                }
            }

            // Choice cards (use real KeyCap UI & remove spoiler badges!)
            var choiceHeader = SelaFigmaUiRuntime.FindLabelExact(root, "PILIH JAWABANMU");
            var choicesRow = choiceHeader?.parent?.childCount >= 2 ? choiceHeader.parent[1] : null;
            if (choicesRow != null)
            {
                SelaFigmaUiRuntime.ApplyGap(choicesRow, 16f, isRow: true);
                int count = node.ChoiceCount;

                if (count == 0)
                {
                    for (int i = 0; i < choicesRow.childCount; i++)
                        choicesRow[i].style.display = i == 0 ? DisplayStyle.Flex : DisplayStyle.None;
                    var first = choicesRow[0];
                    bool finishing = dlg.WillFinishOnAdvance;
                    BindInterviewChoiceCard(first, "Enter", finishing ? "Akhiri panggilan" : "Lanjutkan percakapan", true,
                        () => ui.ToolkitAdvanceDialogue(-1));
                }
                else
                {
                    for (int i = 0; i < choicesRow.childCount; i++)
                    {
                        bool show = i < count;
                        choicesRow[i].style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
                        if (!show) continue;

                        int choiceIdx = i;
                        var card = choicesRow[i];
                        bool isSel = ui.ToolkitDialogueChoice == i || (ui.ToolkitDialogueChoice < 0 && i == 0);
                        BindInterviewChoiceCard(card, (i + 1).ToString(), node.ChoiceAt(i).Text, isSel,
                            () => ui.ToolkitAdvanceDialogue(choiceIdx));
                    }
                }
            }
        }

        void BindInterviewChoiceCard(VisualElement card, string keyCapText, string bodyText, bool isSel, Action onClick)
        {
            if (card == null) return;
            card.style.borderTopWidth = isSel ? 2.5f : 1.2f;
            card.style.borderRightWidth = isSel ? 2.5f : 1.2f;
            card.style.borderBottomWidth = isSel ? 2.5f : 1.2f;
            card.style.borderLeftWidth = isSel ? 2.5f : 1.2f;
            Color bd = isSel ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
            card.style.borderTopColor = bd;
            card.style.borderRightColor = bd;
            card.style.borderBottomColor = bd;
            card.style.borderLeftColor = bd;
            card.style.backgroundColor = isSel ? SelaFigmaUiRuntime.SageSoft : SelaFigmaUiRuntime.CardPaper;

            card.Clear();
            card.style.flexDirection = FlexDirection.Column;
            card.style.justifyContent = Justify.SpaceBetween;
            card.style.alignItems = Align.FlexStart;

            var topRow = new VisualElement();
            topRow.style.flexDirection = FlexDirection.Row;
            topRow.style.alignItems = Align.FlexStart;
            topRow.style.flexGrow = 1;
            var cap = SelaFigmaUiRuntime.CreateKeyCap(keyCapText, compact: false);
            cap.style.marginTop = 2;
            topRow.Add(cap);

            var bodyLbl = new Label(bodyText);
            bodyLbl.style.marginLeft = 10;
            bodyLbl.style.fontSize = 14;
            bodyLbl.style.color = SelaFigmaUiRuntime.InkDark;
            bodyLbl.style.whiteSpace = WhiteSpace.Normal;
            bodyLbl.style.flexShrink = 1;
            bodyLbl.style.flexGrow = 1;
            topRow.Add(bodyLbl);
            card.Add(topRow);

            var hintRow = new VisualElement();
            hintRow.style.marginTop = 8;
            SelaFigmaUiRuntime.PopulateRichKeybindRow(
                hintRow,
                isSel ? "[Enter] Pilih jawaban ini" : "Klik untuk memilih",
                isSel ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.MutedInk,
                11f,
                boldText: true,
                compactKeyCap: true);
            card.Add(hintRow);

            SelaFigmaUiRuntime.BindClick(card, onClick, playClick);
        }
    }
}
