using System.Globalization;
using ViVeManager.App.ViewModels;
using ViVeManager.Core.History;
using ViVeManager.Infrastructure.Broker;
using ViVeManager.Infrastructure.Diagnostics;
using ViVeManager.Infrastructure.History;
using ViVeManager.Infrastructure.Localization;
using ViVeManager.Infrastructure.Operations;
using ViVeManager.Infrastructure.Settings;
using ViVeManager.Infrastructure.Storage;
using ViVeManager.Interop;

namespace ViVeManager.App;

public sealed class AppServices
{
    public AppServices()
    {
        var root = AppDataPaths.GetRoot();
        SettingsStore = new AppSettingsStore(Path.Combine(root, "settings-v1.json"));
        var savedSettings = SettingsStore.LoadAsync(CancellationToken.None).GetAwaiter().GetResult();
        var cultureLanguage = CultureInfo.CurrentUICulture.Name.StartsWith("zh", StringComparison.OrdinalIgnoreCase)
            ? "zh-CN"
            : "en-US";
        var initialLanguage = savedSettings.Language is "en-US" or "zh-CN"
            ? savedSettings.Language
            : cultureLanguage;
        Localization = new JsonLocalizationService(
            Path.Combine(AppContext.BaseDirectory, "Localization"),
            Path.Combine(root, "Languages"),
            initialLanguage);
        HistoryStore = new JsonLinesHistoryStore(Path.Combine(root, "history-v1.jsonl"));
        var nativeStore = new NativeFeatureStore();
        var broker = new BrokerLauncher(Path.Combine(AppContext.BaseDirectory, "ViVeManager.Broker.exe"));
        Operations = new FeatureOperationService(nativeStore, broker, HistoryStore,
            new SystemClock(), new WindowsEnvironmentInfo());

        Features = new FeaturesViewModel(Operations, Localization, savedSettings.ConfirmChanges,
            savedSettings.AllowElevatedScan);
        History = new HistoryViewModel(HistoryStore, Operations, Localization);
        Settings = new SettingsViewModel(SettingsStore, Localization, savedSettings,
            value => Features.AllowElevatedScan = value);
        Settings.SettingsSaved += settings => Features.ConfirmChanges = settings.ConfirmChanges;
        About = new AboutViewModel(Localization);
        Main = new MainViewModel(Localization, Features);
    }

    public JsonLocalizationService Localization { get; }
    public AppSettingsStore SettingsStore { get; }
    public IHistoryStore HistoryStore { get; }
    public FeatureOperationService Operations { get; }
    public MainViewModel Main { get; }
    public FeaturesViewModel Features { get; }
    public HistoryViewModel History { get; }
    public SettingsViewModel Settings { get; }
    public AboutViewModel About { get; }
}
