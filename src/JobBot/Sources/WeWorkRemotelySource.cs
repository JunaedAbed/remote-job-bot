using System.Globalization;
using System.Xml.Linq;

namespace JobBot.Sources;

public sealed class WeWorkRemotelySource : IJobSource
{
    // The "programming" feed only carries the latest 25 jobs, so read the sub-categories too.
    static readonly string[] Feeds =
    [
        "remote-programming-jobs",
        "remote-full-stack-programming-jobs",
        "remote-back-end-programming-jobs",
    ];

    public string Name => "We Work Remotely";

    public async Task<IReadOnlyList<Job>> FetchAsync(HttpClient http, CancellationToken ct = default)
    {
        var jobs = new List<Job>();
        foreach (var feed in Feeds)
        {
            var xml = await http.GetStringAsync($"https://weworkremotely.com/categories/{feed}.rss", ct);
            jobs.AddRange(XDocument.Parse(xml).Descendants("item").Select(Parse));
        }
        return jobs;
    }

    Job Parse(XElement item)
    {
        // Titles look like "Company: Job title".
        var raw = (string?)item.Element("title") ?? "";
        var split = raw.IndexOf(": ", StringComparison.Ordinal);
        return new Job(
            Source: Name,
            Title: split < 0 ? raw : raw[(split + 2)..],
            Company: split < 0 ? "" : raw[..split],
            Url: (string?)item.Element("link") ?? "",
            Location: (string?)item.Element("region") ?? "",
            Tags: [(string?)item.Element("category") ?? ""],
            SalaryMin: null,
            SalaryMax: null,
            PostedAt: DateTimeOffset.Parse((string?)item.Element("pubDate") ?? "", CultureInfo.InvariantCulture),
            Description: Html.ToText((string?)item.Element("description") ?? ""));
    }
}
