using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SELA.Core;

namespace SELA.UI
{
    /// <summary>
    /// Shared Figma v2 tactile Manual Save & Load modal (3 manual slots + Delete & Overwrite confirmations).
    /// Used by both MainMenuController (Load + Delete) and PauseMenuController (Save + Overwrite + Load + Delete).
    /// </summary>
    public class SelaManualSaveModal
    {
        public enum Mode { Load, Save }

        public GameObject Root { get; }
        public bool IsOpen => Root != null && Root.activeSelf;
        public bool HasConfirmationOpen => confirmModal != null && confirmModal.activeSelf;

        readonly SaveSystem saveSystem;
        readonly Action<int> onLoadSlot;
        readonly Action<int> onSaveSlot;
        readonly Action<int> onDeleteSlot;
        readonly Action onClosed;
        readonly Action playClick;

        Mode currentMode = Mode.Load;
        int pendingConfirmSlot = -1;
        bool pendingConfirmIsDelete;

        TMP_Text tabLabel;
        TMP_Text titleText;
        TMP_Text subtitleText;
        GameObject currentProgressBar;
        TMP_Text currentProgressText;
        TMP_Text footerLeftText;
        TMP_Text footerRightText;
        Button closeButton;

        struct SlotRowViews
        {
            public Image Card;
            public Outline Border;
            public TMP_Text SlotTitle;
            public GameObject BadgeObj;
            public Image BadgeBg;
            public TMP_Text BadgeText;
            public TMP_Text SummaryText;
            public TMP_Text DetailText;
            public Button PrimaryBtn;
            public Image PrimaryBtnBg;
            public TMP_Text PrimaryBtnLabel;
            public Button DeleteBtn;
        }

        readonly SlotRowViews[] rows = new SlotRowViews[SaveSystem.ManualSlotCount];

        // Right-side tactile confirmation modal (Delete or Overwrite)
        GameObject confirmModal;
        Image confirmCard;
        Outline confirmBorder;
        TMP_Text confirmTag;
        TMP_Text confirmHeading;
        Image confirmPillBg;
        TMP_Text confirmPillLine1;
        TMP_Text confirmPillLine2;
        Button confirmCancelBtn;
        Button confirmYesBtn;
        Image confirmYesBg;
        TMP_Text confirmYesLabel;

        public SelaManualSaveModal(
            Transform canvasParent,
            SaveSystem saveSystem,
            Action<int> onLoadSlot,
            Action<int> onSaveSlot,
            Action<int> onDeleteSlot,
            Action onClosed,
            Action playClick)
        {
            this.saveSystem = saveSystem ?? new SaveSystem();
            this.onLoadSlot = onLoadSlot;
            this.onSaveSlot = onSaveSlot;
            this.onDeleteSlot = onDeleteSlot;
            this.onClosed = onClosed;
            this.playClick = playClick;

            Root = BuildHierarchy(canvasParent);
            Root.SetActive(false);
        }

        public void Open(Mode mode, GameState liveState = null)
        {
            currentMode = mode;
            CloseConfirmation();
            Root.SetActive(true);
            Refresh(liveState);
            SelaUiTheme.ApplyTextScaleToHierarchy(Root.transform);
            FocusPrimary();
        }

        public void Close()
        {
            CloseConfirmation();
            if (Root != null) Root.SetActive(false);
            onClosed?.Invoke();
        }

        public bool HandleEscape()
        {
            if (!IsOpen) return false;
            playClick?.Invoke();
            if (HasConfirmationOpen)
            {
                CloseConfirmation();
                FocusPrimary();
                return true;
            }
            Close();
            return true;
        }

