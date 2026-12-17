# Station Logic Rules / 物流塔条件规则

Version **1.0.2** · GUID `top.valiantxaiver.stationlogicrules`

Repository: <https://github.com/XSun771/dsp-station-logic-rules>

Branch guide / 分支协作说明: [CONTRIBUTING.md](CONTRIBUTING.md)

Current long-lived branches / 当前长期分支:

- `main` — stable and release-ready / 稳定分支（默认）
- `develop` — integration branch for ongoing work / 集成分支
- `release/v1.0.2` — release stabilization branch for v1.0.2 / v1.0.2 发布稳定分支
- `release/v1.0.1` — preserved v1.0.1 release branch / 保留的 v1.0.1 发布分支
- `release/v1.0.0` — preserved v1.0.0 release branch / 保留的 v1.0.0 发布分支

`main`, `develop` and `release/v1.0.2` carry v1.0.2; `release/v1.0.1` is kept at
v1.0.1 and `release/v1.0.0` is kept at v1.0.0. No tag or GitHub Release has been
created yet. See `CONTRIBUTING.md` for the full branch workflow.

`main`、`develop` 和 `release/v1.0.2` 当前为 v1.0.2；`release/v1.0.1` 保留
v1.0.1，`release/v1.0.0` 保留 v1.0.0 基线。尚未创建 tag 或 GitHub Release。
完整协作流程见 `CONTRIBUTING.md`。

A BepInEx 5 mod for Dyson Sphere Program that lets you write conditional rules for
Planetary Logistics Stations (PLS) and Interstellar Logistics Stations (ILS).
When the conditions of a rule are true, the mod sets the selected item's local
and/or remote logistics mode (Supply / Demand / Storage).

Tested on Dyson Sphere Program **0.10.35.29659** with **BepInEx 5.4.23.3**.
Designed for single-player; Nebula multiplayer is not specifically supported.

---

## 中文说明

### 安装

1. 安装 **BepInEx 5**（本模组在 BepInEx 5.4.23.3 上验证）。
2. 将 `StationLogicRules.dll` 复制到：

   ```
   BepInEx\plugins\StationLogicRules\StationLogicRules.dll
   ```

3. 启动游戏。没有其它 MOD 依赖；不需要 CommonAPI 或 LDBTool。

模组使用游戏自带的 `Newtonsoft.Json` 读写规则，不需要额外安装 JSON 库。

### 打开界面

- 默认快捷键：**Ctrl + Shift + R**。
- 快捷键可以在 `BepInEx\config\top.valiantxaiver.stationlogicrules.cfg` 的
  `[General] Hotkey` 修改，也可以在界面的「设置」页点击按钮后重新按键设置。
- 打开行星/星际物流塔窗口时，窗口标题栏会出现 **「规则」** 按钮；点击它会打开
  规则界面，并自动新建一条条件/动作都已填入该物流塔的草稿规则。
- 界面有四个页签：**规则 / 冲突检查 / 设置 / 运行状态与日志**。
- 关闭窗口可用右上角 ×，也可以再次按快捷键或按 Esc（焦点在输入框时不会触发）。

### 规则

每条规则包含名称、启用状态、顺序、条件树和动作列表。

条件树：

- 支持任意多层嵌套的 **AND / OR** 分组；
- 不提供 NOT；
- 每个叶子条件为：`物流塔 + 物料 + 比较符 + 固定整数阈值`；
- 比较符：`>`、`>=`、`<`、`<=`、`==`、`!=`；
- 数量读取该物流塔物料槽位的**当前总库存**，不是“在途数量”；
- 物料槽位不存在时，该叶子条件为 **false**。

动作：

- 目标为 `物流塔 + 物料`；
- 本地字段和星际字段分别设置；
- 可选值：**不修改 / 供应 / 需求 / 仓储**；
- 行星物流塔（PLS）只处理本地字段，星际字段显示为“—”且不会修改；
- **仓储就是游戏内部的 `ELogisticStorage.None`**。游戏没有独立的“不设置”状态，
  所以没有单独的“不设置”选项；
- 动作阶段物料槽位不存在时会跳过该动作，并在规则状态/日志中提示，不会自动给
  物流塔增加物料槽位。

### 执行语义

- 规则只在界面上点击 **保存并应用** 后生效；未保存的编辑不会执行。
- 条件为 true 时，按当前检查周期持续强制写入指定模式；
- 条件为 false 后，保持最后一次写入的模式，不自动恢复；
- 禁用或删除规则后，也保持最后写入的模式；
- 多条规则按列表顺序执行，后面的规则覆盖前面的规则；一条规则内的多个动作按列表
  顺序执行；
