using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

namespace SELA.UI
{
    /// <summary>
    /// Shared Cat Poster Kos palette, lightweight procedural paper grain,
    /// live TMP text scaling, and uGUI builder helpers for SELA.
    /// </summary>
    public static class SelaUiTheme
    {
        public const string SaveWarningText = "Progres terbaru belum tersimpan. Periksa penyimpanan sebelum keluar.";

        public static readonly Color PaperCream = new Color32(233, 221, 196, 255);      // #E9DDC4 Kertas Beras
        public static readonly Color CardPaper = new Color32(248, 241, 227, 255);       // #F8F1E3
        public static readonly Color PaperFold = new Color32(213, 199, 172, 255);       // #D5C7AC
        public static readonly Color CardBorder = new Color32(189, 178, 155, 255);      // #BDB29B
        public static readonly Color TableGreen = new Color32(113, 133, 121, 255);      // #718579 Hijau Meja
        public static readonly Color InkDark = new Color32(45, 58, 52, 255);            // #2D3A34
        public static readonly Color MutedInk = new Color32(90, 102, 96, 255);          // #5A6660
        public static readonly Color Terracotta = new Color32(174, 116, 98, 255);       // #AE7462
        public static readonly Color Blush = new Color32(234, 212, 201, 255);            // #EAD4C9
        public static readonly Color SlateAccent = new Color32(89, 108, 128, 255);      // #596C80 Biru Tinta
        public static readonly Color SlateDark = new Color32(61, 77, 92, 255);          // #3D4D5C
        public static readonly Color Charcoal = new Color32(48, 62, 56, 255);           // #303E38 Arang Hijau
        public static readonly Color SageGreen = new Color32(107, 138, 114, 255);       // #6B8A72
        public static readonly Color SageSoft = new Color32(215, 228, 218, 255);        // #D7E4DA
        public static readonly Color Ochre = new Color32(194, 162, 98, 255);            // #C2A262 Kuning Kusam
        public static readonly Color AmberSoft = new Color32(244, 232, 198, 255);       // #F4E8C6
        public static readonly Color WarningBrick = new Color32(196, 92, 62, 255);      // #C45C3E Merah Risiko
        public static readonly Color WarningSoft = new Color32(242, 213, 202, 255);     // #F2D5CA
        public static readonly Color FocusBlue = new Color32(42, 117, 194, 255);        // #2A75C2
        public static readonly Color TapeCream = new Color32(228, 217, 191, 218);       // Translucent masking tape
        public static readonly Color CorkBrown = new Color32(148, 121, 91, 255);        // #94795B Papan Gabus
        public static readonly Color WoodFrame = new Color32(74, 57, 44, 255);          // #4A392C Bingkai Kayu
        public static readonly Color BackdropDark = new Color(0.082f, 0.106f, 0.094f, 0.80f);

        static Sprite cachedPaperGrainSprite;
        static readonly Dictionary<string, Sprite> FigmaSpriteCache = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Texture2D> FigmaTexCache = new Dictionary<string, Texture2D>();
        static readonly Dictionary<int, float> BaseFontSizes = new Dictionary<int, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            cachedPaperGrainSprite = null;
            FigmaSpriteCache.Clear();
            FigmaTexCache.Clear();
            BaseFontSizes.Clear();
        }

        /// <summary>Loads a real Figma-exported 2x PNG sprite from Resources/FigmaUI/.</summary>
        public static Sprite GetFigmaSprite(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (FigmaSpriteCache.TryGetValue(name, out var cached) && cached != null)
                return cached;
            var spr = Resources.Load<Sprite>("FigmaUI/" + name);
            if (spr != null) FigmaSpriteCache[name] = spr;
            return spr;
        }

        /// <summary>Loads a real Figma-exported 2x PNG texture for IMGUI panels/icons.</summary>
        public static Texture2D GetFigmaTexture(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (FigmaTexCache.TryGetValue(name, out var cached) && cached != null)
                return cached;
            var tex = Resources.Load<Texture2D>("FigmaUI/" + name);
            if (tex != null) FigmaTexCache[name] = tex;
            return tex;
        }

        public static void ApplyFigmaSliced(Image img, string spriteName, Color tint)
        {
            if (img == null) return;
            var spr = GetFigmaSprite(spriteName);
            if (spr != null)
            {
                img.sprite = spr;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 2f;
            }
            img.color = tint;
        }

        public static Sprite GetPaperGrainSprite()
        {
            if (cachedPaperGrainSprite != null) return cachedPaperGrainSprite;

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear,
                name = "SELA_PaperGrain"
            };

            var pixels = new Color32[size * size];
            uint seed = 0x5E1A2026u;
            for (int i = 0; i < pixels.Length; i++)
            {
                seed = seed * 1664525u + 1013904223u;
                byte n = (byte)(238 + ((seed >> 24) & 0x0F)); // subtle 238..253 paper grain
                pixels[i] = new Color32(n, (byte)(n - 3), (byte)(n - 8), 255);
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);

