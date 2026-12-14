using System.Net.Http;
using System.Text.Json;
using AliceToolkit.Models;

namespace AliceToolkit.Services;

internal static class GitHubIssueService
{
    private const string Repository = "YuzuBubble/AliceToolkit";
    private static readonly HttpClient Http = new(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(15),
        MaxResponseContentBufferSize = 8 * 1024 * 1024
    };

    public static async Task<IReadOnlyList<RepositoryIssue>> RecentAsync(CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            $"https://api.github.com/repos/{Repository}/issues?state=all&sort=updated&direction=desc&per_page=50");
        request.Headers.UserAgent.ParseAdd("AliceToolkit");
        request.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var response = await Http.SendAsync(request, token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return Parse(await response.Content.ReadAsByteArrayAsync(token).ConfigureAwait(false));
    }

    internal static IReadOnlyList<RepositoryIssue> Parse(byte[] bytes)
    {
        using var json = JsonDocument.Parse(bytes);
        var issues = new List<RepositoryIssue>();
        foreach (var row in json.RootElement.EnumerateArray())
        {
            if (row.TryGetProperty("pull_request", out _)) continue;
            issues.Add(new RepositoryIssue(row.GetProperty("number").GetInt32(),
                row.GetProperty("title").GetString() ?? "", row.GetProperty("state").GetString() == "closed",
                row.GetProperty("updated_at").GetDateTimeOffset(), row.GetProperty("comments").GetInt32()));
        }
        return issues;
    }

    internal static string Link(int? number, bool create) =>
        $"https://github.com/{Repository}/issues" + (create ? "/new" : number is > 0 ? $"/{number}" : "");

    public static void Open(int? number, bool create)
    {
        using var browser = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Link(number, create))
        {
            UseShellExecute = true
        });
    }
}