- 默认检查间隔 0.5 秒，可在设置中调整为 0.1–5 秒；
- 只有存档已加载且游戏未暂停时才评估；暂停时会停止评估，恢复后继续；
- 规则没有权限或距离限制，它只调用游戏自身的物流塔设置接口
  `PlanetTransport.SetStationStorage`；
- 不会修改存档格式，也不会直接写存档文件。

### 目标范围与站信息

- 只处理行星物流塔（PLS）和星际物流塔（ILS），不处理储液站、轨道采集器、
  物流背包等其它站点。
- 目标星球范围是已访问过/生成过工厂的星球。模组会缓存曾见过的物流塔信息：
  - 行星物流塔的数据只在星球加载时存在；第一次见过后会缓存，之后即使星球
    未加载也可以在列表中选中；
  - 星际物流塔会从全局站池中缓存；
  - 只要规则引用的**任一物流塔所在星球当前未加载**，整条规则暂停；星际物流塔
    也同样按未加载暂停；
  - 星球加载后规则自动恢复评估；
  - 规则用稳定 ID 定位物流塔。**改名不会使规则失效**，界面显示和日志会使用缓存
    中刷新的名称；站被拆毁或重建、ID/实体身份不匹配时，规则标记为无效。
- 目标星球或站信息缓存缺失时，规则可能无效或暂停；运行状态页会显示原因。
- 「设置」页可以查看缓存数量、刷新缓存或清空缓存。清空缓存只会删除缓存文件，
  不会删除规则；未加载星球上的目标要重新访问/加载后才能继续解析。

### 存档与 JSON

每个存档独立保存，位于：

```
BepInEx\config\top.valiantxaiver.stationlogicrules\saves\<存档名>.rules.json
BepInEx\config\top.valiantxaiver.stationlogicrules\saves\<存档名>.stations.json
```

- 规则和站信息缓存分成两个 JSON 文件；`stations.json` 由模组管理，`rules.json`
  可以手工编辑。
- 存档名使用游戏内的名称；如果你在游戏内给存档改名，模组不会自动把旧的规则文件
  关联到新名字。设置页的「复制规则到当前存档」可以从其他存档复制规则；只复制
  `rules.json`，不复制站缓存。
- 手动编辑 JSON 后，重新载入存档，或在规则页点击「重新加载」读取（会丢弃未保存
  的界面修改）。
- 规则文件示例（站字段的实际值请从 `stations.json` 复制；`starName` 等名称字段
  仅作显示，ID 才是绑定依据）：

```json
{
  "schemaVersion": 1,
  "rules": [
    {
      "name": "Example rule",
      "enabled": true,
      "conditions": {
        "kind": "group",
        "groupOp": "AND",
        "children": [
          {
            "kind": "condition",
            "station": {
              "planetId": 100,
              "isStellar": false,
              "localId": 1,
              "globalId": 0,
              "entityId": 1,
              "name": ""
            },
            "itemId": 1001,
            "comparator": ">=",
            "threshold": 1000
          },
          {
            "kind": "group",
            "groupOp": "OR",
            "children": [
              {
                "kind": "condition",
                "station": {
                  "planetId": 100,
                  "isStellar": false,
                  "localId": 1,
                  "globalId": 0,
                  "entityId": 1,
                  "name": ""
                },
                "itemId": 1002,
                "comparator": "<",
                "threshold": 10
              }
            ]
          }
        ]
      },
      "actions": [
        {
          "station": {
            "planetId": 100,
            "isStellar": false,
            "localId": 1,
            "globalId": 0,
            "entityId": 1,
            "name": ""
          },
          "itemId": 1001,
          "localMode": "Supply",
          "remoteMode": "NoChange"
        }
      ]
    }
  ]
}
```

- `kind` 为 `group` 或 `condition`；组的 `groupOp` 为 `AND`/`OR`；条件使用
  `comparator`/`threshold`。
- 动作模式字符串：`NoChange`（不修改）、`Supply`（供应）、`Demand`（需求）、
  `Storage`（仓储，对应 `ELogisticStorage.None`）。
- 规则缺少 `id` 时会自动生成。保存时会校验所有**启用**规则：至少一个完整条件、
  至少一个完整动作；禁用规则可以暂时不完整，但启用前需要补全。

### 冲突检查

