using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace StationLogicRules
{
    public partial class UIManager
    {
        private readonly Plugin plugin;
        private GameObject canvasGo;
        private Canvas canvas;
        private GameObject entryCanvasGo;
        private Canvas entryCanvas;
        private bool initialized;
        private bool visible;
        private int activeTab;
        private RectTransform windowRect;
        private RectTransform contentRoot;
        private Text titleText;
        private Button[] tabButtons;
        private GameObject tabContentGo;
        private Text dynamicTabText;
        private float lastDynamicRefresh = -999f;

        // Station window entry button
        private Button stationEntryButton;
        private UIStationWindow stationEntryWindow;

        // Native item picker handling
        private bool hiddenForItemPicker;
        private Action<ItemProto> itemPickerCallback;
        private bool inputFieldWasFocused;

        // Hotkey capture
        private bool capturingHotkey;

        private List<Rule> workingRules = new List<Rule>();
        private bool workingRulesLoaded;
        private int selectedRule = -1;
        private bool rulesDirty;
        private string rulesMessage = "";
        private ScrollRect ruleEditorScroll;
        private float pendingRulesScroll = -1f;
        private bool preserveRulesScroll;
        private const int TabRules = 0;
        private const int TabConflicts = 1;
        private const int TabSettings = 2;
        private const int TabStatus = 3;

        public UIManager(Plugin plugin)
        {
            this.plugin = plugin;
        }

        public bool IsVisible { get { return visible; } }
        public bool IsCapturingHotkey { get { return capturingHotkey; } }

        public void EnsureInitialized()
        {
            if (initialized) return;
            if (UIRoot.instance == null) return;
            try
            {
                canvasGo = new GameObject("StationLogicRulesCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                UnityEngine.Object.DontDestroyOnLoad(canvasGo);
                canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                // The game uses several canvases (HUD, windows, top layer). Sit above
                // all of them; when the native item picker is opened we temporarily
                // disable this canvas so the picker remains visible.
                canvas.sortingOrder = 30000;
                CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                canvasGo.SetActive(false);
                BuildWindow();

                // A small always-on helper canvas for the station-window entry button.
                // It sits below the main rule window (30000) but above the gameplay UI.
                entryCanvasGo = new GameObject("StationLogicRulesEntryCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                UnityEngine.Object.DontDestroyOnLoad(entryCanvasGo);
                entryCanvas = entryCanvasGo.GetComponent<Canvas>();
                entryCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                entryCanvas.sortingOrder = 20000;
                CanvasScaler entryScaler = entryCanvasGo.GetComponent<CanvasScaler>();
                entryScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                entryScaler.referenceResolution = new Vector2(1920f, 1080f);
                entryScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                entryScaler.matchWidthOrHeight = 0.5f;
                initialized = true;
            }
            catch (Exception e)
            {
                Plugin.LogError("UI initialization failed: " + e);
            }
        }

        private void BuildWindow()
        {
            // Dimmed click blocker
            Image dim = UIFactory.CreateImage(canvasGo.transform, "Dim", new Color(0f, 0f, 0f, 0.42f));
            UIFactory.Stretch(dim.rectTransform);
            dim.raycastTarget = true;

            Image window = UIFactory.CreateImage(canvasGo.transform, "Window", Theme.WindowBg);
            window.raycastTarget = true;
            windowRect = window.rectTransform;
            windowRect.anchorMin = new Vector2(0.5f, 0.5f);
            windowRect.anchorMax = new Vector2(0.5f, 0.5f);
            windowRect.pivot = new Vector2(0.5f, 0.5f);
            windowRect.anchoredPosition = Vector2.zero;
            windowRect.sizeDelta = new Vector2(1220f, 700f);

            // Title bar
            Image titleBar = UIFactory.CreateImage(windowRect, "TitleBar", new Color(0.05f, 0.10f, 0.12f, 1f));
            titleBar.rectTransform.anchorMin = new Vector2(0f, 1f);
            titleBar.rectTransform.anchorMax = new Vector2(1f, 1f);
            titleBar.rectTransform.pivot = new Vector2(0.5f, 1f);
            titleBar.rectTransform.anchoredPosition = Vector2.zero;
            titleBar.rectTransform.sizeDelta = new Vector2(0f, 42f);
            titleBar.raycastTarget = true;

            titleText = UIFactory.CreateText(titleBar.transform, "Title", "", 22, TextAnchor.MiddleLeft);
            UIFactory.Stretch(titleText.rectTransform, 16f, 60f, 0f, 0f);
            titleText.fontStyle = FontStyle.Bold;

            Button close = UIFactory.CreateButton(titleBar.transform, "Close", "×", () => Hide(), 20);
            close.GetComponent<Image>().color = new Color(0.18f, 0.12f, 0.12f, 1f);
            RectTransform closeRt = close.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 0.5f);
            closeRt.anchorMax = new Vector2(1f, 0.5f);
            closeRt.pivot = new Vector2(1f, 0.5f);
            closeRt.anchoredPosition = new Vector2(-8f, 0f);
            closeRt.sizeDelta = new Vector2(44f, 34f);

            // Tabs
            RectTransform tabBar = UIFactory.CreateHorizontal(windowRect, "TabBar", 4f, 38f);
            tabBar.anchorMin = new Vector2(0f, 1f);
            tabBar.anchorMax = new Vector2(1f, 1f);
            tabBar.pivot = new Vector2(0.5f, 1f);
            tabBar.anchoredPosition = new Vector2(0f, -42f);
            tabBar.sizeDelta = new Vector2(0f, 38f);
            HorizontalLayoutGroup tabLayout = tabBar.GetComponent<HorizontalLayoutGroup>();
            tabLayout.padding = new RectOffset(10, 10, 2, 2);
            tabLayout.childForceExpandWidth = true;
            tabLayout.childControlWidth = true;
            tabButtons = new Button[4];
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                Button b = UIFactory.CreateButton(tabBar, "Tab" + i, TabLabel(i), () => SetTab(index), 15);
                UIFactory.AddLayout(b.gameObject, -1f, 32f, 1f, 0f);
                tabButtons[i] = b;
            }

            // Content area
            RectTransform content = UIFactory.CreateRect(windowRect, "Content");
            UIFactory.Stretch(content, 10f, 10f, 104f, 10f);
            contentRoot = content;

            UpdateTabVisuals();
        }

        private string TabLabel(int tab)
        {
            switch (tab)
            {
                case TabRules: return Loc.T("规则", "Rules");
                case TabConflicts: return Loc.T("冲突检查", "Conflicts");
                case TabSettings: return Loc.T("设置", "Settings");
                default: return Loc.T("运行状态与日志", "Status & Log");
            }
        }

        private void UpdateTabVisuals()
        {
            if (titleText != null) titleText.text = Loc.T("物流塔条件规则", "Station Logic Rules") + "  v" + ModInfo.VERSION;
            if (tabButtons == null) return;
            for (int i = 0; i < tabButtons.Length; i++)
            {
                if (tabButtons[i] == null) continue;
                UIFactory.SetButtonLabel(tabButtons[i], TabLabel(i));
                Image img = tabButtons[i].GetComponent<Image>();
                if (img != null) img.color = i == activeTab ? Theme.ButtonSelected : Theme.ButtonBg;
            }
        }

        private void SetTab(int tab)
        {
            if (tab == activeTab) return;
            ClosePickers();
            activeTab = tab;
            pendingRulesScroll = -1f;
            UpdateTabVisuals();
            RebuildTabContent();
        }

        public void Show()
        {
            EnsureInitialized();
            if (!initialized) return;
            if (Plugin.CurrentData == null)
            {
                // The window can still open in the main menu, but rules cannot be saved.
            }
            else
            {
                if (!workingRulesLoaded) LoadWorkingRulesFromEngine();
                if (selectedRule < 0 && workingRules.Count > 0) selectedRule = 0;
            }
            ClosePickers();
            canvasGo.SetActive(true);
            visible = true;
            Canvas.ForceUpdateCanvases();
            PositionWindowInVisibleArea();
            UpdateTabVisuals();
            RebuildTabContent();
        }

        public void Hide()
        {
            if (!initialized) return;
            ClosePickers();
            inputFieldWasFocused = false;
            visible = false;
            if (canvasGo != null) canvasGo.SetActive(false);
        }

        public void Toggle()
        {
            if (visible) Hide(); else Show();
        }

        public void HandleHotkey()
        {
            if (!initialized) return;
            if (capturingHotkey) return;
            if (hiddenForItemPicker)
            {
                inputFieldWasFocused = false;
                return;
            }

            bool fieldFocused = visible && IsInputFieldFocused();
            // Unity's InputField consumes Esc and clears focus before our update can
            // observe it. Remember focus from the previous frame so that the Esc
            // which ends text editing does not close the whole window.
            if (Input.GetKeyDown(KeyCode.Escape) && visible && !fieldFocused && !inputFieldWasFocused && !IsItemPickerOpen())
            {
                Hide();
                return;
            }
            inputFieldWasFocused = fieldFocused;
            if (fieldFocused || IsItemPickerOpen()) return;
            if (stationPickerOverlay != null && stationPickerOverlay.activeSelf) return;
            try
            {
                if (ModConfig.Hotkey != null && ModConfig.Hotkey.Value.IsDown())
                {
                    Toggle();
                }
            }
            catch (Exception e)
            {
                Plugin.LogWarning("Hotkey handling failed: " + e.Message);
            }
        }

        private bool IsInputFieldFocused()
        {
            if (EventSystem.current == null) return false;
            GameObject go = EventSystem.current.currentSelectedGameObject;
            if (go == null) return false;
            return go.GetComponent<InputField>() != null;
        }

        private bool IsItemPickerOpen()
        {
            try
            {
                return UIRoot.instance != null && UIRoot.instance.uiGame != null && UIRoot.instance.uiGame.itemPicker != null && UIItemPicker.isOpened;
            }
            catch { return false; }
        }

        public void Update()
        {
            if (!initialized) return;
            if (hiddenForItemPicker && !IsItemPickerOpen())
            {
                RestoreCanvasAfterItemPicker();
            }
            if (capturingHotkey)
            {
                HandleHotkeyCapture();
                return;
            }
            UpdateStationEntryButton();

            if (visible && (activeTab == TabConflicts || activeTab == TabStatus) && Time.unscaledTime - lastDynamicRefresh >= 0.5f)
            {
                lastDynamicRefresh = Time.unscaledTime;
                RefreshDynamicTab();
            }

            if (pendingRulesScroll >= 0f && activeTab == TabRules && ruleEditorScroll != null)
            {
                try
                {
                    Canvas.ForceUpdateCanvases();
                    ruleEditorScroll.verticalNormalizedPosition = Mathf.Clamp01(pendingRulesScroll);
                }
                catch { }
                pendingRulesScroll = -1f;
            }
        }

        private void PositionWindowInVisibleArea()
        {
            try
            {
                if (windowRect == null || canvasGo == null || Screen.width <= 0 || Screen.height <= 0) return;
                RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
                if (canvasRt == null) return;
                int physW = NativeScreen.PhysicalWidth;
                int physH = NativeScreen.PhysicalHeight;
                if (physW <= 0) physW = Screen.width;
                if (physH <= 0) physH = Screen.height;
                float visibleW = Mathf.Min((float)Screen.width, (float)physW);
                float visibleH = Mathf.Min((float)Screen.height, (float)physH);
                // Unity can report a render surface larger than the visible desktop
                // (e.g. a 4K surface on a 150%-scaled 1440p desktop). In that case
                // the visible top-left region is used so that the window is not
                // centered off-screen.
                float centerWorldX = visibleW * 0.5f;
                float centerWorldY = Screen.height - visibleH * 0.5f;
                float unitsPerPixelX = canvasRt.rect.width / (float)Screen.width;
                float unitsPerPixelY = canvasRt.rect.height / (float)Screen.height;
                float centerCanvasX = centerWorldX * unitsPerPixelX;
                float centerCanvasY = centerWorldY * unitsPerPixelY;
                windowRect.anchoredPosition = new Vector2(
                    centerCanvasX - canvasRt.rect.width * 0.5f,
                    centerCanvasY - canvasRt.rect.height * 0.5f);
            }
            catch (Exception e)
            {
                Plugin.LogWarning("Window positioning failed: " + e.Message);
            }
        }

        private void RebuildTabContent()
        {
            if (contentRoot == null) return;            if (activeTab == TabRules && rulesDirty)
            {
                rulesMessage = Loc.T("有未保存的修改", "Unsaved changes");
            }
            if (activeTab == TabRules && preserveRulesScroll && ruleEditorScroll != null)
            {
                pendingRulesScroll = ruleEditorScroll.verticalNormalizedPosition;
            }
            preserveRulesScroll = false;
            if (tabContentGo != null) UnityEngine.Object.Destroy(tabContentGo);
            tabContentGo = new GameObject("TabContent" + activeTab, typeof(RectTransform));
            RectTransform rt = tabContentGo.GetComponent<RectTransform>();
            rt.SetParent(contentRoot, false);
            UIFactory.Stretch(rt);
            dynamicTabText = null;
            switch (activeTab)
            {
                case TabRules: BuildRulesTab(rt); break;
                case TabConflicts: BuildConflictsTab(rt); break;
                case TabSettings: BuildSettingsTab(rt); break;
                case TabStatus: BuildStatusTab(rt); break;
            }
        }

        private void RefreshDynamicTab()
        {
            if (dynamicTabText == null) return;
            if (activeTab == TabConflicts) dynamicTabText.text = BuildConflictsText();
            else if (activeTab == TabStatus) dynamicTabText.text = BuildStatusText();
        }

        public void OnSaveLoaded()
        {
            if (!initialized) return;
            LoadWorkingRulesFromEngine();
            selectedRule = workingRules.Count > 0 ? 0 : -1;
            rulesDirty = false;
            rulesMessage = "";
            if (visible) RebuildTabContent();
        }

        public void OnRulesReloaded()
        {
            if (!initialized) return;
            LoadWorkingRulesFromEngine();
            if (selectedRule >= workingRules.Count) selectedRule = workingRules.Count - 1;
            rulesDirty = false;
            rulesMessage = Loc.T("已重新加载", "Reloaded");
            if (visible) RebuildTabContent();
        }

        public void OnSaveUnloaded()
        {
            workingRules.Clear();
            workingRulesLoaded = false;
            selectedRule = -1;
            rulesDirty = false;
            rulesMessage = "";
            Hide();
        }

        private void LoadWorkingRulesFromEngine()
        {
            workingRules = new List<Rule>();
            if (Plugin.Engine != null)
            {
                foreach (Rule r in Plugin.Engine.Rules)
                {
                    if (r != null) workingRules.Add(r.Clone());
                }
            }
            workingRulesLoaded = true;
        }

        public void OpenFromCurrentStation()
        {
            StationRef st = Plugin.GetCurrentStationRef();
            if (st == null) return;
            OpenFromStation(st);
        }

        public void OpenFromStation(StationRef st)
        {
            if (st == null) return;
            EnsureInitialized();
            if (!initialized) return;
            if (!workingRulesLoaded) LoadWorkingRulesFromEngine();
            Rule r = NewDefaultRule();
            RuleIf primaryIf = r.Ifs.Count > 0 ? r.Ifs[0] : null;
            if (primaryIf != null)
            {
                primaryIf.Conditions.Children.Clear();
                ConditionNode c = ConditionNode.CreateCondition();
                c.Station = st.Clone();
                primaryIf.Conditions.Children.Add(c);
                primaryIf.Actions.Clear();
                primaryIf.Actions.Add(new RuleAction { Station = st.Clone(), LocalMode = ModeNames.NoChange, RemoteMode = ModeNames.NoChange });
            }
            r.Name = st.Name;
            workingRules.Add(r);
            selectedRule = workingRules.Count - 1;
            rulesDirty = true;
            rulesMessage = Loc.T("有未保存的修改", "Unsaved changes");
            activeTab = TabRules;
            ClosePickers();
            canvasGo.SetActive(true);
            visible = true;
            Canvas.ForceUpdateCanvases();
            PositionWindowInVisibleArea();
            UpdateTabVisuals();
            RebuildTabContent();
        }

        private void UpdateStationEntryButton()
        {
            try
            {
                if (UIRoot.instance == null || UIRoot.instance.uiGame == null) return;
                UIStationWindow window = UIRoot.instance.uiGame.stationWindow;
                if (window == null || window.gameObject == null || !window.gameObject.activeInHierarchy || window.windowTrans == null)
                {
                    if (stationEntryButton != null) stationEntryButton.gameObject.SetActive(false);
                    return;
                }
                StationRef refStation = Plugin.GetCurrentStationRef();
                if (refStation == null)
                {
                    if (stationEntryButton != null) stationEntryButton.gameObject.SetActive(false);
                    return;
                }
                if (visible)
                {
                    if (stationEntryButton != null) stationEntryButton.gameObject.SetActive(false);
                    return;
                }
                if (stationEntryButton == null || stationEntryWindow != window)
                {
                    if (stationEntryButton != null) UnityEngine.Object.Destroy(stationEntryButton.gameObject);
                    stationEntryWindow = window;
                    if (entryCanvas == null) return;
                    stationEntryButton = UIFactory.CreateButton(entryCanvas.transform, "StationLogicRulesEntry", Loc.T("规则", "Rules"), OpenFromCurrentStation, 11);
                    stationEntryButton.GetComponent<Image>().color = Theme.ButtonBg;
                    RectTransform rt = stationEntryButton.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 0.5f);
                    rt.anchorMax = new Vector2(0.5f, 0.5f);
                    rt.pivot = new Vector2(1f, 1f);
                    rt.sizeDelta = new Vector2(48f, 20f);
                }
                if (stationEntryButton != null)
                {
                    if (entryCanvas == null) return;
                    RectTransform parentRect = entryCanvas.transform as RectTransform;
                    if (parentRect == null) return;
                    Transform parentTransform = entryCanvas.transform;
                    if (stationEntryButton.transform.parent != parentTransform)
                    {
                        stationEntryButton.transform.SetParent(parentTransform, false);
                    }
                    Vector3[] windowCorners = new Vector3[4];
                    window.windowTrans.GetWorldCorners(windowCorners);
                    Canvas stationCanvas = window.GetComponentInParent<Canvas>();
                    Vector2 stationScreenTR = RectTransformUtility.WorldToScreenPoint(stationCanvas != null ? stationCanvas.worldCamera : null, windowCorners[2]);
                    float scale = Mathf.Max(0.01f, entryCanvas.scaleFactor);
                    RectTransform buttonRt = stationEntryButton.GetComponent<RectTransform>();
                    buttonRt.sizeDelta = new Vector2(48f, 20f);
                    float buttonHeightPx = buttonRt.sizeDelta.y * scale;
                    float gapPx = 6f * scale;
                    // Fallback position when the native title-bar icon cannot be found.
                    Vector2 screenTopRight = new Vector2(stationScreenTR.x - 100f * scale, stationScreenTR.y - 6f * scale);

                    // The native menu icon is the leftmost button in the top-right
                    // icon cluster. Place our button to its left so it neither covers
                    // the menu icon nor the native close button.
                    try
                    {
                        UIGenericMenuButton menu = window.menuButton;
                        RectTransform menuRect = menu != null && menu.gameObject.activeInHierarchy ? menu.transform as RectTransform : null;
                        if (menuRect != null)
                        {
                            Vector3[] menuCorners = new Vector3[4];
                            menuRect.GetWorldCorners(menuCorners);
                            Camera stationCamera = stationCanvas != null ? stationCanvas.worldCamera : null;
                            Vector2 menuBL = RectTransformUtility.WorldToScreenPoint(stationCamera, menuCorners[0]);
                            Vector2 menuTR = RectTransformUtility.WorldToScreenPoint(stationCamera, menuCorners[2]);
                            if (menuTR.x > menuBL.x && menuTR.y > menuBL.y)
                            {
                                float centerY = (menuBL.y + menuTR.y) * 0.5f;
                                screenTopRight = new Vector2(menuBL.x - gapPx, centerY + buttonHeightPx * 0.5f);
                            }
                        }
                    }
                    catch
                    {
                    }

                    Vector2 localPoint;
                    if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRect, screenTopRight, null, out localPoint))
                    {
                        return;
                    }
                    buttonRt.anchoredPosition = localPoint;
                    stationEntryButton.transform.SetAsLastSibling();
                    UIFactory.SetButtonLabel(stationEntryButton, Loc.T("规则", "Rules"));
                    stationEntryButton.gameObject.SetActive(true);
                }
            }
            catch (Exception e)
            {
                Plugin.LogWarning("Station entry button failed: " + e.Message);
            }
        }

        private void HandleHotkeyCapture()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                capturingHotkey = false;
                RebuildTabContent();
                return;
            }
            KeyCode main = KeyCode.None;
            Array values = Enum.GetValues(typeof(KeyCode));
            foreach (KeyCode k in values)
            {
                if (k == KeyCode.None || IsModifierKey(k) || IsMouseOrJoystick(k)) continue;
                if (Input.GetKeyDown(k))
                {
                    main = k;
                    break;
                }
            }
            if (main == KeyCode.None) return;
            List<KeyCode> mods = new List<KeyCode>();
            if (Input.GetKey(KeyCode.LeftControl)) mods.Add(KeyCode.LeftControl);
            if (Input.GetKey(KeyCode.RightControl)) mods.Add(KeyCode.RightControl);
            if (Input.GetKey(KeyCode.LeftShift)) mods.Add(KeyCode.LeftShift);
            if (Input.GetKey(KeyCode.RightShift)) mods.Add(KeyCode.RightShift);
            if (Input.GetKey(KeyCode.LeftAlt)) mods.Add(KeyCode.LeftAlt);
            if (Input.GetKey(KeyCode.RightAlt)) mods.Add(KeyCode.RightAlt);
            try
            {
                ModConfig.Hotkey.Value = new KeyboardShortcut(main, mods.ToArray());
                ModConfig.Hotkey.ConfigFile.Save();
            }
            catch (Exception e)
            {
                Plugin.LogError("Failed to save hotkey: " + e.Message);
            }
            capturingHotkey = false;
            RebuildTabContent();
        }

        private static bool IsModifierKey(KeyCode k)
        {
            return k == KeyCode.LeftShift || k == KeyCode.RightShift ||
                   k == KeyCode.LeftControl || k == KeyCode.RightControl ||
                   k == KeyCode.LeftAlt || k == KeyCode.RightAlt ||
                   k == KeyCode.LeftCommand || k == KeyCode.RightCommand ||
                   k == KeyCode.LeftMeta || k == KeyCode.RightMeta ||
                   k == KeyCode.AltGr || k == KeyCode.Numlock || k == KeyCode.CapsLock;
        }

        private static bool IsMouseOrJoystick(KeyCode k)
        {
            string n = k.ToString();
            return n.StartsWith("Mouse", StringComparison.Ordinal) || n.StartsWith("Joystick", StringComparison.Ordinal);
        }

        public void Destroy()
        {
            ClosePickers();
            if (entryCanvasGo != null) UnityEngine.Object.Destroy(entryCanvasGo);
            if (canvasGo != null) UnityEngine.Object.Destroy(canvasGo);
            if (stationEntryButton != null) UnityEngine.Object.Destroy(stationEntryButton.gameObject);
            initialized = false;
        }
    }
}
