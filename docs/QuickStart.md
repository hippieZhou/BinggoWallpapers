# 快速开始指南

本文档将指导您从零开始搭建开发环境、配置和运行 BinggoWallpapers 应用。

---

## 📋 系统要求

-   **操作系统**：Windows 10 版本 17763.0 或更高版本（推荐 Windows 11）
-   **SDK 版本**：Windows App SDK 2.7+
-   **.NET 版本**：.NET 11.0 SDK（采集脚本支持 .NET 10.0+）
-   **架构支持**：x64、ARM64
-   **IDE**：Visual Studio 2022 / 2026（含「.NET 桌面开发」与「Windows 应用 SDK」工作负载）

---

## 🛠️ 技术栈

### 客户端（`BinggoWallpapers.WinUI`）

-   **UI 框架**：WinUI 3（Windows App SDK 2.7）
-   **开发语言**：C#（.NET 11.0）
-   **MVVM 框架**：CommunityToolkit.Mvvm 8.4.2
-   **UI 组件与动画**：CommunityToolkit.WinUI 8.2+、WinUIEx 2.9.3
-   **图像处理与导出**：Microsoft.Graphics.Win2D 1.4.0
-   **图片加载与二级缓存**：ImageEx.WinUI 5.0.0 + `ImageCacheService`（LRU 内存 + 本地磁盘缓存）
-   **日志框架**：Serilog

### 核心库（`BinggoWallpapers.Core`）

-   **运行时**：.NET 11.0
-   **HTTP 与弹性策略**：Microsoft.Extensions.Http.Resilience 11.0.1
-   **内存缓存**：Microsoft.Extensions.Caching.Memory 11.0.0
-   **配置校验**：Microsoft.Extensions.Options.DataAnnotations 11.0.0

### 自动化脚本（`scripts/`）

-   **File-based Apps**：基于 .NET 10+ 单文件应用，零外部 NuGet 依赖，直接 `dotnet run` 执行

---

## 🚀 快速开始

### 1. 克隆仓库

```bash
git clone https://github.com/hippiezhou/BinggoWallpapers.git
cd BinggoWallpapers
```

### 2. 构建与运行

#### 命令行方式

```powershell
# 构建 WinUI 客户端（x64）
dotnet build src/BinggoWallpapers.WinUI/BinggoWallpapers.WinUI.csproj -p:Platform=x64
```

#### Visual Studio 方式

1. 打开根目录的 `BinggoWallpapers.slnx`
2. 选择 `BinggoWallpapers.WinUI` 为启动项目，平台选择 `x64` 或 `ARM64`
3. 按 `F5` 运行调试

---

## 🔧 配置说明

应用配置文件位于 `src/BinggoWallpapers.WinUI/appsettings.json`：

```json
{
  "LocalSettingsOptions": {
    "ApplicationDataFolder": "BinggoWallpapers/ApplicationData",
    "LocalSettingsFile": "LocalSettings.json"
  },
  "LoggingOptions": {
    "RetainedDays": 30,
    "FileSizeLimitBytes": 10485760,
    "RetainedFileCountLimit": 5,
    "MinimumLevel": "Verbose",
    "EnableStructuredLogging": true,
    "EnableDebugOutput": true
  },
  "RemoteArchiveOptions": {
    "BaseUrl": "https://hippiezhou.github.io/BinggoWallpapers",
    "ArchiveDirectory": "archive",
    "IndexCacheMinutes": 30,
    "MaxConcurrentRequests": 6,
    "MaxConcurrentDownloads": 3
  }
}
```

### 配置项说明

-   **`LocalSettingsOptions`**：非 MSIX 环境下的本地设置文件目录与文件名
-   **`LoggingOptions`**：Serilog 日志轮转、保留策略与最小日志级别（详见 [LoggingConfig.md](LoggingConfig.md)）
-   **`RemoteArchiveOptions`**：
    -   `BaseUrl`：壁纸静态归档根地址，默认指向 GitHub Pages（`https://hippiezhou.github.io/BinggoWallpapers`）；本地调试时可设为 `http://localhost:5000`
    -   `ArchiveDirectory`：归档子目录（默认 `archive`；若 `BaseUrl` 已直接指向归档目录可设为空字符串 `""`）
    -   `IndexCacheMinutes`：市场 `index.json` 索引内存缓存时长（分钟）
    -   `MaxConcurrentRequests`：拉取归档 JSON 的最大并发数
    -   `MaxConcurrentDownloads`：下载壁纸原图的最大并发数

### 支持的地区（14 个市场）

| 地区 | 市场代码（目录名） | 语言 |
| --- | --- | --- |
| 🇨🇳 中国 | `zh-CN` | Chinese |
| 🇺🇸 美国 | `en-US` | English |
| 🇬🇧 英国 | `en-GB` | English |
| 🇯🇵 日本 | `ja-JP` | Japanese |
| 🇩🇪 德国 | `de-DE` | German |
| 🇫🇷 法国 | `fr-FR` | French |
| 🇪🇸 西班牙 | `es-ES` | Spanish |
| 🇮🇹 意大利 | `it-IT` | Italian |
| 🇷🇺 俄罗斯 | `ru-RU` | Russian |
| 🇰🇷 韩国 | `ko-KR` | Korean |
| 🇧🇷 巴西 | `pt-BR` | Portuguese |
| 🇦🇺 澳大利亚 | `en-AU` | English |
| 🇨🇦 加拿大 | `en-CA` | English |
| 🇮🇳 印度 | `en-IN` | English |

### 支持的分辨率（5 种）

| 名称 | 分辨率 | 文件后缀 | 适用场景 |
| --- | --- | --- | --- |
| `HD` | 1366×768 | `_1366x768.jpg` | 标准笔记本屏幕 / 默认预览 |
| `FullHD` | 1920×1080 | `_1920x1080.jpg` | 16:9 全高清显示器 |
| `WUXGA` | 1920×1200 | `_1920x1200.jpg` | 16:10 宽屏显示器 |
| `UHD` | 3840×2160 | `_UHD.jpg` | 4K 超高清无水印原图 |
| `Mobile` | 1080×1920 | `_1080x1920.jpg` | 9:16 移动端竖屏壁纸 |

---

## 📜 脚本工具（`scripts/`）

### 1. 必应壁纸采集脚本（`scripts/collect-wallpapers.cs`）

独立的 .NET File-based App，无需任何项目引用或 NuGet 包：

```powershell
# 采集全部 14 个市场最近 8 天壁纸到 ./archive
dotnet run scripts/collect-wallpapers.cs

# 指定市场、天数、分辨率和输出目录
dotnet run scripts/collect-wallpapers.cs -- --country zh-CN --days 1 --resolution FullHD --output archive
```

### 2. 归档格式迁移脚本（`scripts/migrate-resolutions.cs`）

用于将历史归档幂等地迁移为 `archive/{marketCode}/` 目录结构与规范分辨率命名：

```powershell
# 预演检查（不修改文件）
dotnet run scripts/migrate-resolutions.cs -- --dry-run

# 执行迁移
dotnet run scripts/migrate-resolutions.cs
```

---

## 📚 相关文档

-   [README](../README.md) - 项目概览与功能特性
-   [GitHub Actions 说明](../.github/ACTIONS.md) - 自动采集与 GitHub Pages 部署
-   [日志配置说明](LoggingConfig.md) - Serilog 日志配置指南
-   [编辑器配置说明](EditorConfig.md) - 代码风格规范
-   [Conventional Commits 规范](ConventionalCommits.md) - 提交信息规范