- 静态列表按 `物流塔 + 物料 + 本地/星际字段` 分组；
- 列出所有已保存规则（包括禁用规则，禁用项会标记）；
- 同一目标有多个写入者时：模式相同标为 **重复**，模式不同标为 **冲突**；
- 启用且条件当前为真的规则会标记 **当前生效**；
- 实时标记只在冲突检查页打开时计算；
- 模组**不会自动解决冲突、禁用规则或覆盖排序**，只显示供你手动检查。

### 限制

- 仅单人游戏设计；不保证 Nebula 多人同步。
- 仅 PLS/ILS；不处理储液站、轨道采集器、物流背包等。
- 条件没有 NOT，不支持任意布尔表达式解析器；阈值为固定整数。
- 条件读取的是物流塔当前库存总数；不提供“在途数量”或速率条件。
- 动作不会自动添加缺失的物料槽位，也不会把物料从槽位移除；这些情况会跳过并提示。
- 未加载星球上的星际物流塔虽然能从全局站池读到，但按本模组语义仍会暂停规则。
- 站缓存只保存模组曾经见过的站；从未加载过的行星物流塔不会凭空出现在列表中。

### 设置与日志

- 快捷键、语言（自动/中文/English）、检查间隔保存在 BepInEx 配置文件中；
- 规则页的「保存并应用」是唯一让界面修改生效的操作；
- 运行状态页显示每条规则的状态、上次检查时间、跳过的动作以及最近日志；
- 规则模式发生变化时会写入日志（带限频）；缺物料、无效目标等警告也会记录；
- 日志同时写入 BepInEx 日志。

### 项目结构与分支协作

仓库结构：

```
src/                  C# 源码（含 UI 子目录）
build.ps1             本地构建脚本
manifest.json         BepInEx/Thunderstore 元数据
icon.png              模组图标
README.md             本说明
CONTRIBUTING.md       分支模型与协作流程
CHANGELOG.md          版本记录
LICENSE               MIT 许可证
```

分支用途摘要：

- `main`：稳定分支和 GitHub 默认分支；保存经过验证的版本。日常功能不要直接提交到这里。
- `develop`：集成分支；新功能可从它切出 `feature/*`，开发完成后通过 Pull Request 合并回来；小型修复和文档也可以直接合并到 `develop`。
- `release/v1.0.2`：v1.0.2 的发布稳定分支；只接收发布阻塞修复、文档和版本相关改动，验证后合并到 `main` 并回并 `develop`。
- `release/v1.0.1`：保留的 v1.0.1 发布分支，内容停留在 v1.0.1。
- `release/v1.0.0`：保留的 v1.0.0 发布分支，内容停留在 v1.0.0。

`main`、`develop` 和 `release/v1.0.2` 当前为 v1.0.2；`release/v1.0.1` 保留
v1.0.1，`release/v1.0.0` 保留 v1.0.0。尚未创建 tag 或 GitHub Release。完整的命令示例、发布步骤、提交约定和 PR 要求见 [CONTRIBUTING.md](CONTRIBUTING.md)。

### 构建

仓库根目录包含 `build.ps1`，源码位于 `src/`。需要：

- .NET Framework 4.8 引用程序集；
- 一个支持 C# 9 的 Roslyn `csc.exe`（例如 `Microsoft.Net.Compilers.Toolset`）；
- 游戏目录和已安装的 BepInEx 5。

`-GameDir` 必填（或设置环境变量 `DSP_GAME_DIR`）；`-Csc` 未传时会先读取 `CSC_EXE`，再尝试 PATH 中的 `csc.exe`。

```powershell
.\build.ps1 -GameDir "C:\Games\Dyson Sphere Program" -Csc "C:\path\to\csc.exe"
```

输出位于 `bin\StationLogicRules.dll`（`bin/` 已在 `.gitignore` 中忽略，不提交构建产物）。

---

## English

### Installation

1. Install **BepInEx 5** (tested with 5.4.23.3).
2. Copy `StationLogicRules.dll` to:

   ```
   BepInEx\plugins\StationLogicRules\StationLogicRules.dll
   ```

3. Start the game. There are no other mod dependencies; CommonAPI and LDBTool are
   not required.

The mod uses the game's bundled `Newtonsoft.Json`; no extra JSON library is
needed.

### Opening the UI

- Default hotkey: **Ctrl + Shift + R**.
- The hotkey can be edited in `BepInEx\config\top.valiantxaiver.stationlogicrules.cfg`
  (`[General] Hotkey`), or captured from the Settings tab.
- When a PLS/ILS window is open, a **Rules** button appears in its title bar. It
  opens the rule UI and creates a draft rule with that station already filled in.
