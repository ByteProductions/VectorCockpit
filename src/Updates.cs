using System.Net.Http;
using System.Text.Json;

namespace VectorCockpit;

// Reads the public release list on GitHub. Sends no game data, identity or install ID, and downloads nothing.
internal static class Updates
{
    const string List = "https://api.github.com/repos/ByteProductions/VectorCockpit/releases?per_page=100";
    internal const string Page = "https://github.com/ByteProductions/VectorCockpit/releases/latest";
    internal record Result(string state, string current, string? version = null, long downloads = 0);

    internal static Version Current { get; } = typeof(Updates).Assembly.GetName().Version!;
    // Tests replace this so they never contact GitHub.
    internal static Func<Task<string>>? TestSource;

    static async Task<string> Download()
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15), MaxResponseContentBufferSize = 4_000_000 };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("VectorCockpit");
        http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return await http.GetStringAsync(List);
    }

    internal static async Task<Result> Check()
    {
        try { return Read(await (TestSource ?? Download)(), Current); }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException or KeyNotFoundException or FormatException)
        { return new("failed", Current.ToString(3)); }
    }

    internal static Result Read(string json, Version current)
    {
        Version? latest = null;
        long downloads = 0;
        using var doc = JsonDocument.Parse(json);
        foreach (var release in doc.RootElement.EnumerateArray())
        {
            if (release.GetProperty("draft").GetBoolean()) continue;
            // Count the app itself, not its checksum file.
            foreach (var asset in release.GetProperty("assets").EnumerateArray())
                if (asset.GetProperty("name").GetString()?.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) == true)
                    downloads += asset.GetProperty("download_count").GetInt64();
            if (release.GetProperty("prerelease").GetBoolean()) continue;
            var tag = release.GetProperty("tag_name").GetString() ?? "";
            if (tag.StartsWith('v') && tag.Count(c => c == '.') == 2 && Version.TryParse(tag[1..], out var found) && (latest == null || found > latest)) latest = found;
        }
        if (latest == null) return new("failed", current.ToString(3));
        var newer = latest > new Version(current.ToString(3));
        return new(newer ? "newer" : "current", current.ToString(3), latest.ToString(3), downloads);
    }
}
