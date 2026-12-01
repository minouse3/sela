using System;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UIElements;

namespace SELA.UI.Toolkit
{
    /// <summary>
    /// Reusable UI Toolkit controller for standalone Figma v3 screens:
    /// 04 (Pengaturan) and 04B (Kredit).
    /// Implements live draggable sliders (Volume Utama, Volume Musik, Volume SFX, Sensitivitas, FOV),
    /// live pill switches (Balik Sumbu Y, Kurangi Gerak Kamera, Atmosfer Tenang), and live 100%/125%/150% chips.
    /// </summary>
    public class SelaSettingsCreditsToolkitView
    {
        readonly VisualElement host;
        readonly VisualTreeAsset settingsUxml;
        readonly VisualTreeAsset creditsUxml;
        readonly AudioMixer mainMixer;
        readonly Action onClosed;
        readonly Action<string> onToast;
        readonly Action playClick;

        VisualElement settingsContainer;
        VisualElement creditsContainer;
        bool settingsOpen;
        bool creditsOpen;

        Action<float> setMasterSlider;
        Action<float> setBgmSlider;
        Action<float> setSfxSlider;
        Action<float> setSensSlider;
        Action<float> setFovSlider;
        Action<bool> setInvertY;
        Action<bool> setReduceMotion;
        Action<bool> setLowAtmosphere;

        VisualElement chip100;
        VisualElement chip125;
        VisualElement chip150;

        public bool IsOpen => settingsOpen || creditsOpen;

        public SelaSettingsCreditsToolkitView(
            VisualElement host,
            VisualTreeAsset settingsUxml,
            VisualTreeAsset creditsUxml,
            AudioMixer mainMixer,
            Action onClosed,
            Action<string> onToast,
            Action playClick)
        {
            this.host = host;
            this.settingsUxml = settingsUxml;
            this.creditsUxml = creditsUxml;
            this.mainMixer = mainMixer;
            this.onClosed = onClosed;
            this.onToast = onToast;
            this.playClick = playClick;
        }

        public void OpenSettings()
        {
            CloseSilent();
            EnsureSettingsMounted();
            if (settingsContainer == null) return;
            settingsOpen = true;
            settingsContainer.style.display = DisplayStyle.Flex;
            settingsContainer.BringToFront();
            SyncFromSettings();
            SelaFigmaUiRuntime.ApplyTextScale(settingsContainer, GameSettings.TextScaleMultiplier);
        }

        public void OpenCredits()
        {
            CloseSilent();
            EnsureCreditsMounted();
            if (creditsContainer == null) return;
            creditsOpen = true;
            creditsContainer.style.display = DisplayStyle.Flex;
            creditsContainer.BringToFront();
            SelaFigmaUiRuntime.ApplyTextScale(creditsContainer, GameSettings.TextScaleMultiplier);
        }

        public void Close()
        {
            bool wasOpen = IsOpen;
            CloseSilent();
            if (wasOpen) onClosed?.Invoke();
        }

        void CloseSilent()
        {
            settingsOpen = false;
            creditsOpen = false;
            if (settingsContainer != null) settingsContainer.style.display = DisplayStyle.None;
            if (creditsContainer != null) creditsContainer.style.display = DisplayStyle.None;
        }

        public bool HandleEscape()
        {
            if (!IsOpen) return false;
            playClick?.Invoke();
            if (settingsOpen) SaveAndClose();
            else Close();
            return true;
        }

        void SaveAndClose()
        {
            GameSettings.ApplyMixer(mainMixer);
            GameSettings.Save();
            onToast?.Invoke("Pengaturan tersimpan.");
            Close();
        }

        void EnsureSettingsMounted()
        {
            if (settingsContainer != null || settingsUxml == null || host == null) return;

            settingsContainer = SelaFigmaUiRuntime.InstantiateScreen(settingsUxml, host, stripMockupRoom: true, keepDimOverlay: true);
            var settingsCard = settingsContainer.Q(className: "settingscard-vars");
            if (settingsCard != null)
            {
                settingsCard.style.overflow = Overflow.Visible;
                SelaFigmaUiRuntime.ApplyGap(settingsCard, 12f, isRow: false);
                BindSettingsRows(settingsCard);
                var saveBtn = SelaFigmaUiRuntime.FindButtonContaining(settingsCard, "Simpan");
                SelaFigmaUiRuntime.BindButton(saveBtn, SaveAndClose, playClick);
            }
        }

        void EnsureCreditsMounted()
        {
            if (creditsContainer != null || creditsUxml == null || host == null) return;

            creditsContainer = SelaFigmaUiRuntime.InstantiateScreen(creditsUxml, host, stripMockupRoom: true, keepDimOverlay: true);
            var creditsCard = creditsContainer.Q(className: "creditscard-vars");
            if (creditsCard != null)
            {
                creditsCard.style.overflow = Overflow.Visible;
                SelaFigmaUiRuntime.ApplyGap(creditsCard, 14f, isRow: false);
                var backBtn = SelaFigmaUiRuntime.FindButtonContaining(creditsCard, "Kembali");
                SelaFigmaUiRuntime.BindButton(backBtn, Close, playClick);
            }
        }

