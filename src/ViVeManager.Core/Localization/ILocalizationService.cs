namespace ViVeManager.Core.Localization;

public sealed record InstalledLanguage(string LanguageTag, string DisplayName);

public interface ILocalizationService
{
    string CurrentLanguage { get; }
    IReadOnlyList<InstalledLanguage> InstalledLanguages { get; }

    event EventHandler? LanguageChanged;

    string Get(string key);

    Task SetLanguageAsync(string languageTag, CancellationToken cancellationToken);

    Task ImportAsync(string json, CancellationToken cancellationToken);
}
