// Copyright (c) hippieZhou. All rights reserved.

using System.Globalization;
using BinggoWallpapers.Models;
using BinggoWallpapers.Services.Contracts;
using Microsoft.Extensions.Logging;

namespace BinggoWallpapers.Services.Impl;

/// <summary>
/// 日志管理服务，负责日志文件的清理和统计
/// </summary>
public class LoggingSelectorService(ILogger<LoggingSelectorService> logger) : ILoggingSelectorService
{
    private readonly string _logBaseDir = AppInfo.AppLogsPath;

    public long FolderSizeInBytes { get; private set; }

    public Task InitializeAsync() => Task.Run(CalculateLogFileSizeInBytes);

    /// <summary>
    /// 清理旧日志文件
    /// </summary>
    public void CleanUpOldLogs()
    {
        CleanUpOldLogs(_logBaseDir);
        CalculateLogFileSizeInBytes();
    }

    private void CalculateLogFileSizeInBytes()
    {
        FolderSizeInBytes = GetLogDirectorySize(_logBaseDir);
    }

    private void CleanUpOldLogs(string logBaseDir, int daysToKeep = 30)
    {
        if (!Directory.Exists(logBaseDir))
        {
            return;
        }

        try
        {
            var directories = Directory.GetDirectories(logBaseDir);
            var cutoffDate = DateTime.UtcNow.AddDays(-daysToKeep);

            foreach (var dir in directories)
            {
                var dirName = Path.GetFileName(dir);

                if (DateTime.TryParseExact(
                    dirName,
                    ["yyyyMMdd", "yyyy-MM-dd"],
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var folderDate) && folderDate < cutoffDate)
                {
                    try
                    {
                        Directory.Delete(dir, true);
                        logger.LogInformation("已删除旧日志目录: {Directory}", dir);
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "删除日志目录失败: {Directory}", dir);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "清理旧日志时发生错误");
        }
    }

    private long GetLogDirectorySize(string logBaseDir)
    {
        if (!Directory.Exists(logBaseDir))
        {
            return 0;
        }

        try
        {
            return Directory.EnumerateFiles(logBaseDir, "*", SearchOption.AllDirectories)
                .Sum(file => new FileInfo(file).Length);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "计算日志目录大小时发生错误");
            return 0;
        }
    }
}
