using System.Text;
using System.Text.Json;
using VectorToCursor.Conversion;
using VectorToCursor.Domain;

namespace VectorToCursor.Services.Settings;

internal static class AppSettingsSerializer
{
    private const string OutputKey = "output";
    private const string SizesKey = "sizes";
    private const string ImageFormatKey = "imageFormat";
    private const string BleedKey = "edgeColorPercent";
    private const string FrameRateKey = "framesPerSecond";
    private const string ThemeKey = "theme";
    private const string UiScaleKey = "uiScalePercent";
    private const string CheckForUpdatesKey = "checkForUpdatesOnStartup";
    private const string InstallUpdatesKey = "installUpdatesAutomatically";
    private const string WindowKey = "window";
    private const string WindowWidthKey = "width";
    private const string WindowHeightKey = "height";
    private const string WindowMaximizedKey = "maximized";

    public static string Serialize(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        using MemoryStream buffer = new();
        using (Utf8JsonWriter writer = new(buffer, new JsonWriterOptions { Indented = true }))
        {
            writer.WriteStartObject();
            WriteOutput(writer, settings.Output);
            writer.WriteString(ThemeKey, settings.Theme.ToString());
            writer.WriteNumber(UiScaleKey, settings.UiScalePercent);
            writer.WriteBoolean(CheckForUpdatesKey, settings.CheckForUpdatesOnStartup);
            writer.WriteBoolean(InstallUpdatesKey, settings.InstallUpdatesAutomatically);
            if (settings.WindowSize is not null)
                WriteWindowSize(writer, settings.WindowSize);
            writer.WriteEndObject();
        }
        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary>Reads what <see cref="Serialize"/> wrote; every missing or unusable value gets its default.</summary>
    /// <exception cref="JsonException">The text is not JSON.</exception>
    public static AppSettings Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;
        AppSettings defaults = new();
        if (root.ValueKind != JsonValueKind.Object)
            return defaults;

        return new AppSettings
        {
            Output = ReadOutput(root),
            Theme = TryGetEnum<AppTheme>(root, ThemeKey) ?? defaults.Theme,
            UiScalePercent = TryGetInt32(root, UiScaleKey) is int scale and > 0 ? scale : defaults.UiScalePercent,
            CheckForUpdatesOnStartup = TryGetBoolean(root, CheckForUpdatesKey) ?? defaults.CheckForUpdatesOnStartup,
            InstallUpdatesAutomatically = TryGetBoolean(root, InstallUpdatesKey) ?? defaults.InstallUpdatesAutomatically,
            WindowSize = ReadWindowSize(root),
        };
    }

    private static void WriteOutput(Utf8JsonWriter writer, OutputOptions output)
    {
        writer.WriteStartObject(OutputKey);
        writer.WriteStartArray(SizesKey);
        foreach (int size in output.Sizes.Values)
            writer.WriteNumberValue(size);
        writer.WriteEndArray();
        if (output.ImageFormat is CursorImageFormat format)
            writer.WriteString(ImageFormatKey, format.ToString());
        writer.WriteNumber(BleedKey, output.Bleed.Value);
        writer.WriteNumber(FrameRateKey, output.FrameRate.FramesPerSecond);
        writer.WriteEndObject();
    }

    private static OutputOptions ReadOutput(JsonElement root)
    {
        OutputOptions defaults = OutputOptions.Default;
        if (!root.TryGetProperty(OutputKey, out JsonElement output) || output.ValueKind != JsonValueKind.Object)
            return defaults;

        return new OutputOptions(
            CursorSizes.TryCreate(ReadSizes(output), out CursorSizes? sizes) ? sizes : defaults.Sizes,
            TryGetEnum<CursorImageFormat>(output, ImageFormatKey),
            TryGetDouble(output, BleedKey) is double percent && BleedPercentage.TryCreate(percent, out BleedPercentage bleed) ? bleed : defaults.Bleed,
            TryGetInt32(output, FrameRateKey) is int rate && FrameRate.TryCreate(rate, out FrameRate frameRate) ? frameRate : defaults.FrameRate);
    }

    private static List<int> ReadSizes(JsonElement output)
    {
        if (!output.TryGetProperty(SizesKey, out JsonElement sizes) || sizes.ValueKind != JsonValueKind.Array)
            return [];

        return [.. sizes.EnumerateArray().Select(size => size.ValueKind == JsonValueKind.Number && size.TryGetInt32(out int value) ? value : 0)];
    }

    private static void WriteWindowSize(Utf8JsonWriter writer, WindowSize windowSize)
    {
        writer.WriteStartObject(WindowKey);
        writer.WriteNumber(WindowWidthKey, windowSize.Width);
        writer.WriteNumber(WindowHeightKey, windowSize.Height);
        writer.WriteBoolean(WindowMaximizedKey, windowSize.IsMaximized);
        writer.WriteEndObject();
    }

    private static WindowSize? ReadWindowSize(JsonElement root)
    {
        if (!root.TryGetProperty(WindowKey, out JsonElement window) || window.ValueKind != JsonValueKind.Object)
            return null;

        return TryGetDouble(window, WindowWidthKey) is double width and > 0 && TryGetDouble(window, WindowHeightKey) is double height and > 0
            ? new WindowSize(width, height, TryGetBoolean(window, WindowMaximizedKey) ?? false)
            : null;
    }

    private static T? TryGetEnum<T>(JsonElement element, string key) where T : struct, Enum =>
        element.TryGetProperty(key, out JsonElement value) && value.ValueKind == JsonValueKind.String && Enum.TryParse(value.GetString(), ignoreCase: true, out T parsed) && Enum.IsDefined(parsed)
            ? parsed
            : null;

    private static int? TryGetInt32(JsonElement element, string key) =>
        element.TryGetProperty(key, out JsonElement value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out int number) ? number : null;

    private static double? TryGetDouble(JsonElement element, string key) =>
        element.TryGetProperty(key, out JsonElement value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;

    private static bool? TryGetBoolean(JsonElement element, string key) =>
        element.TryGetProperty(key, out JsonElement value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False ? value.GetBoolean() : null;
}
