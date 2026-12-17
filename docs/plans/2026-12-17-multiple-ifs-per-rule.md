# 多 IF 规则模型改造方案

- 日期：2026-12-17
- 基线：`bae3236`（v1.0.2）
- 目标版本：v1.0.3
- 状态：**已确认**

## 1. 需求

把“一条规则只有一个 IF（一套条件和动作）”改成“一条规则可以包含多个 IF 块”。

每个 IF 块：

- 拥有自己的条件树；
- 拥有自己的动作列表；
- 拥有自己的启用状态；
- 在全局范围内通过“规则 ID + IF 稳定序号”唯一标识。

用户已确认的设计决定：

1. IF 使用**稳定序号**，可重排；删除后序号不复用，重排不改变序号；
2. 每个 IF 有独立的启用/禁用开关，并保留规则级总开关；
3. 某个 IF 目标未加载或目标失效时，**只暂停/跳过该 IF**，其他 IF 继续；
4. 规则编辑器使用**纵向 IF 区块**；
5. 不做旧版 v1.0.2 规则 JSON 兼容或迁移；旧规则文件直接删除，新版本重新编写规则；
6. 开发在 `develop` 进行，验证后新建 `release/v1.0.3`，保留旧 release 分支。

## 2. 影响面分析

当前每个 IF 只有一条的实现，存在于以下位置：

| 位置 | 当前假设 |
| --- | --- |
| `DataModel.Rule` | 直接持有 `Conditions` 和 `Actions` |
| `RuleValidator` | 校验整条规则的一套条件和动作 |
| `RulesStorage.Normalize` | 只归一化一个 `Conditions` 树 |
| `RuleEngine` | `RuleRuntimeState` 与 `Rule` 一一对应，按规则评估 |
| `RuleEngine` 预检查 | 任意目标未加载就暂停整个规则 |
| `ConflictAnalyzer` | 冲突写入者使用 `RuleId + actionIndex` |
| `LogThrottled` | 日志限频键只包含 `RuleId + actionIndex` |
| `RuleRuntimeState` | 每条规则只保存一个 Phase、ConditionTrue、SkippedActions |
| `UIManager.Rules` | 直接编辑 `rule.Conditions` / `rule.Actions` |
| `UIManager.Settings` | 状态页和冲突页按规则展示结果 |
| JSON | v1 文件没有 IF 数组 |

因此不仅是增加一个 `Ifs` 列表，还要把运行状态、冲突检查、日志、状态页、编辑器和校验都改为 IF 级。

## 3. 数据模型与 JSON

### 3.1 新模型

新增 IF 块概念，例如：

```csharp
public class RuleIf
{
    public int Sequence { get; set; }        // 稳定序号，从 1 开始
    public bool Enabled { get; set; } = true;
    public ConditionNode Conditions { get; set; }
    public List<RuleAction> Actions { get; set; }
}
```

规则保留：

```csharp
public class Rule
{
    public string Id { get; set; }
    public string Name { get; set; }
    public bool Enabled { get; set; }
    public List<RuleIf> Ifs { get; set; }
    public int NextIfSequence { get; set; } = 2; // 下一个可用序号，不复用
}
```

### 3.2 新 JSON 格式

`schemaVersion` 提升为 **2**：

```json
{
  "schemaVersion": 2,
  "rules": [
    {
      "id": "181bdb8c63984c989e564c018977563d",
      "name": "Example rule",
      "enabled": true,
      "nextIfSequence": 3,
      "ifs": [
        {
          "sequence": 1,
          "enabled": true,
          "conditions": {
            "kind": "group",
            "groupOp": "AND",
            "children": []
          },
          "actions": []
        },
        {
          "sequence": 2,
          "enabled": false,
          "conditions": {
            "kind": "group",
            "groupOp": "AND",
            "children": []
          },
          "actions": []
        }
      ]
    }
  ]
}
```

新格式只使用 `ifs` 数组，不读取旧字段 `conditions` / `actions`。

### 3.3 IF 全局身份

- 规则 ID 已有唯一性约束；
- IF 序号在单条规则内唯一；
- IF 全局唯一键为：`<ruleId>:<sequence>`；
- 界面展示：`IF #<sequence>`；
- 冲突、状态、日志都使用该身份，不再只使用规则 ID。

IF 重排只改变数组顺序，不改变 `sequence`；界面区块按数组顺序显示，标题显示稳定序号。

### 3.4 序号分配

- `NextIfSequence` 始终大于当前存在的最大 IF 序号；
- 新建 IF 使用 `NextIfSequence`，然后递增；
- 删除 IF 不回收序号；
- 加载/归一化时，如果 JSON 中缺少 `NextIfSequence`，设为最大序号 + 1；
- 手工 JSON 出现重复序号时，归一化阶段把它修复为新的未使用序号，并保留唯一性；
- 新建规则：一个 IF，`Sequence = 1`，`NextIfSequence = 2`。

## 4. 执行语义

### 4.1 顺序

