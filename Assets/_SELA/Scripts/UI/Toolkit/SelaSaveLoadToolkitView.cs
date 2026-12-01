using System;
using UnityEngine;
using UnityEngine.UIElements;
using SELA.Core;

namespace SELA.UI.Toolkit
{
    /// <summary>
    /// Reusable UI Toolkit controller for standalone Figma v3 screens:
    /// 02 (Muat Simpanan), 02B (Simpan Permainan), and 02C (Modal Konfirmasi Slot).
    /// Used in both MainMenu and Gameplay Pause Menu.
    /// </summary>
    public class SelaSaveLoadToolkitView
    {
        public enum Mode { Load, Save }

        readonly VisualElement host;
        readonly VisualTreeAsset loadUxml;
        readonly VisualTreeAsset saveUxml;
        readonly VisualTreeAsset confirmUxml;
        readonly SaveSystem saveSystem;
        readonly Func<GameState> currentStateProvider;
        readonly Action<int> onLoadSlot;
        readonly Action<int> onSaveSlot;
        readonly Action<int> onDeleteSlot;
        readonly Action onClosed;
        readonly Action playClick;

        VisualElement activeContainer;
        VisualElement mainCard;
        VisualElement slotsContainer;
        Label footerCountLabel;
        Label currentProgressLabel;

        // Standalone 02C Confirm modal container
        VisualElement confirmContainer;
        VisualElement confirmCard;
        Label confirmKicker;
        Label confirmTitle;
        Label confirmSummary;
        Label confirmNote;
        Button confirmCancelBtn;
        Button confirmActionBtn;

        Mode activeMode;
        int pendingConfirmSlot = -1;
        bool pendingConfirmIsDelete;

        public bool IsOpen => activeContainer != null && activeContainer.style.display != DisplayStyle.None;
        public bool IsConfirmOpen => confirmContainer != null && confirmContainer.style.display != DisplayStyle.None;

        public SelaSaveLoadToolkitView(
            VisualElement host,
            VisualTreeAsset loadUxml,
            VisualTreeAsset saveUxml,
            VisualTreeAsset confirmUxml,
            SaveSystem saveSystem,
            Func<GameState> currentStateProvider,
            Action<int> onLoadSlot,
            Action<int> onSaveSlot,
            Action<int> onDeleteSlot,
            Action onClosed,
            Action playClick)
        {
            this.host = host;
            this.loadUxml = loadUxml;
            this.saveUxml = saveUxml;
            this.confirmUxml = confirmUxml;
            this.saveSystem = saveSystem;
            this.currentStateProvider = currentStateProvider;
            this.onLoadSlot = onLoadSlot;
            this.onSaveSlot = onSaveSlot;
            this.onDeleteSlot = onDeleteSlot;
            this.onClosed = onClosed;
            this.playClick = playClick;
        }

        public void Open(Mode mode)
        {
            CloseImmediate();
            activeMode = mode;
            pendingConfirmSlot = -1;

            var asset = mode == Mode.Save ? saveUxml : loadUxml;
            if (asset == null || host == null) return;

            activeContainer = SelaFigmaUiRuntime.InstantiateScreen(asset, host, stripMockupRoom: true, keepDimOverlay: true);
            var screen = SelaFigmaUiRuntime.GetScreenRoot(activeContainer);

            // v3 Screen children: [0]=dimbackdrop, [1]=folder tab badge, [2]=centered 716px Manila sheet
            if (screen != null && screen.childCount >= 3)
            {
                mainCard = screen[2];
            }

            if (mainCard != null)
            {
                var closeBtn = SelaFigmaUiRuntime.FindButtonContaining(mainCard, "Tutup");
                SelaFigmaUiRuntime.BindButton(closeBtn, Close, playClick);

                slotsContainer = SelaFigmaUiRuntime.FindScrollContent(mainCard);

                if (mode == Mode.Load)
                {
                    // [0]=header, [1]=ScrollView, [2]=footer, [3]=brass clip
                    if (mainCard.childCount >= 3)
                    {
                        var subLbl = mainCard[0].Query<Label>().Last();
                        if (subLbl != null)
                        {
                            subLbl.style.whiteSpace = WhiteSpace.Normal;
                            subLbl.style.maxWidth = 490;
                        }
                        footerCountLabel = mainCard[2].Q<Label>();
                    }
                }
                else
                {
                    // [0]=header, [1]=current progress banner, [2]=ScrollView, [3]=brass clip
                    if (mainCard.childCount >= 2)
                    {
                        currentProgressLabel = mainCard[1].Q<Label>();
                        if (currentProgressLabel != null)
                        {
                            currentProgressLabel.style.whiteSpace = WhiteSpace.Normal;
                            currentProgressLabel.style.flexShrink = 1;
                            currentProgressLabel.style.maxWidth = 500;
                        }
                    }
                }
            }

            HideConfirm();
            Refresh();
            SelaFigmaUiRuntime.ApplyTextScale(activeContainer, GameSettings.TextScaleMultiplier);
        }

