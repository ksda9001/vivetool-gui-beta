using Microsoft.UI.Xaml.Controls;
using ViVeManager.App.ViewModels;

namespace ViVeManager.App.Views;

public sealed partial class AboutPage : Page
{
    public AboutPage(AboutViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        DataContext = ViewModel;
    }

    public AboutViewModel ViewModel { get; }
}
