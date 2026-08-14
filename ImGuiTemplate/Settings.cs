using System.Text.Json;
using System.Text.Json.Serialization;

namespace ImGuiTemplate;

/// <summary>
/// Persisted application state, so the window reopens where it was left. Stored as JSON under
/// <c>%LOCALAPPDATA%/ImGuiTemplate/settings.json</c>. Add your own fields here and they will be
/// saved and restored alongside the window geometry — the source-generated context below keeps
/// this working under trimming/single-file publish.
/// </summary>
public sealed class AppSettings
{
    public int WinW { get; set; } = 1280;
    public int WinH { get; set; } = 800;
    public int WinX { get; set; } = int.MinValue;   // MinValue = centered / unset
    public int WinY { get; set; } = int.MinValue;
    public bool WinMaximized { get; set; }

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ImGuiTemplate", "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize(File.ReadAllText(FilePath), AppJsonContext.Default.AppSettings)
                    ?? new AppSettings();
        }
        catch { /* corrupt/locked settings -> start fresh */ }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this, AppJsonContext.Default.AppSettings));
        }
        catch { /* best-effort */ }
    }
}

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(AppSettings))]
internal partial class AppJsonContext : JsonSerializerContext;