        public void Close()
        {
            CloseImmediate();
            onClosed?.Invoke();
        }

        public void CloseImmediate()
        {
            HideConfirm();
            if (activeContainer != null)
            {
                activeContainer.RemoveFromHierarchy();
                activeContainer = null;
            }
            mainCard = null;
            slotsContainer = null;
            footerCountLabel = null;
            currentProgressLabel = null;
            pendingConfirmSlot = -1;
        }

        public bool HandleEscape()
        {
            if (!IsOpen) return false;
            playClick?.Invoke();
            if (pendingConfirmSlot > 0)
            {
                HideConfirm();
                return true;
            }
            Close();
            return true;
        }

        public void Refresh()
        {
            if (!IsOpen || slotsContainer == null || saveSystem == null) return;

            var slots = saveSystem.GetManualSlots();
            int filledCount = 0;
            for (int i = 0; i < slots.Length; i++)
                if (slots[i].HasSave) filledCount++;

            if (activeMode == Mode.Load && footerCountLabel != null)
                footerCountLabel.text = $"{filledCount} dari {SaveSystem.ManualSlotCount} slot manual terisi";

            if (activeMode == Mode.Save && currentProgressLabel != null)
            {
                var st = currentStateProvider?.Invoke();
                if (st != null)
                    currentProgressLabel.text = $"Hari {st.day} · {st.FormattedTime} ({st.session}) · Bukti: {st.EvidenceSummary}";
            }

            slotsContainer.Clear();
            for (int i = 0; i < slots.Length; i++)
            {
                var row = BuildSlotRow(slots[i], i > 0);
                slotsContainer.Add(row);
            }
        }

