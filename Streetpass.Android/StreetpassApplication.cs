using Android.App;
using Android.Runtime;
using Avalonia;
using Avalonia.Android;
using AvaloniaApp = Streetpass.App.App;

namespace Streetpass.Android;

[Application]
public sealed class StreetpassApplication(nint handle, JniHandleOwnership ownership)
    : AvaloniaAndroidApplication<AvaloniaApp>(handle, ownership)
{
    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        AvaloniaApp.Monitor = AndroidEncounterMonitor.Get(this);
        return base.CustomizeAppBuilder(builder);
    }
}
