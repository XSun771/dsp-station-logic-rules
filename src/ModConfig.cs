using System;
using System.Linq;
using System.Text;
using BepInEx.Configuration;
using UnityEngine;

namespace StationLogicRules
{
    public static class ModConfig
    {
        public static ConfigEntry<KeyboardShortcut> Hotkey;
        public static ConfigEntry<string> Language;
        public static ConfigEntry<float> CheckInterval;

        public static void Init(ConfigFile config)
        {
            Hotkey = config.Bind(
                "General",
                "Hotkey",
                new KeyboardShortcut(KeyCode.R, new[] { KeyCode.LeftControl, KeyCode.LeftShift }),
                "快捷键：打开/关闭“物流塔条件规则”面板。\nHotkey for opening/closing the Station Logic Rules window.\nBepInEx format example: R + LeftControl + LeftShift");

            Language = config.Bind(
                "General",
                "Language",
                "auto",
                "界面语言：auto / zh / en。auto = 跟随游戏语言。\nUI language: auto / zh / en. auto follows the game language.");

            CheckInterval = config.Bind(
                "General",
                "CheckIntervalSeconds",
                0.5f,
                new ConfigDescription(
                    "规则检查间隔（秒）。默认 0.5。\nRule evaluation interval in seconds. Default 0.5.",
                    new AcceptableValueRange<float>(0.1f, 5f)));

            // Clamp values loaded from a hand-edited file.
            if (CheckInterval.Value < 0.1f) CheckInterval.Value = 0.1f;
            if (CheckInterval.Value > 5f) CheckInterval.Value = 5f;
        }

        public static string HotkeyDisplay
        {
            get
            {
                KeyboardShortcut hk = Hotkey != null ? Hotkey.Value : new KeyboardShortcut(KeyCode.R, new[] { KeyCode.LeftControl, KeyCode.LeftShift });
                return FormatShortcut(hk);
            }
        }

        public static string FormatShortcut(KeyboardShortcut shortcut)
        {
            if (shortcut.MainKey == KeyCode.None) return Loc.T("未设置", "Not set");
            StringBuilder sb = new StringBuilder();
            foreach (KeyCode mod in new[] { KeyCode.LeftControl, KeyCode.RightControl, KeyCode.LeftShift, KeyCode.RightShift, KeyCode.LeftAlt, KeyCode.RightAlt })
            {
                if (shortcut.Modifiers.Contains(mod))
                {
                    if (mod == KeyCode.LeftControl || mod == KeyCode.RightControl) sb.Append("Ctrl+");
                    else if (mod == KeyCode.LeftShift || mod == KeyCode.RightShift) sb.Append("Shift+");
                    else sb.Append("Alt+");
                }
            }
            sb.Append(shortcut.MainKey.ToString());
            return sb.ToString();
        }
    }

    public static class Loc
    {
        public static string Mode
        {
            get { return ModConfig.Language != null ? (ModConfig.Language.Value ?? "auto") : "auto"; }
            set
            {
                if (ModConfig.Language != null)
                {
                    ModConfig.Language.Value = value;
                    ModConfig.Language.ConfigFile.Save();
                }
            }
        }

        public static bool IsChinese
        {
            get
            {
                string mode = Mode;
                if (mode == "zh") return true;
                if (mode == "en") return false;
                try
                {
                    if (Localization.CurrentLanguageLCID == 2052) return true;
                    if (Localization.CurrentLanguageLCID == 1033) return false;
                }
                catch { }
                SystemLanguage lang = Application.systemLanguage;
                return lang == SystemLanguage.Chinese || lang == SystemLanguage.ChineseSimplified || lang == SystemLanguage.ChineseTraditional;
            }
        }

        public static string T(string zh, string en)
        {
            return IsChinese ? zh : en;
        }

