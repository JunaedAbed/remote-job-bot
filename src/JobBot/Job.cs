using System.Text.RegularExpressions;

namespace JobBot;

public sealed record Job(
    string Source,
    string Title,
    string Company,
    string Url,
    string Location,
    string[] Tags,
    int? SalaryMin,
    int? SalaryMax,
    DateTimeOffset PostedAt,
    string Description)
{
    // Same posting on two boards has different URLs/ids, so company + title identifies it.
    public string Key => $"{Normalize(Company)}|{Normalize(Title)}";

    static string Normalize(string s) =>
        Regex.Replace(s.ToLowerInvariant(), "[^a-z0-9]+", " ").Trim();
}
