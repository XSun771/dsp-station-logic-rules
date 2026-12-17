using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace StationLogicRules
{
    public partial class UIManager
    {
        private GameObject stationPickerOverlay;
        private RectTransform stationPickerContent;
        private Text stationPickerTitle;
        private Button stationPickerBack;
        private Action<StationRef> stationPickerCallback;
        private int stationPickerLevel;
        private int stationPickerStarId = -1;
        private int stationPickerPlanetId = -1;

        private void MarkDirty(bool rebuild, bool preserveScroll)
        {
            rulesDirty = true;
            rulesMessage = Loc.T("有未保存的修改", "Unsaved changes");
            if (rebuild)
            {
                preserveRulesScroll = preserveScroll;
                RebuildTabContent();
            }
        }

        private Rule NewDefaultRule()
        {
            Rule r = new Rule
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = Loc.T("新规则", "New Rule"),
                Enabled = true,
                NextIfSequence = 2
            };
            RuleIf ruleIf = new RuleIf
            {
                Sequence = 1,
                Enabled = true,
                Conditions = ConditionNode.CreateGroup("AND"),
                Actions = new List<RuleAction>()
            };
            ruleIf.Conditions.Children.Add(ConditionNode.CreateCondition());
            ruleIf.Actions.Add(new RuleAction { LocalMode = ModeNames.NoChange, RemoteMode = ModeNames.NoChange });
            r.Ifs.Add(ruleIf);
            return r;
        }

        private void BuildRulesTab(RectTransform parent)
        {
            rulesStatusText = null;
            ruleEditorScroll = null;
            if (Plugin.CurrentData == null)
            {
                Text t = UIFactory.CreateText(parent, "NoSave", Loc.T("未进入存档，无法读取/保存规则", "No save loaded; rules cannot be read or saved"), 18, TextAnchor.MiddleCenter);
                UIFactory.Stretch(t.rectTransform, 20f, 20f, 20f, 20f);
                return;
            }

            RectTransform toolbar = UIFactory.CreateHorizontal(parent, "Toolbar", 6f, 38f);
            toolbar.anchorMin = new Vector2(0f, 1f);
            toolbar.anchorMax = new Vector2(1f, 1f);
            toolbar.pivot = new Vector2(0.5f, 1f);
            toolbar.anchoredPosition = Vector2.zero;
            toolbar.sizeDelta = new Vector2(0f, 38f);

            Button newBtn = UIFactory.CreateButton(toolbar, "NewRule", Loc.T("新建规则", "New Rule"), () =>
            {
                workingRules.Add(NewDefaultRule());
                selectedRule = workingRules.Count - 1;
                MarkDirty(true, false);
            }, 13);
            UIFactory.AddLayout(newBtn.gameObject, 100f, 32f);
            Button delBtn = UIFactory.CreateButton(toolbar, "DeleteRule", Loc.T("删除规则", "Delete Rule"), () =>
            {
                if (selectedRule < 0 || selectedRule >= workingRules.Count) return;
                workingRules.RemoveAt(selectedRule);
                if (selectedRule >= workingRules.Count) selectedRule = workingRules.Count - 1;
                MarkDirty(true, false);
            }, 13, true);
            UIFactory.AddLayout(delBtn.gameObject, 100f, 32f);
            Button upBtn = UIFactory.CreateButton(toolbar, "MoveUp", "↑", () =>
            {
                if (selectedRule <= 0 || selectedRule >= workingRules.Count) return;
                Rule r = workingRules[selectedRule];
                workingRules.RemoveAt(selectedRule);
                workingRules.Insert(selectedRule - 1, r);
                selectedRule--;
                MarkDirty(true, false);
            }, 14);
            UIFactory.AddLayout(upBtn.gameObject, 42f, 32f);
            Button downBtn = UIFactory.CreateButton(toolbar, "MoveDown", "↓", () =>
            {
                if (selectedRule < 0 || selectedRule + 1 >= workingRules.Count) return;
                Rule r = workingRules[selectedRule];
                workingRules.RemoveAt(selectedRule);
                workingRules.Insert(selectedRule + 1, r);
                selectedRule++;
                MarkDirty(true, false);
            }, 14);
            UIFactory.AddLayout(downBtn.gameObject, 42f, 32f);
            Button saveBtn = UIFactory.CreateButton(toolbar, "Save", Loc.T("保存并应用", "Save & Apply"), SaveWorkingRules, 13);
            saveBtn.GetComponent<Image>().color = new Color(0.15f, 0.34f, 0.25f, 1f);
            UIFactory.AddLayout(saveBtn.gameObject, 132f, 32f);
            Button reloadBtn = UIFactory.CreateButton(toolbar, "Reload", Loc.T("重新加载", "Reload"), () =>
            {
                plugin.ReloadRulesFromDisk();
            }, 13);
            UIFactory.AddLayout(reloadBtn.gameObject, 94f, 32f);

            string statusText = !string.IsNullOrEmpty(rulesMessage)
                ? rulesMessage
                : (rulesDirty
                    ? Loc.T("有未保存的修改", "Unsaved changes")
                    : Loc.T("修改后请点击“保存并应用”；未保存的编辑不会运行。", "Click 'Save & Apply' after editing; unsaved edits do not run."));
            rulesStatusText = UIFactory.CreateText(toolbar, "Status", statusText, 13, TextAnchor.MiddleLeft);
            rulesStatusText.color = rulesDirty ? Theme.Warning : Theme.TextDim;
            UIFactory.AddLayout(rulesStatusText.gameObject, -1f, 32f, 1f, 0f);

            RectTransform body = UIFactory.CreateRect(parent, "RulesBody");
            body.anchorMin = new Vector2(0f, 0f);
            body.anchorMax = new Vector2(1f, 1f);
            body.offsetMin = new Vector2(0f, 0f);
            body.offsetMax = new Vector2(0f, -42f);

            // Left rule list
            RectTransform left = UIFactory.CreateRect(body, "RuleListPanel");
            left.anchorMin = new Vector2(0f, 0f);
            left.anchorMax = new Vector2(0f, 1f);
            left.pivot = new Vector2(0f, 0.5f);
            left.offsetMin = new Vector2(0f, 0f);
            left.offsetMax = new Vector2(288f, 0f);

            Text leftTitle = UIFactory.CreateText(left, "ListTitle", Loc.T("规则列表", "Rule list"), 16, TextAnchor.MiddleLeft);
            leftTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            leftTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            leftTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            leftTitle.rectTransform.anchoredPosition = Vector2.zero;
            leftTitle.rectTransform.sizeDelta = new Vector2(0f, 26f);

            RectTransform listScrollRt;
            ScrollRect listScroll = UIFactory.CreateScrollView(left, "RuleScroll", out listScrollRt);
            UIFactory.Stretch(listScroll.GetComponent<RectTransform>(), 0f, 0f, 30f, 0f);

            if (workingRules.Count == 0)
            {
                Text none = UIFactory.CreateText(listScrollRt, "None", Loc.T("还没有规则", "No rules yet"), 14, TextAnchor.MiddleCenter);
                UIFactory.AddLayout(none.gameObject, -1f, 40f, 1f, 0f);
            }
            for (int i = 0; i < workingRules.Count; i++)
            {
                int index = i;
                Rule r = workingRules[i];
                string name = string.IsNullOrEmpty(r.Name) ? Loc.T("未命名规则", "Untitled Rule") : r.Name;
                int ifCount = r.Ifs == null ? 0 : r.Ifs.Count;
                string label = (i + 1) + ". " + name + "  (" + ifCount + " IF)" + (r.Enabled ? "" : "  [" + Loc.T("已禁用", "Disabled") + "]");
                Button b = UIFactory.CreateButton(listScrollRt, "Rule" + i, label, () =>
                {
                    selectedRule = index;
                    preserveRulesScroll = false;
                    RebuildTabContent();
                }, 13);
                Image img = b.GetComponent<Image>();
                if (i == selectedRule)
                {
                    img.color = Theme.ButtonSelected;
                }
                UIFactory.AddLayout(b.gameObject, -1f, 34f, 1f, 0f);
            }

            // Right editor
            RectTransform right = UIFactory.CreateRect(body, "EditorPanel");
            right.anchorMin = new Vector2(0f, 0f);
            right.anchorMax = new Vector2(1f, 1f);
            right.offsetMin = new Vector2(300f, 0f);
            right.offsetMax = new Vector2(0f, 0f);

            RectTransform editorContent;
            ruleEditorScroll = UIFactory.CreateScrollView(right, "EditorScroll", out editorContent);
            UIFactory.Stretch(ruleEditorScroll.GetComponent<RectTransform>());
            if (selectedRule < 0 || selectedRule >= workingRules.Count)
            {
                Text no = UIFactory.CreateText(editorContent, "NoRule", Loc.T("请选择或新建一条规则", "Select or create a rule"), 18, TextAnchor.MiddleCenter);
                UIFactory.AddLayout(no.gameObject, -1f, 80f, 1f, 0f);
                return;
            }

            BuildRuleEditor(editorContent, workingRules[selectedRule]);
        }

        private Text rulesStatusText;

        private void BuildRuleEditor(RectTransform parent, Rule rule)
        {
            if (rule.Ifs == null) rule.Ifs = new List<RuleIf>();
            if (rule.Ifs.Count == 0) rule.Ifs.Add(CreateEmptyIf(rule));

            RectTransform nameRow = UIFactory.CreateHorizontal(parent, "NameRow", 6f, 34f);
            Text nameLabel = UIFactory.CreateText(nameRow, "NameLabel", Loc.T("规则名称", "Rule name"), 14);
            UIFactory.AddLayout(nameLabel.gameObject, 92f, 32f);
            InputField nameField = UIFactory.CreateInputField(nameRow, "RuleName", rule.Name ?? "", 14, false, v =>
            {
                rule.Name = v ?? "";
                MarkDirty(true, true);
            });
            UIFactory.AddLayout(nameField.gameObject, -1f, 32f, 1f, 0f);

            RectTransform enabledRow = UIFactory.CreateHorizontal(parent, "EnabledRow", 6f, 34f);
            Button enabledBtn = UIFactory.CreateToggleButton(enabledRow, "Enabled", rule.Enabled ? Loc.T("已启用", "Enabled") : Loc.T("已禁用", "Disabled"), rule.Enabled, () =>
            {
                rule.Enabled = !rule.Enabled;
                MarkDirty(true, true);
            }, 13);
            UIFactory.AddLayout(enabledBtn.gameObject, 120f, 30f);
            Text orderHint = UIFactory.CreateText(enabledRow, "Hint", Loc.T("规则按列表顺序执行；IF 从上到下执行，后执行覆盖前执行；IF 序号固定。", "Rules run in list order; IFs run top to bottom; later overrides earlier; IF numbers are stable."), 12);
            orderHint.color = Theme.TextDim;
            UIFactory.AddLayout(orderHint.gameObject, -1f, 30f, 1f, 0f);

            for (int i = 0; i < rule.Ifs.Count; i++)
            {
                RuleIf ruleIf = rule.Ifs[i];
                if (ruleIf == null) continue;
                BuildIfBlock(parent, rule, ruleIf, i);
            }

            RectTransform addIfRow = UIFactory.CreateHorizontal(parent, "AddIfRow", 6f, 38f);
            Button addIf = UIFactory.CreateButton(addIfRow, "AddIf", Loc.T("+ IF", "+ IF"), () =>
            {
                rule.Ifs.Add(CreateEmptyIf(rule));
                MarkDirty(true, true);
            }, 13);
            UIFactory.AddLayout(addIf.gameObject, 100f, 32f);
        }

        private RuleIf CreateEmptyIf(Rule rule)
        {
            if (rule.Ifs == null) rule.Ifs = new List<RuleIf>();
            if (rule.NextIfSequence < 1) rule.NextIfSequence = 1;
            int sequence = rule.NextIfSequence;
            while (rule.Ifs.Exists(x => x != null && x.Sequence == sequence)) sequence++;
            rule.NextIfSequence = sequence + 1;
            RuleIf ruleIf = new RuleIf
            {
                Sequence = sequence,
                Enabled = true,
                Conditions = ConditionNode.CreateGroup("AND"),
                Actions = new List<RuleAction>()
            };
            ruleIf.Conditions.Children.Add(ConditionNode.CreateCondition());
            ruleIf.Actions.Add(new RuleAction { LocalMode = ModeNames.NoChange, RemoteMode = ModeNames.NoChange });
            return ruleIf;
        }

        private void BuildIfBlock(RectTransform parent, Rule rule, RuleIf ruleIf, int index)
        {
            RectTransform block = UIFactory.CreateVertical(parent, "IfBlock" + ruleIf.Sequence, 4, new RectOffset(8, 8, 8, 8));
            Image bg = block.gameObject.AddComponent<Image>();
            bg.color = new Color(0.055f, 0.09f, 0.105f, 0.92f);
            bg.raycastTarget = false;

            RectTransform header = UIFactory.CreateHorizontal(block, "Header", 6f, 34f);
            Text title = UIFactory.CreateText(header, "Title", "IF #" + ruleIf.Sequence, 15);
            title.fontStyle = FontStyle.Bold;
            if (!ruleIf.Enabled) title.color = Theme.TextDim;
            UIFactory.AddLayout(title.gameObject, 84f, 30f);

            Button enabledBtn = UIFactory.CreateToggleButton(header, "IfEnabled", ruleIf.Enabled ? Loc.T("已启用", "Enabled") : Loc.T("已禁用", "Disabled"), ruleIf.Enabled, () =>
            {
                ruleIf.Enabled = !ruleIf.Enabled;
                MarkDirty(true, true);
            }, 12);
            UIFactory.AddLayout(enabledBtn.gameObject, 100f, 28f);

            Button up = UIFactory.CreateButton(header, "MoveUp", "↑", () =>
            {
                MoveIf(rule, index, -1);
            }, 13);
            up.interactable = index > 0;
            UIFactory.AddLayout(up.gameObject, 38f, 28f);

            Button down = UIFactory.CreateButton(header, "MoveDown", "↓", () =>
            {
                MoveIf(rule, index, 1);
            }, 13);
            down.interactable = index < rule.Ifs.Count - 1;
            UIFactory.AddLayout(down.gameObject, 38f, 28f);

            Button remove = UIFactory.CreateButton(header, "RemoveIf", Loc.T("删除 IF", "Remove IF"), () =>
            {
                if (rule.Ifs.Count <= 1) return;
                rule.Ifs.Remove(ruleIf);
                MarkDirty(true, true);
            }, 12, true);
            remove.interactable = rule.Ifs.Count > 1;
            UIFactory.AddLayout(remove.gameObject, 84f, 28f);

            RectTransform condTitle = UIFactory.CreateHorizontal(block, "ConditionsTitle", 4f, 30f);
            Text ct = UIFactory.CreateText(condTitle, "Label", Loc.T("条件（满足时执行动作）", "Conditions (actions run when true)"), 14);
            UIFactory.AddLayout(ct.gameObject, -1f, 28f, 1f, 0f);

            BuildConditionNode(block, ruleIf.Conditions, null, 0);

            RectTransform actionTitle = UIFactory.CreateHorizontal(block, "ActionsTitle", 6f, 34f);
            Text at = UIFactory.CreateText(actionTitle, "Label", Loc.T("动作", "Actions"), 14);
            UIFactory.AddLayout(at.gameObject, -1f, 30f, 1f, 0f);
            Button addAction = UIFactory.CreateButton(actionTitle, "AddAction", Loc.T("+ 动作", "+ Action"), () =>
            {
                ruleIf.Actions.Add(new RuleAction { LocalMode = ModeNames.NoChange, RemoteMode = ModeNames.NoChange });
                MarkDirty(true, true);
            }, 13);
            UIFactory.AddLayout(addAction.gameObject, 88f, 28f);

            if (ruleIf.Actions.Count == 0)
            {
                Text none = UIFactory.CreateText(block, "NoActions", Loc.T("还没有动作，请点击“+ 动作”。", "No actions yet. Click '+ Action'."), 14);
                none.color = Theme.TextDim;
                UIFactory.AddLayout(none.gameObject, -1f, 30f, 1f, 0f);
            }
            for (int i = 0; i < ruleIf.Actions.Count; i++)
            {
                BuildActionRow(block, ruleIf, ruleIf.Actions[i], i);
            }
        }

        private void MoveIf(Rule rule, int index, int delta)
        {
            if (rule == null || rule.Ifs == null) return;
            int target = index + delta;
            if (index < 0 || index >= rule.Ifs.Count || target < 0 || target >= rule.Ifs.Count) return;
            RuleIf tmp = rule.Ifs[index];
            rule.Ifs[index] = rule.Ifs[target];
            rule.Ifs[target] = tmp;
            MarkDirty(true, true);
        }

        private void BuildConditionNode(RectTransform parent, ConditionNode node, ConditionNode parentGroup, int depth)
        {
            if (node == null) return;
            if (node.IsGroup)
            {
                RectTransform group = UIFactory.CreateRect(parent, "Group");
                Image bg = group.gameObject.AddComponent<Image>();
                bg.color = depth == 0 ? new Color(0.075f, 0.12f, 0.14f, 0.85f) : new Color(0.085f, 0.135f, 0.155f, 0.78f);
                bg.raycastTarget = false;
                VerticalLayoutGroup vlg = group.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.childAlignment = TextAnchor.UpperLeft;
                vlg.childControlWidth = true;
                vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;
                vlg.spacing = 4f;
                vlg.padding = new RectOffset(8 + depth * 18, 6, 6, 6);

                RectTransform header = UIFactory.CreateHorizontal(group, "Header", 4f, 30f);
                // Header gets its own padding; wrap in a row is enough.
                Button and = UIFactory.CreateToggleButton(header, "And", "AND", node.GroupOp == "AND", () =>
                {
                    node.GroupOp = "AND";
                    MarkDirty(true, true);
                }, 12);
                UIFactory.AddLayout(and.gameObject, 46f, 27f);
                Button or = UIFactory.CreateToggleButton(header, "Or", "OR", node.GroupOp == "OR", () =>
                {
                    node.GroupOp = "OR";
                    MarkDirty(true, true);
                }, 12);
                UIFactory.AddLayout(or.gameObject, 40f, 27f);
                Button addCond = UIFactory.CreateButton(header, "AddCondition", Loc.T("+ 条件", "+ Condition"), () =>
                {
                    node.Children.Add(ConditionNode.CreateCondition());
                    MarkDirty(true, true);
                }, 12);
                UIFactory.AddLayout(addCond.gameObject, 82f, 27f);
                Button addGroup = UIFactory.CreateButton(header, "AddGroup", Loc.T("+ 条件组", "+ Group"), () =>
                {
                    node.Children.Add(ConditionNode.CreateGroup("AND"));
                    MarkDirty(true, true);
                }, 12);
                UIFactory.AddLayout(addGroup.gameObject, 86f, 27f);
                if (parentGroup != null)
                {
                    Button del = UIFactory.CreateButton(header, "DeleteGroup", Loc.T("删除", "Remove"), () =>
                    {
                        parentGroup.Children.Remove(node);
                        MarkDirty(true, true);
                    }, 12, true);
                    UIFactory.AddLayout(del.gameObject, 58f, 27f);
                }
                foreach (ConditionNode child in node.Children)
                {
                    BuildConditionNode(group, child, node, depth + 1);
                }
            }
            else
            {
                RectTransform row = UIFactory.CreateHorizontal(parent, "Condition", 4f, 34f);
                Image rowBg = row.gameObject.AddComponent<Image>();
                rowBg.color = Theme.RowBg;
                rowBg.raycastTarget = false;

                Button stationBtn = MakeStationButton(row, node.Station, selected =>
                {
                    node.Station = selected == null ? null : selected.Clone();
                    MarkDirty(true, true);
                }, 215f);
                Button itemBtn = UIFactory.CreateButton(row, "Item", node.ItemId > 0 ? UIFactory.Shorten(UIFactory.ItemName(node.ItemId), 18) : Loc.T("选择物品", "Select item"), () =>
                {
                    OpenNativeItemPicker(itemId =>
                    {
                        node.ItemId = itemId;
                        MarkDirty(true, true);
                    });
                }, 12);
                UIFactory.AddLayout(itemBtn.gameObject, 138f, 28f);

                Button op = UIFactory.CreateButton(row, "Operator", node.Comparator, () =>
                {
                    int i = Array.IndexOf(ComparatorNames.All, node.Comparator);
                    node.Comparator = ComparatorNames.All[(i + 1 + ComparatorNames.All.Length) % ComparatorNames.All.Length];
                    MarkDirty(true, true);
                }, 13);
                UIFactory.AddLayout(op.gameObject, 50f, 28f);

                InputField threshold = UIFactory.CreateInputField(row, "Threshold", node.Threshold.ToString(), 13, true, v =>
                {
                    long n;
                    if (long.TryParse(v, out n))
                    {
                        node.Threshold = n;
                        MarkDirty(true, true);
                    }
                    else
                    {
                        MarkDirty(true, true);
                    }
                });
                UIFactory.AddLayout(threshold.gameObject, 82f, 28f);

                Button del = UIFactory.CreateButton(row, "Delete", Loc.T("删除", "Remove"), () =>
                {
                    if (parentGroup != null) parentGroup.Children.Remove(node);
                    MarkDirty(true, true);
                }, 12, true);
                UIFactory.AddLayout(del.gameObject, 58f, 28f);
            }
        }

        private Button MakeStationButton(Transform parent, StationRef current, Action<StationRef> onSelected, float width)
        {
            string label = current == null ? Loc.T("选择物流塔", "Select station") : UIFactory.Shorten(StationShortLabel(current), 32);
            Button b = UIFactory.CreateButton(parent, "Station", label, () =>
            {
                OpenStationPicker(onSelected);
            }, 12);
            UIFactory.AddLayout(b.gameObject, width, 28f);
            return b;
        }

        private string StationShortLabel(StationRef s)
        {
            if (s == null) return "";
            return StationRegistry.GetShortLabel(s);
        }

        private void BuildActionRow(RectTransform parent, RuleIf ruleIf, RuleAction action, int index)
        {
            RectTransform row = UIFactory.CreateHorizontal(parent, "Action", 4f, 34f);
            Image rowBg = row.gameObject.AddComponent<Image>();
            rowBg.color = Theme.RowBg;
            rowBg.raycastTarget = false;

            Button stationBtn = MakeStationButton(row, action.Station, selected =>
            {
                action.Station = selected == null ? null : selected.Clone();
                if (selected != null && !selected.IsStellar)
                {
                    action.RemoteMode = ModeNames.NoChange;
                }
                MarkDirty(true, true);
            }, 215f);

            Button itemBtn = UIFactory.CreateButton(row, "Item", action.ItemId > 0 ? UIFactory.Shorten(UIFactory.ItemName(action.ItemId), 18) : Loc.T("选择物品", "Select item"), () =>
            {
                OpenNativeItemPicker(itemId =>
                {
                    action.ItemId = itemId;
                    MarkDirty(true, true);
                });
            }, 12);
            UIFactory.AddLayout(itemBtn.gameObject, 138f, 28f);

            Button localBtn = UIFactory.CreateButton(row, "LocalMode", ModeLabel(action.LocalMode), () =>
            {
                action.LocalMode = NextMode(action.LocalMode);
                MarkDirty(true, true);
            }, 12);
            UIFactory.AddLayout(localBtn.gameObject, 82f, 28f);

            if (action.Station == null || action.Station.IsStellar)
            {
                Button remoteBtn = UIFactory.CreateButton(row, "RemoteMode", ModeLabel(action.RemoteMode), () =>
                {
                    action.RemoteMode = NextMode(action.RemoteMode);
                    MarkDirty(true, true);
                }, 12);
                UIFactory.AddLayout(remoteBtn.gameObject, 82f, 28f);
            }
            else
            {
                Text noRemote = UIFactory.CreateText(row, "NoRemote", "—", 13, TextAnchor.MiddleCenter);
                noRemote.color = Theme.TextDim;
                UIFactory.AddLayout(noRemote.gameObject, 82f, 28f);
            }

            Button del = UIFactory.CreateButton(row, "DeleteAction", Loc.T("删除", "Remove"), () =>
            {
                ruleIf.Actions.Remove(action);
                MarkDirty(true, true);
            }, 12, true);
            UIFactory.AddLayout(del.gameObject, 58f, 28f);
        }

        private string ModeLabel(string mode)
        {
            switch (mode)
            {
                case ModeNames.Supply: return Loc.T("供应", "Supply");
                case ModeNames.Demand: return Loc.T("需求", "Demand");
                case ModeNames.Storage: return Loc.T("仓储", "Storage");
                default: return Loc.T("不修改", "No change");
            }
        }

        private string NextMode(string mode)
        {
            int i = Array.IndexOf(ModeNames.All, mode);
            if (i < 0) i = 0;
            return ModeNames.All[(i + 1) % ModeNames.All.Length];
        }

        private void SaveWorkingRules()
        {
            if (Plugin.CurrentData == null)
            {
                rulesMessage = Loc.T("未进入存档，无法保存", "No save loaded; cannot save");
                preserveRulesScroll = true;
                RebuildTabContent();
                return;
            }
            RulesStorage.Normalize(workingRules);
            foreach (Rule r in workingRules)
            {
                if (r == null || !r.Enabled) continue;
                string error;
                if (!RuleValidator.Validate(r, out error))
                {
                    string name = string.IsNullOrEmpty(r.Name) ? Loc.T("未命名规则", "Untitled Rule") : r.Name;
                    rulesMessage = Loc.T("保存失败：", "Save failed: ") + name + " — " + error;
                    LogBuffer.Add("Warning", "[Station Logic Rules] " + rulesMessage, true);
                    preserveRulesScroll = true;
                    RebuildTabContent();
                    return;
                }
            }
            bool ok = plugin.ApplyRules(workingRules);
            if (ok)
            {
                rulesDirty = false;
                rulesMessage = Loc.T("已保存并应用", "Saved and applied");
            }
            else
            {
                rulesMessage = Loc.T("保存失败：无法写入规则文件", "Save failed: could not write rules file");
            }
            preserveRulesScroll = true;
            RebuildTabContent();
        }

        private void OpenNativeItemPicker(Action<int> onItem)
        {
            try
            {
                if (UIRoot.instance == null || UIRoot.instance.uiGame == null || UIRoot.instance.uiGame.itemPicker == null)
                {
                    return;
                }
                if (UIItemPicker.isOpened) UIItemPicker.Close();
                hiddenForItemPicker = true;
                itemPickerCallback = proto =>
                {
                    if (proto == null)
                    {
                        RestoreCanvasAfterItemPicker();
                        return;
                    }
                    RestoreCanvasAfterItemPicker();
                    onItem(proto.ID);
                };
                if (canvas != null) canvas.enabled = false;
                UIItemPicker.showAll = true;
                UIItemPicker.Popup(new Vector2(0f, 0f), itemPickerCallback);
            }
            catch (Exception e)
            {
                RestoreCanvasAfterItemPicker();
                Plugin.LogError("Item picker failed: " + e);
            }
        }

        private void RestoreCanvasAfterItemPicker()
        {
            if (!hiddenForItemPicker) return;
            hiddenForItemPicker = false;
            itemPickerCallback = null;
            if (canvas != null) canvas.enabled = true;
        }

        private void ClosePickers()
        {
            if (stationPickerOverlay != null)
            {
                UnityEngine.Object.Destroy(stationPickerOverlay);
                stationPickerOverlay = null;
            }
            stationPickerContent = null;
            stationPickerTitle = null;
            stationPickerBack = null;
            stationPickerCallback = null;
            stationPickerLevel = 0;
            stationPickerStarId = -1;
            stationPickerPlanetId = -1;
        }

        private void OpenStationPicker(Action<StationRef> onSelected)
        {
            if (!initialized) return;
            ClosePickers();
            StationRegistry.Refresh(true);
            stationPickerCallback = onSelected;
            stationPickerLevel = 0;
            stationPickerStarId = -1;
            stationPickerPlanetId = -1;

            stationPickerOverlay = new GameObject("StationPickerOverlay", typeof(RectTransform));
            RectTransform overlayRt = stationPickerOverlay.GetComponent<RectTransform>();
            overlayRt.SetParent(canvasGo.transform, false);
            UIFactory.Stretch(overlayRt);
            overlayRt.SetAsLastSibling();
            Image dim = stationPickerOverlay.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f);
            dim.raycastTarget = true;

            Image panel = UIFactory.CreateImage(overlayRt, "PickerPanel", Theme.PanelBg);
            panel.raycastTarget = true;
            RectTransform panelRt = panel.rectTransform;
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.pivot = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(820f, 660f);

            stationPickerTitle = UIFactory.CreateText(panelRt, "PickerTitle", Loc.T("选择物流塔", "Select station"), 20, TextAnchor.MiddleLeft);
            stationPickerTitle.rectTransform.anchorMin = new Vector2(0f, 1f);
            stationPickerTitle.rectTransform.anchorMax = new Vector2(1f, 1f);
            stationPickerTitle.rectTransform.pivot = new Vector2(0.5f, 1f);
            stationPickerTitle.rectTransform.anchoredPosition = new Vector2(0f, -6f);
            stationPickerTitle.rectTransform.offsetMin = new Vector2(16f, stationPickerTitle.rectTransform.offsetMin.y);
            stationPickerTitle.rectTransform.offsetMax = new Vector2(-120f, stationPickerTitle.rectTransform.offsetMax.y);
            stationPickerTitle.rectTransform.sizeDelta = new Vector2(0f, 34f);

            Button current = UIFactory.CreateButton(panelRt, "CurrentStation", Loc.T("使用当前选中的物流塔", "Use currently selected station"), () =>
            {
                StationRef st = Plugin.GetCurrentStationRef();
                if (st == null) return;
                Action<StationRef> cb = stationPickerCallback;
                ClosePickers();
                if (cb != null) cb(st);
            }, 13);
            RectTransform currentRt = current.GetComponent<RectTransform>();
            currentRt.anchorMin = new Vector2(0f, 1f);
            currentRt.anchorMax = new Vector2(0f, 1f);
            currentRt.pivot = new Vector2(0f, 1f);
            currentRt.anchoredPosition = new Vector2(16f, -48f);
            currentRt.sizeDelta = new Vector2(230f, 32f);
            current.interactable = Plugin.GetCurrentStationRef() != null;

            Button back = UIFactory.CreateButton(panelRt, "Back", Loc.T("返回", "Back"), () =>
            {
                if (stationPickerLevel > 0) stationPickerLevel--;
                BuildStationPickerList();
            }, 13);
            stationPickerBack = back;
            RectTransform backRt = back.GetComponent<RectTransform>();
            backRt.anchorMin = new Vector2(1f, 1f);
            backRt.anchorMax = new Vector2(1f, 1f);
            backRt.pivot = new Vector2(1f, 1f);
            backRt.anchoredPosition = new Vector2(-82f, -48f);
            backRt.sizeDelta = new Vector2(70f, 32f);

            Button close = UIFactory.CreateButton(panelRt, "PickerClose", "×", () => ClosePickers(), 18);
            RectTransform closeRt = close.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-10f, -8f);
            closeRt.sizeDelta = new Vector2(40f, 32f);

            RectTransform content;
            ScrollRect scroll = UIFactory.CreateScrollView(panelRt, "PickerScroll", out content);
            UIFactory.Stretch(scroll.GetComponent<RectTransform>(), 12f, 12f, 92f, 12f);
            stationPickerContent = content;
            BuildStationPickerList();
        }

        private void BuildStationPickerList()
        {
            if (stationPickerContent == null) return;
            UIFactory.ClearChildren(stationPickerContent);
            if (stationPickerBack != null)
            {
                stationPickerBack.interactable = stationPickerLevel > 0;
                UIFactory.SetButtonLabel(stationPickerBack, Loc.T("返回", "Back") + (stationPickerLevel > 0 ? " (" + stationPickerLevel + ")" : ""));
            }
            List<StationRef> all = StationRegistry.GetKnownStations();
            if (all.Count == 0)
            {
                if (stationPickerTitle != null) stationPickerTitle.text = Loc.T("选择物流塔", "Select station");
                Text empty = UIFactory.CreateText(stationPickerContent, "Empty", Loc.T("没有可用的物流塔。请在行星/星际物流塔中先访问一次。", "No eligible station. Visit a PLS/ILS once first."), 15, TextAnchor.MiddleCenter);
                UIFactory.AddLayout(empty.gameObject, -1f, 60f, 1f, 0f);
                return;
            }

            if (stationPickerLevel == 0)
            {
                if (stationPickerTitle != null) stationPickerTitle.text = Loc.T("选择星系", "Select star system");
                foreach (IGrouping<int, StationRef> starGroup in all.GroupBy(s => s.StarId))
                {
                    int starId = starGroup.Key;
                    string starName = starGroup.First().StarName;
                    int count = starGroup.Count();
                    Button b = UIFactory.CreateButton(stationPickerContent, "Star" + starId, (string.IsNullOrEmpty(starName) ? ("Star " + starId) : starName) + "  (" + count + ")", () =>
                    {
                        stationPickerStarId = starId;
                        stationPickerLevel = 1;
                        stationPickerPlanetId = -1;
                        BuildStationPickerList();
                    }, 15);
                    UIFactory.AddLayout(b.gameObject, -1f, 34f, 1f, 0f);
                }
            }
            else if (stationPickerLevel == 1)
            {
                if (stationPickerTitle != null)
                {
                    StationRef first = all.FirstOrDefault(s => s.StarId == stationPickerStarId);
                    string star = first == null ? ("Star " + stationPickerStarId) : first.StarName;
                    stationPickerTitle.text = Loc.T("选择行星：", "Select planet: ") + star;
                }
                foreach (IGrouping<int, StationRef> planetGroup in all.Where(s => s.StarId == stationPickerStarId).GroupBy(s => s.PlanetId))
                {
                    int planetId = planetGroup.Key;
                    string planetName = planetGroup.First().PlanetName;
                    int count = planetGroup.Count();
                    Button b = UIFactory.CreateButton(stationPickerContent, "Planet" + planetId, (string.IsNullOrEmpty(planetName) ? ("Planet " + planetId) : planetName) + "  (" + count + ")", () =>
                    {
                        stationPickerPlanetId = planetId;
                        stationPickerLevel = 2;
                        BuildStationPickerList();
                    }, 15);
                    UIFactory.AddLayout(b.gameObject, -1f, 34f, 1f, 0f);
                }
            }
            else
            {
                if (stationPickerTitle != null)
                {
                    StationRef first = all.FirstOrDefault(s => s.StarId == stationPickerStarId && s.PlanetId == stationPickerPlanetId);
                    string label = first == null ? "" : (first.StarName + " / " + first.PlanetName);
                    stationPickerTitle.text = Loc.T("选择物流塔：", "Select station: ") + label;
                }
                foreach (StationRef s in all.Where(s => s.StarId == stationPickerStarId && s.PlanetId == stationPickerPlanetId))
                {
                    StationRef captured = s.Clone();
                    string label = (string.IsNullOrEmpty(s.Name) ? ("# " + s.LocalId) : s.Name) + "  [" + (s.IsStellar ? "ILS" : "PLS") + "]";
                    Button b = UIFactory.CreateButton(stationPickerContent, "Station" + s.Key, label, () =>
                    {
                        Action<StationRef> cb = stationPickerCallback;
                        ClosePickers();
                        if (cb != null) cb(captured);
                    }, 15);
                    UIFactory.AddLayout(b.gameObject, -1f, 34f, 1f, 0f);
                }
            }
        }
    }
}
