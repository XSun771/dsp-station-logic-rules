# Changelog / 更新日志

All notable changes to Station Logic Rules are documented here.
本文件记录 Station Logic Rules 的主要变更。

## [Unreleased]

## [1.0.4] - 2026-12-17

### 中文

- 修复在规则名称输入框中按 Esc 会恢复旧名称、导致无法改名的问题；现在按 Esc 会提交当前输入并结束编辑，窗口保持打开，再次按 Esc 才关闭窗口。
- 同一行为也适用于条件阈值等其它文本输入框。

### English

- Fixed pressing Esc in the rule name field restoring the old name and making the rule appear unrenamable. Esc now commits the current text and ends editing while keeping the window open; press Esc again to close the window.
- The same behavior applies to other text fields, such as condition thresholds.

## [1.0.3] - 2026-12-17

### 中文

- 一条规则现在可以包含多个 IF 块，每个 IF 有自己的条件树、动作列表和启用开关。
- IF 使用稳定序号，全局身份为“规则 ID + IF 序号”；支持 IF 重排、删除后序号不复用。
- 执行引擎按 IF 独立评估；某个 IF 暂停或无效不会阻止同规则的其他 IF。
- 冲突检查、运行状态和日志按 IF 展示。
- 规则 JSON 格式升级为 schemaVersion 2；旧格式不兼容、不做迁移，需要重新编写规则。
- 保存校验失败时，规则页会显示具体错误信息（包含 IF 序号），不再被“有未保存的修改”覆盖。
- 规则编辑区、规则列表、冲突/状态/设置页以及物流塔选择器增加纵向滚动条。
- 打开模组窗口时禁用鼠标滚轮导致的游戏视角缩放，关闭窗口后恢复。

### English

- A rule can now contain multiple IF blocks, each with its own condition tree,
  action list and enabled switch.
- IF blocks use stable sequence numbers and are globally identified by
  rule ID + IF sequence. IFs can be reordered without changing their numbers;
  deleted sequence numbers are not reused.
- The engine evaluates each IF independently; a paused or invalid IF no longer
  blocks other IFs in the same rule.
- Conflicts, runtime status and logs now identify IF blocks.
- Rule JSON is schemaVersion 2. The old format is not compatible or migrated;
  rules must be recreated.
- Save validation errors are now shown on the Rules page (including the IF
  sequence), instead of being hidden behind "Unsaved changes".
- Added visible vertical scrollbars to the rule editor, rule list,
  conflicts/status/settings pages and station picker.
- Mouse-wheel camera zoom is disabled while the mod window is open and restored
  when it closes.

## [1.0.2] - 2026-12-17

### 中文

- 修复规则管理窗口右上角关闭按钮超出标题栏的问题。
- 调整物流塔窗口的“规则”按钮：改为紧凑的深色原生风样式，并按原生标题栏图标
  的实际边界放到其左侧，避免遮挡原生图标。

### English

- Fixed the rule window's top-right close button extending outside the title bar.
- Reworked the logistics station "Rules" button into a compact dark native-style
  control placed to the left of the native title-bar icons instead of overlapping
  them.

## [1.0.1] - 2026-12-17

### 中文

- 修复文本输入框被内部文本组件拦截鼠标点击、无法获得焦点的问题；
  规则名称、条件阈值和设置页检查间隔输入框均受影响。
- 修复输入框获得焦点时按 Esc 会关闭整个规则窗口的问题；Esc 会先结束编辑，
  窗口保持打开。

### English

- Fixed text input fields being unable to receive pointer clicks/focus because the
  inner text graphic intercepted raycasts. This affected the rule name, condition
  threshold and settings check-interval fields.
- Fixed Esc closing the whole rule window while a text field had focus; Esc now
  ends the edit first and keeps the window open.

## [1.0.0] - 2026-12-17

### 中文

- 首个版本。
- 支持行星物流塔（PLS）和星际物流塔（ILS）的条件规则。
- 条件树支持任意多层 AND/OR 嵌套；叶子条件比较物流塔当前总库存。
- 支持本地/星际模式的 不修改 / 供应 / 需求 / 仓储 设置。
- 支持规则顺序、启用/禁用、条件/动作顺序、持续强制和失效保持。
- 原生风格四页签界面：规则、冲突检查、设置、运行状态与日志。
- 支持层级物流塔选择、当前物流塔填入和游戏原生物料选择器。
- 每个存档独立保存规则与站信息缓存 JSON。
- 冲突检查包含禁用规则，并支持实时标记当前生效规则。
- 中英文界面与文档。

### English

- Initial release.
- Conditional rules for Planetary Logistics Stations (PLS) and Interstellar
  Logistics Stations (ILS).
- Condition trees support arbitrary nested AND/OR groups; leaves compare the
  station's current total stored count.
- Local/remote modes: NoChange / Supply / Demand / Storage.
- Rule ordering, enable/disable, action ordering, continuous enforcement and
  keep-last behavior.
- Native-style four-tab UI: Rules, Conflicts, Settings, Status & Log.
- Hierarchical station picker, current-station fill and the game's native item
  picker.
- Per-save rules and station-cache JSON files.
- Conflict inspection includes disabled rules and live active markers.
- Chinese and English UI and documentation.
