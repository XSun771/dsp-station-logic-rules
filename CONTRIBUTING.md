# 协作与分支说明 / Contributing and Branch Workflow

本文件说明 `dsp-station-logic-rules` 的分支用途、开发流程和合并规则。
This file explains the branch model, development flow, and merge rules for
`dsp-station-logic-rules`.

仓库地址 / Repository: <https://github.com/XSun771/dsp-station-logic-rules>

---

## 中文

### 当前分支状态

创建分支时的基线是 **v0.1.0**。按照项目决定，目前三个长期分支都从同一个
v0.1.0 基线开始：

| 分支 | 当前用途 |
| --- | --- |
| `main` | 稳定分支，也是 GitHub 默认分支；保存已通过验证的代码和文档 |
| `developer` | 集成分支；后续功能开发、重构和集成测试在这里汇合 |
| `release/v1.0.0` | 为将来的 v1.0.0 预留的发布稳定分支；当前保存 v0.1.0 代码基线 |

> 当前没有创建 GitHub Release 或 tag；`release/v1.0.0` 目前只是准备好并包含
> 代码内容。真正开始 v1.0.0 发布工作时，再在该分支更新版本号、CHANGELOG、
> 文档和发布验证。

### 各分支怎么用

#### `main`：稳定分支

- 始终保持可安装、可构建、经过验证的版本；
- 默认分支；
- 不接受日常功能开发或重构的直接提交；
- 只通过 `release/vX.Y.Z`、`hotfix/*` 或经过审查的修正合并更新；
- 合并到 `main` 的代码应已通过构建和至少一次游戏内验证（涉及界面/运行时变更时）。

#### `developer`：集成分支

- 作为下一个版本的开发集成分支；
- 所有功能开发从它切出 `feature/*` 分支，开发完成后通过 Pull Request 合并回来；
- 允许不断合并较小的功能提交；
- 合并前至少确保仓库可以构建；涉及游戏行为时再验证；
- 当准备开始某个正式版本发布时，从最新的 `developer` 切出
  `release/vX.Y.Z`。

#### `release/v1.0.0`：发布稳定分支

- 从最新 `developer` 切出，用于 v1.0.0 的发布稳定工作；
- 只接受发布阻塞修复、文档修正和版本号/CHANGELOG 更新；
- 不加入新的功能需求；需要新功能的改动应回到 `developer`；
- 发布验证完成后，合并到 `main`，再合并回 `developer`，避免后续版本丢失
  发布分支上的修复；
- 发布分支本身可以保留用于追溯，也可以在正式发布后归档。

#### 临时分支

| 分支模式 | 从哪里切出 | 合并到哪里 | 用途 |
| --- | --- | --- | --- |
| `feature/<topic>` | `developer` | `developer` | 新功能、界面改动、重构 |
| `fix/<topic>` | `developer` 或对应 `release/vX.Y.Z` | 同源分支 | 非紧急修复 |
| `hotfix/<version>` | `main` | `main` 和 `developer` | 已发布版本的紧急修复 |
| `docs/<topic>` | 目标分支 | 目标分支 | 文档整理 |

### 日常工作流

以新功能为例：

```powershell
git switch developer
git pull --ff-only origin developer
git switch -c feature/my-new-rule-option

# 编辑 src/ 下的代码、文档
# 构建并测试
.\build.ps1 -GameDir "<游戏目录>" -Csc "<Csc.exe路径>"

git add .
git commit -m "feat: add my new rule option"
git push -u origin feature/my-new-rule-option
```

然后在 GitHub 上向 `developer` 提交 Pull Request。

### 发布工作流（未来版本）

1. 从最新的 `developer` 创建发布分支，例如 `release/v1.0.0`。
2. 在该分支更新版本号（`src/ModConfig.cs` 的 `ModInfo.VERSION`、
   `manifest.json`、`README.md`）、更新 `CHANGELOG.md`。
3. 只做发布阻塞修复；每个修复都合并回 `developer`，避免遗漏。
4. 完成构建和验证后，将发布分支合并到 `main`。
5. 在 `main` 上创建版本 tag（例如 `v1.0.0`），再合并回 `developer`。
6. 发布产物由维护者根据 `main` 上构建；本仓库不要求提交 DLL/zip。

```powershell
git switch developer
git pull --ff-only origin developer
git switch -c release/v1.0.0
# 版本号、CHANGELOG、文档
git commit -m "chore(release): prepare v1.0.0"
git push -u origin release/v1.0.0

# 验证后（由有权限的维护者操作）
git switch main
git pull --ff-only origin main
git merge --no-ff release/v1.0.0
git tag -a v1.0.0 -m "Station Logic Rules v1.0.0"
git push origin main --tags

git switch developer
git merge --no-ff release/v1.0.0
git push origin developer
```

### 提交与 PR 约定

- 推荐使用 Conventional Commits：
  `feat:`、`fix:`、`docs:`、`refactor:`、`test:`、`chore:`、`release:`；
