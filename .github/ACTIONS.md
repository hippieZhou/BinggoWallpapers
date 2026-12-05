# GitHub Actions 工作流说明

本项目使用 GitHub Actions 实现必应壁纸元数据的自动采集、归档提交与 GitHub Pages 静态 API 部署。

---

## 📋 工作流概览

| 工作流 | 文件名 | 用途 | 运行环境 |
| --- | --- | --- | --- |
| 🌅 Collect Bing Wallpapers | `collect-wallpapers.yml` | 采集壁纸元数据、推送至 `archive/` 并部署 GitHub Pages | Ubuntu Latest |

---

## 🌅 Workflow: Collect Bing Wallpapers

工作流由两个串联 Job 组成：`collect-wallpapers`（数据采集与提交）与 `deploy-pages`（静态索引生成与 GitHub Pages 部署）。

### 触发方式

#### 1. 定时触发（仅默认分支 `main`）
- **Cron**：`0 1 * * *`（每天 UTC 01:00，北京时间 09:00）
- **默认策略**：采集全部 14 个市场最近 `1` 天壁纸，分辨率 `FullHD`，并发度 `5`。

#### 2. 手动触发（`workflow_dispatch`）
1. 进入 GitHub 仓库的 [**Actions**](https://github.com/hippiezhou/BinggoWallpapers/actions) 页面
2. 选择 **Collect Bing Wallpapers** → 点击 **Run workflow**
3. 配置输入参数：
   - `target_market`：目标市场代码（`zh-CN`、`en-US`、`en-GB`、`ja-JP`、`de-DE`、`fr-FR`、`es-ES`、`it-IT`、`ru-RU`、`ko-KR`、`pt-BR`、`en-AU`、`en-CA`、`en-IN` 或 `All`，默认 `zh-CN`）
   - `collect_days`：采集天数（`1`–`8`，默认 `1`）
   - `resolution_code`：API 请求分辨率（`HD` / `FullHD` / `WUXGA` / `UHD` / `Mobile`，默认 `FullHD`）

### 执行流程

```mermaid
flowchart TD
    A[触发 Workflow] --> B[collect-wallpapers Job]
    B --> C[检出代码 & 设置 .NET 10.0]
    C --> D[运行 scripts/collect-wallpapers.cs]
    D --> E{archive/ 有新增文件?}
    E -->|有| F[提交并推送 archive/]
    E -->|无| G[跳过提交]
    F --> H[生成执行摘要]
    G --> H
    H --> I{有新数据 或 手动触发?}
    I -->|是| J[deploy-pages Job]
    I -->|否| K[结束]
    J --> L[打包 _site/archive/ + .nojekyll]
    L --> M[生成各市场 index.json 与根目录 index.json]
    M --> N[部署至 GitHub Pages]
```

### 核心命令

#### 1. 运行单文件采集脚本（零外部依赖）
```bash
dotnet run scripts/collect-wallpapers.cs -- \
  --country "$TARGET_MARKET" \
  --all "$COLLECT_ALL" \
  --days "$COLLECT_DAYS" \
  --resolution "$RESOLUTION_CODE" \
  --concurrency 5 \
  --output archive
```

**输出路径**：`archive/{marketCode}/{yyyy-MM-dd}.json`（例如 `archive/zh-CN/2026-12-05.json`）。

#### 2. 生成静态索引并部署 GitHub Pages
`deploy-pages` Job 会将 `archive/` 复制到 `_site/archive/`，写入空 `.nojekyll`，并为每个市场生成按日期倒序排列的 `index.json`：
- 市场列表：`https://hippiezhou.github.io/BinggoWallpapers/archive/index.json`
- 单市场索引：`https://hippiezhou.github.io/BinggoWallpapers/archive/zh-CN/index.json`
- 单日壁纸：`https://hippiezhou.github.io/BinggoWallpapers/archive/zh-CN/2026-12-05.json`

### 权限与环境配置

```yaml
permissions:
  contents: write   # 提交并推送 archive/ 新增文件
  actions: read     # 读取工作流上下文
  pages: write      # 部署 GitHub Pages
  id-token: write   # GitHub Pages OIDC 身份认证
```

> 首次启用 Pages 部署前，请在仓库 `Settings -> Pages -> Build and deployment -> Source` 中选择 **GitHub Actions**。

---

## 🛠️ 故障排查

1. **未收集到新数据**：当天壁纸可能已采集过或必应 API 尚未更新；可手动触发并将 `collect_days` 调大至 `3`–`8`。
2. **Git 推送失败**：确认工作流已配置 `contents: write`，且分支保护规则未拦截 Actions 推送。
3. **GitHub Pages 部署被拒**：`github-pages` 环境默认仅允许默认分支（`main`）部署，请在 `main` 分支运行或在 `Settings -> Environments -> github-pages` 中调整分支策略。

---

## 📊 工作流状态

[![Collect Wallpapers](https://github.com/hippiezhou/BinggoWallpapers/actions/workflows/collect-wallpapers.yml/badge.svg)](https://github.com/hippiezhou/BinggoWallpapers/actions/workflows/collect-wallpapers.yml)
