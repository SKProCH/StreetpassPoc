using Android.Content;
using Android.Content.PM;
using Android.OS;
using Android.Provider;
using Streetpass.App;
using Application = Android.App.Application;
using Permission = Android.Content.PM.Permission;

namespace Streetpass.Android;

// Activity, service, receiver and BLE result handling all use the main thread.
internal sealed class AndroidEncounterMonitor : IEncounterMonitor
{
    internal static readonly string[] BluetoothPermissions =
    [
        global::Android.Manifest.Permission.BluetoothScan,
        global::Android.Manifest.Permission.BluetoothAdvertise,
        global::Android.Manifest.Permission.BluetoothConnect
    ];

    private static AndroidEncounterMonitor? instance;
    private readonly Context context;
    private readonly ISharedPreferences preferences;
    private readonly EncounterJournal journal;
    private readonly PowerManager power;
    private string status = "Off";

    private AndroidEncounterMonitor(Context context)
    {
        this.context = context;
        preferences = context.GetSharedPreferences("streetpass", FileCreationMode.Private)!;
        power = (PowerManager)context.GetSystemService(Context.PowerService)!;
        journal = new EncounterJournal(Path.Combine(context.FilesDir!.AbsolutePath, "encounters.json"));
        if (Enabled)
            status = "Background service is not running";
    }

    internal static AndroidEncounterMonitor Get(Context _) => instance ??= new(Application.Context);

    internal MainActivity? Activity { get; set; }
    internal bool ServiceRunning { get; set; }
    internal bool HasBluetoothPermissions => Array.TrueForAll(BluetoothPermissions,
        permission => context.CheckSelfPermission(permission) == Permission.Granted);

    public bool Enabled => preferences.GetBoolean("enabled", false);
    public string Status => journal.Error is { } error ? $"{status}\n{error}" : status;
    public string BatteryStatus => power.IsIgnoringBatteryOptimizations(context.PackageName!)
        ? "Battery optimization is disabled"
        : "Battery optimization is enabled";
    public IReadOnlyList<Encounter> Encounters => journal.Entries;
    public event Action? Changed;

    public void SetEnabled(bool enabled)
    {
        if (!enabled)
        {
            preferences.Edit()!.PutBoolean("enabled", false)!.Commit();
            context.StopService(new Intent(context, typeof(EncounterService)));
            SetStatus("Off");
            return;
        }

        if (!HasBluetoothPermissions)
        {
            Activity?.RequestNearbyPermissions();
            Refresh();
            return;
        }

        preferences.Edit()!.PutBoolean("enabled", true)!.Commit();
        TryStart();
        Activity?.RequestNotificationsIfNeeded();
    }

    internal void TryStart()
    {
        if (!Enabled)
            return;
        if (!HasBluetoothPermissions)
        {
            SetStatus("Nearby devices permission is missing");
            return;
        }

        try
        {
            context.StartForegroundService(new Intent(context, typeof(EncounterService)));
            if (!ServiceRunning)
                SetStatus("Starting…");
        }
        catch (Java.Lang.IllegalStateException)
        {
            SetStatus("Android did not allow background startup");
        }
        catch (Java.Lang.SecurityException)
        {
            SetStatus("Background service permission is missing");
        }
    }

    public void OpenBatterySettings() => context.StartActivity(new Intent(Settings.ActionIgnoreBatteryOptimizationSettings)
        .SetFlags(ActivityFlags.NewTask));

    internal void SetStatus(string value)
    {
        status = value;
        Refresh();
    }

    internal void Refresh() => Changed?.Invoke();

    internal void Record(DateTimeOffset seenAt, string id)
    {
        if (journal.Record(seenAt, id))
            Refresh();
    }
}
