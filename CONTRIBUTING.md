# 协作与分支说明 / Contributing and Branch Workflow

本文件说明 `dsp-station-logic-rules` 的分支用途、开发流程和合并规则。
This file explains the branch model, development flow, and merge rules for
`dsp-station-logic-rules`.

仓库地址 / Repository: <https://github.com/XSun771/dsp-station-logic-rules>

---

## 中文

### 当前分支状态

当前开发目标为 **v1.0.4**；`main`、`develop`、`release/v1.0.4` 为 v1.0.4，
`release/v1.0.3`、`release/v1.0.2`、`release/v1.0.1`、`release/v1.0.0` 保留为历史版本：

| 分支 | 当前用途 |
| --- | --- |
| `main` | 稳定分支，也是 GitHub 默认分支；保存已通过验证的代码和文档 |
| `develop` | 集成分支；后续功能开发、重构和集成测试在这里汇合 |
| `release/v1.0.4` | v1.0.4 发布稳定分支；保存 v1.0.4 代码基线 |
| `release/v1.0.3` | 保留的 v1.0.3 发布分支；保存 v1.0.3 代码基线 |
| `release/v1.0.2` | 保留的 v1.0.2 发布分支；保存 v1.0.2 代码基线 |
| `release/v1.0.1` | 保留的 v1.0.1 发布分支；保存 v1.0.1 代码基线 |
| `release/v1.0.0` | 保留的 v1.0.0 发布分支；保存 v1.0.0 代码基线 |

> 当前没有创建 GitHub Release 或 tag；`release/v1.0.4` 已包含 v1.0.4 代码内容。
> 正式发布前，再在该分支完成发布验证。

### 各分支怎么用

#### `main`：稳定分支

- 始终保持可安装、可构建、经过验证的版本；
- 默认分支；
- 不接受日常功能开发或重构的直接提交；
- 只通过 `release/vX.Y.Z` 或经过审查的修正合并更新；
- 合并到 `main` 的代码应已通过构建和至少一次游戏内验证（涉及界面/运行时变更时）。

#### `develop`：集成分支

- 作为下一个版本的开发集成分支；
- 所有功能开发从它切出 `feature/*` 分支，开发完成后通过 Pull Request 合并回来；
- 允许不断合并较小的功能提交；
- 合并前至少确保仓库可以构建；涉及游戏行为时再验证；
- 当准备开始某个正式版本发布时，从最新的 `develop` 切出
  `release/vX.Y.Z`。

#### `release/v1.0.4`：发布稳定分支

- 从最新 `develop` 切出，用于 v1.0.4 的发布稳定工作；
- 只接受发布阻塞修复、文档修正和版本号/CHANGELOG 更新；
- 不加入新的功能需求；需要新功能的改动应回到 `develop`；
- 发布验证完成后，合并到 `main`，再合并回 `develop`，避免后续版本丢失
  发布分支上的修复；
- 发布分支本身可以保留用于追溯，也可以在正式发布后归档。

`release/v1.0.3`、`release/v1.0.2`、`release/v1.0.1` 和 `release/v1.0.0` 保留为历史发布分支，不再接收 v1.0.4 的改动。

#### 功能分支（可选）

| 分支模式 | 从哪里切出 | 合并到哪里 | 用途 |
| --- | --- | --- | --- |
| `feature/<topic>` | `develop` | `develop` | 新功能、界面改动、重构 |

简单的修复和文档修改可以直接提交到对应的 `develop` 或 `release/vX.Y.Z` 分支，
不需要额外建立分支。

### 日常工作流

以新功能为例：

```powershell
git switch develop
git pull --ff-only origin develop
git switch -c feature/my-new-rule-option

# 编辑 src/ 下的代码、文档
# 构建并测试
.\build.ps1 -GameDir "<游戏目录>" -Csc "<Csc.exe路径>"

git add .
git commit -m "feat: add my new rule option"
git push -u origin feature/my-new-rule-option
```

然后在 GitHub 上向 `develop` 提交 Pull Request。

### 发布工作流（未来版本）

1. 从最新的 `develop` 创建目标版本的发布分支，例如 `release/vX.Y.Z`。
2. 在该分支更新版本号（`src/Persistence.cs` 的 `ModInfo.VERSION`、
   `README.md`）、更新 `CHANGELOG.md`。Thunderstore 的 `manifest.json`、`icon.png`、
   页面 README/CHANGELOG 和打包脚本维护在仓库外的发布资产目录，不提交到本仓库。
3. 只做发布阻塞修复；每个修复都合并回 `develop`，避免遗漏。
4. 完成构建和验证后，将发布分支合并到 `main`。
5. 在 `main` 上创建版本 tag（例如 `vX.Y.Z`），再合并回 `develop`。
6. 发布产物由维护者根据 `main` 上构建；本仓库不要求提交 DLL/zip。

```powershell
git switch develop
git pull --ff-only origin develop
git switch -c release/vX.Y.Z
# 版本号、CHANGELOG、文档
git commit -m "chore(release): prepare vX.Y.Z"
git push -u origin release/vX.Y.Z

# 验证后（由有权限的维护者操作）
git switch main
git pull --ff-only origin main
git merge --no-ff release/vX.Y.Z
git tag -a vX.Y.Z -m "Station Logic Rules vX.Y.Z"
git push origin main --tags

git switch develop
git merge --no-ff release/vX.Y.Z
git push origin develop
```

### 提交与 PR 约定

- 推荐使用 Conventional Commits：
  `feat:`、`fix:`、`docs:`、`refactor:`、`test:`、`chore:`、`release:`；
