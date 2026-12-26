// Copyright (c) hippieZhou. All rights reserved.

using System.Text;
using BinggoWallpapers.Infrastructure.Helpers;
using BinggoWallpapers.Services.Contracts;

namespace BinggoWallpapers.Services.Impl;

public class LocalStorageService : ILocalStorageService
{
    public async Task<T> ReadAsync<T>(string folderPath, string fileName)
    {
        var path = Path.Combine(folderPath, fileName);
        if (!File.Exists(path))
        {
            return default;
        }

        var json = await File.ReadAllTextAsync(path, Encoding.UTF8).ConfigureAwait(false);
        return Json.ToObject<T>(json);
    }

    public async Task SaveAsync<T>(string folderPath, string fileName, T content)
    {
        Directory.CreateDirectory(folderPath);

        var targetPath = Path.Combine(folderPath, fileName);
        var tempPath = $"{targetPath}.{Guid.NewGuid():N}.tmp";
        var fileContent = Json.Stringify(content);

        try
        {
            await File.WriteAllTextAsync(tempPath, fileContent, Encoding.UTF8).ConfigureAwait(false);
            File.Move(tempPath, targetPath, overwrite: true);
        }
        catch
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                    // ignore cleanup failure
                }
            }

            throw;
        }
    }
}
