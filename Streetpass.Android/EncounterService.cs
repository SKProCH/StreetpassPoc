using Android.App;
using Android.Bluetooth;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace Streetpass.Android;

[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeConnectedDevice)]
public sealed class EncounterService : Service
{
    private const string ChannelId = "streetpass_monitor";
    private const string StopAction = "app.streetpass.poc.STOP";
    private const int NotificationId = 1;
    private AndroidEncounterMonitor monitor = null!;
    private BluetoothReceiver? receiver;
    private BleSession? session;

    public override void OnCreate()
    {
        base.OnCreate();
        monitor = AndroidEncounterMonitor.Get(this);
    }

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        if (intent?.Action == StopAction)
        {
            monitor.SetEnabled(false);
            StopSelf();
            return StartCommandResult.NotSticky;
        }

        if (!monitor.Enabled || !monitor.HasBluetoothPermissions)
        {
            monitor.SetStatus(monitor.Enabled ? "Nearby devices permission is missing" : "Off");
            StopSelf();
            return StartCommandResult.NotSticky;
        }

        try
        {
            StartForeground(NotificationId, BuildNotification(), ForegroundService.TypeConnectedDevice);
        }
        catch (Java.Lang.SecurityException)
        {
            monitor.SetStatus("Background service permission is missing");
            StopSelf();
            return StartCommandResult.NotSticky;
        }

        monitor.ServiceRunning = true;
        if (receiver is null)
        {
            receiver = new BluetoothReceiver(UpdateBluetooth);
            // Some devices deliver Bluetooth broadcasts from a privileged non-system UID.
            using var filter = new IntentFilter(BluetoothAdapter.ActionStateChanged);
            if (OperatingSystem.IsAndroidVersionAtLeast(33))
                RegisterReceiver(receiver, filter, ReceiverFlags.Exported);
            else
                RegisterReceiver(receiver, filter);
        }
        UpdateBluetooth();
        return StartCommandResult.Sticky;
    }

    private void UpdateBluetooth()
    {
        if (!monitor.Enabled)
            return;

        try
        {
            var adapter = (GetSystemService(BluetoothService) as BluetoothManager)?.Adapter;
            if (adapter?.State != State.On || !monitor.HasBluetoothPermissions)
            {
                EndSession();
                monitor.SetStatus(!monitor.HasBluetoothPermissions ? "Nearby devices permission is missing" :
                    adapter is null ? "Bluetooth is unavailable" : "Waiting for Bluetooth to be enabled");
                return;
            }

            if (session is not null)
                return;

            var scanner = adapter.BluetoothLeScanner;
            var advertiser = adapter.BluetoothLeAdvertiser;
            if (scanner is null || advertiser is null)
            {
                monitor.SetStatus("This phone does not support BLE advertising and scanning");
                return;
            }

            session = new BleSession(scanner, advertiser, monitor);
            session.Start();
        }
        catch (Java.Lang.SecurityException)
        {
            EndSession();
            monitor.SetStatus("Nearby devices permission is missing");
        }
    }

    private void EndSession()
    {
        session?.Dispose();
        session = null;
    }

    private Notification BuildNotification()
    {
        var manager = (NotificationManager)GetSystemService(NotificationService)!;
        manager.CreateNotificationChannel(new NotificationChannel(ChannelId, "Background discovery", NotificationImportance.Low));
        var open = PendingIntent.GetActivity(this, 0, new Intent(this, typeof(MainActivity)), PendingIntentFlags.Immutable);
        var stop = PendingIntent.GetService(this, 1, new Intent(this, typeof(EncounterService)).SetAction(StopAction), PendingIntentFlags.Immutable);

        return new Notification.Builder(this, ChannelId)
            .SetSmallIcon(Resource.Drawable.ic_streetpass)
            .SetContentTitle("StreetPass")
            .SetContentText("Background discovery is enabled")
            .SetContentIntent(open)
            .SetOngoing(true)
            .AddAction(new Notification.Action.Builder(null, "Turn Off", stop).Build())
            .Build();
    }

    public override IBinder? OnBind(Intent? intent) => null;

    public override void OnDestroy()
    {
        EndSession();
        if (receiver is not null)
        {
            UnregisterReceiver(receiver);
            receiver.Dispose();
        }
        if (monitor.ServiceRunning)
            monitor.SetStatus(monitor.Enabled ? "Background service stopped" : "Off");
        monitor.ServiceRunning = false;
        base.OnDestroy();
    }

    private sealed class BluetoothReceiver(Action changed) : BroadcastReceiver
    {
        public override void OnReceive(Context? context, Intent? intent)
        {
            if (intent?.Action == BluetoothAdapter.ActionStateChanged)
                changed();
        }
    }
}
