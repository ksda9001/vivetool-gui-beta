using ViVeManager.Core.Localization;
using ViVeManager.Infrastructure.Localization;
using ViVeManager.Infrastructure.Settings;

namespace ViVeManager.App.ViewModels;

public sealed record LanguageOption(string Label, string Tag);

public sealed class SettingsViewModel : ViewModelBase
{
    private readonly AppSettingsStore settingsStore;
    private readonly ILocalizationService localization;
    private LanguageOption selectedLanguage;
    private AppTheme selectedTheme;
    private bool confirmChanges = true;
    private bool allowElevatedScan = true;
    private string importPath = string.Empty;
    private string status = string.Empty;

    public SettingsViewModel(
        AppSettingsStore settingsStore,
        ILocalizationService localization,
        AppSettings initialSettings)
    {
        this.settingsStore = settingsStore;
        this.localization = localization;
        Languages = [new("English", "en-US"), new("简体中文", "zh-CN")];
        selectedLanguage = Languages.First(option => option.Tag == localization.CurrentLanguage);
        Themes = Enum.GetValues<AppTheme>();
        selectedTheme = initialSettings.Theme;
        confirmChanges = initialSettings.ConfirmChanges;
        allowElevatedScan = initialSettings.AllowElevatedScan;
        SaveCommand = new(SaveAsync, onError: SetError);
        ImportCommand = new(ImportAsync, () => !string.IsNullOrWhiteSpace(ImportPath), SetError);
        localization.LanguageChanged += RefreshLocalizedProperties;
    }

    public IReadOnlyList<LanguageOption> Languages { get; }
    public IReadOnlyList<AppTheme> Themes { get; }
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
    public AppTheme SelectedTheme { get => selectedTheme; set => SetProperty(ref selectedTheme, value); }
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

    private async Task SaveAsync()
    {
        await localization.SetLanguageAsync(SelectedLanguage.Tag, CancellationToken.None);
        await settingsStore.SaveAsync(new(SelectedLanguage.Tag, SelectedTheme, ConfirmChanges,
            AllowElevatedScan), CancellationToken.None);
        Status = localization.Get("Operation.Success");
    }

    private async Task ImportAsync()
    {
        var json = await File.ReadAllTextAsync(ImportPath, CancellationToken.None);
        await localization.ImportAsync(json, CancellationToken.None);
        Status = localization.Get("Operation.Success");
    }

    private void SetError(Exception exception) => Status = exception.Message;
}
