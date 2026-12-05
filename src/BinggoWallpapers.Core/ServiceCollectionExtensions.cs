// Copyright (c) hippieZhou. All rights reserved.

using BinggoWallpapers.Core.Http.Configuration;
using BinggoWallpapers.Core.Http.Network;
using BinggoWallpapers.Core.Http.Network.Impl;
using BinggoWallpapers.Core.Http.Options;
using BinggoWallpapers.Core.Http.Services;
using BinggoWallpapers.Core.Http.Services.Impl;
using BinggoWallpapers.Core.Services;
using BinggoWallpapers.Core.Services.Impl;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace BinggoWallpapers.Core;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCoreLayer(this IServiceCollection services)
    {
        services.AddSingleton<IValidateOptions<RemoteArchiveOptions>, RemoteArchiveOptionsValidator>();
        services
            .AddOptionsWithValidateOnStart<RemoteArchiveOptions>()
            .BindConfiguration(nameof(RemoteArchiveOptions));

        services.AddHttpClient<IGithubArchiveClient, GithubArchiveClient>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(HTTPConstants.HttpTimeoutSeconds);
            client.DefaultRequestHeaders.Add("User-Agent", HTTPConstants.HttpHeaders.UserAgent);
        }).AddStandardResilienceHandler(ResilienceConfiguration.ConfigureStandardResilience);

        services.AddHttpClient<IImageDownloadClient, ImageDownloadClient>(client =>
        {
            client.Timeout = Timeout.InfiniteTimeSpan;
            client.DefaultRequestHeaders.Add("User-Agent", HTTPConstants.HttpHeaders.UserAgent);
        }).AddStandardResilienceHandler(ResilienceConfiguration.ConfigureDownloadResilience);

        services.AddMemoryCache();

        services.AddSingleton<IImageDownloadService, ImageDownloadService>();
        services.AddSingleton<IManagementService, RemoteManagementService>();
        services.AddSingleton<ILocalStorageService, LocalStorageService>();
        services.AddSingleton<IDownloadService, DownloadService>();

        return services;
    }
}
