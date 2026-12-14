using System.Text.Json;

namespace JobBot.Sources;

// API terms: credit "Remote OK" and link back to the job's Remote OK URL.
public sealed class RemoteOkSource : IJobSource
{
    public string Name => "Remote OK";

    public async Task<IReadOnlyList<Job>> FetchAsync(HttpClient http, CancellationToken ct = default)
    {
        await using var stream = await http.GetStreamAsync("https://remoteok.com/api", ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        // The first element is the API's legal notice, not a job.
        return doc.RootElement.EnumerateArray()
            .Where(e => e.TryGetProperty("position", out _))
            .Select(e => new Job(
                Source: Name,
                Title: Str(e, "position"),
                Company: Str(e, "company"),
                Url: Str(e, "url"),
                Location: Str(e, "location"),
                Tags: e.TryGetProperty("tags", out var tags)
                    ? tags.EnumerateArray().Select(t => t.GetString() ?? "").ToArray()
                    : [],
                SalaryMin: Salary(e, "salary_min"),
                SalaryMax: Salary(e, "salary_max"),
                PostedAt: DateTimeOffset.FromUnixTimeSeconds(long.Parse(Str(e, "epoch"))),
                Description: Html.ToText(Str(e, "description"))))
            .ToList();
    }

    static string Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v)
            ? v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : v.GetRawText()
            : "";

    // 0 means the post has no salary.
    static int? Salary(JsonElement e, string name) =>
        int.TryParse(Str(e, name), out var n) && n > 0 ? n : null;
}