            cachedPaperGrainSprite = Sprite.Create(
                tex,
                new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f),
                100f);
            return cachedPaperGrainSprite;
        }

        public static void ApplyTextScaleToHierarchy(Transform root)
        {
            if (root == null) return;
            float factor = GameSettings.TextScaleMultiplier;
            var texts = root.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                var txt = texts[i];
                if (txt == null) continue;
                int id = txt.GetInstanceID();
                if (!BaseFontSizes.TryGetValue(id, out float baseSize))
                {
                    baseSize = txt.fontSize;
                    BaseFontSizes[id] = baseSize;
                }
                txt.fontSize = baseSize * factor;
            }

            if (root is RectTransform rt)
                LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
        }

        public static void FocusControl(Selectable preferred, Transform scope = null)
        {
            var events = EventSystem.current;
            if (events == null) return;

            if (preferred != null && preferred.IsActive() && preferred.IsInteractable())
            {
                events.SetSelectedGameObject(preferred.gameObject);
                return;
            }

            if (scope != null)
            {
                foreach (var control in scope.GetComponentsInChildren<Selectable>())
                {
                    if (!control.IsActive() || !control.IsInteractable() ||
                        control.navigation.mode == Navigation.Mode.None) continue;
                    events.SetSelectedGameObject(control.gameObject);
                    return;
                }
            }
            events.SetSelectedGameObject(null);
        }

        public static void RevealControl(Selectable control)
        {
            var scroll = control.GetComponentInParent<ScrollRect>();
            if (scroll == null || !scroll.vertical || scroll.viewport == null || scroll.content == null) return;

            var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, control.transform);
            var viewport = scroll.viewport.rect;
            float contentHeight = RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport, scroll.content).size.y;
            float scrollableHeight = contentHeight - viewport.height;
            if (scrollableHeight <= 0f) return;

            float offset = bounds.min.y < viewport.yMin ? viewport.yMin - bounds.min.y :
                           Mathf.Min(0f, viewport.yMax - bounds.max.y);
            if (offset != 0f)
                scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition - offset / scrollableHeight);
        }

        public static void ApplyPaperGrainIfPlain(Image img)
        {
            if (img == null || img.sprite != null) return;
            img.sprite = GetPaperGrainSprite();
            img.type = Image.Type.Tiled;
            img.pixelsPerUnitMultiplier = 1f;
        }

        public static GameObject CreateUIObject(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        public static Image CreatePanel(string name, Transform parent, Color color, bool withGrain = true)
        {
            var go = CreateUIObject(name, parent);
            var img = go.AddComponent<Image>();
            if (withGrain)
            {
                ApplyFigmaSliced(img, "card_white_9s", color);
            }
            else
            {
                img.color = color;
            }
            return img;
        }

        public static Image CreateFigmaCard(string name, Transform parent, string spriteName = "card_paper_9s", Color? tint = null)
        {
            var go = CreateUIObject(name, parent);
            var img = go.AddComponent<Image>();
            ApplyFigmaSliced(img, spriteName, tint ?? Color.white);
            return img;
        }

        public static Image CreateFigmaIcon(string name, Transform parent, string iconSpriteName, float size = 20f, Color? tint = null)
        {
            var go = CreateUIObject(name, parent);
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            img.sprite = GetFigmaSprite(iconSpriteName);
            img.color = tint ?? Color.white;
            var le = go.AddComponent<LayoutElement>();
            le.minWidth = size; le.preferredWidth = size;
            le.minHeight = size; le.preferredHeight = size;
            return img;
        }

        public static void Stretch(RectTransform rt, float left = 0f, float bottom = 0f, float right = 0f, float top = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static TMP_Text CreateText(
            string name,
            Transform parent,
            string content,
            float fontSize,
            Color color,
            FontStyles style = FontStyles.Normal,
            TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft)
        {
            var go = CreateUIObject(name, parent);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = content;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = alignment;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            return tmp;
        }

        public static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Color bgColor,
            Color textColor,
            float fontSize = 16f,
            float minHeight = 44f)
        {
            string sprName = "btn_secondary_9s";
            Color tint = Color.white;
            if (bgColor == SlateAccent) sprName = "btn_primary_9s";
            else if (bgColor == Terracotta) sprName = "btn_warm_9s";
            else if (bgColor == WarningBrick) sprName = "btn_danger_9s";
            else if (bgColor == PaperCream) sprName = "btn_subtle_9s";
            else if (bgColor != CardPaper) { sprName = "card_white_9s"; tint = bgColor; }

            var img = CreateFigmaCard(name, parent, sprName, tint);
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.minHeight = minHeight;
            le.preferredHeight = minHeight;

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.94f, 0.92f, 0.89f, 1f);
            colors.pressedColor = new Color(0.86f, 0.84f, 0.80f, 1f);
            colors.selectedColor = new Color(0.95f, 0.93f, 0.88f, 1f);
            colors.disabledColor = new Color(0.82f, 0.80f, 0.76f, 0.60f);
            btn.colors = colors;

            var txt = CreateText("Label", img.transform, label, fontSize, textColor, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(txt.rectTransform, 14f, 6f, 14f, 6f);
            return btn;
        }

        // --- Real Figma-Exported Craft Primitives (MaskingTape, BrassClip, DogEar, Stamp, Plate) ---

        public static void AddPaperShadow(GameObject go, float offsetX = 4f, float offsetY = -5f, float alpha = 0.24f)
        {
            if (go == null) return;
            var sh = go.GetComponent<Shadow>() ?? go.AddComponent<Shadow>();
            sh.effectColor = new Color(0.11f, 0.14f, 0.12f, alpha);
            sh.effectDistance = new Vector2(offsetX, offsetY);
        }

        public static Outline AddBorder(GameObject go, Color color, float thickness = 1.5f)
        {
            if (go == null) return null;
            var ol = go.GetComponent<Outline>() ?? go.AddComponent<Outline>();
            ol.effectColor = color;
            ol.effectDistance = new Vector2(thickness, -thickness);
            return ol;
        }

        public static Image AddMaskingTape(Transform parent, Vector2 anchor, Vector2 anchoredPos, float width = 88f, float height = 24f, float rotationZ = -3f)
        {
            var go = CreateUIObject("Craft_MaskingTape", parent);
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            img.sprite = GetFigmaSprite("craft_tape");
            img.color = img.sprite != null ? Color.white : TapeCream;

            var le = go.AddComponent<LayoutElement>();
            le.ignoreLayout = true;

            var rt = img.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(width, height);
            rt.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            return img;
        }

        public static GameObject AddBrassClip(Transform parent, Vector2 anchor, Vector2 anchoredPos, float width = 34f, float height = 34f)
        {
            var go = CreateUIObject("Craft_BrassClip", parent);
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            img.sprite = GetFigmaSprite("craft_clip");
            img.color = img.sprite != null ? Color.white : Ochre;

            var le = go.AddComponent<LayoutElement>();
            le.ignoreLayout = true;

            var rt = img.rectTransform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = new Vector2(width, height);
            return go;
        }

        public static GameObject AddDogEar(Transform parent, float size = 24f)
        {
            var go = CreateUIObject("Craft_DogEar", parent);
            var img = go.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            img.sprite = GetFigmaSprite("craft_dogear");
            img.color = img.sprite != null ? Color.white : PaperFold;

            var le = go.AddComponent<LayoutElement>();
            le.ignoreLayout = true;

            var rt = img.rectTransform;
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(size, size);
            return go;
        }

        public static GameObject CreateKamar07Plate(Transform parent, string label = "• KAMAR 07")
        {
            var spr = GetFigmaSprite("motif_kamar07");
            if (spr != null)
            {
                var go = CreateUIObject("Motif_Kamar07Plate", parent);
                var img = go.AddComponent<Image>();
                img.raycastTarget = false;
                img.preserveAspect = true;
                img.sprite = spr;
                img.color = Color.white;
                var le = go.AddComponent<LayoutElement>();
                le.minWidth = 104f; le.preferredWidth = 104f;
                le.minHeight = 32f; le.preferredHeight = 32f;
                return go;
            }

            var plate = CreateFigmaCard("Motif_Kamar07Plate", parent, "badge_9s", Ochre);
            plate.raycastTarget = false;
            var hlg = plate.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(12, 12, 5, 5);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            var txt = CreateText("Label", plate.transform, label, 12f, InkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            return plate.gameObject;
        }

        public static GameObject CreateBadgePill(Transform parent, string label, Color bg, Color fg, Color? border = null)
        {
            var pill = CreateFigmaCard("Badge_" + label, parent, "badge_9s", bg);
            pill.raycastTarget = false;

            var hlg = pill.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(10, 10, 4, 4);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            var txt = CreateText("Text", pill.transform, label, 11f, fg, FontStyles.Bold, TextAlignmentOptions.Center);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            return pill.gameObject;
        }

        public static GameObject CreateStamp(Transform parent, string label, Color inkColor, float rotationZ = -6f)
        {
            var stamp = CreateFigmaCard("Craft_Stamp_" + label, parent, "stamp_dashed_9s", inkColor);
            stamp.raycastTarget = false;
            stamp.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);

            var hlg = stamp.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(12, 12, 5, 5);
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            var txt = CreateText("Text", stamp.transform, label, 11.5f, inkColor, FontStyles.Bold, TextAlignmentOptions.Center);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            return stamp.gameObject;
        }

        public static GameObject CreateManilaTab(Transform parent, string label, Vector2 anchoredPos)
        {
            var tab = CreateFigmaCard("Craft_ManilaTab", parent, "card_manila_9s", Color.white);
            tab.raycastTarget = false;
            var le = tab.gameObject.AddComponent<LayoutElement>();
            le.ignoreLayout = true;

            var rt = tab.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = anchoredPos;

            var hlg = tab.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(16, 16, 6, 6);
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;

            var csf = tab.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var txt = CreateText("Label", tab.transform, label, 11f, InkDark, FontStyles.Bold, TextAlignmentOptions.Center);
            txt.textWrappingMode = TextWrappingModes.NoWrap;
            return tab.gameObject;
        }
    }
}
