using ViVeManager.Core.Features;
using ViVeManager.Core.Localization;

namespace ViVeManager.App.ViewModels;

public sealed class MainViewModel : ViewModelBase
{
    private readonly ILocalizationService localization;
    private readonly FeaturesViewModel features;

    public MainViewModel(ILocalizationService localization, FeaturesViewModel features)
    {
        this.localization = localization;
        this.features = features;
        localization.LanguageChanged += RefreshLocalizedProperties;
    }

    public string AppName => localization.Get("App.Name");
    public string FeaturesLabel => localization.Get("Nav.Features");
    public string HistoryLabel => localization.Get("Nav.History");
    public string SettingsLabel => localization.Get("Nav.Settings");
    public string AboutLabel => localization.Get("Nav.About");
    public string BasicLabel => localization.Get("Mode.Basic");
    public string AdvancedLabel => localization.Get("Mode.Advanced");

    public void SetMode(UserMode mode)
    {
        features.Mode = mode;
        OnPropertyChanged(nameof(IsBasic));
        OnPropertyChanged(nameof(IsAdvanced));
    }

    public bool IsBasic => features.Mode == UserMode.Basic;
    public bool IsAdvanced => features.Mode == UserMode.Advanced;
}