        VisualElement BuildSlotRow(ManualSaveSlotInfo info, bool addTopMargin)
        {
            bool highlight = (activeMode == Mode.Load && info.IsTopSlot) ||
                             (activeMode == Mode.Save && !info.HasSave);

            var card = new VisualElement();
            card.style.flexDirection = FlexDirection.Row;
            card.style.justifyContent = Justify.SpaceBetween;
            card.style.alignItems = Align.Center;
            card.style.width = 660;
            card.style.paddingLeft = 18;
            card.style.paddingRight = 18;
            card.style.paddingTop = 16;
            card.style.paddingBottom = 16;
            card.style.borderTopLeftRadius = 6;
            card.style.borderTopRightRadius = 6;
            card.style.borderBottomLeftRadius = 6;
            card.style.borderBottomRightRadius = 6;
            card.style.borderTopWidth = highlight ? 2.5f : 1.2f;
            card.style.borderRightWidth = highlight ? 2.5f : 1.2f;
            card.style.borderBottomWidth = highlight ? 2.5f : 1.2f;
            card.style.borderLeftWidth = highlight ? 2.5f : 1.2f;
            card.style.borderTopColor = highlight ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
            card.style.borderRightColor = highlight ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
            card.style.borderBottomColor = highlight ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
            card.style.borderLeftColor = highlight ? SelaFigmaUiRuntime.FocusBlue : SelaFigmaUiRuntime.PaperBorder;
            card.style.backgroundColor = highlight
                ? SelaFigmaUiRuntime.SageSoft
                : (info.HasSave ? SelaFigmaUiRuntime.CardPaper : new Color(0.973f, 0.945f, 0.890f, 0.65f));
            if (addTopMargin) card.style.marginTop = 12;

            var left = new VisualElement();
            left.style.flexDirection = FlexDirection.Column;
            left.style.alignItems = Align.FlexStart;
            left.style.width = 408;

            var titleRow = new VisualElement();
            titleRow.style.flexDirection = FlexDirection.Row;
            titleRow.style.alignItems = Align.Center;

            var titleLbl = new Label(info.HasSave ? $"Slot {info.SlotIndex:00}" : $"Slot {info.SlotIndex:00} — Kosong");
            titleLbl.style.fontSize = 20;
            titleLbl.style.unityFontStyleAndWeight = FontStyle.Bold;
            titleLbl.style.color = info.HasSave || activeMode == Mode.Save ? SelaFigmaUiRuntime.InkDark : SelaFigmaUiRuntime.MutedInk;
            titleRow.Add(titleLbl);

            if (info.IsTopSlot)
            {
                var pill = new VisualElement();
                pill.style.marginLeft = 10;
                pill.style.paddingLeft = 8;
                pill.style.paddingRight = 8;
                pill.style.paddingTop = 2;
                pill.style.paddingBottom = 2;
                pill.style.borderTopLeftRadius = 999;
                pill.style.borderTopRightRadius = 999;
                pill.style.borderBottomLeftRadius = 999;
                pill.style.borderBottomRightRadius = 999;
                pill.style.backgroundColor = SelaFigmaUiRuntime.AmberSoft;
                pill.style.borderTopWidth = 1;
                pill.style.borderRightWidth = 1;
                pill.style.borderBottomWidth = 1;
                pill.style.borderLeftWidth = 1;
                pill.style.borderTopColor = SelaFigmaUiRuntime.GoldAccent;
                pill.style.borderRightColor = SelaFigmaUiRuntime.GoldAccent;
                pill.style.borderBottomColor = SelaFigmaUiRuntime.GoldAccent;
                pill.style.borderLeftColor = SelaFigmaUiRuntime.GoldAccent;

                var pillLbl = new Label("TERBARU");
                pillLbl.style.fontSize = 10;
                pillLbl.style.unityFontStyleAndWeight = FontStyle.Bold;
                pillLbl.style.color = SelaFigmaUiRuntime.InkDark;
                pill.Add(pillLbl);
                titleRow.Add(pill);
            }
            left.Add(titleRow);

            var summaryText = info.HasSave
                ? info.SummaryLine
                : (activeMode == Mode.Save ? "Simpan progres saat ini ke slot baru." : "Belum ada simpanan manual di slot ini.");
            var summaryLbl = new Label(summaryText);
            summaryLbl.style.marginTop = 4;
            summaryLbl.style.fontSize = info.HasSave ? 15 : 13;
            summaryLbl.style.unityFontStyleAndWeight = info.HasSave ? FontStyle.Bold : FontStyle.Normal;
            summaryLbl.style.color = info.HasSave ? SelaFigmaUiRuntime.InkDark : SelaFigmaUiRuntime.MutedInk;
            left.Add(summaryLbl);

            if (info.HasSave)
            {
                var detailLbl = new Label(info.DetailLine);
                detailLbl.style.marginTop = 3;
                detailLbl.style.fontSize = 13;
                detailLbl.style.color = SelaFigmaUiRuntime.MutedInk;
                left.Add(detailLbl);
            }

            card.Add(left);

            var actions = new VisualElement();
            actions.style.flexDirection = FlexDirection.Row;
            actions.style.alignItems = Align.Center;

            int slotNum = info.SlotIndex;

            if (activeMode == Mode.Load)
            {
                if (info.HasSave)
                {
                    var loadBtn = new Button { text = "Muat" };
                    loadBtn.AddToClassList(info.IsTopSlot ? "sela-button-primary" : "sela-button-secondary");
                    loadBtn.style.width = 104;
                    SelaFigmaUiRuntime.BindButton(loadBtn, () => onLoadSlot?.Invoke(slotNum), playClick);
                    actions.Add(loadBtn);

                    var delBtn = new Button { text = "Hapus" };
                    delBtn.AddToClassList("sela-button-danger");
                    delBtn.style.width = 96;
                    delBtn.style.marginLeft = 8;
                    SelaFigmaUiRuntime.BindButton(delBtn, () => ShowConfirm(info, isDelete: true), playClick);
                    actions.Add(delBtn);
                }
                else
                {
                    var badge = new VisualElement();
                    badge.style.paddingLeft = 12;
                    badge.style.paddingRight = 12;
                    badge.style.paddingTop = 5;
                    badge.style.paddingBottom = 5;
                    badge.style.borderTopLeftRadius = 999;
                    badge.style.borderTopRightRadius = 999;
                    badge.style.borderBottomLeftRadius = 999;
                    badge.style.borderBottomRightRadius = 999;
                    badge.style.backgroundColor = SelaFigmaUiRuntime.PaperFold;
                    var bl = new Label("KOSONG");
                    bl.style.fontSize = 11;
                    bl.style.unityFontStyleAndWeight = FontStyle.Bold;
                    bl.style.color = SelaFigmaUiRuntime.MutedInk;
                    badge.Add(bl);
                    actions.Add(badge);
                }
            }
            else
            {
                if (info.HasSave)
                {
                    var owBtn = new Button { text = "Timpa" };
                    owBtn.AddToClassList("sela-button-warm");
                    owBtn.style.width = 104;
                    SelaFigmaUiRuntime.BindButton(owBtn, () => ShowConfirm(info, isDelete: false), playClick);
                    actions.Add(owBtn);

                    var delBtn = new Button { text = "Hapus" };
                    delBtn.AddToClassList("sela-button-danger");
                    delBtn.style.width = 96;
                    delBtn.style.marginLeft = 8;
                    SelaFigmaUiRuntime.BindButton(delBtn, () => ShowConfirm(info, isDelete: true), playClick);
                    actions.Add(delBtn);
                }
                else
                {
                    var saveBtn = new Button { text = "+ Simpan di Sini" };
                    saveBtn.AddToClassList("sela-button-primary");
                    saveBtn.style.width = 208;
                    SelaFigmaUiRuntime.BindButton(saveBtn, () =>
                    {
                        onSaveSlot?.Invoke(slotNum);
                        Refresh();
                    }, playClick);
                    actions.Add(saveBtn);
                }
            }

            card.Add(actions);
            return card;
        }

