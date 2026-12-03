// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Core.Http.Enums;

namespace BinggoWallpapers.Core.Http.Configuration;

/// <summary>
/// HTTP 与壁纸领域常量
/// </summary>
public static class HTTPConstants
{
    /// <summary>
    /// 必应壁纸 API 地址模板
    /// 参数说明: {0}=dayIndex, {1}=count, {2}=marketCode, {3}=simpleLanguageCode, {4}=width, {5}=height
    /// </summary>
    public const string BingApiUrlTemplate = "https://global.bing.com/HPImageArchive.aspx?format=js&idx={0}&n={1}&setmkt={2}&setlang={3}&pid=hp&FORM=BEHPTB&uhd=1&uhdwidth={4}&uhdheight={5}";

    /// <summary>
    /// 必应基础 URL
    /// </summary>
    public const string BingBaseUrl = "https://www.bing.com";

    /// <summary>
    /// Bing API 支持的最大历史天数
    /// </summary>
    public const int MaxHistoryDays = 8;

    /// <summary>
    /// 最大并发请求数
    /// </summary>
    public const int MaxConcurrentRequests = 5;

    /// <summary>
    /// 默认并发请求数
    /// </summary>
    public const int DefaultConcurrentRequests = 3;

    /// <summary>
    /// 最大并发下载数
    /// </summary>
    public const int MaxConcurrentDownloads = 5;

    /// <summary>
    /// 默认并发下载数
    /// </summary>
    public const int DefaultConcurrentDownloads = 3;

    /// <summary>
    /// HTTP 超时时间（秒）
    /// </summary>
    public const int HttpTimeoutSeconds = 30;

    /// <summary>
    /// 进度报告间隔（毫秒）
    /// </summary>
    public const int ProgressReportIntervalMs = 100;

    /// <summary>
    /// 图片子目录名称
    /// </summary>
    public const string ImagesSubDirectoryName = "Images";

    public static MarketCode[] GetSupportedMarketCodes() => Enum.GetValues<MarketCode>();

    public static ResolutionCode[] GetSupportedResolutions() => Enum.GetValues<ResolutionCode>();

    public static class HttpHeaders
    {
        public const string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36";
        public const string Accept = "application/json,text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8";
        public const string AcceptImage = "image/webp,image/apng,image/*,*/*;q=0.8";
        public const string AcceptEncoding = "gzip, deflate, br";
        public const string CacheControl = "no-cache";
    }
}
