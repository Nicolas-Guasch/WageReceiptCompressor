using System.Text.Json;

namespace WageReceiptCompressor.Services;

internal sealed record AppSettings(string? GhostscriptPath, string? QpdfPath, string Language)
{
    public static AppSettings Load(string baseDirectory)
    {
        var path = Path.Combine(baseDirectory, "appsettings.json");
        if (!File.Exists(path))
        {
            return new AppSettings(null, null, "es");
        }

        try
        {
            using var document = JsonDocument.Parse(File.ReadAllText(path));
            var root = document.RootElement;
            return new AppSettings(
                GetString(root, "GhostscriptPath"),
                GetString(root, "QpdfPath"),
                GetString(root, "Language") ?? "es");
        }
        catch (JsonException)
        {
            return new AppSettings(null, null, "es");
        }
        catch (IOException)
        {
            return new AppSettings(null, null, "es");
        }
    }

    private static string? GetString(JsonElement root, string name)
    {
        if (!root.TryGetProperty(name, out var property) || property.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var value = property.GetString();
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
