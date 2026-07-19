using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ViVeManager.Core.Localization;

namespace ViVeManager.Infrastructure.Localization;

public sealed partial class JsonLocalizationService : ILocalizationService
{
    private const int MaxPackBytes = 512 * 1024;
    private const int MaxKeys = 2048;
    private const int MaxKeyLength = 128;
    private const int MaxValueLength = 4096;
    private readonly string importedDirectory;
    private readonly Dictionary<string, LanguagePack> packs = new(StringComparer.OrdinalIgnoreCase);

    public JsonLocalizationService(
        string builtInDirectory,
        string importedDirectory,
        string initialLanguage)
    {
        this.importedDirectory = importedDirectory;
        LoadDirectory(builtInDirectory);
        LoadDirectory(importedDirectory);
        if (!packs.ContainsKey("en-US"))
        {
            throw new InvalidOperationException("The required en-US language pack is missing.");
        }

        CurrentLanguage = packs.ContainsKey(initialLanguage) ? initialLanguage : "en-US";
    }

    public string CurrentLanguage { get; private set; }
    public IReadOnlyList<InstalledLanguage> InstalledLanguages => packs.Values
        .Select(pack => new InstalledLanguage(pack.LanguageTag, pack.DisplayName))
        .OrderBy(pack => pack.DisplayName, StringComparer.CurrentCultureIgnoreCase)
        .ToArray();

    public event EventHandler? LanguageChanged;

    public string Get(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        if (packs[CurrentLanguage].Strings.TryGetValue(key, out var value))
        {
            return value;
        }

        return packs["en-US"].Strings.GetValueOrDefault(key) ?? $"[{key}]";
    }

    public Task SetLanguageAsync(string languageTag, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!packs.ContainsKey(languageTag))
        {
            throw new LanguagePackValidationException($"Language pack '{languageTag}' is not installed.");
        }

        if (!string.Equals(CurrentLanguage, languageTag, StringComparison.OrdinalIgnoreCase))
        {
            CurrentLanguage = packs.Keys.First(tag =>
                string.Equals(tag, languageTag, StringComparison.OrdinalIgnoreCase));
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }

        return Task.CompletedTask;
    }

    public async Task ImportAsync(string json, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(json);
        cancellationToken.ThrowIfCancellationRequested();
        var pack = ParseAndValidate(json);
        Directory.CreateDirectory(importedDirectory);
        var destination = Path.Combine(importedDirectory, pack.LanguageTag + ".json");
        var temporary = destination + ".tmp";
        var normalized = JsonSerializer.Serialize(pack, LanguagePackJsonContext.Default.LanguagePack);
        await File.WriteAllTextAsync(temporary, normalized, new UTF8Encoding(false), cancellationToken);
        File.Move(temporary, destination, overwrite: true);
        packs[pack.LanguageTag] = pack;
    }

    private void LoadDirectory(string directory)
    {
        if (!Directory.Exists(directory))
        {
            return;
        }

        foreach (var file in Directory.EnumerateFiles(directory, "*.json", SearchOption.TopDirectoryOnly))
        {
            var pack = ParseAndValidate(File.ReadAllText(file));
            packs[pack.LanguageTag] = pack;
        }
    }

    private static LanguagePack ParseAndValidate(string json)
    {
        if (Encoding.UTF8.GetByteCount(json) > MaxPackBytes)
        {
            throw new LanguagePackValidationException("Language pack exceeds 512 KiB.");
        }

        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow,
                MaxDepth = 8,
            });
            ValidateNoDuplicateKeys(document.RootElement);
            var pack = document.RootElement.Deserialize(LanguagePackJsonContext.Default.LanguagePack)
                ?? throw new LanguagePackValidationException("Language pack is empty.");
            Validate(pack);
            return pack;
        }
        catch (JsonException exception)
        {
            throw new LanguagePackValidationException("Language pack JSON is invalid: " + exception.Message);
        }
    }

    private static void Validate(LanguagePack pack)
    {
        if (pack.SchemaVersion != 1)
        {
            throw new LanguagePackValidationException("Only language-pack schema version 1 is supported.");
        }

        if (!LanguageTagPattern().IsMatch(pack.LanguageTag) || pack.LanguageTag.Length > 64)
        {
            throw new LanguagePackValidationException("Language tag is invalid.");
        }

        if (string.IsNullOrWhiteSpace(pack.DisplayName) || pack.DisplayName.Length > 128 ||
            ContainsMarkup(pack.DisplayName))
        {
            throw new LanguagePackValidationException("Display name is invalid.");
        }

        if (pack.Strings.Count > MaxKeys)
        {
            throw new LanguagePackValidationException("Language pack contains too many keys.");
        }

        foreach (var (key, value) in pack.Strings)
        {
            if (string.IsNullOrWhiteSpace(key) || key.Length > MaxKeyLength || ContainsMarkup(key))
            {
                throw new LanguagePackValidationException($"Language key '{key}' is invalid.");
            }

            if (value.Length > MaxValueLength || ContainsMarkup(value))
            {
                throw new LanguagePackValidationException($"Language value for '{key}' is invalid.");
            }
        }
    }

    private static void ValidateNoDuplicateKeys(JsonElement root)
    {
        if (!root.TryGetProperty("strings", out var strings) || strings.ValueKind != JsonValueKind.Object)
        {
            throw new LanguagePackValidationException("Language pack strings object is required.");
        }

        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var property in strings.EnumerateObject())
        {
            if (!keys.Add(property.Name))
            {
                throw new LanguagePackValidationException($"Duplicate language key '{property.Name}'.");
            }

            if (property.Value.ValueKind != JsonValueKind.String)
            {
                throw new LanguagePackValidationException($"Language value for '{property.Name}' must be a string.");
            }
        }
    }

    private static bool ContainsMarkup(string value) =>
        value.Contains('<', StringComparison.Ordinal) ||
        value.Contains('>', StringComparison.Ordinal) ||
        value.Contains('\0', StringComparison.Ordinal);

    [GeneratedRegex("^[A-Za-z]{2,8}(?:-[A-Za-z0-9]{1,8})*$", RegexOptions.CultureInvariant)]
    private static partial Regex LanguageTagPattern();
}
