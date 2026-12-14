using System.Text.Json;

namespace JobBot;

// Job keys already alerted on, with when they were first seen. Kept between runs by the Actions cache.
public sealed class SeenStore
{
    readonly string _path;
    readonly Dictionary<string, DateTimeOffset> _seen;

    SeenStore(string path, Dictionary<string, DateTimeOffset> seen, bool isNew)
    {
        _path = path;
        _seen = seen;
        IsNew = isNew;
    }

    public bool IsNew { get; }

    public static SeenStore Load(string path) =>
        File.Exists(path)
            ? new(path, JsonSerializer.Deserialize<Dictionary<string, DateTimeOffset>>(File.ReadAllText(path))!, false)
            : new(path, [], true);

    public bool Contains(string key) => _seen.ContainsKey(key);

    public void Add(string key) => _seen[key] = DateTimeOffset.UtcNow;

    public void Save(TimeSpan keepFor)
    {
        var cutoff = DateTimeOffset.UtcNow - keepFor;
        foreach (var key in _seen.Where(kv => kv.Value < cutoff).Select(kv => kv.Key).ToList())
            _seen.Remove(key);

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(_path))!);
        File.WriteAllText(_path, JsonSerializer.Serialize(_seen));
    }
}
