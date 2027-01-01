using System.Text.Json;

namespace BlogEngine.Services;

// Local preferences for one running college demo. No new SQL tables.
internal static class BlogTheme
{
    private static readonly object Gate = new();
    private static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BlogEngine");
    private static readonly string FileName = Path.Combine(Folder, "themes.json");

    private static Dictionary<string,string> Read()
    {
        if (!File.Exists(FileName)) return new();
        try { return JsonSerializer.Deserialize<Dictionary<string,string>>(File.ReadAllText(FileName)) ?? new(); }
        catch (JsonException) { return new(); }
    }

    internal static string Get(string author)
    {
        lock (Gate) return Read().GetValueOrDefault(author, "paper");
    }

    internal static void Save(string author, string theme)
    {
        lock (Gate)
        {
            Directory.CreateDirectory(Folder);
            var map = Read();
            map[author] = theme;
            File.WriteAllText(FileName + ".tmp", JsonSerializer.Serialize(map));
            File.Move(FileName + ".tmp", FileName, true);
        }
    }
}