        public static string T(string key)
        {
            switch (key)
            {
                case "title": return T("物流塔条件规则", "Station Logic Rules");
                case "rules": return T("规则", "Rules");
                case "conflicts": return T("冲突检查", "Conflicts");
                case "settings": return T("设置", "Settings");
                case "status": return T("运行状态与日志", "Status & Log");
                case "save": return T("保存并应用", "Save & Apply");
                case "reload": return T("重新加载", "Reload");
                case "add_rule": return T("新建规则", "New Rule");
                case "delete_rule": return T("删除规则", "Delete Rule");
                case "up": return T("上移", "Up");
                case "down": return T("下移", "Down");
                case "close": return T("关闭", "Close");
                case "enabled": return T("已启用", "Enabled");
                case "disabled": return T("已禁用", "Disabled");
                case "rule_name": return T("规则名称", "Rule Name");
                case "conditions": return T("条件（满足时执行动作）", "Conditions (actions run when true)");
                case "actions": return T("动作", "Actions");
                case "add_condition": return T("+ 条件", "+ Condition");
                case "add_group": return T("+ 条件组", "+ Group");
                case "add_action": return T("+ 动作", "+ Action");
                case "remove": return T("删除", "Remove");
                case "and": return T("AND", "AND");
                case "or": return T("OR", "OR");
                case "select_station": return T("选择物流塔", "Select station");
                case "select_item": return T("选择物品", "Select item");
                case "no_rule_selected": return T("请选择或新建一条规则", "Select or create a rule");
                case "no_rules": return T("还没有规则", "No rules yet");
                case "unknown": return T("未选择", "Not selected");
                case "confirm": return T("确定", "OK");
                case "cancel": return T("取消", "Cancel");
                case "back": return T("返回", "Back");
                case "use_current_station": return T("使用当前选中的物流塔", "Use currently selected station");
                case "search_items": return T("搜索物品名称或 ID", "Search item name or ID");
                case "no_eligible_station": return T("没有可用的物流塔。请在行星/星际物流塔中先访问一次。", "No eligible station. Visit a PLS/ILS once first.");
                case "select_star": return T("选择星系", "Select star system");
                case "select_planet": return T("选择行星", "Select planet");
                case "select_station_level": return T("选择物流塔", "Select station");
                case "save_ok": return T("已保存并应用", "Saved and applied");
                case "save_failed": return T("保存失败：", "Save failed: ");
                case "saved": return T("保存成功", "Saved");
                case "auto": return T("自动", "Auto");
                case "zh": return T("中文", "中文");
                case "en": return T("English", "English");
                case "language": return T("界面语言", "Language");
                case "hotkey": return T("打开/关闭界面快捷键", "Open/close hotkey");
                case "set_hotkey": return T("点击后按下新的组合键", "Click, then press the new shortcut");
                case "capturing": return T("请按下新的快捷键…（Esc 取消）", "Press the new shortcut... (Esc cancels)");
                case "check_interval": return T("检查间隔（秒）", "Check interval (seconds)");
                case "copy_rules": return T("复制规则到当前存档", "Copy rules to current save");
                case "copy_rules_hint": return T("从其他存档的规则文件复制到当前存档；只复制规则，不复制站信息缓存。", "Copy rules from another save into this save; station cache is not copied.");
                case "copy": return T("复制", "Copy");
                case "no_other_saves": return T("没有其他存档规则文件", "No other save rule files");
                case "cache": return T("站信息缓存", "Station cache");
                case "cache_count": return T("已缓存物流塔", "Cached stations");
                case "clear_cache": return T("清空缓存", "Clear cache");
                case "refresh_cache": return T("刷新缓存", "Refresh cache");
                case "cache_cleared": return T("缓存已清空", "Cache cleared");
                case "copy_done": return T("规则已复制", "Rules copied");
                case "copy_failed": return T("复制失败", "Copy failed");
                case "rule_status": return T("规则状态", "Rule status");
                case "no_status": return T("没有可显示的运行状态", "No runtime status to show");
                case "conflict_static": return T("静态冲突列表（含禁用规则；实时标记仅针对启用且条件满足的规则）", "Static conflicts (including disabled rules; live markers only for enabled rules whose conditions are true)");
                case "conflict_none": return T("没有发现目标冲突", "No target conflicts found");
                case "duplicate": return T("重复", "Duplicate");
                case "conflict": return T("冲突", "Conflict");
                case "active": return T("当前生效", "Active now");
                case "disabled_tag": return T("禁用", "disabled");
                case "refresh": return T("刷新", "Refresh");
                case "mode_nochange": return T("不修改", "No change");
                case "mode_supply": return T("供应", "Supply");
                case "mode_demand": return T("需求", "Demand");
                case "mode_storage": return T("仓储", "Storage");
                case "local": return T("本地", "Local");
                case "remote": return T("星际", "Remote");
                case "station": return T("物流塔", "Station");
                case "item": return T("物料", "Item");
                case "operator": return T("比较", "Op");
                case "threshold": return T("阈值", "Value");
                case "root_group": return T("根条件组", "Root group");
                case "current_station_none": return T("当前没有选中的物流塔", "No currently selected station");
                case "rules_saved": return T("规则已保存", "Rules saved");
                case "reload_done": return T("已重新加载", "Reloaded");
                case "status_paused": return T("暂停（目标未加载）", "Paused (target not loaded)");
                case "status_invalid": return T("无效", "Invalid");
                case "status_active": return T("生效中", "Active");
                case "status_inactive": return T("未命中", "Not active");
                case "status_disabled": return T("已禁用", "Disabled");
                case "status_unavailable": return T("未进入存档", "No save loaded");
                case "status_skipped": return T("跳过的动作", "Skipped actions");
                case "status_last": return T("上次检查", "Last checked");
                case "status_error": return T("错误", "Error");
                case "add_rule_default": return T("新规则", "New Rule");
                case "untitled": return T("未命名规则", "Untitled Rule");
                case "log_empty": return T("暂无日志", "No log entries yet");
                case "hotkey_hint": return T("也可以在 BepInEx 配置文件中直接修改 Hotkey。", "You can also edit Hotkey directly in the BepInEx config file.");
                case "copy_from": return T("来源存档", "Source save");
                case "station_type_pls": return T("行星物流塔", "PLS");
                case "station_type_ils": return T("星际物流塔", "ILS");
                case "not_in_save": return T("未进入存档，无法读取/保存规则", "No save loaded; rules cannot be read or saved");
                case "close_only": return T("关闭", "Close");
                case "tab_rules_hint": return T("修改后请点击“保存并应用”；未保存的编辑不会运行。", "Click 'Save & Apply' after editing; unsaved edits do not run.");
                case "edit_unsaved": return T("有未保存的修改", "Unsaved changes");
                case "rule_order_hint": return T("规则按列表顺序执行，后面的规则会覆盖前面的规则。", "Rules run in list order; later rules override earlier ones.");
                default: return key;
            }
        }
    }
}
