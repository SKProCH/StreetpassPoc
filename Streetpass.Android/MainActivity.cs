using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Avalonia.Android;

namespace Streetpass.Android;

[Activity(MainLauncher = true, Exported = true, Theme = "@style/Theme.AppCompat.Light.NoActionBar",
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public sealed class MainActivity : AvaloniaMainActivity
{
    private const int PermissionRequest = 1;
    private AndroidEncounterMonitor Monitor => AndroidEncounterMonitor.Get(this);

    protected override void OnResume()
    {
        base.OnResume();
        Monitor.Activity = this;
        if (Monitor.Enabled && !Monitor.ServiceRunning)
            Monitor.TryStart();
        Monitor.Refresh();
    }

    protected override void OnPause()
    {
        if (Monitor.Activity == this)
            Monitor.Activity = null;
        base.OnPause();
    }

    internal void RequestNearbyPermissions()
    {
        string[] permissions = OperatingSystem.IsAndroidVersionAtLeast(33)
            ? [.. AndroidEncounterMonitor.BluetoothPermissions, global::Android.Manifest.Permission.PostNotifications]
            : AndroidEncounterMonitor.BluetoothPermissions;
        RequestPermissions(permissions, PermissionRequest);
    }

    public override void OnRequestPermissionsResult(int requestCode, string[] permissions, Permission[] grantResults)
    {
        base.OnRequestPermissionsResult(requestCode, permissions, grantResults);
        if (requestCode != PermissionRequest)
            return;

        if (Monitor.HasBluetoothPermissions)
            Monitor.SetEnabled(true);
        else
            Monitor.SetStatus("Nearby devices permission is missing");
    }

    internal void RequestNotificationsIfNeeded()
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(33) &&
            CheckSelfPermission(global::Android.Manifest.Permission.PostNotifications) != Permission.Granted &&
            !PreferencesAskedForNotifications())
        {
            GetPreferences(FileCreationMode.Private)?.Edit()?.PutBoolean("askedNotifications", true)?.Apply();
            RequestPermissions([global::Android.Manifest.Permission.PostNotifications], 2);
        }
    }

    private bool PreferencesAskedForNotifications() =>
        GetPreferences(FileCreationMode.Private)?.GetBoolean("askedNotifications", false) == true;
}