- The window has four tabs: **Rules / Conflicts / Settings / Status & Log**.
- Close it with the ×, the hotkey again, or Esc (Esc is ignored while an input
  field has focus).

### Rules

A rule contains a name, enabled flag, order, a condition tree and an action list.

Condition tree:

- Arbitrarily nested **AND / OR** groups;
- No NOT operator;
- Each leaf is `station + item + comparator + fixed integer threshold`;
- Comparators: `>`, `>=`, `<`, `<=`, `==`, `!=`;
- The count is the station slot's **current total stored count**, not items in
  transit;
- If the item slot does not exist, the leaf condition is **false**.

Actions:

- Target is `station + item`;
- Local and remote fields are set independently;
- Values: **NoChange / Supply / Demand / Storage**;
- PLS only has local handling; its remote field is shown as “—” and is not
  modified;
- **Storage is the game's `ELogisticStorage.None`**. There is no separate “unset”
  state in the game and therefore no separate “unset” option;
- If the item slot does not exist when applying an action, the action is skipped
  and reported in the rule status/log. The mod never adds a missing item slot.

### Execution semantics

- Only rules saved with **Save & Apply** run; unsaved edits never execute.
- While conditions are true, modes are enforced on every evaluation interval.
- When conditions become false, the last written modes are kept; there is no
  automatic restore.
- Disabling or deleting a rule also leaves the last written modes unchanged.
- Rules execute in list order; later rules override earlier rules. Actions inside
  a rule execute in list order.
- The evaluation interval defaults to 0.5 seconds and is configurable from
  0.1–5 seconds.
- Evaluation runs only when a save is loaded and the game is not paused. While
  paused, evaluation pauses too.
- There is no distance/permission restriction; the mod calls the game's own
  `PlanetTransport.SetStationStorage` API.
- The save format is not modified.

### Scope and station cache

- Only PLS/ILS are supported; storage tanks, orbital collectors, logistics
  backpacks, etc. are not.
- The target planet range is planets that have been visited or have had a factory
  generated. The mod caches stations it has seen:
  - A PLS exists only while its planet is loaded. After it has been seen once, it
    remains selectable while unloaded.
  - ILS stations are also cached from the global station pool.
  - If **any target station's planet is not loaded**, the entire rule pauses,
    including ILS targets.
  - The rule resumes when the planet is loaded.
  - Rules bind stations by stable IDs. **Renaming a station does not break a
    rule**; displayed/logged names use the refreshed cache. A station that was
    dismantled/rebuilt or whose identity no longer matches is marked invalid.
- Missing targets/cache entries can make a rule invalid or paused; the Status tab
  explains the state.
- The Settings tab shows the cache count and offers Refresh/Clear. Clearing the
  cache does not delete rules; targets on unloaded planets need to be visited
  again before they can be resolved.

### Save files and JSON

Per-save data is stored under:

```
BepInEx\config\top.valiantxaiver.stationlogicrules\saves\<save name>.rules.json
BepInEx\config\top.valiantxaiver.stationlogicrules\saves\<save name>.stations.json
```

- Rules and station cache are separate JSON files. `stations.json` is maintained by
  the mod; `rules.json` can be edited by hand.
- The filename uses the in-game save name. If you rename a save in-game, the mod
  does not automatically follow the old rule file. Use Settings → Copy rules to
  current save to copy rules from another save; only `rules.json` is copied, not
  the station cache.
- After editing JSON by hand, reload the save or click Reload in the Rules tab
  (this discards unsaved UI edits).
- Example rule file (copy real station objects from `stations.json`; name fields
  are display-only, IDs are authoritative):

```json
{
  "schemaVersion": 1,
  "rules": [
    {
      "name": "Example rule",
      "enabled": true,
      "conditions": {
        "kind": "group",
        "groupOp": "AND",
        "children": [
          {
            "kind": "condition",
            "station": {
              "planetId": 100,
              "isStellar": false,
              "localId": 1,
              "globalId": 0,
              "entityId": 1,
              "name": ""
            },
            "itemId": 1001,
            "comparator": ">=",
            "threshold": 1000
          },
          {
            "kind": "group",
            "groupOp": "OR",
            "children": [
              {
                "kind": "condition",
                "station": {
                  "planetId": 100,
                  "isStellar": false,
                  "localId": 1,
                  "globalId": 0,
                  "entityId": 1,
                  "name": ""
                },
                "itemId": 1002,
                "comparator": "<",
                "threshold": 10
              }
            ]
          }
        ]
      },
      "actions": [
        {
          "station": {
            "planetId": 100,
            "isStellar": false,
            "localId": 1,
            "globalId": 0,
            "entityId": 1,
            "name": ""
          },
          "itemId": 1001,
          "localMode": "Supply",
          "remoteMode": "NoChange"
        }
      ]
    }
  ]
}
```

