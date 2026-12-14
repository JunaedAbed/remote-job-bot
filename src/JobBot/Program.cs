using System.Text.Json;
using JobBot;
using JobBot.Sources;

var dryRun = args.Contains("--dry-run");
var maxAge = TimeSpan.FromDays(7);

var profile = JsonSerializer.Deserialize<Profile>(
    File.ReadAllText("profile.json"),
    new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower })!;

using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
http.DefaultRequestHeaders.UserAgent.ParseAdd("remote-job-bot/1.0");

IJobSource[] sources = [new RemoteOkSource(), new WeWorkRemotelySource()];
var jobs = new List<Job>();
var failed = 0;
foreach (var source in sources)
{
    try
    {
        var fetched = await source.FetchAsync(http);
        Console.WriteLine($"{source.Name}: {fetched.Count} jobs");
        jobs.AddRange(fetched);
    }
    catch (Exception e)
    {
        failed++;
        Console.Error.WriteLine($"{source.Name} failed: {e.Message}");
    }
}
if (failed == sources.Length) return 1;

var cutoff = DateTimeOffset.UtcNow - maxAge;
var matches = jobs
    .Where(j => j.PostedAt >= cutoff && Matcher.IsMatch(j, profile))
    .DistinctBy(j => j.Key)
    .OrderBy(j => j.PostedAt)
    .ToList();
Console.WriteLine($"{matches.Count} matches in the last {maxAge.TotalDays} days");

if (dryRun)
{
    foreach (var j in matches)
        Console.WriteLine($"- {j.Title} @ {j.Company} [{j.Location}] {j.Url}");
    return 0;
}

var telegram = new TelegramNotifier(
    http,
    Environment.GetEnvironmentVariable("TELEGRAM_BOT_TOKEN") ?? throw new InvalidOperationException("TELEGRAM_BOT_TOKEN is not set"),
    Environment.GetEnvironmentVariable("TELEGRAM_CHAT_ID") ?? throw new InvalidOperationException("TELEGRAM_CHAT_ID is not set"));
var store = SeenStore.Load(Environment.GetEnvironmentVariable("STATE_PATH") ?? "state/seen.json");

try
{
    // First run (or lost cache): record what's already out there instead of sending a flood.
    if (store.IsNew)
    {
        matches.ForEach(j => store.Add(j.Key));
        await telegram.SendAsync($"✅ Job bot started. {matches.Count} current matches recorded; you'll get alerts for new ones.");
        return 0;
    }

    foreach (var job in matches.Where(j => !store.Contains(j.Key)))
    {
        await telegram.SendJobAsync(job);
        store.Add(job.Key);
        await Task.Delay(TimeSpan.FromSeconds(1.1)); // Telegram allows ~1 message/second per chat.
    }
}
finally
{
    // Save even on failure so jobs already sent aren't sent again next run.
    store.Save(keepFor: TimeSpan.FromDays(30));
}
return 0;