        void BindSettingsRows(VisualElement card)
        {
            for (int i = 0; i < card.childCount; i++)
            {
                var row = card[i];
                var lbl = row.Q<Label>();
                if (lbl == null) continue;
                string t = lbl.text ?? string.Empty;

                if (t == "Volume Utama" || t == "Volume Musik" || t == "Volume SFX" || t == "Sensitivitas" || t == "FOV")
                {
                    lbl.style.width = 160;
                    lbl.style.minWidth = 160;
                    lbl.style.marginRight = 10;
                    lbl.style.whiteSpace = WhiteSpace.NoWrap;
                    if (row.childCount >= 3 && row[2] is Label valLbl)
                    {
                        valLbl.style.width = 56;
                        valLbl.style.minWidth = 56;
                        valLbl.style.marginLeft = 10;
                        valLbl.style.whiteSpace = WhiteSpace.NoWrap;
                    }
                }

                if (t == "Volume Utama")
                {
                    setMasterSlider = SelaFigmaUiRuntime.BindFigmaSlider(
                        row, 0f, 1f, GameSettings.MasterVolume,
                        v => $"{Mathf.RoundToInt(v * 100f)}%",
                        v => { GameSettings.MasterVolume = v; GameSettings.ApplyMixer(mainMixer); });
                }
                else if (t == "Volume Musik")
                {
                    setBgmSlider = SelaFigmaUiRuntime.BindFigmaSlider(
                        row, 0f, 1f, GameSettings.BgmVolume,
                        v => $"{Mathf.RoundToInt(v * 100f)}%",
                        v => { GameSettings.BgmVolume = v; GameSettings.ApplyMixer(mainMixer); });
                }
                else if (t == "Volume SFX")
                {
                    setSfxSlider = SelaFigmaUiRuntime.BindFigmaSlider(
                        row, 0f, 1f, GameSettings.EffectsVolume,
                        v => $"{Mathf.RoundToInt(v * 100f)}%",
                        v => { GameSettings.EffectsVolume = v; GameSettings.ApplyMixer(mainMixer); });
                }
                else if (t == "Sensitivitas")
                {
                    setSensSlider = SelaFigmaUiRuntime.BindFigmaSlider(
                        row, 0.03f, 0.35f, GameSettings.MouseSensitivity,
                        v => $"{v:0.00}",
                        v => GameSettings.MouseSensitivity = v);
                }
                else if (t == "FOV")
                {
                    setFovSlider = SelaFigmaUiRuntime.BindFigmaSlider(
                        row, 60f, 90f, GameSettings.FieldOfView,
                        v => $"{Mathf.RoundToInt(v)}°",
                        v => GameSettings.FieldOfView = v);
                }
                else if (t == "Balik Sumbu Y" && row.childCount >= 2)
                {
                    setInvertY = SelaFigmaUiRuntime.BindFigmaPillSwitch(
                        row[1], GameSettings.InvertY, v => GameSettings.InvertY = v, playClick);
                }
                else if (t == "Kurangi Gerak Kamera" && row.childCount >= 2)
                {
                    setReduceMotion = SelaFigmaUiRuntime.BindFigmaPillSwitch(
                        row[1], GameSettings.ReduceMotion, v => GameSettings.ReduceMotion = v, playClick);
                }
                else if (t == "Atmosfer Tenang" && row.childCount >= 2)
                {
                    setLowAtmosphere = SelaFigmaUiRuntime.BindFigmaPillSwitch(
                        row[1], GameSettings.LowAtmosphere, v => GameSettings.LowAtmosphere = v, playClick);
                }
                else if (t == "Ukuran Teks" && row.childCount >= 4)
                {
                    chip100 = row[1];
                    chip125 = row[2];
                    chip150 = row[3];
                    chip125.style.marginLeft = 8;
                    chip150.style.marginLeft = 8;

                    SelaFigmaUiRuntime.BindClick(chip100, () => SetTextScale(0), playClick);
                    SelaFigmaUiRuntime.BindClick(chip125, () => SetTextScale(1), playClick);
                    SelaFigmaUiRuntime.BindClick(chip150, () => SetTextScale(2), playClick);
                }
            }
        }

        void SetTextScale(int index)
        {
            GameSettings.TextScaleIndex = index;
            RefreshTextScaleChips();
        }

        void RefreshTextScaleChips()
        {
            int idx = GameSettings.TextScaleIndex;
            StyleChip(chip100, idx == 0);
            StyleChip(chip125, idx == 1);
            StyleChip(chip150, idx == 2);
        }

        static void StyleChip(VisualElement chip, bool active)
        {
            if (chip == null) return;
            chip.style.backgroundColor = active ? SelaFigmaUiRuntime.SlateAccent : SelaFigmaUiRuntime.PaperCream;
            var lbl = chip.Q<Label>();
            if (lbl != null)
                lbl.style.color = active ? SelaFigmaUiRuntime.CardPaper : SelaFigmaUiRuntime.InkDark;
        }

        void SyncFromSettings()
        {
            setMasterSlider?.Invoke(GameSettings.MasterVolume);
            setBgmSlider?.Invoke(GameSettings.BgmVolume);
            setSfxSlider?.Invoke(GameSettings.EffectsVolume);
            setSensSlider?.Invoke(GameSettings.MouseSensitivity);
            setFovSlider?.Invoke(GameSettings.FieldOfView);
            setInvertY?.Invoke(GameSettings.InvertY);
            setReduceMotion?.Invoke(GameSettings.ReduceMotion);
            setLowAtmosphere?.Invoke(GameSettings.LowAtmosphere);
            RefreshTextScaleChips();
        }
    }
}
