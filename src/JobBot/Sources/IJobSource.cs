using System.Net;
using System.Text.RegularExpressions;

namespace JobBot.Sources;

public interface IJobSource
{
    string Name { get; }
    Task<IReadOnlyList<Job>> FetchAsync(HttpClient http, CancellationToken ct = default);
}

static class Html
{
    public static string ToText(string html) =>
        WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", " "));
}
