<div align="center">

# Binggo Wallpapers

  <img src="design/app_icon.svg" alt="BinggoWallpapers" width="128" height="128">

  <br/>

  <a href="https://apps.microsoft.com/detail/9ph6t26g23xh?referrer=appbadge&mode=direct">
	  <img src="https://get.microsoft.com/images/en-us%20dark.svg" width="200"/>
  </a>

</div>

> A WinUI 3-based Bing wallpaper application that lets you easily browse, edit, and download beautiful wallpapers from around the world.

English | **[中文](README.zh-CN.md)**

[![Collect Wallpapers](https://github.com/hippiezhou/BinggoWallpapers/actions/workflows/collect-wallpapers.yml/badge.svg)](https://github.com/hippiezhou/BinggoWallpapers/actions/workflows/collect-wallpapers.yml)
![Platform](https://img.shields.io/badge/Platform-Windows-blue)
![WinUI 3](https://img.shields.io/badge/WinUI-3.0-blue)
![.NET 11](https://img.shields.io/badge/.NET-11.0-blue)
![License](https://img.shields.io/badge/License-MIT-green)

## 📸 Preview

<div align="center">
  <img src="design/Screenshorts/Snipaste_2026-12-06_19-08-47.png" alt="Binggo Wallpapers Screenshot" width="100%">
</div>

## ✨ Features

### 🌍 Multi-Region Support

-   **14 Markets**: `zh-CN` 🇨🇳, `en-US` 🇺🇸, `en-GB` 🇬🇧, `ja-JP` 🇯🇵, `de-DE` 🇩🇪, `fr-FR` 🇫🇷, `es-ES` 🇪🇸, `it-IT` 🇮🇹, `ru-RU` 🇷🇺, `ko-KR` 🇰🇷, `pt-BR` 🇧🇷, `en-AU` 🇦🇺, `en-CA` 🇨🇦, `en-IN` 🇮🇳
-   **Localized Content**: Each region offers unique daily wallpapers reflecting local culture and scenery
-   **One-Click Switch**: Switch regions seamlessly in Settings with instant gallery refresh

### 🖼️ Wallpaper Browsing & Downloads

-   **Static Cloud Archive**: Loads directly from configurable static archive endpoints (default: GitHub Pages `https://hippiezhou.github.io/BinggoWallpapers/archive/`, or local dev servers like `http://localhost:5000`) with zero database setup
-   **Two-Tier Image Cache**: Bounded in-memory LRU `BitmapImage` cache + local disk cache shared between the gallery and Win2D editor for instant page transitions
-   **5 Resolutions**: Download in `HD (1366×768)`, `FullHD (1920×1080)`, `WUXGA (1920×1200)`, `UHD (3840×2160)`, and `Mobile (1080×1920)`
-   **Edge-Style Downloads Manager**: Track active download progress, speed, cancellation, and history directly from the title bar flyout
-   **Incremental Loading**: Smooth infinite scrolling with scroll-position preservation across page navigations

### 🎨 Image Editing & Effects

-   **Real-Time Effect Preview**: 7 GPU-accelerated image effects (Exposure, Temperature, Tint, Blur, Contrast, Saturation, Pixelation) plus adjustable corner radius
-   **Win2D Graphics Engine**: High-performance real-time rendering via `Microsoft.Graphics.Win2D`
-   **High-Quality Export**: Export edited wallpapers at 2× resolution in PNG or JPEG format

### 💎 User Experience

-   **Fluent Design 2**: Modern WinUI 3 interface with adaptive breakpoints, hero banner, and hover zoom cards
-   **Connected Animation**: Smooth bidirectional connected animations between the gallery and detail editor
-   **Settings Dialog**: Manage theme, app language (with instant restart prompt), wallpaper region, startup, download folder, image cache cleanup, and diagnostic logs

## 🚀 Quick Start

Check out the [Quick Start Guide](docs/QuickStart.md) for system requirements, tech stack, configuration (`RemoteArchiveOptions`), and standalone collector scripts.

## 🔄 Automation & GitHub Pages

This repository uses GitHub Actions to run a standalone .NET file-based collector (`scripts/collect-wallpapers.cs`) daily and publish the JSON archive + market `index.json` files to GitHub Pages. See [GitHub Actions Documentation](.github/ACTIONS.md) for details.

## 🤝 Contributing

Contributions of all kinds are welcome!

1. **Fork the Project**
2. **Create a Feature Branch** (`git checkout -b feature/AmazingFeature`)
3. **Commit Your Changes** (follow [Conventional Commits](docs/ConventionalCommits.md))
4. **Push to the Branch** (`git push origin feature/AmazingFeature`)
5. **Open a Pull Request**

## 🔒 Privacy Policy

We take your privacy seriously. This application:

-   ✅ **Does not collect** any personal information
-   ✅ **Does not track** user behavior
-   ✅ **Does not upload** any data to servers
-   ✅ All settings, downloads, and caches are **stored locally only**

View the complete [Privacy Policy](PRIVACY_POLICY.md) or [online version](https://hippiezhou.github.io/products/binggo-wallpapers/privacy-policy).

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE.txt) file for details.

## 🙏 Acknowledgments

-   [Microsoft WinUI](https://github.com/microsoft/microsoft-ui-xaml) - Modern Windows UI framework
-   [CommunityToolkit](https://github.com/CommunityToolkit) - WinUI controls, behaviors, animations, and MVVM toolkit
-   [Bing Wallpaper API](https://www.bing.com/HPImageArchive.aspx) - Bing wallpaper data source
-   [Microsoft.Graphics.Win2D](https://github.com/Microsoft/Win2D) - High-performance 2D graphics rendering
-   [Serilog](https://github.com/serilog/serilog) - Structured logging framework

## 📞 Contact

-   **Project Homepage**: [GitHub Repository](https://github.com/hippiezhou/BinggoWallpapers)
-   **Issue Reporting**: [Issues](https://github.com/hippiezhou/BinggoWallpapers/issues)
-   **Feature Suggestions**: [Discussions](https://github.com/hippiezhou/BinggoWallpapers/discussions)

---

⭐ If this project helps you, please give it a star!
