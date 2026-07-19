using Microsoft.UI.Xaml.Controls;
using ViVeManager.App.ViewModels;

namespace ViVeManager.App.Views;

public sealed partial class FeaturesPage : Page
{
    public FeaturesPage(FeaturesViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        DataContext = ViewModel;
    }

    public FeaturesViewModel ViewModel { get; }
}
