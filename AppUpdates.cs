using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace ScreenDraw;

static partial class AppUpdates
{
    const string Repo = "Gimran/screendraw";
    public const string LatestReleasePage = "https://github.com/" + Repo + "/releases/latest";
    const string AssetName = "ScreenDraw-win-x64.exe";
    const int MaxDownload = 50 * 1024 * 1024;
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    public static Version CurrentVersion
    {
        get
        {
            var v = typeof(AppUpdates).Assembly.GetName().Version!;
            return new Version(v.Major, v.Minor, v.Build);
        }
    }

    public sealed record Release(Version Version, Uri Url, long Size, byte[] Hash);

    static AppUpdates() => Http.DefaultRequestHeaders.UserAgent.ParseAdd("ScreenDraw/" + CurrentVersion);

    public static async Task<Release?> Check()
    {
        using var response = await Http.GetAsync($"https://api.github.com/repos/{Repo}/releases/latest");
        response.EnsureSuccessStatusCode();
        using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync());
        return ParseRelease(json.RootElement, CurrentVersion);
    }

    internal static Release? ParseRelease(JsonElement release, Version current)
    {
        string tag = release.GetProperty("tag_name").GetString() ?? "";
        if (!tag.StartsWith('v') || !Version.TryParse(tag[1..], out var version) ||
            version.Build < 0 || version.Revision >= 0 || tag != "v" + version)
            throw new InvalidDataException("Invalid GitHub release version.");
        if (version <= current) return null;

        var asset = release.GetProperty("assets").EnumerateArray()
            .FirstOrDefault(a => a.GetProperty("name").GetString() == AssetName);
        if (asset.ValueKind == JsonValueKind.Undefined ||
            !asset.TryGetProperty("digest", out var digestValue) ||
            digestValue.GetString() is not { Length: 71 } digest || !digest.StartsWith("sha256:", StringComparison.Ordinal))
            throw new InvalidDataException("The update executable or its SHA-256 digest is missing.");

        long size = asset.GetProperty("size").GetInt64();
        if (size <= 0 || size > MaxDownload) throw new InvalidDataException("Invalid update size.");
        var url = new Uri($"https://github.com/{Repo}/releases/download/{tag}/{AssetName}");
        return new Release(version, url, size, Convert.FromHexString(digest[7..]));
    }

    public static async Task<string> Download(Release release)
    {
        string path = ExecutablePath() + ".download";
        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(2));
            using var response = await Http.GetAsync(release.Url, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();
            await using var source = await response.Content.ReadAsStreamAsync(timeout.Token);
            await using var output = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            byte[] buffer = new byte[65536];
            long size = 0;
            int count;
            while ((count = await source.ReadAsync(buffer, timeout.Token)) > 0)
            {
                size += count;
                if (size > release.Size) throw new InvalidDataException("The download exceeded the expected size.");
                hash.AppendData(buffer, 0, count);
                await output.WriteAsync(buffer.AsMemory(0, count), timeout.Token);
            }
            if (size != release.Size || !CryptographicOperations.FixedTimeEquals(hash.GetHashAndReset(), release.Hash))
                throw new InvalidDataException("The downloaded file did not match the release checksum.");
            return path;
        }
        catch
        {
            DeleteIfPresent(path);
            throw;
        }
    }
}