- `kind` is `group` or `condition`; groups use `groupOp` `AND`/`OR`; conditions
  use `comparator`/`threshold`.
- Action mode strings: `NoChange`, `Supply`, `Demand`, `Storage` (Storage maps to
  `ELogisticStorage.None`).
- Missing rule IDs are generated automatically. On save, every **enabled** rule is
  validated: at least one complete condition and at least one complete action.
  Disabled rules may be temporarily incomplete, but must be completed before they
  can be enabled and saved.

### Conflicts

- Static groups are keyed by `station + item + local/remote field`;
- All saved rules are listed, including disabled rules (marked as disabled);
- Multiple writers to the same target are **duplicate** when their modes match and
  **conflict** when their modes differ;
- Enabled rules whose conditions are currently true are marked **active now**;
- Live markers are computed only while the Conflicts tab is open;
- The mod **never auto-resolves conflicts, disables rules, or rewrites rule order**.
  It only displays them for manual inspection.

### Limitations

- Designed for single-player; Nebula multiplayer synchronization is not guaranteed.
- Only PLS/ILS; no storage tanks, orbital collectors, logistics backpacks, etc.
- No NOT and no arbitrary boolean expression parser; thresholds are fixed integers.
- The condition reads the station's current total stored count; no in-transit count
  or rate condition.
- Actions do not add missing item slots and do not remove item slots; those cases
  are skipped and reported.
- ILS targets on unloaded planets pause even though their data is available in the
  global pool, matching the requested “target planet not loaded” rule.
- The station cache only contains stations the mod has seen; an unvisited planet's
  PLS does not appear out of nowhere.

### Settings and logs

- Hotkey, language (Auto / 中文 / English), and check interval are stored in the
  BepInEx config file.
- Save & Apply in the Rules tab is the only action that makes unsaved UI edits
  active.
- The Status & Log tab shows each rule's phase, last check, skipped actions and
  recent log entries.
- Mode changes are logged (rate-limited); warnings such as missing item slots and
  invalid targets are also logged.
- Logs are also written to the BepInEx log.

### Repository layout and branch collaboration

Repository layout:

```
src/                  C# source (UI code in src/UI)
build.ps1             local build script
manifest.json         BepInEx/Thunderstore metadata
icon.png              mod icon
README.md             this document
CONTRIBUTING.md       branch model and collaboration process
CHANGELOG.md          version history
LICENSE               MIT license
```

Branch summary:

- `main`: stable branch and GitHub default; holds validated versions. Avoid direct day-to-day feature commits.
- `develop`: integration branch; new features may use `feature/*` branches and merge back through a Pull Request; small fixes and documentation can go directly into `develop`.
- `release/v1.0.2`: release stabilization branch for v1.0.2; accepts release-blocking fixes, documentation and version work, then merges into `main` and back into `develop`.
- `release/v1.0.1`: preserved v1.0.1 release branch, kept at v1.0.1.
- `release/v1.0.0`: preserved v1.0.0 release branch, kept at v1.0.0.

`main`, `develop` and `release/v1.0.2` currently carry v1.0.2; `release/v1.0.1` is
kept at v1.0.1 and `release/v1.0.0` is kept at v1.0.0. No tag or GitHub Release
has been created yet. See [CONTRIBUTING.md](CONTRIBUTING.md) for command examples,
release steps, commit conventions and PR requirements.

### Building

The repository root contains `build.ps1`; source files live under `src/`.
Requirements:

- .NET Framework 4.8 reference assemblies;
- a C# 9 capable Roslyn `csc.exe` (for example from
  `Microsoft.Net.Compilers.Toolset`);
- a Dyson Sphere Program installation with BepInEx 5.

`-GameDir` is required (or set the `DSP_GAME_DIR` environment variable). If
`-Csc` is omitted, the script reads `CSC_EXE` and then tries `csc.exe` on PATH.

```powershell
.\build.ps1 -GameDir "C:\Games\Dyson Sphere Program" -Csc "C:\path\to\csc.exe"
```

The output is `bin\StationLogicRules.dll` (`bin/` is ignored by `.gitignore`;
build artifacts should not be committed).
