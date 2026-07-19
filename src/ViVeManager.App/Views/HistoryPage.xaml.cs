using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using ViVeManager.App.ViewModels;

namespace ViVeManager.App.Views;

public sealed partial class HistoryPage : Page
{
    public HistoryPage(HistoryViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        DataContext = ViewModel;
        Loaded += OnLoaded;
    }

    public HistoryViewModel ViewModel { get; }

    private async void OnLoaded(object sender, RoutedEventArgs args) => await ViewModel.RefreshAsync();
}
