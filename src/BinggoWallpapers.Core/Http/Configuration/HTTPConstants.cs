// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Core.Http.Enums;

namespace BinggoWallpapers.Core.Http.Configuration;

/// <summary>
/// HTTP 与壁纸领域常量
/// </summary>
public static class HTTPConstants
{
    public const string BingBaseUrl = "https://www.bing.com";

    public const int HttpTimeoutSeconds = 30;

    public const int ProgressReportIntervalMs = 100;

    public const string ImagesSubDirectoryName = "Images";

    public static MarketCode[] GetSupportedMarketCodes() => Enum.GetValues<MarketCode>();

    public static ResolutionCode[] GetSupportedResolutions() => Enum.GetValues<ResolutionCode>();

    public static class HttpHeaders
    {
        public const string UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36";
        public const string AcceptImage = "image/webp,image/apng,image/*,*/*;q=0.8";
        public const string CacheControl = "no-cache";
    }
}