- 一个提交解决一个明确问题；不要混入无关格式化改动；
- Pull Request 请填写：做什么、为什么、如何测试、影响的游戏版本；
- 修改规则语义、配置格式、存档兼容性或界面交互时，同步更新中英文 README；
- 不提交 `bin/`、`obj/`、`release/`、本地 `tools/`、日志、测试截图或其它构建产物；
  README 使用的文档截图放在 `docs/screenshots/`；
- 不提交 Thunderstore 的 manifest、图标、页面文案或宣传物料；这些资产放在仓库外；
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

The current release target is **v1.0.4**; `main`, `develop` and `release/v1.0.4`
carry v1.0.4, while `release/v1.0.3`, `release/v1.0.2`, `release/v1.0.1` and
`release/v1.0.0` are preserved at their respective versions:

| Branch | Purpose |
| --- | --- |
| `main` | Stable branch and GitHub default; contains validated code and docs |
| `develop` | Integration branch where feature work and refactors merge |
| `release/v1.0.4` | v1.0.4 release stabilization branch; holds the v1.0.4 code baseline |
| `release/v1.0.3` | Preserved v1.0.3 release branch; holds the v1.0.3 code baseline |
| `release/v1.0.2` | Preserved v1.0.2 release branch; holds the v1.0.2 code baseline |
| `release/v1.0.1` | Preserved v1.0.1 release branch; holds the v1.0.1 code baseline |
| `release/v1.0.0` | Preserved v1.0.0 release branch; holds the v1.0.0 code baseline |

> No GitHub Release or tag has been created yet. `release/v1.0.4` contains the
> v1.0.4 code. Final release validation will be done on that branch before
> publication.

### How to use each branch

#### `main`: stable branch

- Always stays installable, buildable and validated;
- GitHub default branch;
- No day-to-day feature work or refactors directly on it;
- Updated only by merging `release/vX.Y.Z` or reviewed fixes;
- Runtime/UI changes merged here should have been built and verified in-game at
  least once.

#### `develop`: integration branch

- Integration target for the next version;
- Create `feature/*` branches from it and merge them back via Pull Request;
- Small feature commits may land frequently;
- It should remain buildable; verify gameplay behavior when relevant;
- When starting a version release, cut `release/vX.Y.Z` from current `develop`.

#### `release/v1.0.4`: release stabilization branch

- Cut from the latest `develop` for v1.0.4 stabilization;
- Accepts release-blocking fixes, documentation fixes and version/CHANGELOG
  updates only;
- No new feature work; new features go back to `develop`;
- After verification, merge into `main`, then back into `develop` so fixes are
  not lost to future versions;
- The branch may be retained for history or archived after the release.

`release/v1.0.3`, `release/v1.0.2`, `release/v1.0.1` and `release/v1.0.0` are
retained as historical release branches and no longer receive v1.0.4 changes.

#### Optional feature branches

| Pattern | Cut from | Merge into | Purpose |
| --- | --- | --- | --- |
| `feature/<topic>` | `develop` | `develop` | Features, UI changes, refactors |

For simple fixes and documentation, commit directly to the relevant `develop` or
`release/vX.Y.Z` branch; no extra branch is needed.

### Daily workflow

Example feature workflow:

```powershell
git switch develop
git pull --ff-only origin develop
git switch -c feature/my-new-rule-option

# edit code/docs under src/
# build and test
.\build.ps1 -GameDir "<game folder>" -Csc "<path to csc.exe>"

git add .
git commit -m "feat: add my new rule option"
git push -u origin feature/my-new-rule-option
```

Then open a Pull Request into `develop` on GitHub.

### Release workflow (future version)

1. Create a release branch for the target version from the latest `develop`, e.g.
   `release/vX.Y.Z`.
2. Bump the version in `src/Persistence.cs` (`ModInfo.VERSION`) and `README.md`;
   update `CHANGELOG.md`. The Thunderstore `manifest.json`, `icon.png`, page
   README/CHANGELOG and packaging script live in release assets outside this
   repository and are not committed here.
3. Only release-blocking fixes; merge each fix back into `develop`.
4. Build and validate, then merge the release branch into `main`.
5. Tag `vX.Y.Z` on `main`, then merge `main`/`release` back into `develop`.
6. Release artifacts are built by the maintainer from `main`; this repository does
   not require committed DLLs/zips.

```powershell
git switch develop
git pull --ff-only origin develop
git switch -c release/vX.Y.Z
# version, CHANGELOG and docs
git commit -m "chore(release): prepare vX.Y.Z"
git push -u origin release/vX.Y.Z

# after validation (maintainer with permissions)
git switch main
git pull --ff-only origin main
git merge --no-ff release/vX.Y.Z
git tag -a vX.Y.Z -m "Station Logic Rules vX.Y.Z"
git push origin main --tags

git switch develop
git merge --no-ff release/vX.Y.Z
git push origin develop
```

### Commit and PR conventions

- Prefer Conventional Commits: `feat:`, `fix:`, `docs:`, `refactor:`, `test:`,
  `chore:`, `release:`;
- One commit per coherent change; avoid unrelated formatting churn;
- PR descriptions should cover what/why/how tested and affected game version;
- Update both Chinese and English README when changing rule semantics, config
  format, save compatibility or UI behavior;
- Do not commit `bin/`, `obj/`, `release/`, local `tools/`, logs, test screenshots
  or other build artifacts; README documentation screenshots belong in
  `docs/screenshots/`;
- Do not commit Thunderstore manifests, icons, page copy or promotional assets;
  those live outside the repository;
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
