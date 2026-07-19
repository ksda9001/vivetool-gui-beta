using System.Text.Json.Serialization;

namespace ViVeManager.Infrastructure.Localization;

public sealed record LanguagePack(
    int SchemaVersion,
    string LanguageTag,
    string DisplayName,
    Dictionary<string, string> Strings);

public sealed class LanguagePackValidationException(string message) : Exception(message);

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    WriteIndented = true,
    GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(LanguagePack))]
public sealed partial class LanguagePackJsonContext : JsonSerializerContext;
