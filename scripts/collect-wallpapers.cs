#!/usr/bin/env dotnet run
#:property PublishAot=false

using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

Console.OutputEncoding = Encoding.UTF8;

var sw = Stopwatch.StartNew();
var options = CollectorOptions.Load(args);

Console.WriteLine($"=== Bing Wallpaper Collector ({options.Summary}) ===");

IReadOnlyDictionary<string, string> markets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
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

ResolutionSpec[] resolutions =
[
    new("HD", "_1366x768.jpg", 1366, 768),
    new("FullHD", "_1920x1080.jpg", 1920, 1080),
    new("WUXGA", "_1920x1200.jpg", 1920, 1200),
    new("UHD", "_UHD.jpg", 3840, 2160),
    new("Mobile", "_1080x1920.jpg", 1080, 1920),
];

var selectedRes = resolutions.FirstOrDefault(r => r.Name.Equals(options.ResolutionCode, StringComparison.OrdinalIgnoreCase))
    ?? resolutions[1];

var targetMarkets = options.CollectAllCountries
    ? markets.ToArray()
    : markets.FirstOrDefault(kv =>
        kv.Key.Equals(options.MarketCode, StringComparison.OrdinalIgnoreCase) ||
        kv.Value.Equals(options.MarketCode, StringComparison.OrdinalIgnoreCase)) is { Key: not null } matched
        ? [matched]
        : throw new ArgumentException($"Unsupported MarketCode: {options.MarketCode}");

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/91.0.4472.124 Safari/537.36");
http.DefaultRequestHeaders.TryAddWithoutValidation("Accept", "application/json,text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8");
http.DefaultRequestHeaders.TryAddWithoutValidation("Cache-Control", "no-cache");

var jsonContext = new AppJsonContext(new JsonSerializerOptions
{
    WriteIndented = options.PrettyJsonFormat,
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
});

var savedCount = 0;
var skippedCount = 0;
var failedCount = 0;
var createdAt = DateTime.UtcNow.ToString("yyyyMMddHHmm", CultureInfo.InvariantCulture);

await Parallel.ForEachAsync(
    targetMarkets,
    new ParallelOptions { MaxDegreeOfParallelism = options.MaxConcurrentRequests },
    async (entry, ct) =>
    {
        var (country, marketCode) = entry;
        var simpleLang = marketCode.Split('-')[0];
        var apiUrl = $"https://global.bing.com/HPImageArchive.aspx?format=js&idx=0&n={options.CollectDays}&setmkt={marketCode}&setlang={simpleLang}&pid=hp&FORM=BEHPTB&uhd=1&uhdwidth={selectedRes.Width}&uhdheight={selectedRes.Height}";

        var images = await FetchWithRetryAsync(http, apiUrl, marketCode, jsonContext, ct);
        if (images.Count == 0)
        {
            Interlocked.Increment(ref failedCount);
            return;
        }

        var marketDir = Path.Combine(options.OutputDirectory, marketCode);
        Directory.CreateDirectory(marketDir);

        foreach (var img in images)
        {
            if (!DateOnly.TryParseExact(img.StartDate, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var startDate))
            {
                Console.Error.WriteLine($"[WARN] Invalid startdate '{img.StartDate}' for {marketCode}, skipping.");
                continue;
            }

            var dateStr = startDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var filePath = Path.Combine(marketDir, $"{dateStr}.json");

            if (File.Exists(filePath))
            {
                Interlocked.Increment(ref skippedCount);
                continue;
            }

            var storage = new WallpaperArchiveRecord(
                Date: img.Date ?? string.Empty,
                Country: country,
                MarketCode: marketCode,
                Title: img.Title ?? string.Empty,
                BsTitle: img.BsTitle ?? string.Empty,
                Caption: img.Caption ?? string.Empty,
                Copyright: img.Copyright ?? string.Empty,
                CopyrightOnly: img.CopyrightOnly ?? string.Empty,
                CopyrightLink: img.CopyrightLink ?? string.Empty,
                Description: img.Desc ?? string.Empty,
                Quiz: img.Quiz ?? string.Empty,
                Hash: img.Hash ?? string.Empty,
                ImageResolutions: [.. resolutions.Select(r => new ImageResolutionRecord(
                    Resolution: r.Name,
                    Url: $"https://www.bing.com{img.UrlBase}{r.Suffix}",
                    Size: $"{r.Width}x{r.Height}"))],
                TimeInfo: new TimeInfoRecord(
                    StartDate: img.StartDate ?? string.Empty,
                    FullStartDateTime: img.FullStartDate ?? string.Empty,
                    EndDate: img.EndDate ?? string.Empty),
                CreatedAt: createdAt,
                OriginalUrlBase: img.UrlBase ?? string.Empty);

            var json = JsonSerializer.Serialize(storage, jsonContext.WallpaperArchiveRecord);
            await File.WriteAllTextAsync(filePath, json, Encoding.UTF8, ct);
            Interlocked.Increment(ref savedCount);

            var shortTitle = storage.Title.Length > 24 ? storage.Title[..24] + "..." : storage.Title;
            Console.WriteLine($"[+] {marketCode} - {dateStr} - {shortTitle}");
        }
    });