- 一个提交解决一个明确问题；不要混入无关格式化改动；
- Pull Request 请填写：做什么、为什么、如何测试、影响的游戏版本；
- 修改规则语义、配置格式、存档兼容性或界面交互时，同步更新中英文 README；
- 不提交 `bin/`、`obj/`、`release/`、本地 `tools/`、日志、截图或其它构建产物；
- 不提交个人路径、私钥、令牌、存档数据或用户存档中的物流塔信息；
- 发布前至少执行一次干净构建；涉及运行时的改动请启动游戏验证关键路径；
- 如果当前版本尚未准备发布，请不要修改 `main` 上的版本号；把版本相关改动放在
  `release/*` 分支。

### 分支保护建议

建议在 GitHub 仓库设置中对 `main` 启用保护：

- 禁止强制推送和直接删除；
- 要求 Pull Request 合并；
- 要求构建/检查通过；
- 可要求至少一名维护者审查。

---

## English

### Current branch state

The baseline when the branches were created is **v0.1.0**. Per project decision,
all three long-lived branches currently start from that same v0.1.0 baseline:

| Branch | Purpose |
| --- | --- |
| `main` | Stable branch and GitHub default; contains validated code and docs |
| `developer` | Integration branch where feature work and refactors merge |
| `release/v1.0.0` | Stabilization branch reserved for the future v1.0.0 release; currently holds the v0.1.0 code baseline |

> No GitHub Release or tag has been created yet. `release/v1.0.0` is prepared
> and contains the code. Version bump, CHANGELOG, documentation and release
> validation will happen on that branch when v1.0.0 work begins.

### How to use each branch

#### `main`: stable branch

- Always stays installable, buildable and validated;
- GitHub default branch;
- No day-to-day feature work or refactors directly on it;
- Updated only by merging `release/vX.Y.Z`, `hotfix/*`, or reviewed fixes;
- Runtime/UI changes merged here should have been built and verified in-game at
  least once.

#### `developer`: integration branch

- Integration target for the next version;
- Create `feature/*` branches from it and merge them back via Pull Request;
- Small feature commits may land frequently;
- It should remain buildable; verify gameplay behavior when relevant;
- When starting a version release, cut `release/vX.Y.Z` from current `developer`.

#### `release/v1.0.0`: release stabilization branch

- Cut from the latest `developer` for v1.0.0 stabilization;
- Accepts release-blocking fixes, documentation fixes and version/CHANGELOG
  updates only;
- No new feature work; new features go back to `developer`;
- After verification, merge into `main`, then back into `developer` so fixes are
  not lost to future versions;
- The branch may be retained for history or archived after the release.

#### Temporary branch names

| Pattern | Cut from | Merge into | Purpose |
| --- | --- | --- | --- |
| `feature/<topic>` | `developer` | `developer` | Features, UI changes, refactors |
| `fix/<topic>` | `developer` or matching `release/vX.Y.Z` | Same branch series | Non-urgent fixes |
| `hotfix/<version>` | `main` | `main` and `developer` | Urgent fixes to a released version |
| `docs/<topic>` | Target branch | Target branch | Documentation work |

### Daily workflow

Example feature workflow:

```powershell
git switch developer
git pull --ff-only origin developer
git switch -c feature/my-new-rule-option

# edit code/docs under src/
# build and test
.\build.ps1 -GameDir "<game folder>" -Csc "<path to csc.exe>"

git add .
git commit -m "feat: add my new rule option"
git push -u origin feature/my-new-rule-option
```

Then open a Pull Request into `developer` on GitHub.

### Release workflow (future version)

1. Create a release branch from the latest `developer`, e.g. `release/v1.0.0`.
2. Bump the version in `src/ModConfig.cs` (`ModInfo.VERSION`), `manifest.json` and
   `README.md`; update `CHANGELOG.md`.
3. Only release-blocking fixes; merge each fix back into `developer`.
4. Build and validate, then merge the release branch into `main`.
5. Tag `v1.0.0` on `main`, then merge `main`/`release` back into `developer`.
6. Release artifacts are built by the maintainer from `main`; this repository does
   not require committed DLLs/zips.

```powershell
git switch developer
git pull --ff-only origin developer
git switch -c release/v1.0.0
# version, CHANGELOG and docs
git commit -m "chore(release): prepare v1.0.0"
git push -u origin release/v1.0.0

# after validation (maintainer with permissions)
git switch main
git pull --ff-only origin main
git merge --no-ff release/v1.0.0
git tag -a v1.0.0 -m "Station Logic Rules v1.0.0"
git push origin main --tags

git switch developer
git merge --no-ff release/v1.0.0
git push origin developer
```

### Commit and PR conventions

- Prefer Conventional Commits: `feat:`, `fix:`, `docs:`, `refactor:`, `test:`,
  `chore:`, `release:`;
- One commit per coherent change; avoid unrelated formatting churn;
- PR descriptions should cover what/why/how tested and affected game version;
- Update both Chinese and English README when changing rule semantics, config
  format, save compatibility or UI behavior;
- Do not commit `bin/`, `obj/`, `release/`, local `tools/`, logs, screenshots or
  other build artifacts;
- Do not commit personal paths, private keys, tokens, save data or station data
  from user saves;
- Run a clean build before release; for runtime changes, verify key paths in-game;
- Do not change the version on `main` before a release; keep version work on
  `release/*` branches.

### Recommended branch protection

For `main`, enable protection in GitHub repository settings:

- Block force pushes and deletion;
- Require Pull Requests;
- Require build/checks to pass;
- Optionally require at least one maintainer review.
