using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace StationLogicRules
{
    public partial class UIManager
    {
        private void BuildConflictsTab(RectTransform parent)
        {
            RectTransform content;
            ScrollRect scroll = UIFactory.CreateScrollView(parent, "ConflictsScroll", out content);
            UIFactory.Stretch(scroll.GetComponent<RectTransform>());
            Text text = UIFactory.CreateText(content, "ConflictsText", BuildConflictsText(), 14);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            dynamicTabText = text;
        }

        private void BuildStatusTab(RectTransform parent)
        {
            RectTransform content;
            ScrollRect scroll = UIFactory.CreateScrollView(parent, "StatusScroll", out content);
            UIFactory.Stretch(scroll.GetComponent<RectTransform>());
            Text text = UIFactory.CreateText(content, "StatusText", BuildStatusText(), 14);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            dynamicTabText = text;
        }

        private string BuildConflictsText()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(Loc.T("静态冲突列表（含禁用规则和禁用 IF；实时标记仅针对启用且条件满足的 IF）", "Static conflicts (including disabled rules and IFs; live markers only for enabled IFs whose conditions are true)"));
            sb.AppendLine();
            List<ConflictReport> reports = ConflictAnalyzer.Analyze(Plugin.Engine);
            if (reports.Count == 0)
            {
                sb.Append(Loc.T("没有发现目标冲突", "No target conflicts found"));
                return sb.ToString();
            }
            foreach (ConflictReport report in reports)
            {
                string label = report.IsConflict ? Loc.T("冲突", "Conflict") : Loc.T("重复", "Duplicate");
                string station = string.IsNullOrEmpty(report.StationLabel) ? report.Station.DisplayName : report.StationLabel;
                sb.AppendLine("[" + label + "] " + station + "  |  " + UIFactory.ItemName(report.ItemId) + " (ID " + report.ItemId + ")  |  " + (report.Field == "Remote" ? Loc.T("星际", "Remote") : Loc.T("本地", "Local")));
                foreach (ConflictWriter w in report.Writers)
                {
                    string ruleName = string.IsNullOrEmpty(w.RuleName) ? Loc.T("未命名规则", "Untitled Rule") : w.RuleName;
                    string flags = "";
                    if (!w.RuleEnabled) flags += " [" + Loc.T("规则已禁用", "rule disabled") + "]";
                    if (!w.IfEnabled) flags += " [" + Loc.T("IF 已禁用", "IF disabled") + "]";
                    if (w.RuleEnabled && w.IfEnabled && w.ConditionTrue) flags += " [" + Loc.T("当前生效", "active now") + "]";
                    sb.AppendLine("    #" + (w.RuleIndex + 1) + " " + ruleName + " / IF #" + w.IfSequence + " (action " + (w.ActionIndex + 1) + ") -> " + ModeLabel(w.Mode) + flags);
                }
                sb.AppendLine();
            }
            return sb.ToString();
        }

        private string BuildStatusText()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(Loc.T("规则状态", "Rule status"));
            sb.AppendLine();
            if (Plugin.CurrentData == null)
            {
                sb.AppendLine(Loc.T("未进入存档。", "No save loaded."));
            }
            else
            {
                IReadOnlyList<RuleIfRuntimeState> states = Plugin.Engine.States;
                if (states.Count == 0)
                {
                    sb.AppendLine(Loc.T("没有规则或 IF。", "No rules or IF blocks."));
                }
                else
                {
                    int i = 0;
                    while (i < states.Count)
                    {
                        int ruleIndex = states[i].RuleIndex;
                        Rule rule = states[i].Rule;
                        string ruleName = rule != null && !string.IsNullOrEmpty(rule.Name) ? rule.Name : Loc.T("未命名规则", "Untitled Rule");
                        string ruleEnabled = rule != null && rule.Enabled ? Loc.T("已启用", "Enabled") : Loc.T("已禁用", "Disabled");
                        sb.AppendLine("#" + (ruleIndex + 1) + " " + ruleName + "  [" + ruleEnabled + "]");
                        while (i < states.Count && states[i].RuleIndex == ruleIndex)
                        {
                            RuleIfRuntimeState st = states[i];
                            string ifLabel = st.RuleIf != null ? "IF #" + st.RuleIf.Sequence : "IF";
                            sb.AppendLine("    " + ifLabel + "  [" + PhaseLabel(st.Phase) + "]");
                            if (!string.IsNullOrEmpty(st.Message)) sb.AppendLine("        " + st.Message);
                            if (st.LastEvaluated != DateTime.MinValue) sb.AppendLine("        " + Loc.T("上次检查：", "Last checked: ") + st.LastEvaluated.ToString("HH:mm:ss"));
                            if (st.SkippedActions != null && st.SkippedActions.Count > 0)
                            {
                                foreach (string skipped in st.SkippedActions) sb.AppendLine("        ! " + skipped);
                            }
                            i++;
                        }
                        sb.AppendLine();
                    }
                }
            }

            sb.AppendLine();
            sb.AppendLine(Loc.T("日志（最近记录）", "Log (recent)"));
            List<LogEntry> logs = LogBuffer.Snapshot();
            if (logs.Count == 0)
            {
                sb.AppendLine(Loc.T("暂无日志", "No log entries yet"));
            }
            else
            {
                int start = Math.Max(0, logs.Count - 120);
                for (int i = start; i < logs.Count; i++)
                {
                    LogEntry e = logs[i];
                    sb.AppendLine("[" + e.Time.ToString("HH:mm:ss") + "] " + e.Level + ": " + e.Message);
                }
            }
            return sb.ToString();
        }

        private string PhaseLabel(RulePhase phase)
        {
            switch (phase)
            {
                case RulePhase.Disabled: return Loc.T("已禁用", "Disabled");
                case RulePhase.Paused: return Loc.T("暂停（目标未加载）", "Paused (target not loaded)");
                case RulePhase.Invalid: return Loc.T("无效", "Invalid");
                case RulePhase.Active: return Loc.T("生效中", "Active");
                case RulePhase.Inactive: return Loc.T("未命中", "Not active");
                default: return Loc.T("未进入存档", "No save loaded");
            }
        }

        private void BuildSettingsTab(RectTransform parent)
        {
            RectTransform content;
            ScrollRect scroll = UIFactory.CreateScrollView(parent, "SettingsScroll", out content);
            UIFactory.Stretch(scroll.GetComponent<RectTransform>());
            // Let the scroll content use a wider padding for readable settings rows.
            VerticalLayoutGroup vlg = content.GetComponent<VerticalLayoutGroup>();
            if (vlg != null) vlg.padding = new RectOffset(16, 16, 14, 14);

            Text intro = UIFactory.CreateText(content, "Intro", Loc.T("这些设置保存在 BepInEx 配置文件中，修改后立即生效。", "These settings are stored in the BepInEx config file and take effect immediately."), 14);
            intro.color = Theme.TextDim;

            // Hotkey
            RectTransform hotkeyRow = UIFactory.CreateHorizontal(content, "HotkeyRow", 8f, 36f);
            Text hotkeyLabel = UIFactory.CreateText(hotkeyRow, "Label", Loc.T("打开/关闭界面快捷键", "Open/close hotkey"), 15);
            UIFactory.AddLayout(hotkeyLabel.gameObject, 230f, 32f);
            string hotkeyText = capturingHotkey ? Loc.T("请按下新的快捷键…（Esc 取消）", "Press the new shortcut... (Esc cancels)") : ModConfig.HotkeyDisplay;
            Button hotkeyBtn = UIFactory.CreateButton(hotkeyRow, "Hotkey", hotkeyText, () =>
            {
                capturingHotkey = true;
                preserveRulesScroll = true;
                RebuildTabContent();
            }, 14);
            UIFactory.AddLayout(hotkeyBtn.gameObject, 260f, 32f);
            Text hotkeyHint = UIFactory.CreateText(hotkeyRow, "Hint", Loc.T("也可以在 BepInEx 配置文件中直接修改 Hotkey。", "You can also edit Hotkey directly in the BepInEx config file."), 12);
            hotkeyHint.color = Theme.TextDim;
            UIFactory.AddLayout(hotkeyHint.gameObject, -1f, 30f, 1f, 0f);

            // Language
            RectTransform langRow = UIFactory.CreateHorizontal(content, "LanguageRow", 8f, 36f);
            Text langLabel = UIFactory.CreateText(langRow, "Label", Loc.T("界面语言", "Language"), 15);
            UIFactory.AddLayout(langLabel.gameObject, 230f, 32f);
            string[] modes = { "auto", "zh", "en" };
            string[] modeLabels = { Loc.T("自动", "Auto"), "中文", "English" };
            for (int i = 0; i < modes.Length; i++)
            {
                string mode = modes[i];
                Button b = UIFactory.CreateToggleButton(langRow, "Lang" + mode, modeLabels[i], string.Equals(Loc.Mode, mode, StringComparison.OrdinalIgnoreCase), () =>
                {
                    Loc.Mode = mode;
                    RebuildAllForLanguage();
                }, 13);
                UIFactory.AddLayout(b.gameObject, 100f, 32f);
            }

            // Interval
            RectTransform intervalRow = UIFactory.CreateHorizontal(content, "IntervalRow", 8f, 36f);
            Text intervalLabel = UIFactory.CreateText(intervalRow, "Label", Loc.T("检查间隔（秒）", "Check interval (seconds)"), 15);
            UIFactory.AddLayout(intervalLabel.gameObject, 230f, 32f);
            InputField intervalField = UIFactory.CreateInputField(intervalRow, "Interval", ModConfig.CheckInterval.Value.ToString("0.###", CultureInfo.InvariantCulture), 14, false, v =>
            {
                float n;
                if (float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out n))
                {
                    n = Mathf.Clamp(n, 0.1f, 5f);
                    ModConfig.CheckInterval.Value = n;
                    ModConfig.CheckInterval.ConfigFile.Save();
                }
                preserveRulesScroll = true;
                RebuildTabContent();
            });
            UIFactory.AddLayout(intervalField.gameObject, 130f, 32f);
            Text intervalHint = UIFactory.CreateText(intervalRow, "Hint", "0.1 – 5.0", 12);
            intervalHint.color = Theme.TextDim;
            UIFactory.AddLayout(intervalHint.gameObject, -1f, 30f, 1f, 0f);

            Text currentSave = UIFactory.CreateText(content, "CurrentSave", Loc.T("当前存档：", "Current save: ") + (string.IsNullOrEmpty(Plugin.CurrentSaveName) ? Loc.T("未进入存档", "No save") : Plugin.CurrentSaveName), 14);
            currentSave.color = Theme.TextDim;

            // Copy rules
            Text copyHeader = UIFactory.CreateText(content, "CopyHeader", Loc.T("复制规则到当前存档", "Copy rules to current save"), 16);
            Text copyHint = UIFactory.CreateText(content, "CopyHint", Loc.T("从其他存档的规则文件复制到当前存档；只复制规则，不复制站信息缓存。", "Copy rules from another save into this save; station cache is not copied."), 12);
            copyHint.color = Theme.TextDim;
            List<string> others = string.IsNullOrEmpty(Plugin.CurrentSaveName) ? new List<string>() : RulesStorage.ListOtherRuleFiles(Plugin.CurrentSaveName);
            if (others.Count == 0)
            {
                Text none = UIFactory.CreateText(content, "NoOtherSaves", Loc.T("没有其他存档规则文件", "No other save rule files"), 13);
                none.color = Theme.TextDim;
            }
            else
            {
                foreach (string path in others)
                {
                    string source = ModPaths.RulesNameFromFile(path);
                    RectTransform row = UIFactory.CreateHorizontal(content, "CopyRow", 8f, 34f);
                    Text label = UIFactory.CreateText(row, "Source", source, 14);
                    UIFactory.AddLayout(label.gameObject, -1f, 30f, 1f, 0f);
                    Button copy = UIFactory.CreateButton(row, "Copy", Loc.T("复制", "Copy"), () =>
                    {
                        if (RulesStorage.CopyRules(path, Plugin.CurrentSaveName))
                        {
                            LogBuffer.Add("Info", "[Station Logic Rules] " + Loc.T("规则已复制", "Rules copied") + ": " + source + " -> " + Plugin.CurrentSaveName, true);
                            plugin.ReloadRulesFromDisk();
                            rulesMessage = Loc.T("规则已复制", "Rules copied");
                        }
                        else
                        {
                            LogBuffer.Add("Warning", "[Station Logic Rules] " + Loc.T("规则复制失败", "Copy failed") + ": " + source, true);
                        }
                    }, 13);
                    UIFactory.AddLayout(copy.gameObject, 80f, 28f);
                }
            }

            // Cache
            Text cacheHeader = UIFactory.CreateText(content, "CacheHeader", Loc.T("站信息缓存", "Station cache"), 16);
            Text cacheCount = UIFactory.CreateText(content, "CacheCount", Loc.T("已缓存物流塔：", "Cached stations: ") + StationRegistry.CachedCount, 14);
            cacheCount.color = Theme.TextDim;
            RectTransform cacheRow = UIFactory.CreateHorizontal(content, "CacheRow", 8f, 34f);
            Button refreshCache = UIFactory.CreateButton(cacheRow, "RefreshCache", Loc.T("刷新缓存", "Refresh cache"), () =>
            {
                StationRegistry.Refresh(true);
                LogBuffer.Add("Info", "[Station Logic Rules] " + Loc.T("站信息缓存已刷新", "Station cache refreshed"), false);
                preserveRulesScroll = true;
                RebuildTabContent();
            }, 13);
            UIFactory.AddLayout(refreshCache.gameObject, 140f, 28f);
            Button clearCache = UIFactory.CreateButton(cacheRow, "ClearCache", Loc.T("清空缓存", "Clear cache"), () =>
            {
                StationRegistry.ClearCache();
                LogBuffer.Add("Info", "[Station Logic Rules] " + Loc.T("缓存已清空", "Cache cleared"), true);
                preserveRulesScroll = true;
                RebuildTabContent();
            }, 13, true);
            UIFactory.AddLayout(clearCache.gameObject, 120f, 28f);

            Text version = UIFactory.CreateText(content, "Version", Loc.T("版本 ", "Version ") + ModInfo.VERSION + "   GUID: " + ModInfo.GUID, 12);
            version.color = Theme.TextDim;
        }

        private void RebuildAllForLanguage()
        {
            UpdateTabVisuals();
            if (visible)
            {
                preserveRulesScroll = true;
                RebuildTabContent();
            }
            if (stationEntryButton != null) UIFactory.SetButtonLabel(stationEntryButton, Loc.T("规则", "Rules"));
        }
    }
}