        public void Refresh(GameState liveState = null)
        {
            bool isSave = currentMode == Mode.Save;
            tabLabel.text = isSave ? "SIMPAN PERMAINAN · MANUAL" : "MUAT SIMPANAN · MANUAL";
            titleText.text = isSave ? "Simpan Permainan" : "Muat Simpanan";
            subtitleText.text = isSave
                ? "Simpan ke slot kosong atau timpa slot lama. Simpanan terbaru naik ke paling atas."
                : "Pilih slot manual untuk dilanjutkan. Slot teratas dipakai tombol Lanjutkan.";

            currentProgressBar.SetActive(isSave && liveState != null);
            if (isSave && liveState != null)
                currentProgressText.text = $"PROGRES SAAT INI: Hari {liveState.day} · {liveState.FormattedTime} ({liveState.session}) · Bukti {liveState.EvidenceSummary}";

            var slots = saveSystem.GetManualSlots();
            int filledCount = 0;

            for (int i = 0; i < SaveSystem.ManualSlotCount; i++)
            {
                var info = slots[i];
                var row = rows[i];
                if (info.HasSave) filledCount++;

                if (info.HasSave)
                {
                    row.SlotTitle.text = $"Slot {info.SlotIndex:00}";
                    row.SlotTitle.color = SelaUiTheme.InkDark;
                    row.SummaryText.text = info.SummaryLine;
                    row.SummaryText.color = SelaUiTheme.InkDark;
                    row.DetailText.text = info.DetailLine;
                    row.DetailText.gameObject.SetActive(true);

                    row.BadgeObj.SetActive(true);
                    if (info.IsTopSlot)
                    {
                        row.BadgeBg.color = SelaUiTheme.SageSoft;
                        row.BadgeText.color = SelaUiTheme.InkDark;
                        row.BadgeText.text = isSave ? "TERATAS" : "TERATAS · LANJUTKAN";
                    }
                    else
                    {
                        row.BadgeBg.color = SelaUiTheme.PaperCream;
                        row.BadgeText.color = SelaUiTheme.MutedInk;
                        row.BadgeText.text = "MANUAL";
                    }

                    bool highlight = (!isSave && info.IsTopSlot);
                    SelaUiTheme.ApplyFigmaSliced(row.Card, highlight ? "card_focus_9s" : "card_paper_9s", highlight ? SelaUiTheme.SageSoft : Color.white);
                    if (row.Border != null) row.Border.enabled = false;

                    row.PrimaryBtn.gameObject.SetActive(true);
                    row.PrimaryBtn.interactable = true;
                    var pLeFilled = row.PrimaryBtn.GetComponent<LayoutElement>();
                    if (pLeFilled != null) { pLeFilled.minWidth = 96f; pLeFilled.preferredWidth = 96f; }
                    if (isSave)
                    {
                        row.PrimaryBtnLabel.text = "Timpa";
                        SelaUiTheme.ApplyFigmaSliced(row.PrimaryBtnBg, "btn_warm_9s", Color.white);
                        row.PrimaryBtnLabel.color = SelaUiTheme.CardPaper;
                    }
                    else
                    {
                        row.PrimaryBtnLabel.text = "Muat";
                        SelaUiTheme.ApplyFigmaSliced(row.PrimaryBtnBg, info.IsTopSlot ? "btn_primary_9s" : "btn_secondary_9s", Color.white);
                        row.PrimaryBtnLabel.color = info.IsTopSlot ? SelaUiTheme.CardPaper : SelaUiTheme.InkDark;
                    }

                    row.DeleteBtn.gameObject.SetActive(true);
                    row.DeleteBtn.interactable = true;
                }
                else
                {
                    row.SlotTitle.text = $"Slot {info.SlotIndex:00} — Kosong";
                    row.SlotTitle.color = isSave ? SelaUiTheme.InkDark : SelaUiTheme.MutedInk;
                    row.SummaryText.text = isSave && liveState != null
                        ? $"Simpan progres Hari {liveState.day} · {liveState.FormattedTime} ke slot baru."
                        : "Belum ada simpanan manual di slot ini.";
                    row.SummaryText.color = SelaUiTheme.MutedInk;
                    row.DetailText.gameObject.SetActive(false);

                    row.BadgeObj.SetActive(!isSave);
                    if (!isSave)
                    {
                        row.BadgeBg.color = SelaUiTheme.PaperCream;
                        row.BadgeText.color = SelaUiTheme.MutedInk;
                        row.BadgeText.text = "KOSONG";
                    }

                    bool highlightEmptyForSave = isSave && filledCount < SaveSystem.ManualSlotCount;
                    SelaUiTheme.ApplyFigmaSliced(
                        row.Card,
                        highlightEmptyForSave ? "card_focus_9s" : "card_dashed_9s",
                        isSave ? SelaUiTheme.SageSoft : new Color(1f, 1f, 1f, 0.78f));
                    if (row.Border != null) row.Border.enabled = false;

                    row.PrimaryBtn.gameObject.SetActive(isSave);
                    if (isSave)
                    {
                        row.PrimaryBtn.interactable = true;
                        var pLeEmpty = row.PrimaryBtn.GetComponent<LayoutElement>();
                        if (pLeEmpty != null) { pLeEmpty.minWidth = 188f; pLeEmpty.preferredWidth = 188f; }
                        row.PrimaryBtnLabel.text = "+ Simpan di Sini";
                        SelaUiTheme.ApplyFigmaSliced(row.PrimaryBtnBg, "btn_primary_9s", Color.white);
                        row.PrimaryBtnLabel.color = SelaUiTheme.CardPaper;
                    }

                    row.DeleteBtn.gameObject.SetActive(false);
                }
            }

            footerLeftText.text = $"{filledCount} dari {SaveSystem.ManualSlotCount} slot manual terisi";
            footerRightText.text = isSave
                ? "[Enter] Simpan / Timpa  ·  [Esc] Tutup"
                : "[Enter] Muat Slot  ·  [Esc] Tutup";
        }

