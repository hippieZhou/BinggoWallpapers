// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Models;

namespace BinggoWallpapers.Infrastructure.Network;

/// <summary>
/// 图片下载客户端接口
/// </summary>
public interface IImageDownloadClient
{
    Task<string> DownloadImageAsync(
        FileDownloadRequest request,
        IProgress<FileDownloadProgress> progress = null,
        CancellationToken cancellationToken = default);
}
