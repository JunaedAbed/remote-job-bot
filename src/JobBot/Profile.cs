namespace JobBot;

public sealed record Profile(
    string[] MustHaveAny,
    string[] Exclude,
    string[] LocationOk,
    int MinSalaryUsd);

public static class Matcher
{
    public static bool IsMatch(Job job, Profile p)
    {
        var text = $"{job.Title} {string.Join(' ', job.Tags)} {job.Description}".ToLowerInvariant();
        var location = job.Location.ToLowerInvariant();

        if (!p.MustHaveAny.Any(t => ContainsTerm(text, t))) return false;
        if (p.Exclude.Any(t => ContainsTerm(text, t) || ContainsTerm(location, t))) return false;
        // An empty location is unknown, not a restriction.
        if (location.Length > 0 && !p.LocationOk.Any(t => ContainsTerm(location, t))) return false;

        var topSalary = job.SalaryMax ?? job.SalaryMin;
        return topSalary is null || topSalary >= p.MinSalaryUsd;
    }

    // Whole-word match that also works for terms like ".net" and "c#", where \b fails.
    static bool ContainsTerm(string text, string term)
    {
        term = term.ToLowerInvariant();
        for (var i = text.IndexOf(term, StringComparison.Ordinal); i >= 0;
             i = text.IndexOf(term, i + 1, StringComparison.Ordinal))
        {
            var end = i + term.Length;
            if ((i == 0 || !char.IsLetterOrDigit(text[i - 1])) &&
                (end == text.Length || !char.IsLetterOrDigit(text[end])))
                return true;
        }
        return false;
    }
}
