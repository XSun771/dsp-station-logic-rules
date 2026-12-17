using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace StationLogicRules
{
    public static class Theme
    {
        public static readonly Color WindowBg = new Color(0.035f, 0.065f, 0.075f, 0.97f);
        public static readonly Color PanelBg = new Color(0.065f, 0.105f, 0.12f, 0.96f);
        public static readonly Color GroupBg = new Color(0.085f, 0.13f, 0.15f, 0.85f);
        public static readonly Color RowBg = new Color(0.10f, 0.16f, 0.18f, 0.60f);
        public static readonly Color ButtonBg = new Color(0.12f, 0.21f, 0.24f, 1f);
        public static readonly Color ButtonHover = new Color(0.18f, 0.31f, 0.35f, 1f);
        public static readonly Color ButtonPressed = new Color(0.10f, 0.17f, 0.20f, 1f);
        public static readonly Color ButtonSelected = new Color(0.28f, 0.42f, 0.43f, 1f);
        public static readonly Color ButtonDanger = new Color(0.36f, 0.14f, 0.13f, 1f);
        public static readonly Color TextMain = new Color(0.86f, 0.93f, 0.91f, 1f);
        public static readonly Color TextDim = new Color(0.60f, 0.70f, 0.69f, 1f);
        public static readonly Color Accent = new Color(0.98f, 0.66f, 0.28f, 1f);
        public static readonly Color Good = new Color(0.47f, 0.82f, 0.53f, 1f);
        public static readonly Color Warning = new Color(0.96f, 0.75f, 0.35f, 1f);
        public static readonly Color Bad = new Color(0.93f, 0.44f, 0.40f, 1f);
    }

    public static class UIFactory
    {
        private static Font cachedFont;

        public static Font GameFont
        {
            get
            {
                if (cachedFont != null) return cachedFont;
                try
                {
                    if (UIRoot.instance != null)
                    {
                        if (UIRoot.instance.uiMainMenu != null && UIRoot.instance.uiMainMenu.newGameButton != null && UIRoot.instance.uiMainMenu.newGameButton.text != null)
                        {
                            cachedFont = UIRoot.instance.uiMainMenu.newGameButton.text.font;
                        }
                        if (cachedFont == null && UIRoot.instance.uiGame != null && UIRoot.instance.uiGame.stationWindow != null && UIRoot.instance.uiGame.stationWindow.titleText != null)
                        {
                            cachedFont = UIRoot.instance.uiGame.stationWindow.titleText.font;
                        }
                        if (cachedFont == null && UIRoot.instance.uiMainMenu != null && UIRoot.instance.uiMainMenu.loadGameButton != null && UIRoot.instance.uiMainMenu.loadGameButton.text != null)
                        {
                            cachedFont = UIRoot.instance.uiMainMenu.loadGameButton.text.font;
                        }
                    }
                }
                catch { }
                return cachedFont;
            }
        }

        public static RectTransform CreateRect(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.localScale = Vector3.one;
            return rt;
        }

        public static Image CreateImage(Transform parent, string name, Color color)
        {
            RectTransform rt = CreateRect(parent, name);
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Text CreateText(Transform parent, string name, string text, int fontSize, TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            RectTransform rt = CreateRect(parent, name);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = GameFont;
            t.fontSize = fontSize;
            t.color = Theme.TextMain;
            t.alignment = anchor;
            t.text = text ?? "";
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            return t;
        }

        public static Button CreateButton(Transform parent, string name, string label, Action onClick, int fontSize = 14, bool danger = false)
        {
            RectTransform rt = CreateRect(parent, name);
            Image image = rt.gameObject.AddComponent<Image>();
            image.color = danger ? Theme.ButtonDanger : Theme.ButtonBg;
            Button button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock cb = button.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            button.colors = cb;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            Text text = CreateText(rt, "Label", label, fontSize, TextAnchor.MiddleCenter);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(4f, 2f);
            text.rectTransform.offsetMax = new Vector2(-4f, -2f);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;

            if (onClick != null) button.onClick.AddListener(() => { try { onClick(); } catch (Exception e) { Plugin.LogError("Button error: " + e); } });
            return button;
        }

        public static void SetButtonLabel(Button button, string label)
        {
            if (button == null) return;
            Text t = button.GetComponentInChildren<Text>();
            if (t != null) t.text = label ?? "";
        }

        public static Button CreateToggleButton(Transform parent, string name, string label, bool active, Action onClick, int fontSize = 13)
        {
            Button b = CreateButton(parent, name, label, onClick, fontSize);
            if (active)
            {
                Image img = b.GetComponent<Image>();
                if (img != null) img.color = Theme.ButtonSelected;
            }
            return b;
        }

        public static InputField CreateInputField(Transform parent, string name, string value, int fontSize = 14, bool integer = false, Action<string> onEndEdit = null)
        {
            RectTransform rt = CreateRect(parent, name);
            Image bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(0.025f, 0.04f, 0.05f, 1f);
            InputField field = rt.gameObject.AddComponent<InputField>();
            field.targetGraphic = bg;
            field.lineType = InputField.LineType.SingleLine;
            field.contentType = integer ? InputField.ContentType.IntegerNumber : InputField.ContentType.Standard;
            field.caretColor = Theme.Accent;
            field.selectionColor = new Color(0.35f, 0.50f, 0.55f, 0.65f);
            field.customCaretColor = true;

            Text text = CreateText(rt, "Text", value ?? "", fontSize, TextAnchor.MiddleLeft);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = new Vector2(8f, 2f);
            text.rectTransform.offsetMax = new Vector2(-8f, -2f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.supportRichText = false;
            // The child text covers the entire field. If it receives raycasts it
            // intercepts pointer events and the InputField never gains focus.
            text.raycastTarget = false;

            Text placeholder = CreateText(rt, "Placeholder", "", fontSize, TextAnchor.MiddleLeft);
            placeholder.color = new Color(0.55f, 0.65f, 0.65f, 0.55f);
            placeholder.rectTransform.anchorMin = Vector2.zero;
            placeholder.rectTransform.anchorMax = Vector2.one;
            placeholder.rectTransform.offsetMin = new Vector2(8f, 2f);
            placeholder.rectTransform.offsetMax = new Vector2(-8f, -2f);

            field.textComponent = text;
            field.placeholder = placeholder;
            field.text = value ?? "";
            // Escape in the game's InputField would otherwise restore the original
            // text (canceling the edit). Commit the current text instead.
            try
            {
                FieldInfo escapeCancel = typeof(InputField).GetField("escapeCancel", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (escapeCancel != null) escapeCancel.SetValue(field, false);
            }
            catch { }
            if (onEndEdit != null) field.onEndEdit.AddListener(v => { try { onEndEdit(v); } catch (Exception e) { Plugin.LogError("Input error: " + e); } });
            return field;
        }

        public static ScrollRect CreateScrollView(Transform parent, string name, out RectTransform content)
        {
            RectTransform rt = CreateRect(parent, name);
            Image bg = rt.gameObject.AddComponent<Image>();
            bg.color = new Color(0.03f, 0.05f, 0.06f, 0.55f);
            bg.raycastTarget = true;
            ScrollRect scroll = rt.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 32f;
            scroll.inertia = true;

            const float scrollbarWidth = 16f;
            const float scrollbarGap = 4f;

            RectTransform viewport = CreateRect(rt, "Viewport");
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = new Vector2(-(scrollbarWidth + scrollbarGap), 0f);
            Image viewportBg = viewport.gameObject.AddComponent<Image>();
            viewportBg.color = new Color(0f, 0f, 0f, 0f);
            viewportBg.raycastTarget = false;
            viewport.gameObject.AddComponent<RectMask2D>();

            RectTransform c = CreateRect(viewport, "Content");
            c.anchorMin = new Vector2(0f, 1f);
            c.anchorMax = new Vector2(1f, 1f);
            c.pivot = new Vector2(0.5f, 1f);
            c.anchoredPosition = Vector2.zero;
            c.sizeDelta = new Vector2(0f, 0f);

            VerticalLayoutGroup vlg = c.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 6f;
            vlg.padding = new RectOffset(8, 8, 8, 8);

            ContentSizeFitter fitter = c.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            RectTransform scrollbarRt = CreateRect(rt, "VerticalScrollbar");
            scrollbarRt.anchorMin = new Vector2(1f, 0f);
            scrollbarRt.anchorMax = new Vector2(1f, 1f);
            scrollbarRt.pivot = new Vector2(1f, 0.5f);
            scrollbarRt.anchoredPosition = Vector2.zero;
            scrollbarRt.sizeDelta = new Vector2(scrollbarWidth, 0f);
            Image scrollbarBg = scrollbarRt.gameObject.AddComponent<Image>();
            scrollbarBg.color = new Color(0.02f, 0.035f, 0.04f, 0.9f);
            scrollbarBg.raycastTarget = true;

            Scrollbar scrollbar = scrollbarRt.gameObject.AddComponent<Scrollbar>();
            scrollbar.direction = Scrollbar.Direction.BottomToTop;
            scrollbar.size = 0.2f;
            scrollbar.value = 1f;
            scrollbar.numberOfSteps = 0;

            RectTransform slidingArea = CreateRect(scrollbarRt, "SlidingArea");
            slidingArea.anchorMin = Vector2.zero;
            slidingArea.anchorMax = Vector2.one;
            slidingArea.offsetMin = new Vector2(2f, 2f);
            slidingArea.offsetMax = new Vector2(-2f, -2f);
            Image slideHit = slidingArea.gameObject.AddComponent<Image>();
            slideHit.color = new Color(0f, 0f, 0f, 0.001f);
            slideHit.raycastTarget = true;

            RectTransform handle = CreateRect(slidingArea, "Handle");
            handle.anchorMin = Vector2.zero;
            handle.anchorMax = Vector2.one;
            handle.offsetMin = Vector2.zero;
            handle.offsetMax = Vector2.zero;
            Image handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = Theme.ButtonSelected;
            handleImg.raycastTarget = true;
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handleImg;

            scroll.viewport = viewport;
            scroll.content = c;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            content = c;
            return scroll;
        }

        public static RectTransform CreateVertical(Transform parent, string name, int spacing = 4, RectOffset padding = null)
        {
            RectTransform rt = CreateRect(parent, name);
            VerticalLayoutGroup vlg = rt.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = spacing;
            vlg.padding = padding ?? new RectOffset(0, 0, 0, 0);
            return rt;
        }

        public static RectTransform CreateHorizontal(Transform parent, string name, float spacing = 4f, float height = -1f)
        {
            RectTransform rt = CreateRect(parent, name);
            HorizontalLayoutGroup hlg = rt.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.spacing = spacing;
            if (height > 0f)
            {
                LayoutElement le = rt.gameObject.AddComponent<LayoutElement>();
                le.preferredHeight = height;
                le.minHeight = height;
            }
            return rt;
        }

        public static LayoutElement AddLayout(GameObject go, float preferredWidth, float preferredHeight, float flexibleWidth = 0f, float flexibleHeight = 0f, float minWidth = -1f, float minHeight = -1f)
        {
            LayoutElement le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.preferredWidth = preferredWidth;
            le.preferredHeight = preferredHeight;
            le.flexibleWidth = flexibleWidth;
            le.flexibleHeight = flexibleHeight;
            if (minWidth >= 0f) le.minWidth = minWidth;
            if (minHeight >= 0f) le.minHeight = minHeight;
            return le;
        }

        public static void Stretch(RectTransform rt, float left = 0f, float right = 0f, float top = 0f, float bottom = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
        }

        public static void ClearChildren(Transform t)
        {
            if (t == null) return;
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                GameObject go = t.GetChild(i).gameObject;
                UnityEngine.Object.Destroy(go);
            }
        }

        public static string Shorten(string text, int max)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (text.Length <= max) return text;
            return text.Substring(0, Math.Max(0, max - 1)) + "…";
        }

        public static string ItemName(int itemId)
        {
            try
            {
                ItemProto item = LDB.items.Select(itemId);
                if (item != null) return item.name;
            }
            catch { }
            return "Item " + itemId;
        }
    }
}
