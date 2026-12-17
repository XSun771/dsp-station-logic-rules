# Changelog / 更新日志

All notable changes to Station Logic Rules are documented here.
本文件记录 Station Logic Rules 的主要变更。

## [Unreleased]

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
