using System.Collections.ObjectModel;
using ViVeManager.Core.Localization;
using ViVeManager.Infrastructure.Localization;
using ViVeManager.Infrastructure.Settings;

namespace ViVeManager.App.ViewModels;

public sealed record LanguageOption(string Label, string Tag);
public sealed record ThemeOption(string Label, AppTheme Value);

public sealed class SettingsViewModel : ViewModelBase
{
    private readonly AppSettingsStore settingsStore;
    private readonly ILocalizationService localization;
    private readonly Action<bool> elevatedScanChanged;
    private LanguageOption selectedLanguage = null!;
    private ThemeOption selectedTheme = null!;
    private bool confirmChanges = true;
    private bool allowElevatedScan = true;
    private string importPath = string.Empty;
    private string status = string.Empty;

    public SettingsViewModel(
        AppSettingsStore settingsStore,
        ILocalizationService localization,
        AppSettings initialSettings,
        Action<bool> elevatedScanChanged)
    {
        this.settingsStore = settingsStore;
        this.localization = localization;
        this.elevatedScanChanged = elevatedScanChanged;
        RebuildLanguages(localization.CurrentLanguage);
        RebuildThemes(initialSettings.Theme);
        confirmChanges = initialSettings.ConfirmChanges;
        allowElevatedScan = initialSettings.AllowElevatedScan;
        SaveCommand = new(SaveAsync, onError: SetError);
        ImportCommand = new(ImportAsync, () => !string.IsNullOrWhiteSpace(ImportPath), SetError);
        localization.LanguageChanged += OnLanguageChanged;
    }

    public ObservableCollection<LanguageOption> Languages { get; } = [];
    public ObservableCollection<ThemeOption> Themes { get; } = [];
    public AsyncCommand SaveCommand { get; }
    public AsyncCommand ImportCommand { get; }
    public string Title => localization.Get("Nav.Settings");
    public string LanguageLabel => localization.Get("Settings.Language");
    public string ThemeLabel => localization.Get("Settings.Theme");
    public string ConfirmLabel => localization.Get("Settings.Confirm");
    public string ElevatedScanLabel => localization.Get("Settings.ElevatedScan");
    public string ImportLabel => localization.Get("Settings.Language.Import");
    public string SaveLabel => localization.Get("Action.Confirm");
    public string Status { get => status; private set => SetProperty(ref status, value); }

    public LanguageOption SelectedLanguage { get => selectedLanguage; set => SetProperty(ref selectedLanguage, value); }
    public ThemeOption SelectedTheme { get => selectedTheme; set => SetProperty(ref selectedTheme, value); }
    public bool ConfirmChanges { get => confirmChanges; set => SetProperty(ref confirmChanges, value); }
    public bool AllowElevatedScan { get => allowElevatedScan; set => SetProperty(ref allowElevatedScan, value); }
    public string ImportPath
    {
        get => importPath;
        set
        {
            if (SetProperty(ref importPath, value ?? string.Empty))
            {
                ImportCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public event Action<AppSettings>? SettingsSaved;

    private async Task SaveAsync()
    {
        await localization.SetLanguageAsync(SelectedLanguage.Tag, CancellationToken.None);
        var settings = new AppSettings(SelectedLanguage.Tag, SelectedTheme.Value, ConfirmChanges,
            AllowElevatedScan);
        await settingsStore.SaveAsync(settings, CancellationToken.None);
        elevatedScanChanged(AllowElevatedScan);
        SettingsSaved?.Invoke(settings);
        Status = localization.Get("Operation.Success");
    }

    private async Task ImportAsync()
    {
        var json = await File.ReadAllTextAsync(ImportPath, CancellationToken.None);
        await localization.ImportAsync(json, CancellationToken.None);
        RebuildLanguages(SelectedLanguage.Tag);
        Status = localization.Get("Operation.Success");
    }

    private void OnLanguageChanged(object? sender, EventArgs args)
    {
        var selectedThemeValue = SelectedTheme.Value;
        RebuildLanguages(localization.CurrentLanguage);
        RebuildThemes(selectedThemeValue);
        RefreshLocalizedProperties(sender, args);
    }

    private void RebuildLanguages(string selectedTag)
    {
        Languages.Clear();
        foreach (var language in localization.InstalledLanguages)
        {
            Languages.Add(new(language.DisplayName, language.LanguageTag));
        }
        SelectedLanguage = Languages.First(option =>
            string.Equals(option.Tag, selectedTag, StringComparison.OrdinalIgnoreCase));
    }

    private void RebuildThemes(AppTheme selectedValue)
    {
        Themes.Clear();
        Themes.Add(new(localization.Get("Settings.Theme.System"), AppTheme.System));
        Themes.Add(new(localization.Get("Settings.Theme.Light"), AppTheme.Light));
        Themes.Add(new(localization.Get("Settings.Theme.Dark"), AppTheme.Dark));
        SelectedTheme = Themes.First(option => option.Value == selectedValue);
    }

    private void SetError(Exception exception) => Status = exception.Message;
}
