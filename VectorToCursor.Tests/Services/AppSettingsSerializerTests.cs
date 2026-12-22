using System.Text.Json;
using VectorToCursor.Conversion;
using VectorToCursor.Cursors;
using VectorToCursor.Domain;
using VectorToCursor.Services.Settings;

namespace VectorToCursor.Tests.Services;

public sealed class AppSettingsSerializerTests
{
    [Fact]
    public void Deserialize_WhatWasSerialized_GivesTheSameSettings()
    {
        CursorSizes.TryCreate([24, 40], out CursorSizes? sizes);
        AppSettings settings = new()
        {
            Output = new OutputOptions(sizes!, CursorImageFormat.Png, new BleedPercentage(7.5), new FrameRate(60)),
            Theme = AppTheme.Dark,
            UiScalePercent = 125,
            CheckForUpdatesOnStartup = false,
            InstallUpdatesAutomatically = false,
            WindowSize = new WindowSize(1000, 700, IsMaximized: true),
        };

        Assert.Equal(settings, AppSettingsSerializer.Deserialize(AppSettingsSerializer.Serialize(settings)));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("""{ "output": 1, "theme": 2, "uiScalePercent": "big", "checkForUpdatesOnStartup": "no", "installUpdatesAutomatically": null, "window": [] }""")]
    [InlineData("""{ "output": { "sizes": [], "imageFormat": "gif", "edgeColorPercent": 900, "framesPerSecond": 7 }, "theme": "blue", "uiScalePercent": -1, "window": { "width": 0, "height": 10 } }""")]
    [InlineData("""{ "output": { "sizes": [32, "48"] }, "theme": "7" }""")]
    public void Deserialize_MissingOrUnusableValues_GivesDefaults(string json)
    {
        Assert.Equal(new AppSettings(), AppSettingsSerializer.Deserialize(json));
    }

    [Theory]
    [InlineData("")]
    [InlineData("theme = dark")]
    public void Deserialize_NoJson_ThrowsJsonException(string json)
    {
        Assert.ThrowsAny<JsonException>(() => AppSettingsSerializer.Deserialize(json));
    }
}
