using Microsoft.UI.Xaml.Controls;
using ViVeManager.App.ViewModels;

namespace ViVeManager.App.Views;

public sealed partial class SettingsPage : Page
{
    public SettingsPage(SettingsViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        DataContext = ViewModel;
    }

    public SettingsViewModel ViewModel { get; }
}
