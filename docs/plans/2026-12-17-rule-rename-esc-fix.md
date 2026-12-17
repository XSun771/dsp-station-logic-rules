# 规则改名的 Esc 行为修复

- 日期：2026-12-17
- 基线：v1.0.3（`abea6c9`）
- 目标版本：v1.0.4
- 状态：已实现并验证

## 问题

在规则名称输入框中编辑名称后按 Esc，Unity `InputField` 的取消逻辑会把文本恢复成
编辑前的值，因此用户会看到“规则无法改名”。

基线逻辑只处理了“按 Esc 时不要关闭整个规则窗口”，但没有阻止 `InputField` 自身
把名称恢复为旧值。

## 根因

游戏内使用的 `UnityEngine.UI.InputField` 增加了 `escapeCancel` 字段：

- `escapeCancel == true`（默认）时，按 Esc 会取消输入并恢复 `m_OriginalText`；
- 恢复后 `onEndEdit` 收到的也是旧文本，规则名称因此不会更新。

## 修复

在 `UIFactory.CreateInputField` 创建输入框时，将此字段通过反射设置为 `false`：

- 按 Esc 不再恢复旧文本；
- `onEndEdit` 收到当前文本，名称/阈值等会正常提交；
- `UIManager` 原有的“输入框获得焦点时不关闭窗口”逻辑保持不变。

因此：

- 第一次 Esc：提交当前输入，结束编辑，规则窗口保持打开；
- 第二次 Esc：关闭规则窗口。

## 验证

- 修改规则名称后按 Esc，名称和左侧规则列表都保留新值，窗口不关闭；
- 再按 Esc，规则窗口关闭；
- 按 Esc 提交后点击“保存并应用”，磁盘 JSON 中保存的是新名称；
- Enter、点击窗口外、点击保存、粘贴中文等原有改名方式仍然正常。

## 版本与发布

- 版本号升级为 v1.0.4；
- 保留 `release/v1.0.3`、`release/v1.0.2`、`release/v1.0.1`、`release/v1.0.0`；
- 新建并推送 `release/v1.0.4`；
- 不创建 tag 或 GitHub Release。
