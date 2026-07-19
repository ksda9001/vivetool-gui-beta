using System.Reflection;
using System.Runtime.InteropServices;
using ViVeManager.Core.Localization;

namespace ViVeManager.App.ViewModels;

public sealed class AboutViewModel : ViewModelBase
{
    private readonly ILocalizationService localization;

    public AboutViewModel(ILocalizationService localization)
    {
        this.localization = localization;
        localization.LanguageChanged += RefreshLocalizedProperties;
    }

    public string Title => localization.Get("About.Title");
    public string Unofficial => localization.Get("About.Unofficial");
    public string Offline => localization.Get("About.Offline");
    public string License => localization.Get("About.License");
    public string Restart => localization.Get("About.Restart");
    public string Version => $"{localization.Get("About.Version")}: " +
        (Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "0.0.0");
    public string Environment => $"Windows {System.Environment.OSVersion.Version} · {RuntimeInformation.ProcessArchitecture}";
    public string SourceUrl => "https://github.com/thebookisclosed/ViVe";
}
