using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace SELA.UI.Toolkit
{
    public static class SelaFigmaUiRuntime
    {
        public static readonly Color PaperCream = new Color(0.941f, 0.902f, 0.824f, 1f);     // #F0E6D2
        public static readonly Color CardPaper = new Color(0.973f, 0.945f, 0.890f, 1f);      // #F8F1E3
        public static readonly Color KertasBeras = new Color(0.914f, 0.867f, 0.769f, 1f);    // #E9DDC4
        public static readonly Color PaperFold = new Color(0.835f, 0.780f, 0.675f, 1f);      // #D5C7AC
        public static readonly Color PaperBorder = new Color(0.741f, 0.698f, 0.608f, 1f);    // #BDB29B
        public static readonly Color InkDark = new Color(0.176f, 0.227f, 0.204f, 1f);        // #2D3A34
        public static readonly Color MutedInk = new Color(0.353f, 0.400f, 0.376f, 1f);       // #5A6660
        public static readonly Color DarkChrome = new Color(0.188f, 0.243f, 0.220f, 1f);     // #303E38
        public static readonly Color SlateAccent = new Color(0.349f, 0.424f, 0.502f, 1f);    // #596C80
        public static readonly Color SlateDark = new Color(0.239f, 0.302f, 0.361f, 1f);      // #3D4D5C
        public static readonly Color Terracotta = new Color(0.682f, 0.455f, 0.384f, 1f);     // #AE7462
        public static readonly Color SageGreen = new Color(0.420f, 0.541f, 0.447f, 1f);      // #6B8A72
        public static readonly Color SageSoft = new Color(0.843f, 0.894f, 0.855f, 1f);       // #D7E4DA
        public static readonly Color AmberSoft = new Color(0.957f, 0.910f, 0.776f, 1f);      // #F4E8C6
        public static readonly Color GoldAccent = new Color(0.761f, 0.635f, 0.384f, 1f);     // #C2A262
        public static readonly Color RiskBrick = new Color(0.769f, 0.361f, 0.243f, 1f);      // #C45C3E
        public static readonly Color RiskSoft = new Color(0.949f, 0.835f, 0.792f, 1f);       // #F2D5CA
        public static readonly Color FocusBlue = new Color(0.165f, 0.459f, 0.761f, 1f);      // #2A75C2
        public static readonly Color BackdropDim = new Color(0.078f, 0.102f, 0.090f, 0.74f); // rgba(20,26,23,0.74)

        static readonly Dictionary<Label, float> BaseFontSizes = new Dictionary<Label, float>();
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Button, ActionSlot> ButtonSlots =
            new System.Runtime.CompilerServices.ConditionalWeakTable<Button, ActionSlot>();
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<VisualElement, ActionSlot> ClickSlots =
            new System.Runtime.CompilerServices.ConditionalWeakTable<VisualElement, ActionSlot>();

        sealed class ActionSlot
        {
            public Action OnClick;
            public Action PlayClick;
        }

        /// <summary>
        /// Instantiates a Figma UXML screen into <paramref name="parent"/>, stretches it to fill 1280x720,
        /// and strips the static Figma room mockup SVG so the live 3D scene shows through.
        /// </summary>
        public static VisualElement InstantiateScreen(
            VisualTreeAsset asset,
            VisualElement parent,
            bool stripMockupRoom = true,
            bool keepDimOverlay = true,
            bool passThroughPointerOnRoot = false)
        {
            if (asset == null || parent == null) return null;
            var container = asset.Instantiate();
            container.style.position = Position.Absolute;
            container.style.left = 0;
            container.style.top = 0;
            container.style.right = 0;
            container.style.bottom = 0;

            var screenRoot = container.childCount > 0 ? container[0] : container;
            screenRoot.style.position = Position.Absolute;
            screenRoot.style.left = 0;
            screenRoot.style.top = 0;
            screenRoot.style.right = 0;
            screenRoot.style.bottom = 0;
            screenRoot.style.width = StyleKeyword.Auto;
            screenRoot.style.height = StyleKeyword.Auto;

            if (stripMockupRoom)
                StripMockupBackdrop(screenRoot, keepDimOverlay);

            if (passThroughPointerOnRoot)
            {
                container.pickingMode = PickingMode.Ignore;
                screenRoot.pickingMode = PickingMode.Ignore;
            }

            parent.Add(container);
            return container;
        }

        public static VisualElement GetScreenRoot(VisualElement templateContainer)
        {
            if (templateContainer == null) return null;
            return templateContainer.childCount > 0 ? templateContainer[0] : templateContainer;
        }

        /// <summary>
        /// Clears any opaque mockup background color on the imported Figma screen root
        /// and handles fullscreen dim backdrops cleanly (v3 Figma screens no longer have static room SVGs).
        /// </summary>
        public static void StripMockupBackdrop(VisualElement screenRoot, bool keepDimOverlay)
        {
            if (screenRoot == null) return;
            screenRoot.style.backgroundColor = Color.clear;

            for (int i = 0; i < screenRoot.childCount; i++)
            {
                var child = screenRoot[i];
                if (child.childCount > 0) continue;

                bool isDim = HasClassContaining(child, "dimbackdrop");
                if (isDim)
                {
                    if (!keepDimOverlay)
                    {
                        child.style.display = DisplayStyle.None;
                    }
                    else
                    {
                        child.style.display = DisplayStyle.Flex;
                        child.style.left = 0;
                        child.style.top = 0;
                        child.style.right = 0;
                        child.style.bottom = 0;
                        child.style.width = StyleKeyword.Auto;
                        child.style.height = StyleKeyword.Auto;
                    }
                }
                else if (i == 0 && IsFullScreenOverlay(child) && !HasClassContaining(child, "backing") && !HasClassContaining(child, "ellipse"))
                {
                    // Legacy v2 static mockup SVG fallback
                    child.style.display = DisplayStyle.None;
                }
            }
        }

        public static bool HasClassContaining(VisualElement el, string token)
        {
            if (el == null || string.IsNullOrEmpty(token)) return false;
            foreach (var cls in el.GetClasses())
            {
                if (cls != null && cls.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        public static VisualElement FindScrollContent(VisualElement root)
        {
            if (root == null) return null;
            var sv = root.Q<ScrollView>();
            if (sv == null) return null;
            return sv.Q("figma-content") ?? sv.contentContainer;
        }

        static bool IsFullScreenOverlay(VisualElement el)
        {
            if (el == null) return false;
            bool w1280 = (el.style.width.keyword == StyleKeyword.Undefined || el.style.width.keyword == StyleKeyword.Null)
                         && Mathf.Abs(el.style.width.value.value - 1280f) < 4f;
            bool h720 = (el.style.height.keyword == StyleKeyword.Undefined || el.style.height.keyword == StyleKeyword.Null)
                        && Mathf.Abs(el.style.height.value.value - 720f) < 4f;
            return w1280 && h720 && el.childCount == 0;
        }

        public static void SetVisible(VisualElement el, bool visible)
        {
            if (el == null) return;
            el.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public static void ApplyGap(VisualElement container, float gapPx, bool isRow = false)
        {
            if (container == null) return;
            for (int i = 0; i < container.childCount; i++)
            {
                var child = container[i];
                if (child.style.position == Position.Absolute) continue;
                bool isFirst = true;
                for (int j = 0; j < i; j++)
                {
                    if (container[j].style.position != Position.Absolute && container[j].style.display != DisplayStyle.None)
                    {
                        isFirst = false;
                        break;
                    }
                }
                if (isFirst) continue;
                if (isRow)
                    child.style.marginLeft = gapPx;
                else
                    child.style.marginTop = gapPx;
            }
        }

        public static void CenterHorizontal(VisualElement card, float widthPx, float topPx = -1f)
        {
            if (card == null) return;
            card.style.left = Mathf.Round((1280f - widthPx) * 0.5f);
            if (topPx >= 0f) card.style.top = topPx;
        }

        public static Label FindLabelExact(VisualElement root, string text)
        {
            if (root == null) return null;
            Label found = null;
            root.Query<Label>().ForEach(l =>
            {
                if (found == null && string.Equals(l.text, text, StringComparison.Ordinal))
                    found = l;
            });
            return found;
        }

        public static Label FindLabelContaining(VisualElement root, string substring)
        {
            if (root == null) return null;
            Label found = null;
            root.Query<Label>().ForEach(l =>
            {
                if (found == null && l.text != null && l.text.IndexOf(substring, StringComparison.OrdinalIgnoreCase) >= 0)
                    found = l;
            });
            return found;
        }

        public static Button FindButtonExact(VisualElement root, string text)
        {
            if (root == null) return null;
            Button found = null;
            root.Query<Button>().ForEach(b =>
            {
                if (found == null && string.Equals(b.text, text, StringComparison.Ordinal))
                    found = b;
            });
            return found;
        }

        public static Button FindButtonContaining(VisualElement root, string substring)
        {
            if (root == null) return null;
            Button found = null;
            root.Query<Button>().ForEach(b =>
            {
                if (found == null && b.text != null && b.text.IndexOf(substring, StringComparison.OrdinalIgnoreCase) >= 0)
                    found = b;
            });
            return found;
        }

        public static List<Button> FindAllButtons(VisualElement root)
        {
            var list = new List<Button>();
            if (root == null) return list;
            root.Query<Button>().ForEach(b => list.Add(b));
            return list;
        }

        /// <summary>
        /// Idempotently binds a Button click handler WITHOUT recreating btn.clickable.
        /// Safe to call on UI refreshes without ever canceling an in-progress mouse press!
        /// </summary>
        static void PlayFigmaHoverSound()
        {
            if (SFXManager.instance == null || SFXManager.instance.sfxSource == null) return;
            AudioClip klip = SFXManager.instance.hover != null ? SFXManager.instance.hover : SFXManager.instance.click;
            if (klip == null) return;

            SFXManager.instance.sfxSource.pitch = SFXManager.instance.hover != null ? 1f : 1.25f;
            SFXManager.instance.sfxSource.volume = SFXManager.instance.hover != null ? 1f : 0.4f;
            SFXManager.instance.PlaySFX(klip);
        }

        static void PlayFigmaClickSound()
        {
            if (SFXManager.instance == null || SFXManager.instance.sfxSource == null) return;
            if (SFXManager.instance.click != null)
            {
                SFXManager.instance.sfxSource.pitch = 1f;
                SFXManager.instance.sfxSource.volume = 1f;
                SFXManager.instance.PlaySFX(SFXManager.instance.click);
            }
        }
        public static void BindButton(Button btn, Action onClick, Action playClick = null)
        {
            if (btn == null) return;
            if (!ButtonSlots.TryGetValue(btn, out var slot))
            {
                slot = new ActionSlot();
                ButtonSlots.Add(btn, slot);
                btn.RegisterCallback<PointerEnterEvent>(_ => PlayFigmaHoverSound());
                btn.clicked += () =>
                {
                    if (SFXManager.instance != null) PlayFigmaClickSound();
                    else slot.PlayClick?.Invoke();
                    slot.OnClick?.Invoke();
                };
            }
            slot.OnClick = onClick;
            slot.PlayClick = playClick;
        }


        /// <summary>
        /// Idempotently binds a ClickEvent handler on any VisualElement WITHOUT stacking duplicate callbacks.
        /// </summary>
        public static void BindClick(VisualElement el, Action onClick, Action playClick = null)
        {
            if (el == null) return;
            el.AddToClassList("sela-clickable");
            el.pickingMode = PickingMode.Position;
            if (!ClickSlots.TryGetValue(el, out var slot))
            {
                slot = new ActionSlot();
                ClickSlots.Add(el, slot);
                el.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    if (slot.OnClick != null) PlayFigmaHoverSound();
                });
                el.RegisterCallback<ClickEvent>(evt =>
                {
                    if (slot.OnClick == null) return;
                    evt.StopPropagation();
                    if (SFXManager.instance != null) PlayFigmaClickSound();
                    else slot.PlayClick?.Invoke();
                    slot.OnClick.Invoke();
                });
            }
            slot.OnClick = onClick;
            slot.PlayClick = playClick;
        }

        /// <summary>
        /// Turns an imported Figma 3-rect slider row (Label, TrackContainer[bg, fill, handle], ValueLabel)
        /// into a fully draggable interactive slider while preserving 100% Figma visuals.
        /// Uses GeometryChangedEvent so all sliders immediately sync to full track width on first layout.
        /// </summary>
        public static Action<float> BindFigmaSlider(
            VisualElement row,
            float min,
            float max,
            float initial,
            Func<float, string> formatter,
            Action<float> onChanged)
        {
            if (row == null || row.childCount < 3) return _ => { };

            var trackWrap = row[1];
            var valueLabel = row[2] as Label;
            if (trackWrap.childCount < 3) return _ => { };

            var bgBar = trackWrap[0];
            var fillBar = trackWrap[1];
            var handle = trackWrap[2];

            // Make track container fill available width nicely and accept pointer events
            trackWrap.style.height = 24;
            trackWrap.style.justifyContent = Justify.Center;
            trackWrap.style.overflow = Overflow.Visible;
            trackWrap.pickingMode = PickingMode.Position;

            // Anchor background bar to full trackWrap width so all 5 sliders are 100% identical immediately
            bgBar.style.position = Position.Absolute;
            bgBar.style.left = 0;
            bgBar.style.right = 0;
            bgBar.style.width = StyleKeyword.Auto;
            bgBar.style.top = 9;
            bgBar.pickingMode = PickingMode.Ignore;

            fillBar.style.position = Position.Absolute;
            fillBar.style.left = 0;
            fillBar.style.top = 9;
            fillBar.pickingMode = PickingMode.Ignore;

            handle.style.position = Position.Absolute;
            handle.style.top = 4;
            handle.pickingMode = PickingMode.Ignore;

            float currentValue = Mathf.Clamp(initial, min, max);

            float ResolveTrackWidth()
            {
                float rw = trackWrap.resolvedStyle.width;
                if (!float.IsNaN(rw) && rw > 40f) return rw;
                return 310f;
            }

            void ApplyVisual(float value)
            {
                currentValue = Mathf.Clamp(value, min, max);
                float t = Mathf.InverseLerp(min, max, currentValue);
                float w = ResolveTrackWidth();
                float fillW = Mathf.Clamp(t * w, 0f, w);
                fillBar.style.width = fillW;
                handle.style.left = Mathf.Clamp(fillW - 7f, 0f, Mathf.Max(0f, w - 14f));
                if (valueLabel != null && formatter != null)
                    valueLabel.text = formatter(currentValue);
            }

            trackWrap.RegisterCallback<GeometryChangedEvent>(_ => ApplyVisual(currentValue));

            bool dragging = false;

            void UpdateFromLocalX(float localX)
            {
                float w = ResolveTrackWidth();
                float t = Mathf.Clamp01(localX / Mathf.Max(1f, w));
                float val = Mathf.Lerp(min, max, t);
                ApplyVisual(val);
                onChanged?.Invoke(val);
            }

            trackWrap.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0) return;
                dragging = true;
                trackWrap.CapturePointer(evt.pointerId);
                UpdateFromLocalX(evt.localPosition.x);
                evt.StopPropagation();
            });

            trackWrap.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (!dragging || !trackWrap.HasPointerCapture(evt.pointerId)) return;
                UpdateFromLocalX(evt.localPosition.x);
                evt.StopPropagation();
            });

            trackWrap.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (!dragging) return;
                dragging = false;
                if (trackWrap.HasPointerCapture(evt.pointerId))
                    trackWrap.ReleasePointer(evt.pointerId);
                evt.StopPropagation();
            });

            ApplyVisual(initial);
            return ApplyVisual;
        }

        /// <summary>
        /// Creates a native SELA KeyCap UI badge matching the Figma SELA---KeyCap design system token.
        /// </summary>
        public static VisualElement CreateKeyCap(string keyText, bool compact = false)
        {
            var cap = new VisualElement();
            cap.AddToClassList("sela-keycap");
            cap.style.flexDirection = FlexDirection.Row;
            cap.style.alignItems = Align.Center;
            cap.style.justifyContent = Justify.Center;
            cap.style.flexShrink = 0;
            cap.style.minWidth = compact ? 20 : 24;
            cap.style.height = compact ? 20 : 24;
            cap.style.paddingLeft = compact ? 5 : 7;
            cap.style.paddingRight = compact ? 5 : 7;
            cap.style.paddingTop = 1;
            cap.style.paddingBottom = 1;
            cap.style.borderTopLeftRadius = 4;
            cap.style.borderTopRightRadius = 4;
            cap.style.borderBottomLeftRadius = 4;
            cap.style.borderBottomRightRadius = 4;
            cap.style.borderTopWidth = 1.25f;
            cap.style.borderRightWidth = 1.25f;
            cap.style.borderBottomWidth = 2f;
            cap.style.borderLeftWidth = 1.25f;
            cap.style.borderTopColor = GoldAccent;
            cap.style.borderRightColor = GoldAccent;
            cap.style.borderBottomColor = GoldAccent;
            cap.style.borderLeftColor = GoldAccent;
            cap.style.backgroundColor = DarkChrome;
            cap.pickingMode = PickingMode.Ignore;

            var lbl = new Label(keyText ?? "");
            lbl.AddToClassList("sela-keycap__e");
            lbl.style.color = CardPaper;
            lbl.style.fontSize = compact ? 10 : 12;
            lbl.style.unityFontStyleAndWeight = FontStyle.Bold;
            lbl.style.whiteSpace = WhiteSpace.NoWrap;
            lbl.style.unityTextAlign = TextAnchor.MiddleCenter;
            lbl.pickingMode = PickingMode.Ignore;
            cap.Add(lbl);
            return cap;
        }

        /// <summary>
        /// Populates a horizontal container by converting EVERY "[Key]" token in <paramref name="rawText"/>
        /// into a real SELA KeyCap UI element (e.g. "[E] Buka pintu · [P] Cek ponsel · [G] Letakkan Ponsel").
        /// </summary>
        public static void PopulateRichKeybindRow(
            VisualElement container,
            string rawText,
            Color textColor,
            float fontSize = 14f,
            bool boldText = true,
            bool compactKeyCap = false)
        {
            if (container == null) return;
            container.Clear();
            container.style.flexDirection = FlexDirection.Row;
            container.style.alignItems = Align.Center;
            if (string.IsNullOrEmpty(rawText)) return;

            int idx = 0;
            bool first = true;
            while (idx < rawText.Length)
            {
                int open = rawText.IndexOf('[', idx);
                int close = open >= 0 ? rawText.IndexOf(']', open + 1) : -1;

                if (open >= 0 && close > open + 1 && (close - open - 1) <= 8)
                {
                    if (open > idx)
                    {
                        string before = rawText.Substring(idx, open - idx).Trim();
                        if (!string.IsNullOrEmpty(before))
                        {
                            AddPromptTextChunk(container, before, textColor, fontSize, boldText, first);
                            first = false;
                        }
                    }

                    string keyToken = rawText.Substring(open + 1, close - open - 1).Trim();
                    var cap = CreateKeyCap(keyToken, compactKeyCap);
                    if (!first) cap.style.marginLeft = 8;
                    container.Add(cap);
                    first = false;
                    idx = close + 1;
                }
                else
                {
                    string rest = rawText.Substring(idx).Trim();
                    if (!string.IsNullOrEmpty(rest))
                    {
                        AddPromptTextChunk(container, rest, textColor, fontSize, boldText, first);
                        first = false;
                    }
                    break;
                }
            }
        }

        static void AddPromptTextChunk(VisualElement container, string text, Color color, float fontSize, bool bold, bool isFirst)
        {
            // Split standalone dot separators nicely so spacing stays crisp on both sides of "·"
            var parts = text.Split('·');
            for (int p = 0; p < parts.Length; p++)
            {
                if (p > 0)
                {
                    var dot = new Label("·");
                    dot.style.color = MutedInk;
                    dot.style.fontSize = fontSize;
                    dot.style.unityFontStyleAndWeight = FontStyle.Bold;
                    dot.style.marginLeft = 10;
                    dot.style.marginRight = 2;
                    dot.style.whiteSpace = WhiteSpace.NoWrap;
                    dot.pickingMode = PickingMode.Ignore;
                    container.Add(dot);
                    isFirst = false;
                }

                string seg = parts[p].Trim();
                if (string.IsNullOrEmpty(seg)) continue;

                var lbl = new Label(seg);
                lbl.style.color = color;
                lbl.style.fontSize = fontSize;
                lbl.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
                lbl.style.whiteSpace = WhiteSpace.NoWrap;
                lbl.pickingMode = PickingMode.Ignore;
                if (!isFirst) lbl.style.marginLeft = 8;
                container.Add(lbl);
                isFirst = false;
            }
        }

        /// <summary>
        /// Turns an imported Figma pill switch VisualElement into an interactive toggle (Aktif / Mati).
        /// </summary>
        public static Action<bool> BindFigmaPillSwitch(
            VisualElement switchEl,
            bool initial,
            Action<bool> onChanged,
            Action playClick = null)
        {
            if (switchEl == null) return _ => { };
            var label = switchEl.Q<Label>();
            bool current = initial;

            void ApplyVisual(bool on)
            {
                current = on;
                switchEl.style.backgroundColor = on ? SageGreen : PaperFold;
                if (label != null)
                {
                    label.text = on ? "Aktif" : "Mati";
                    label.style.color = on ? CardPaper : MutedInk;
                }
            }

            BindClick(switchEl, () =>
            {
                ApplyVisual(!current);
                onChanged?.Invoke(current);
            }, playClick);

            ApplyVisual(initial);
            return ApplyVisual;
        }

        public static void ApplyTextScale(VisualElement root, float multiplier)
        {
            if (root == null) return;
            float clamped = Mathf.Clamp(multiplier, 0.9f, 1.5f);
            root.Query<Label>().ForEach(lbl =>
            {
                if (!BaseFontSizes.TryGetValue(lbl, out float baseSize))
                {
                    float inlineSize = lbl.style.fontSize.keyword == StyleKeyword.Null ? lbl.style.fontSize.value.value : 0f;
                    baseSize = inlineSize > 0f ? inlineSize : (lbl.resolvedStyle.fontSize > 0f ? lbl.resolvedStyle.fontSize : 14f);
                    BaseFontSizes[lbl] = baseSize;
                }

                // Keep compact fixed-chrome badges, stat meters, keycaps, and brass plates crisp without overflowing
                bool isCompactChrome = IsInsideCompactChrome(lbl);
                float scaled;
                if (isCompactChrome)
                    scaled = Mathf.Round(baseSize * Mathf.Lerp(1f, clamped, 0.15f));
                else if (baseSize >= 32f)
                    scaled = Mathf.Round(baseSize * Mathf.Lerp(1f, clamped, 0.35f));
                else
                    scaled = Mathf.Round(baseSize * clamped);

                lbl.style.fontSize = scaled;
            });
        }

        static bool IsInsideCompactChrome(VisualElement el)
        {
            var cur = el;
            for (int depth = 0; cur != null && depth < 4; depth++, cur = cur.parent)
            {
                if (HasClassContaining(cur, "sela-motif-room07plate") ||
                    HasClassContaining(cur, "sela-statmeter-") ||
                    HasClassContaining(cur, "sela-statusbadge-") ||
                    HasClassContaining(cur, "sela-chip-statdelta-") ||
                    HasClassContaining(cur, "sela-craft-inkstamp-") ||
                    HasClassContaining(cur, "sela-keycap"))
                {
                    return true;
                }
            }
            return false;
        }

        public static void ClearFontCache()
        {
            BaseFontSizes.Clear();
        }
    }
}
