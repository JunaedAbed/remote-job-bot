using System.Net;

namespace JobBot;

public sealed class TelegramNotifier(HttpClient http, string token, string chatId)
{
    public Task SendJobAsync(Job job) => SendAsync(Format(job));

    public async Task SendAsync(string html)
    {
        using var response = await http.PostAsync(
            $"https://api.telegram.org/bot{token}/sendMessage",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["chat_id"] = chatId,
                ["text"] = html,
                ["parse_mode"] = "HTML",
                ["disable_web_page_preview"] = "true",
            }));
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException(
                $"Telegram {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }

    static string Format(Job job)
    {
        var salary = (job.SalaryMin, job.SalaryMax) switch
        {
            (int min, int max) => $" · ${min / 1000}k–${max / 1000}k",
            (int min, null) => $" · from ${min / 1000}k",
            (null, int max) => $" · up to ${max / 1000}k",
            _ => "",
        };
        var location = job.Location.Length > 0 ? job.Location : "Location not stated";

        return $"""
            <b>{E(job.Title)}</b>
            {E(job.Company)} · {E(location)}{salary}
            <a href="{E(job.Url)}">View on {E(job.Source)}</a>
            """;
    }

    static string E(string s) => WebUtility.HtmlEncode(s);
}