sw.Stop();
Console.WriteLine($"Done in {sw.ElapsedMilliseconds}ms: saved={savedCount}, skipped={skippedCount}, failedMarkets={failedCount}");

static async Task<List<BingImageItem>> FetchWithRetryAsync(
    HttpClient http,
    string apiUrl,
    string marketCode,
    AppJsonContext jsonContext,
    CancellationToken ct)
{
    const int maxAttempts = 3;
    for (var attempt = 1; attempt <= maxAttempts; attempt++)
    {
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, apiUrl);
            req.Headers.TryAddWithoutValidation("Accept-Language", $"{marketCode},en;q=0.9");

            using var resp = await http.SendAsync(req, ct);
            resp.EnsureSuccessStatusCode();

            var body = await resp.Content.ReadAsStringAsync(ct);
            var payload = JsonSerializer.Deserialize(body, jsonContext.BingApiResponse);
            return payload?.Images ?? [];
        }
        catch (Exception ex) when (attempt < maxAttempts)
        {
            Console.Error.WriteLine($"[RETRY {attempt}/{maxAttempts}] {marketCode}: {ex.Message}");
            await Task.Delay(TimeSpan.FromMilliseconds(500 * attempt), ct);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[ERROR] {marketCode}: {ex.Message}");
        }
    }

    return [];
}

internal sealed record ResolutionSpec(string Name, string Suffix, int Width, int Height);

