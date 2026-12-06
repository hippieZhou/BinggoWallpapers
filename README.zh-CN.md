<div align="center">

# Binggo Wallpapers

  <img src="design/app_icon.svg" alt="BinggoWallpapers" width="128" height="128">

  <br/>

  <a href="https://apps.microsoft.com/detail/9ph6t26g23xh?referrer=appbadge&mode=direct">
	  <img src="https://get.microsoft.com/images/en-us%20dark.svg" width="200"/>
  </a>

</div>

> 一个基于 WinUI 3 的必应壁纸应用，让您轻松浏览、编辑和下载来自世界各地的精美壁纸。

中文 | **[English](README.md)**

[![Collect Wallpapers](https://github.com/hippiezhou/BinggoWallpapers/actions/workflows/collect-wallpapers.yml/badge.svg)](https://github.com/hippiezhou/BinggoWallpapers/actions/workflows/collect-wallpapers.yml)
![Platform](https://img.shields.io/badge/Platform-Windows-blue)
![WinUI 3](https://img.shields.io/badge/WinUI-3.0-blue)
![.NET 11](https://img.shields.io/badge/.NET-11.0-blue)
![License](https://img.shields.io/badge/License-MIT-green)

## 📸 效果预览

<div align="center">
  <img src="design/Screenshorts/Snipaste_2026-12-06_19-08-47.png" alt="Binggo Wallpapers 效果图" width="100%">
</div>

## ✨ 功能特性

### 🌍 多地区支持

-   **14 个市场**：`zh-CN` 🇨🇳、`en-US` 🇺🇸、`en-GB` 🇬🇧、`ja-JP` 🇯🇵、`de-DE` 🇩🇪、`fr-FR` 🇫🇷、`es-ES` 🇪🇸、`it-IT` 🇮🇹、`ru-RU` 🇷🇺、`ko-KR` 🇰🇷、`pt-BR` 🇧🇷、`en-AU` 🇦🇺、`en-CA` 🇨🇦、`en-IN` 🇮🇳
-   **本地化内容**：每个地区提供独特的每日必应壁纸，展现各地风光与文化
-   **一键切换**：在设置中切换地区即可即时刷新画廊内容

### 🖼️ 壁纸浏览与下载

-   **云端静态归档源**：直接从可配置的静态归档源加载（默认 GitHub Pages `https://hippiezhou.github.io/BinggoWallpapers/archive/`，也可切换为本地 `http://localhost:5000`），无需本地数据库与同步等待
-   **二级图片缓存**：内置有界 LRU 内存缓存 + 本地磁盘缓存，首页画廊与详情页 Win2D 画布共享缓存，页面切换更流畅
-   **5 种分辨率下载**：支持 `HD (1366×768)`、`FullHD (1920×1080)`、`WUXGA (1920×1200)`、`UHD (3840×2160)`、`Mobile (1080×1920)`
-   **Edge 风格下载列表**：在标题栏弹出面板中实时查看下载进度、速率、取消任务与历史记录
-   **增量加载与状态保持**：无限滚动加载，详情页返回首页自动保持滚动位置与已加载数据

### 🎨 图像编辑与特效

-   **实时特效预览**：7 种 GPU 加速图像特效（曝光、色温、色调、模糊、对比度、饱和度、像素化）与可调圆角
-   **Win2D 图形引擎**：基于 `Microsoft.Graphics.Win2D` 实现高性能实时渲染
-   **高质量导出**：支持 2× 高分辨率导出为 PNG 或 JPEG 格式

### 💎 用户体验

-   **Fluent Design 2**：基于 WinUI 3 的现代化自适应布局、今日精选 Hero 横幅与卡片悬停缩放动效
-   **Connected Animation**：首页与详情页之间支持双向平滑连接动画
-   **一体化设置弹窗**：集中管理主题、界面语言（切换后提示立即重启）、壁纸地区、开机自启、下载目录、图片缓存清理与诊断日志

## 🚀 快速开始

查看 [快速开始指南](docs/QuickStart.md) 了解系统要求、技术栈、应用配置（`RemoteArchiveOptions`）及独立采集脚本的使用方法。

## 🔄 自动化采集与 GitHub Pages

本项目使用 GitHub Actions 定时运行零依赖的单文件 .NET 采集脚本（`scripts/collect-wallpapers.cs`），并自动生成各市场 `index.json` 部署至 GitHub Pages。查看 [GitHub Actions 说明文档](.github/ACTIONS.md) 了解详情。

## 🤝 贡献指南

欢迎所有形式的贡献！

1. **Fork 项目**
2. **创建功能分支** (`git checkout -b feature/AmazingFeature`)
3. **提交更改**（遵循 [Conventional Commits](docs/ConventionalCommits.md)）
4. **推送到分支** (`git push origin feature/AmazingFeature`)
5. **创建 Pull Request**

## 🔒 隐私策略

我们非常重视您的隐私。本应用：

-   ✅ **不收集**任何个人信息
-   ✅ **不跟踪**用户行为
-   ✅ **不上传**任何数据到服务器
-   ✅ 所有设置、下载与图片缓存**仅本地存储**

查看完整的 [隐私策略](PRIVACY_POLICY.md) 或 [在线版本](https://hippiezhou.github.io/products/binggo-wallpapers/privacy-policy)。

## 📄 许可证

本项目采用 MIT 许可证 - 查看 [LICENSE](LICENSE.txt) 文件了解详情。

## 🙏 致谢

-   [Microsoft WinUI](https://github.com/microsoft/microsoft-ui-xaml) - 现代化的 Windows UI 框架
-   [CommunityToolkit](https://github.com/CommunityToolkit) - WinUI 组件、动画、行为与 MVVM 工具包
-   [Bing Wallpaper API](https://www.bing.com/HPImageArchive.aspx) - 必应壁纸数据源
-   [Microsoft.Graphics.Win2D](https://github.com/Microsoft/Win2D) - 高性能 2D 图形渲染
-   [Serilog](https://github.com/serilog/serilog) - 结构化日志框架

## 📞 联系我

-   **项目主页**：[GitHub Repository](https://github.com/hippiezhou/BinggoWallpapers)
-   **问题反馈**：[Issues](https://github.com/hippiezhou/BinggoWallpapers/issues)
-   **功能建议**：[Discussions](https://github.com/hippiezhou/BinggoWallpapers/discussions)

---

⭐ 如果这个项目对您有帮助，请给我一个星标！
