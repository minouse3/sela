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

        public static readonly Color PaperCream = new Color32(240, 230, 210, 255);      // #F0E6D2
        public static readonly Color CardPaper = new Color32(248, 241, 227, 255);       // #F8F1E3
        public static readonly Color CardBorder = new Color32(189, 178, 155, 255);      // #BDB29B
        public static readonly Color InkDark = new Color32(45, 58, 52, 255);            // #2D3A34
        public static readonly Color MutedInk = new Color32(90, 102, 96, 255);          // #5A6660
        public static readonly Color Terracotta = new Color32(174, 116, 98, 255);       // #AE7462
        public static readonly Color SlateAccent = new Color32(89, 108, 128, 255);      // #596C80
        public static readonly Color SlateDark = new Color32(48, 62, 56, 255);          // #303E38
        public static readonly Color SageGreen = new Color32(107, 138, 114, 255);       // #6B8A72
        public static readonly Color SageSoft = new Color32(215, 228, 218, 255);        // #D7E4DA
        public static readonly Color AmberSoft = new Color32(244, 232, 198, 255);       // #F4E8C6
        public static readonly Color WarningBrick = new Color32(196, 92, 62, 255);      // #C45C3E
        public static readonly Color WarningSoft = new Color32(242, 213, 202, 255);     // #F2D5CA
        public static readonly Color BackdropDark = new Color(0.055f, 0.071f, 0.067f, 0.78f);

        static Sprite cachedPaperGrainSprite;
        static readonly Dictionary<int, float> BaseFontSizes = new Dictionary<int, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            cachedPaperGrainSprite = null;
            BaseFontSizes.Clear();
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
            img.color = color;
            if (withGrain)
            {
                img.sprite = GetPaperGrainSprite();
                img.type = Image.Type.Tiled;
            }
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
            float fontSize = 18f,
            float minHeight = 46f)
        {
            var img = CreatePanel(name, parent, bgColor, withGrain: false);
            var le = img.gameObject.AddComponent<LayoutElement>();
            le.minHeight = minHeight;
            le.preferredHeight = minHeight;

            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;

            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.90f, 0.86f, 1f);
            colors.pressedColor = new Color(0.84f, 0.81f, 0.76f, 1f);
            colors.selectedColor = new Color(0.94f, 0.91f, 0.86f, 1f);
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.55f);
            btn.colors = colors;

            var outline = img.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.18f, 0.23f, 0.20f, 0.28f);
            outline.effectDistance = new Vector2(1f, -1f);

            var txt = CreateText("Label", img.transform, label, fontSize, textColor, FontStyles.Bold, TextAlignmentOptions.Center);
            Stretch(txt.rectTransform, 14f, 6f, 14f, 6f);
            return btn;
        }
    }
}
