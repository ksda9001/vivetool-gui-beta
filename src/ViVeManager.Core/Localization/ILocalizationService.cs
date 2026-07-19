namespace ViVeManager.Core.Localization;

public interface ILocalizationService
{
    string CurrentLanguage { get; }

    event EventHandler? LanguageChanged;

    string Get(string key);

    Task SetLanguageAsync(string languageTag, CancellationToken cancellationToken);

    Task ImportAsync(string json, CancellationToken cancellationToken);
}