        public void ShowConfirm(ManualSaveSlotInfo info, bool isDelete)
        {
            pendingConfirmSlot = info.SlotIndex;
            pendingConfirmIsDelete = isDelete;

            if (confirmContainer == null && confirmUxml != null && host != null)
            {
                confirmContainer = SelaFigmaUiRuntime.InstantiateScreen(confirmUxml, host, stripMockupRoom: true, keepDimOverlay: true);
                var sr = SelaFigmaUiRuntime.GetScreenRoot(confirmContainer);
                confirmCard = sr != null && sr.childCount >= 2 ? sr[1] : null;
                if (confirmCard != null)
                {
                    if (confirmCard.childCount > 0)
                    {
                        SelaFigmaUiRuntime.ApplyGap(confirmCard[0], 10f, isRow: false);
                        if (confirmCard[0].childCount > 0)
                            SelaFigmaUiRuntime.ApplyGap(confirmCard[0][0], 8f, isRow: true);
                    }
                    var labels = confirmCard.Query<Label>().ToList();
                    if (labels.Count >= 4)
                    {
                        confirmKicker = labels[0];
                        confirmTitle = labels[1];
                        confirmSummary = labels[2];
                        confirmNote = labels[3];
                    }
                    var btns = SelaFigmaUiRuntime.FindAllButtons(confirmCard);
                    if (btns.Count >= 2)
                    {
                        confirmCancelBtn = btns[0];
                        confirmActionBtn = btns[1];
                        SelaFigmaUiRuntime.BindButton(confirmCancelBtn, HideConfirm, playClick);
                        SelaFigmaUiRuntime.BindButton(confirmActionBtn, ExecutePendingConfirm, playClick);
                        SelaFigmaUiRuntime.ApplyGap(confirmCancelBtn.parent, 12f, isRow: true);
                    }
                }
            }

            if (confirmContainer == null)
            {
                ExecutePendingConfirm();
                return;
            }

            confirmContainer.style.display = DisplayStyle.Flex;
            confirmContainer.BringToFront();

            if (confirmCard != null)
            {
                Color border = isDelete ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.GoldAccent;
                confirmCard.style.borderTopColor = border;
                confirmCard.style.borderRightColor = border;
                confirmCard.style.borderBottomColor = border;
                confirmCard.style.borderLeftColor = border;
            }

            if (confirmKicker != null)
            {
                confirmKicker.text = isDelete ? "KONFIRMASI HAPUS" : "KONFIRMASI TIMPA";
                confirmKicker.style.color = isDelete ? SelaFigmaUiRuntime.RiskBrick : SelaFigmaUiRuntime.Terracotta;
            }

            if (confirmTitle != null)
                confirmTitle.text = isDelete ? $"Hapus Slot {info.SlotIndex:00}?" : $"Timpa Slot {info.SlotIndex:00}?";

            if (confirmSummary != null)
            {
                confirmSummary.style.whiteSpace = WhiteSpace.Normal;
                confirmSummary.style.maxWidth = 356;
                if (isDelete)
                {
                    confirmSummary.text = $"Slot {info.SlotIndex:00} · Hari {info.Day} · {info.FormattedTime} ({info.Session})";
                }
                else
                {
                    var st = currentStateProvider?.Invoke();
                    string cur = st != null ? $"Hari {st.day} · {st.FormattedTime}" : "Progres Saat Ini";
                    confirmSummary.text = $"Lama: Hari {info.Day} · {info.FormattedTime}  →  Baru: {cur}";
                }
            }

            if (confirmNote != null)
                confirmNote.text = isDelete
                    ? "Data simpanan yang dihapus tidak dapat dikembalikan."
                    : $"Simpanan lama pada Slot {info.SlotIndex:00} akan diganti progres saat ini.";

            if (confirmActionBtn != null)
            {
                confirmActionBtn.text = isDelete ? "Ya, Hapus" : "Ya, Timpa";
                confirmActionBtn.RemoveFromClassList("sela-button-danger");
                confirmActionBtn.RemoveFromClassList("sela-button-warm");
                confirmActionBtn.AddToClassList(isDelete ? "sela-button-danger" : "sela-button-warm");
            }

            SelaFigmaUiRuntime.ApplyTextScale(confirmContainer, GameSettings.TextScaleMultiplier);
        }

        public void HideConfirm()
        {
            pendingConfirmSlot = -1;
            if (confirmContainer != null)
            {
                confirmContainer.RemoveFromHierarchy();
                confirmContainer = null;
            }
            confirmCard = null;
            confirmKicker = null;
            confirmTitle = null;
            confirmSummary = null;
            confirmNote = null;
            confirmCancelBtn = null;
            confirmActionBtn = null;
        }

        void ExecutePendingConfirm()
        {
            if (pendingConfirmSlot < 1) return;
            int slot = pendingConfirmSlot;
            bool isDelete = pendingConfirmIsDelete;
            HideConfirm();

            if (isDelete)
            {
                saveSystem.DeleteManualSlot(slot);
                onDeleteSlot?.Invoke(slot);
            }
            else
            {
                onSaveSlot?.Invoke(slot);
            }
            Refresh();
        }
    }
}
