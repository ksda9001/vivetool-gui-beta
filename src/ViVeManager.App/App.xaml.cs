using Microsoft.UI.Xaml;

namespace ViVeManager.App;

public partial class App : Application
{
    private Window? window;

    public App()
    {
        InitializeComponent();
    }

    public static AppServices Services { get; private set; } = null!;

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Services = new AppServices();
        window = new MainWindow(Services);
        window.Activate();
    }
}
