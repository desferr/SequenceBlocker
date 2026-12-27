using System.Text.Json;
using SequenceBlocker.Rendering;

namespace SequenceBlocker.App.Settings;

public sealed class UserSettings
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new ColorJsonConverter() }
    };

    public EditorSettings Editor { get; set; } = new();
    public RenderSettings Render { get; set; } = new();

    public bool ShowGrid { get; set; } = true;
    public bool ShowFrames { get; set; } = true;
    public bool ConfirmDataLoss { get; set; } = false;

    public int? WindowX { get; set; }
    public int? WindowY { get; set; }
    public int? WindowWidth { get; set; }
    public int? WindowHeight { get; set; }
    public bool WindowMaximized { get; set; }

    public static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SequenceBlocker", "settings.json");

    public static UserSettings Load(string path)
    {
        try
        {
            if (!File.Exists(path)) return new UserSettings();

            var settings = JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(path), Options) ?? new UserSettings();
            settings.DropAbsurdWindowBounds();
            settings.Editor ??= new EditorSettings();
            settings.Editor.Normalize();
            if (settings.Render is null || Check(settings.Render) is not null) settings.Render = new RenderSettings();
            return settings;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException or NotSupportedException or InvalidOperationException)
        {
            return new UserSettings();
        }
    }
    public bool Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(this, Options));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            return false;
        }
    }

    private void DropAbsurdWindowBounds()
    {
        bool sane = WindowWidth is >= 200 and <= 20000 && WindowHeight is >= 150 and <= 20000 && WindowX is not null && WindowY is not null;
        if (sane) return;

        WindowX = WindowY = WindowWidth = WindowHeight = null;
    }

    public static T Copy<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, Options), Options)!;

    public static string? Check(RenderSettings render)
    {
        try
        {
            using var renderer = new DiagramRenderer(render);
            return null;
        }
        catch (Exception ex) when (ex is ArgumentException or OverflowException or OutOfMemoryException)
        {
            return ex.Message;
        }
    }
}