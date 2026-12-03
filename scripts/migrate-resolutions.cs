#!/usr/bin/env dotnet run
#:property PublishAot=false

using System.Diagnostics;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

Console.OutputEncoding = Encoding.UTF8;

var sw = Stopwatch.StartNew();
var dryRun = args.Any(a => a.Equals("--dry-run", StringComparison.OrdinalIgnoreCase));
var targetDir = Path.GetFullPath(GetArgValue(args, "--dir") ?? Path.Combine(Environment.CurrentDirectory, "archive"));

if (!Directory.Exists(targetDir))
{
    Console.Error.WriteLine($"[ERROR] Directory not found: {targetDir}");
    return 1;
}

IReadOnlyDictionary<string, string> countryToMarket = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    ["China"] = "zh-CN",
    ["UnitedStates"] = "en-US",
    ["UnitedKingdom"] = "en-GB",
    ["Japan"] = "ja-JP",
    ["Germany"] = "de-DE",
    ["France"] = "fr-FR",
    ["Spain"] = "es-ES",
    ["Italy"] = "it-IT",
    ["Russia"] = "ru-RU",
    ["SouthKorea"] = "ko-KR",
    ["Brazil"] = "pt-BR",
    ["Australia"] = "en-AU",
    ["Canada"] = "en-CA",
    ["India"] = "en-IN",
};

var writeOptions = new JsonSerializerOptions
{
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
};

var files = Directory.EnumerateFiles(targetDir, "*.json", SearchOption.AllDirectories).ToArray();
var updatedCount = 0;
var movedCount = 0;
var skippedCount = 0;
var failedCount = 0;

Console.WriteLine($"=== Migrate Archive ({files.Length} files, Dir={targetDir}, DryRun={dryRun}) ===");

await Parallel.ForEachAsync(files, async (filePath, ct) =>
{
    try
    {
        var originalText = await File.ReadAllTextAsync(filePath, Encoding.UTF8, ct);
        var root = JsonNode.Parse(originalText) as JsonObject;
        if (root is null)
        {
            Interlocked.Increment(ref skippedCount);
            return;
        }

        // 1. Fix imageResolutions[].resolution names idempotently
        var contentChanged = false;
        if (root["imageResolutions"] is JsonArray resolutions)
        {
            foreach (var item in resolutions)
            {
                if (item is not JsonObject obj)
                {
                    continue;
                }

                var current = obj["resolution"]?.GetValue<string>();
                var size = obj["size"]?.GetValue<string>();
                var url = obj["url"]?.GetValue<string>();
                var canonical = ResolveCanonicalResolution(size, url, current);

                if (canonical is not null && !string.Equals(current, canonical, StringComparison.Ordinal))
                {
                    obj["resolution"] = canonical;
                    contentChanged = true;
                }
            }
        }

        // 2. Determine target directory by marketCode (e.g. archive/zh-CN/2026-12-03.json)
        var currentDirName = Path.GetFileName(Path.GetDirectoryName(filePath)) ?? string.Empty;
        var marketCode = root["marketCode"]?.GetValue<string>();
        if (string.IsNullOrWhiteSpace(marketCode) && countryToMarket.TryGetValue(currentDirName, out var mapped))
        {
            marketCode = mapped;
        }

        var destinationPath = !string.IsNullOrWhiteSpace(marketCode)
            ? Path.Combine(targetDir, marketCode, Path.GetFileName(filePath))
            : filePath;

        var needsMove = !string.Equals(Path.GetFullPath(filePath), Path.GetFullPath(destinationPath), StringComparison.OrdinalIgnoreCase);

        if (!contentChanged && !needsMove)
        {
            Interlocked.Increment(ref skippedCount);
            return;
        }

        if (!dryRun)
        {
            if (needsMove)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(destinationPath)!);
            }

            if (contentChanged)
            {
                var updatedJson = root.ToJsonString(writeOptions);
                await File.WriteAllTextAsync(destinationPath, updatedJson, Encoding.UTF8, ct);
                if (needsMove && File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }
            else if (needsMove)
            {
                File.Move(filePath, destinationPath, overwrite: true);
            }
        }

        if (contentChanged)
        {
            Interlocked.Increment(ref updatedCount);
        }

        if (needsMove)
        {
            Interlocked.Increment(ref movedCount);
        }
    }
    catch (Exception ex)
    {
        Interlocked.Increment(ref failedCount);
        Console.Error.WriteLine($"[ERROR] {filePath}: {ex.Message}");
    }
});

// 3. Remove empty legacy country directories after migration
var removedDirs = 0;
if (!dryRun)
{
    foreach (var dir in Directory.EnumerateDirectories(targetDir))
    {
        if (!Directory.EnumerateFileSystemEntries(dir).Any())
        {
            Directory.Delete(dir);
            removedDirs++;
        }
    }
}

sw.Stop();
Console.WriteLine($"Done in {sw.ElapsedMilliseconds}ms: updated={updatedCount}, moved={movedCount}, skipped={skippedCount}, removedDirs={removedDirs}, failed={failedCount}");
return failedCount > 0 ? 1 : 0;

// Determine canonical resolution name from immutable size/url so the script is 100% idempotent.
static string? ResolveCanonicalResolution(string? size, string? url, string? current)
{
    if (string.Equals(size, "1366x768", StringComparison.OrdinalIgnoreCase) ||
        url?.EndsWith("_1366x768.jpg", StringComparison.OrdinalIgnoreCase) == true)
    {
        return "HD";
    }

    if (string.Equals(size, "1920x1080", StringComparison.OrdinalIgnoreCase) ||
        url?.EndsWith("_1920x1080.jpg", StringComparison.OrdinalIgnoreCase) == true)
    {
        return "FullHD";
    }

    if (string.Equals(size, "1920x1200", StringComparison.OrdinalIgnoreCase) ||
        url?.EndsWith("_1920x1200.jpg", StringComparison.OrdinalIgnoreCase) == true)
    {
        return "WUXGA";
    }

    if (string.Equals(size, "3840x2160", StringComparison.OrdinalIgnoreCase) ||
        url?.EndsWith("_UHD.jpg", StringComparison.OrdinalIgnoreCase) == true)
    {
        return "UHD";
    }

    if (string.Equals(size, "1080x1920", StringComparison.OrdinalIgnoreCase) ||
        url?.EndsWith("_1080x1920.jpg", StringComparison.OrdinalIgnoreCase) == true)
    {
        return "Mobile";
    }

    return current;
}

static string? GetArgValue(string[] args, string name)
{
    for (var i = 0; i < args.Length; i++)
    {
        if (args[i].Equals(name, StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length)
        {
            return args[i + 1];
        }

        if (args[i].StartsWith(name + "=", StringComparison.OrdinalIgnoreCase))
        {
            return args[i][(name.Length + 1)..];
        }
    }

    return null;
}