- 规则仍按规则列表顺序执行；
- 一条规则内的 IF 按其数组顺序执行；
- 每个 IF 内的动作按动作列表顺序执行；
- 后执行的 IF/动作覆盖先执行的模式；
- 条件为 false 时跳过该 IF；
- 条件变为 false、IF 禁用、规则禁用或删除后，不恢复旧模式。

### 4.2 IF 级独立评估

对每条启用的规则，逐个处理启用的 IF：

1. 收集该 IF 条件与动作引用的目标物流塔；
2. 解析目标站；
3. 若该 IF 目标站所在星球未加载，仅该 IF 进入 Paused；
4. 若该 IF 目标失效/身份不一致，仅该 IF 进入 Invalid；
5. 评估该 IF 条件树；
6. 条件为 true 时执行该 IF 的动作；
7. 其它 IF 不受该 IF 的 Paused/Invalid 影响。

规则总开关关闭时，所有 IF 停用；规则启用但某个 IF 禁用时，该 IF 停用，其余 IF 继续。

### 4.3 组合键使用点

- 运行状态：必须按 IF 保存，而不是按规则保存；
- 冲突写入者：必须包含 RuleId、IF sequence、IF 启用状态、IF ConditionTrue；
- 日志限频键：必须包含 RuleId、IF sequence、动作序号；
- 状态页/日志显示：必须显示规则名 + IF 序号；
- 冲突页显示：必须显示规则名 + IF 序号 + 动作序号。

## 5. 校验规则

提议如下（如用户确认本方案，则按此实现）：

- 一条规则至少保留一个 IF；界面禁止删除最后一个 IF；
- 规则禁用时，允许不完整配置（保持 v1.0.2 的已禁用规则行为）；
- 规则启用时：
  - 每个 **启用** 的 IF 必须有完整条件树和至少一个完整动作；
  - 每个 **禁用** 的 IF 可以不完整；
  - 规则启用但所有 IF 都禁用是允许的，此时没有活动 IF；
- 条件树校验、动作目标/物品/模式校验沿用现有规则；
- 校验错误信息带上规则名和 IF 序号，便于定位。

## 6. UI 方案

规则编辑器：

- 顶部保留：规则名称、规则启用开关、规则顺序操作；
- 下方按执行顺序显示 IF 区块（纵向排列）；
- 每个 IF 区块包含：
  - 标题 `IF #<stable sequence>`；
  - IF 启用/禁用按钮；
  - 上移/下移按钮；
  - 删除 IF 按钮（至少保留一个 IF）；
  - 条件树：AND/OR、添加条件、添加条件组、删除；
  - 动作列表：添加动作、删除动作；
- 规则编辑器末尾提供“新建 IF”按钮；
  - 新 IF 默认 `Enabled = true`；
  - 包含一个空条件和一个空动作；
  - 分配下一个稳定序号；
- IF 标题显示稳定序号；区块的上下顺序表示执行顺序；
- 新增/删除/重排 IF 后按现有 dirty/save 流程生效；
- 界面支持中英文标签。

规则列表：

- 仍以规则为一行；
- 可以追加显示该规则的 IF 数量（例如 `2 IF`），作为可读性辅助。

状态与冲突页：

- 状态页按规则分组，显示每个 IF 的状态、最近检查、跳过动作；
- 冲突页的写入者标识使用“规则名 + IF #序号 + 动作 #序号”；
- 禁用规则/禁用 IF 标记保持可见；
- 实时“当前生效”标记按 IF 的 `ConditionTrue` 计算。

## 7. 旧规则文件处理

本项目不做旧格式兼容或迁移：

- 旧的 v1.0.2 规则文件不能由 v1.0.3 加载为可执行规则；
- 用户已确认直接删除现有旧规则文件；新版本安装后重新编写规则；
- 新版本读取到旧 schema 文件时，不转换，记录一条警告并按空规则处理；
- 新版本保存时只写 schemaVersion 2；不写旧的 `conditions` / `actions` 字段；
- 由于旧格式不可用，旧版本存档中的规则不会自动进入新版本；
- 新格式无法被 v1.0.2 及更旧插件可靠读取，不建议降级。

## 8. 版本、文档与分支

目标版本：**v1.0.3**。

更新：

- `src/Persistence.cs`：`ModInfo.VERSION`；
- `manifest.json`；
- `README.md`：版本、分支状态、相应中英文字段、JSON 示例（schemaVersion 2）、旧格式不兼容说明；
- `CONTRIBUTING.md`：当前分支状态和 release 分支说明；
- `CHANGELOG.md`：新增 `[1.0.3]`；
- 新增本方案文档。

验证通过后的分支：

| 分支 | 版本 |
| --- | --- |
| `main` | v1.0.3 |
| `develop` | v1.0.3 |
| `release/v1.0.3` | v1.0.3（验证后新建） |
| `release/v1.0.2` | v1.0.2，保留 |
| `release/v1.0.1` | v1.0.1，保留 |
| `release/v1.0.0` | v1.0.0，保留 |

不创建 git tag，不创建 GitHub Release。

## 9. 分阶段开发

### 阶段 1：核心模型、执行和状态基础

产出：

