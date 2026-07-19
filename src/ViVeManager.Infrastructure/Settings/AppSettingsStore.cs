using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ViVeManager.Infrastructure.Settings;

public enum AppTheme
{
    System,
    Light,
    Dark,
}

public sealed record AppSettings(
    string Language,
    AppTheme Theme,
    bool ConfirmChanges,
    bool AllowElevatedScan)
{
    public static AppSettings Default { get; } = new("system", AppTheme.System, true, true);
}

public sealed class AppSettingsStore(string path)
{
    public async Task<AppSettings> LoadAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return AppSettings.Default;
        }

        await using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
            4096, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return await JsonSerializer.DeserializeAsync(stream, AppSettingsJsonContext.Default.AppSettings,
            cancellationToken) ?? AppSettings.Default;
    }

    public async Task SaveAsync(AppSettings settings, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporary = path + ".tmp";
        var json = JsonSerializer.Serialize(settings, AppSettingsJsonContext.Default.AppSettings);
        await File.WriteAllTextAsync(temporary, json, new UTF8Encoding(false), cancellationToken);
        File.Move(temporary, path, overwrite: true);
    }
}

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(AppSettings))]
public sealed partial class AppSettingsJsonContext : JsonSerializerContext;
