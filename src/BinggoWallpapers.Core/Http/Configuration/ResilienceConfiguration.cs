// Copyright (c) hippieZhou. All rights reserved.

using System.Net;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace BinggoWallpapers.Core.Http.Configuration;

/// <summary>
/// HTTP 弹性配置（仅对 5xx / 408 / 429 及网络瞬态异常重试与熔断，不惩罚 404 或用户主动取消）
/// </summary>
public static class ResilienceConfiguration
{
    public static void ConfigureStandardResilience(HttpStandardResilienceOptions options)
    {
        ConfigureTransientPredicates(options, attemptTimeout: TimeSpan.FromSeconds(15), totalTimeout: TimeSpan.FromSeconds(30));
    }

    public static void ConfigureDownloadResilience(HttpStandardResilienceOptions options)
    {
        ConfigureTransientPredicates(options, attemptTimeout: TimeSpan.FromSeconds(60), totalTimeout: TimeSpan.FromMinutes(3));
    }

    private static void ConfigureTransientPredicates(
        HttpStandardResilienceOptions options,
        TimeSpan attemptTimeout,
        TimeSpan totalTimeout)
    {
        options.Retry = new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 3,
            BackoffType = DelayBackoffType.Exponential,
            Delay = TimeSpan.FromSeconds(1),
            MaxDelay = TimeSpan.FromSeconds(15),
            ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                .Handle<HttpRequestException>()
                .Handle<TimeoutException>()
                .HandleResult(IsTransientStatusCode)
        };

        options.AttemptTimeout = new HttpTimeoutStrategyOptions
        {
            Timeout = attemptTimeout
        };

        options.TotalRequestTimeout = new HttpTimeoutStrategyOptions
        {
            Timeout = totalTimeout
        };

        options.CircuitBreaker = new HttpCircuitBreakerStrategyOptions
        {
            FailureRatio = 0.5,
            MinimumThroughput = 10,
            SamplingDuration = TimeSpan.FromSeconds(Math.Max(30, attemptTimeout.TotalSeconds * 2)),
            BreakDuration = TimeSpan.FromSeconds(60),
            ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                .Handle<HttpRequestException>()
                .Handle<TimeoutException>()
                .HandleResult(IsTransientStatusCode)
        };
    }

    private static bool IsTransientStatusCode(HttpResponseMessage response) =>
        response.StatusCode >= HttpStatusCode.InternalServerError ||
        response.StatusCode == HttpStatusCode.RequestTimeout ||
        response.StatusCode == HttpStatusCode.TooManyRequests;
}
