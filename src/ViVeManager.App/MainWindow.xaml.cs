using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ViVeManager.App.ViewModels;
using ViVeManager.App.Views;
using ViVeManager.Core.Features;
using ViVeManager.Infrastructure.Settings;

namespace ViVeManager.App;

public sealed partial class MainWindow : Window
{
    private readonly AppServices services;

    public MainWindow(AppServices services)
    {
        this.services = services;
        ViewModel = services.Main;
        InitializeComponent();
        services.Features.ConfirmMutationAsync = ConfirmMutationAsync;
        services.Settings.SettingsSaved += settings => ApplyTheme(settings.Theme);
        ApplyTheme(services.Settings.SelectedTheme.Value);
        Title = ViewModel.AppName;
        Navigation.SelectedItem = Navigation.MenuItems[0];
        ShowFeatures();
    }

    public MainViewModel ViewModel { get; }

    private void Navigation_SelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItemContainer?.Tag is not string tag)
        {
            return;
        }

        ContentFrame.Content = tag switch
        {
            "features" => new FeaturesPage(services.Features),
            "history" => new HistoryPage(services.History),
            "settings" => new SettingsPage(services.Settings),
            "about" => new AboutPage(services.About),
            _ => ContentFrame.Content,
        };
    }

    private void BasicModeButton_Click(object sender, RoutedEventArgs args)
    {
        BasicModeButton.IsChecked = true;
        AdvancedModeButton.IsChecked = false;
        ViewModel.SetMode(UserMode.Basic);
    }

    private void AdvancedModeButton_Click(object sender, RoutedEventArgs args)
    {
        BasicModeButton.IsChecked = false;
        AdvancedModeButton.IsChecked = true;
        ViewModel.SetMode(UserMode.Advanced);
    }

    private async Task<bool> ConfirmMutationAsync()
    {
        var dialog = new ContentDialog
        {
            XamlRoot = Content.XamlRoot,
            Title = services.Localization.Get("Confirm.Title"),
            Content = services.Localization.Get("Confirm.Warning"),
            PrimaryButtonText = services.Localization.Get("Action.Confirm"),
            CloseButtonText = services.Localization.Get("Action.Cancel"),
            DefaultButton = ContentDialogButton.Primary,
        };
        return await dialog.ShowAsync() == ContentDialogResult.Primary;
    }

    private void ApplyTheme(AppTheme theme)
    {
        if (Content is FrameworkElement root)
        {
            root.RequestedTheme = theme switch
            {
                AppTheme.Light => ElementTheme.Light,
                AppTheme.Dark => ElementTheme.Dark,
                _ => ElementTheme.Default,
            };
        }
    }

    private void ShowFeatures() => ContentFrame.Content = new FeaturesPage(services.Features);
}