1. 引入 `RuleIf`，规则改为 `Ifs` 列表，不再兼容旧 JSON；
2. schemaVersion 2 保存，旧 schema 文件忽略并警告；
3. IF 校验器、稳定序号分配；
4. 执行引擎按 IF 独立评估、Paused/Invalid 隔离；
5. 冲突分析、日志限频、运行状态改用 RuleId + IF sequence；
6. 更新状态页和冲突页的数据来源；
7. 保持现有 UI 能编译（此阶段旧编辑器只覆盖第一个 IF，完整多 IF 编辑在阶段 2）；
8. 构建和核心验证，在 `develop` 上提交阶段 commit；
9. 向用户汇报并暂停。

### 阶段 2：多 IF 编辑器和展示完善

产出：

1. 纵向 IF 区块编辑器；
2. 新建 IF、IF 启用/禁用、删除 IF、上移/下移；
3. 每个 IF 独立的条件下树/动作编辑；
4. 稳定序号和重排规则；
5. 中英文界面；
6. 状态/冲突页按 IF 展示；
7. 构建，在 `develop` 上提交阶段 commit；
8. 向用户汇报并暂停。

### 阶段 3：游戏内验证、版本文档和分支同步

产出：

1. 安装 v1.0.3（旧规则文件已由用户确认删除）；
2. 验证多个 IF、IF 级启用、稳定序号、重排/删除、条件/动作、冲突、状态和日志；
3. 验证新格式保存和重新加载；
4. 版本 1.0.3 文档和分支同步：
   - 创建 `release/v1.0.3`；
   - `main` 快进到同一提交；
   - 推送 `main`、`develop`、`release/v1.0.3`；
   - 保留所有旧 release 分支；
5. 生成 v1.0.3 安装包/源码包；
6. 向用户提交最终验证结果和分支状态。

每个阶段结束后都暂停等待用户确认；阶段 1/2 不推送远端。

## 10. 测试清单

数据格式：

- 新的 schemaVersion 2 规则文件能正常保存和读取；
- 旧 schema 文件不迁移，记录警告并按空规则处理；
- 旧规则文件由用户删除；
- 保存时只写 `ifs` / `nextIfSequence`，不写旧 `conditions` / `actions`；
- 新文件重新加载后规则、IF、序号、启用状态都保持；
- 复制新格式规则后加载正常。

IF 身份：

- 新建 IF 使用下一个稳定序号；
- 删除 IF 后新 IF 不复用旧序号；
- 重排 IF 后序号不变，执行顺序按界面顺序变化；
- 规则 ID + IF 序号全局唯一。

执行与状态：

- 同一规则内多个 IF 独立评估；
- 后执行的 IF/动作覆盖先执行的；
- IF 级禁用不影响其他 IF；
- 某个 IF 目标未加载只暂停该 IF；
- 某个 IF 目标失效只标记该 IF Invalid；
- 规则总开关关闭后所有 IF 停用；
- 状态页、冲突页、日志都显示 IF 序号；
- 日志限频不会把不同 IF 合并。

UI：

- 添加/删除/重排 IF；
- IF 级启用开关；
- 每个 IF 内条件树和动作编辑；
- 中文/English 标签；
- 保存校验；
- 最后一个 IF 不可删除；
- 滚动条和布局正常。

兼容/回归：

- 新格式下的单 IF 规则行为不变；
- 规则保存、复制、重新加载正常；
- 检查 BepInEx 无异常；
- 测试时不留下测试规则。

## 11. 风险

- 数据模型改变较大，必须确保新格式保存/读取稳定；
- 运行状态从规则级改为 IF 级，冲突/状态/日志容易漏改；
- 稳定序号、重排和删除语义必须一致，否则“全局唯一身份”可能失效；
- UI 多 IF 后编辑器变长，需要确认滚动与布局；
- 新 schema 无法被旧插件可靠读取；
- 阶段 1 的中间 UI 只覆盖第一个 IF，不能作为最终版本使用；最终验证必须在阶段 2 完成后进行。

## 12. 已确认的实现默认值

1. IF 全局键格式使用 `<ruleId>:<sequence>`；
2. 界面标题显示稳定序号 `IF #<sequence>`，上下位置表示执行顺序；
3. 规则至少保留一个 IF，界面禁止删除最后一个 IF；
4. 新 IF 默认启用，包含一个空条件和一个空动作；
5. 规则启用但所有 IF 禁用时允许保存，运行时没有活动 IF；
6. 规则启用时校验所有启用的 IF；禁用的 IF 可不完整；
7. 禁用的规则跳过 IF 校验；
8. 阶段 1 旧 UI 只兼容第一个 IF，阶段 2 提供完整多 IF 编辑。

## 13. 追加需求（2026-12-17）

- 规则编辑区、规则列表、冲突/状态/设置页以及物流塔选择器增加可见的纵向滚动条；
- 打开模组窗口时屏蔽鼠标滚轮引起的游戏视角缩放，关闭窗口后恢复；
- 保存校验失败时，规则页显示具体错误信息（包含 IF 序号），而不是被“有未保存的修改”覆盖；
- 这些改动纳入 v1.0.3，不改变版本目标。