        void FocusPrimary()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i].PrimaryBtn != null && rows[i].PrimaryBtn.gameObject.activeInHierarchy && rows[i].PrimaryBtn.interactable)
                {
                    SelaUiTheme.FocusControl(rows[i].PrimaryBtn, Root.transform);
                    return;
                }
            }
            SelaUiTheme.FocusControl(closeButton, Root.transform);
        }

        void HandleSlotPrimaryClicked(int slotIndex)
        {
            playClick?.Invoke();
            var slots = saveSystem.GetManualSlots();
            var info = slots[slotIndex - 1];

            if (currentMode == Mode.Load)
            {
                if (!info.HasSave) return;
                onLoadSlot?.Invoke(slotIndex);
            }
            else
            {
                if (info.HasSave)
                {
                    OpenOverwriteConfirm(info);
                }
                else
                {
                    onSaveSlot?.Invoke(slotIndex);
                }
            }
        }

        void HandleSlotDeleteClicked(int slotIndex)
        {
            playClick?.Invoke();
            var slots = saveSystem.GetManualSlots();
            var info = slots[slotIndex - 1];
            if (!info.HasSave) return;
            OpenDeleteConfirm(info);
        }

        void OpenDeleteConfirm(ManualSaveSlotInfo info)
        {
            pendingConfirmSlot = info.SlotIndex;
            pendingConfirmIsDelete = true;
            confirmBorder.effectColor = SelaUiTheme.WarningBrick;
            confirmTag.text = "KONFIRMASI HAPUS";
            confirmTag.color = SelaUiTheme.WarningBrick;
            confirmHeading.text = $"Hapus Slot {info.SlotIndex:00}?";
            confirmPillBg.color = SelaUiTheme.WarningSoft;
            confirmPillLine1.text = $"Slot {info.SlotIndex:00} · Hari {info.Day} · {info.FormattedTime} ({info.Session})";
            confirmPillLine2.text = "Data simpanan yang dihapus tidak dapat dikembalikan.";
            confirmYesBg.color = SelaUiTheme.WarningBrick;
            confirmYesLabel.text = "Ya, Hapus";
            confirmModal.SetActive(true);
            SelaUiTheme.FocusControl(confirmCancelBtn, confirmModal.transform);
        }

        void OpenOverwriteConfirm(ManualSaveSlotInfo info)
        {
            pendingConfirmSlot = info.SlotIndex;
            pendingConfirmIsDelete = false;
            var live = GameLoopController.Instance != null ? GameLoopController.Instance.State : null;
            string newStamp = live != null ? $"Hari {live.day} · {live.FormattedTime}" : "Progres Baru";

            confirmBorder.effectColor = SelaUiTheme.Ochre;
            confirmTag.text = "KONFIRMASI TIMPA";
            confirmTag.color = SelaUiTheme.Terracotta;
            confirmHeading.text = $"Timpa Slot {info.SlotIndex:00}?";
            confirmPillBg.color = SelaUiTheme.AmberSoft;
            confirmPillLine1.text = $"Lama: Hari {info.Day} · {info.FormattedTime}  ->  Baru: {newStamp}";
            confirmPillLine2.text = $"Simpanan lama pada Slot {info.SlotIndex:00} akan diganti progres saat ini.";
            confirmYesBg.color = SelaUiTheme.Terracotta;
            confirmYesLabel.text = "Ya, Timpa";
            confirmModal.SetActive(true);
            SelaUiTheme.FocusControl(confirmCancelBtn, confirmModal.transform);
        }

        void CloseConfirmation()
        {
            pendingConfirmSlot = -1;
            if (confirmModal != null) confirmModal.SetActive(false);
        }

        void OnConfirmYesClicked()
        {
            playClick?.Invoke();
            int slot = pendingConfirmSlot;
            bool isDelete = pendingConfirmIsDelete;
            CloseConfirmation();
            if (slot < 1) return;

            if (isDelete)
            {
                saveSystem.DeleteManualSlot(slot);
                onDeleteSlot?.Invoke(slot);
                var live = GameLoopController.Instance != null ? GameLoopController.Instance.State : null;
                Refresh(live);
                FocusPrimary();
            }
            else
            {
                onSaveSlot?.Invoke(slot);
            }
        }

        GameObject BuildHierarchy(Transform parent)
        {
            var overlay = SelaUiTheme.CreatePanel("ManualSaveLoadOverlay", parent, SelaUiTheme.BackdropDark, withGrain: false);
            SelaUiTheme.Stretch(overlay.rectTransform);

            // Centered container holding left Manila folder sheet + optional right confirmation card
            var sheet = SelaUiTheme.CreatePanel("SaveLoadSheet", overlay.transform, SelaUiTheme.PaperCream, withGrain: true);
            var sheetRt = sheet.rectTransform;
            sheetRt.anchorMin = new Vector2(0.5f, 0.5f);
            sheetRt.anchorMax = new Vector2(0.5f, 0.5f);
            sheetRt.pivot = new Vector2(0.5f, 0.5f);
            sheetRt.anchoredPosition = Vector2.zero;
            sheetRt.sizeDelta = new Vector2(780f, 600f);
            SelaUiTheme.AddBorder(sheet.gameObject, SelaUiTheme.CardBorder, 1.5f);
            SelaUiTheme.AddPaperShadow(sheet.gameObject, 6f, -8f, 0.35f);

            var tab = SelaUiTheme.CreateManilaTab(sheet.transform, "MUAT SIMPANAN · MANUAL", new Vector2(18f, -1f));
            tabLabel = tab.GetComponentInChildren<TMP_Text>();
            SelaUiTheme.AddBrassClip(sheet.transform, new Vector2(1f, 1f), new Vector2(-46f, 2f));

            var vlg = sheet.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(28, 28, 26, 22);
            vlg.spacing = 14f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Header row
            var hdr = SelaUiTheme.CreateUIObject("HeaderRow", sheet.transform);
            var hdrHlg = hdr.AddComponent<HorizontalLayoutGroup>();
            hdrHlg.spacing = 12f;
            hdrHlg.childAlignment = TextAnchor.MiddleLeft;
            hdrHlg.childControlWidth = true;
            hdrHlg.childControlHeight = true;
            hdrHlg.childForceExpandWidth = false;
            hdrHlg.childForceExpandHeight = false;

            var titleCol = SelaUiTheme.CreateUIObject("TitleCol", hdr.transform);
            var titleLe = titleCol.AddComponent<LayoutElement>();
            titleLe.flexibleWidth = 1f;
            var tVlg = titleCol.AddComponent<VerticalLayoutGroup>();
            tVlg.spacing = 2f;
            tVlg.childControlWidth = true;
            tVlg.childControlHeight = true;

            titleText = SelaUiTheme.CreateText("Title", titleCol.transform, "Muat Simpanan", 28f, SelaUiTheme.InkDark, FontStyles.Bold);
            subtitleText = SelaUiTheme.CreateText("Subtitle", titleCol.transform, "", 13f, SelaUiTheme.MutedInk, FontStyles.Normal);

            closeButton = SelaUiTheme.CreateButton("CloseButton", hdr.transform, "Tutup [Esc]", SelaUiTheme.CardPaper, SelaUiTheme.InkDark, 14f, 40f);
            var closeLe = closeButton.GetComponent<LayoutElement>();
            closeLe.minWidth = 132f;
            closeLe.preferredWidth = 132f;
            closeLe.minHeight = 40f;
            closeLe.preferredHeight = 40f;
            closeButton.onClick.AddListener(() => { playClick?.Invoke(); Close(); });

            // Current progress bar (visible in Save mode)
            var curBarImg = SelaUiTheme.CreatePanel("CurrentProgressBar", sheet.transform, SelaUiTheme.AmberSoft, withGrain: false);
            currentProgressBar = curBarImg.gameObject;
            SelaUiTheme.AddBorder(currentProgressBar, SelaUiTheme.Ochre, 1f);
            var curHlg = currentProgressBar.AddComponent<HorizontalLayoutGroup>();
            curHlg.padding = new RectOffset(14, 14, 10, 10);
            curHlg.childAlignment = TextAnchor.MiddleLeft;
            curHlg.childControlWidth = true;
            curHlg.childControlHeight = true;
            currentProgressText = SelaUiTheme.CreateText("CurrentProgressText", currentProgressBar.transform, "", 13.5f, SelaUiTheme.InkDark, FontStyles.Bold);

            // 3 Manual Slot Cards
            var listObj = SelaUiTheme.CreateUIObject("SlotList", sheet.transform);
            var listLe = listObj.AddComponent<LayoutElement>();
            listLe.flexibleHeight = 1f;
            var listVlg = listObj.AddComponent<VerticalLayoutGroup>();
            listVlg.spacing = 12f;
            listVlg.childControlWidth = true;
            listVlg.childControlHeight = true;
            listVlg.childForceExpandWidth = true;
            listVlg.childForceExpandHeight = false;

            for (int i = 0; i < SaveSystem.ManualSlotCount; i++)
            {
                int slotNum = i + 1;
                var card = SelaUiTheme.CreatePanel($"SlotCard_{slotNum}", listObj.transform, SelaUiTheme.CardPaper, withGrain: false);
                var cardLe = card.gameObject.AddComponent<LayoutElement>();
                cardLe.minHeight = 112f;
                var border = SelaUiTheme.AddBorder(card.gameObject, SelaUiTheme.CardBorder, 1.2f);

                var rowHlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
                rowHlg.padding = new RectOffset(18, 18, 14, 14);
                rowHlg.spacing = 14f;
                rowHlg.childAlignment = TextAnchor.MiddleLeft;
                rowHlg.childControlWidth = true;
                rowHlg.childControlHeight = true;
                rowHlg.childForceExpandWidth = false;
                rowHlg.childForceExpandHeight = false;

                var infoCol = SelaUiTheme.CreateUIObject("Info", card.transform);
                var infoLe = infoCol.AddComponent<LayoutElement>();
                infoLe.flexibleWidth = 1f;
                var infoVlg = infoCol.AddComponent<VerticalLayoutGroup>();
                infoVlg.spacing = 4f;
                infoVlg.childControlWidth = true;
                infoVlg.childControlHeight = true;
                infoVlg.childForceExpandWidth = true;
                infoVlg.childForceExpandHeight = false;

                var topRow = SelaUiTheme.CreateUIObject("TopRow", infoCol.transform);
                var topHlg = topRow.AddComponent<HorizontalLayoutGroup>();
                topHlg.spacing = 10f;
                topHlg.childAlignment = TextAnchor.MiddleLeft;
                topHlg.childControlWidth = true;
                topHlg.childControlHeight = true;
                topHlg.childForceExpandWidth = false;
                topHlg.childForceExpandHeight = false;

                var sTitle = SelaUiTheme.CreateText("SlotTitle", topRow.transform, $"Slot {slotNum:00}", 18f, SelaUiTheme.InkDark, FontStyles.Bold);
                sTitle.textWrappingMode = TextWrappingModes.NoWrap;
                var badgeObj = SelaUiTheme.CreateBadgePill(topRow.transform, "MANUAL", SelaUiTheme.PaperCream, SelaUiTheme.MutedInk);
                var badgeBg = badgeObj.GetComponent<Image>();
                var badgeTxt = badgeObj.GetComponentInChildren<TMP_Text>();
                var topSpacer = SelaUiTheme.CreateUIObject("TopSpacer", topRow.transform);
                topSpacer.AddComponent<LayoutElement>().flexibleWidth = 1f;

                var sumTxt = SelaUiTheme.CreateText("Summary", infoCol.transform, "", 14.5f, SelaUiTheme.InkDark, FontStyles.Bold);
                var detTxt = SelaUiTheme.CreateText("Detail", infoCol.transform, "", 12.5f, SelaUiTheme.MutedInk, FontStyles.Normal);

                var actRow = SelaUiTheme.CreateUIObject("Actions", card.transform);
                var actHlg = actRow.AddComponent<HorizontalLayoutGroup>();
                actHlg.spacing = 8f;
                actHlg.childAlignment = TextAnchor.MiddleRight;
                actHlg.childControlWidth = true;
                actHlg.childControlHeight = true;
                actHlg.childForceExpandWidth = false;
                actHlg.childForceExpandHeight = false;

                var pBtn = SelaUiTheme.CreateButton("PrimaryAction", actRow.transform, "Muat", SelaUiTheme.SlateAccent, SelaUiTheme.CardPaper, 14f, 40f);
                var pLe = pBtn.GetComponent<LayoutElement>();
                pLe.minWidth = 96f; pLe.preferredWidth = 96f;
                pLe.minHeight = 40f; pLe.preferredHeight = 40f;
                pBtn.onClick.AddListener(() => HandleSlotPrimaryClicked(slotNum));

                var dBtn = SelaUiTheme.CreateButton("DeleteAction", actRow.transform, "Hapus", SelaUiTheme.WarningBrick, SelaUiTheme.CardPaper, 14f, 40f);
                var dLe = dBtn.GetComponent<LayoutElement>();
                dLe.minWidth = 88f; dLe.preferredWidth = 88f;
                dLe.minHeight = 40f; dLe.preferredHeight = 40f;
                dBtn.onClick.AddListener(() => HandleSlotDeleteClicked(slotNum));

                rows[i] = new SlotRowViews
                {
                    Card = card,
                    Border = border,
                    SlotTitle = sTitle,
                    BadgeObj = badgeObj,
                    BadgeBg = badgeBg,
                    BadgeText = badgeTxt,
                    SummaryText = sumTxt,
                    DetailText = detTxt,
                    PrimaryBtn = pBtn,
                    PrimaryBtnBg = pBtn.GetComponent<Image>(),
                    PrimaryBtnLabel = pBtn.GetComponentInChildren<TMP_Text>(),
                    DeleteBtn = dBtn
                };
            }

            // Footer
            var foot = SelaUiTheme.CreateUIObject("Footer", sheet.transform);
            var footHlg = foot.AddComponent<HorizontalLayoutGroup>();
            footHlg.childAlignment = TextAnchor.MiddleLeft;
            footHlg.childControlWidth = true;
            footHlg.childControlHeight = true;

            footerLeftText = SelaUiTheme.CreateText("FooterLeft", foot.transform, "", 12f, SelaUiTheme.MutedInk, FontStyles.Bold);
            footerLeftText.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            footerRightText = SelaUiTheme.CreateText("FooterRight", foot.transform, "", 12f, SelaUiTheme.SlateAccent, FontStyles.Bold, TextAlignmentOptions.Right);

            // Confirmation Modal overlay (Delete / Overwrite)
            var cOverlay = SelaUiTheme.CreatePanel("ConfirmSlotOverlay", overlay.transform, new Color(0.06f, 0.08f, 0.07f, 0.62f), withGrain: false);
            confirmModal = cOverlay.gameObject;
            SelaUiTheme.Stretch(cOverlay.rectTransform);

            confirmCard = SelaUiTheme.CreatePanel("ConfirmCard", confirmModal.transform, SelaUiTheme.CardPaper, withGrain: true);
            var cRt = confirmCard.rectTransform;
            cRt.anchorMin = new Vector2(0.5f, 0.5f);
            cRt.anchorMax = new Vector2(0.5f, 0.5f);
            cRt.pivot = new Vector2(0.5f, 0.5f);
            cRt.sizeDelta = new Vector2(460f, 300f);
            confirmBorder = SelaUiTheme.AddBorder(confirmCard.gameObject, SelaUiTheme.WarningBrick, 2f);
            SelaUiTheme.AddPaperShadow(confirmCard.gameObject, 6f, -8f, 0.42f);
            SelaUiTheme.AddMaskingTape(confirmCard.transform, new Vector2(0.5f, 1f), new Vector2(0f, 2f), 84f, 20f, -3f);

            var cVlg = confirmCard.gameObject.AddComponent<VerticalLayoutGroup>();
            cVlg.padding = new RectOffset(26, 26, 26, 22);
            cVlg.spacing = 12f;
            cVlg.childControlWidth = true;
            cVlg.childControlHeight = true;
            cVlg.childForceExpandWidth = true;
            cVlg.childForceExpandHeight = false;

            confirmTag = SelaUiTheme.CreateText("Tag", confirmCard.transform, "KONFIRMASI", 12f, SelaUiTheme.WarningBrick, FontStyles.Bold);
            confirmHeading = SelaUiTheme.CreateText("Heading", confirmCard.transform, "Hapus Slot?", 22f, SelaUiTheme.InkDark, FontStyles.Bold);

            confirmPillBg = SelaUiTheme.CreatePanel("PreviewPill", confirmCard.transform, SelaUiTheme.WarningSoft, withGrain: false);
            var pVlg = confirmPillBg.gameObject.AddComponent<VerticalLayoutGroup>();
            pVlg.padding = new RectOffset(14, 14, 12, 12);
            pVlg.spacing = 4f;
            pVlg.childControlWidth = true;
            pVlg.childControlHeight = true;
            confirmPillLine1 = SelaUiTheme.CreateText("Line1", confirmPillBg.transform, "", 14f, SelaUiTheme.InkDark, FontStyles.Bold);
            confirmPillLine2 = SelaUiTheme.CreateText("Line2", confirmPillBg.transform, "", 12.5f, SelaUiTheme.MutedInk, FontStyles.Normal);

            var spacer = SelaUiTheme.CreateUIObject("Spacer", confirmCard.transform);
            spacer.AddComponent<LayoutElement>().flexibleHeight = 1f;

            var cBtns = SelaUiTheme.CreateUIObject("Buttons", confirmCard.transform);
            var cbHlg = cBtns.AddComponent<HorizontalLayoutGroup>();
            cbHlg.spacing = 12f;
            cbHlg.childControlWidth = true;
            cbHlg.childControlHeight = true;
            cbHlg.childForceExpandWidth = true;

            confirmCancelBtn = SelaUiTheme.CreateButton("CancelBtn", cBtns.transform, "Batal", SelaUiTheme.CardPaper, SelaUiTheme.InkDark, 15f, 44f);
            confirmCancelBtn.onClick.AddListener(() => { playClick?.Invoke(); CloseConfirmation(); FocusPrimary(); });

            confirmYesBtn = SelaUiTheme.CreateButton("YesBtn", cBtns.transform, "Ya, Hapus", SelaUiTheme.WarningBrick, SelaUiTheme.CardPaper, 15f, 44f);
            confirmYesBg = confirmYesBtn.GetComponent<Image>();
            confirmYesLabel = confirmYesBtn.GetComponentInChildren<TMP_Text>();
            confirmYesBtn.onClick.AddListener(OnConfirmYesClicked);

            confirmModal.SetActive(false);
            return overlay.gameObject;
        }
    }
}
