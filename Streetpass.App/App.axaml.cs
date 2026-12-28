using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace Streetpass.App;

public sealed partial class App : Application
{
    public static IEncounterMonitor Monitor { get; set; } = null!;

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IActivityApplicationLifetime lifetime)
        {
            lifetime.MainViewFactory = () => new MainView { DataContext = new MainViewModel(Monitor) };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