internal sealed record CollectorOptions(
    string MarketCode,
    string ResolutionCode,
    bool CollectAllCountries,
    int CollectDays,
    int MaxConcurrentRequests,
    bool PrettyJsonFormat,
    string OutputDirectory)
{
    public string Summary =>
        $"Target={(CollectAllCountries ? "All" : MarketCode)}, Days={CollectDays}, Resolution={ResolutionCode}, Concurrency={MaxConcurrentRequests}, Output={OutputDirectory}";

    public static CollectorOptions Load(string[] args)
    {
        var cli = ParseArgs(args);

        var marketCode = GetValue(cli, "country", "COLLECTIONOPTIONS__MARKETCODE") ?? "China";
        var resolutionCode = GetValue(cli, "resolution", "COLLECTIONOPTIONS__RESOLUTIONCODE") ?? "FullHD";
        var collectAll = ParseBool(GetValue(cli, "all", "COLLECTIONOPTIONS__COLLECTALLCOUNTRIES"), defaultValue: true);
        if (cli.ContainsKey("country") && !cli.ContainsKey("all"))
        {
            collectAll = marketCode.Equals("All", StringComparison.OrdinalIgnoreCase);
        }

        var collectDays = Math.Clamp(ParseInt(GetValue(cli, "days", "COLLECTIONOPTIONS__COLLECTDAYS"), 8), 1, 8);
        var concurrency = Math.Clamp(ParseInt(GetValue(cli, "concurrency", "COLLECTIONOPTIONS__MAXCONCURRENTREQUESTS"), 3), 1, 10);
        var pretty = ParseBool(GetValue(cli, "pretty", "COLLECTIONOPTIONS__PRETTYJSONFORMAT"), defaultValue: true);
        var outputDir = GetValue(cli, "output", "COLLECTIONOPTIONS__OUTPUTDIR") ?? Path.Combine(Environment.CurrentDirectory, "archive");

        return new CollectorOptions(marketCode, resolutionCode, collectAll, collectDays, concurrency, pretty, outputDir);
    }

    private static Dictionary<string, string> ParseArgs(string[] args)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            var key = args[i][2..];
            var eqIdx = key.IndexOf('=');
            if (eqIdx > 0)
            {
                map[key[..eqIdx]] = key[(eqIdx + 1)..];
            }
            else if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                map[key] = args[++i];
            }
            else
            {
                map[key] = "true";
            }
        }

        return map;
    }

    private static string? GetValue(Dictionary<string, string> cli, string cliKey, string envKey)
    {
        if (cli.TryGetValue(cliKey, out var cliVal) && !string.IsNullOrWhiteSpace(cliVal))
        {
            return cliVal;
        }

        var envVal = Environment.GetEnvironmentVariable(envKey);
        return string.IsNullOrWhiteSpace(envVal) ? null : envVal;
    }

    private static bool ParseBool(string? value, bool defaultValue) =>
        bool.TryParse(value, out var parsed) ? parsed : defaultValue;

    private static int ParseInt(string? value, int defaultValue) =>
        int.TryParse(value, out var parsed) ? parsed : defaultValue;
}

internal sealed class BingApiResponse
{
    [JsonPropertyName("images")]
    public List<BingImageItem>? Images { get; set; }
}

internal sealed class BingImageItem
{
    [JsonPropertyName("urlbase")]
    public string? UrlBase { get; set; }

    [JsonPropertyName("copyright")]
    public string? Copyright { get; set; }

    [JsonPropertyName("copyrightonly")]
    public string? CopyrightOnly { get; set; }

    [JsonPropertyName("copyrightlink")]
    public string? CopyrightLink { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("bsTitle")]
    public string? BsTitle { get; set; }

    [JsonPropertyName("caption")]
    public string? Caption { get; set; }

    [JsonPropertyName("desc")]
    public string? Desc { get; set; }

    [JsonPropertyName("quiz")]
    public string? Quiz { get; set; }

    [JsonPropertyName("hsh")]
    public string? Hash { get; set; }

    [JsonPropertyName("startdate")]
    public string? StartDate { get; set; }

    [JsonPropertyName("fullstartdate")]
    public string? FullStartDate { get; set; }

    [JsonPropertyName("enddate")]
    public string? EndDate { get; set; }

    [JsonPropertyName("date")]
    public string? Date { get; set; }
}

internal sealed record ImageResolutionRecord(string Resolution, string Url, string Size);

internal sealed record TimeInfoRecord(string StartDate, string FullStartDateTime, string EndDate);

internal sealed record WallpaperArchiveRecord(
    string Date,
    string Country,
    string MarketCode,
    string Title,
    string BsTitle,
    string Caption,
    string Copyright,
    string CopyrightOnly,
    string CopyrightLink,
    string Description,
    string Quiz,
    string Hash,
    List<ImageResolutionRecord> ImageResolutions,
    TimeInfoRecord TimeInfo,
    string CreatedAt,
    string OriginalUrlBase);

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNameCaseInsensitive = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(BingApiResponse))]
[JsonSerializable(typeof(WallpaperArchiveRecord))]
internal partial class AppJsonContext : JsonSerializerContext;
