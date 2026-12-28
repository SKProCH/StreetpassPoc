using System.Security.Cryptography;
using Android.Bluetooth.LE;
using Android.OS;
using Java.Util;

namespace Streetpass.Android;

internal sealed class BleSession(BluetoothLeScanner scanner, BluetoothLeAdvertiser advertiser, AndroidEncounterMonitor monitor) : IDisposable
{
    private const byte Version = 1;
    private const int PacketLength = 9;
    private const long RotationMilliseconds = 15 * 60 * 1000;
    private static readonly ParcelUuid Protocol = new(UUID.FromString("906bcbb4-1cd2-4437-9a78-c9f064ca1e94")!);
    private readonly Handler main = new(Looper.MainLooper!);
    private ScanListener? scan;
    private AdvertiseListener? advertisement;
    private Java.Lang.Runnable? rotation;
    private string? ownId;
    private string? previousId;
    private bool active;

    public void Start()
    {
        active = true;
        scan = new ScanListener(this);
        rotation = new Java.Lang.Runnable(Rotate);
        monitor.SetStatus("Starting BLE…");
        // Service Data is the only AD structure: 16-byte UUID + version + 8-byte ID fit legacy advertising.
        using var filter = new ScanFilter.Builder().SetServiceData(Protocol, [Version])!.Build();
        using var settings = new ScanSettings.Builder().SetScanMode(global::Android.Bluetooth.LE.ScanMode.Balanced)!.Build();
        scanner.StartScan([filter!], settings, scan);
        Rotate();
    }

    private void Rotate()
    {
        if (!active)
            return;

        try
        {
            StopAdvertisement();
            var packet = new byte[PacketLength];
            packet[0] = Version;
            RandomNumberGenerator.Fill(packet.AsSpan(1));
            previousId = ownId;
            ownId = Convert.ToHexString(packet.AsSpan(1));
            advertisement = new AdvertiseListener(this);
            using var settings = new AdvertiseSettings.Builder()
                .SetAdvertiseMode(AdvertiseMode.Balanced)!
                .SetConnectable(false)!
                .Build();
            using var data = new AdvertiseData.Builder().AddServiceData(Protocol, packet)!.Build();
            advertiser.StartAdvertising(settings, data, advertisement);
        }
        catch (Java.Lang.SecurityException)
        {
            Fail("Nearby devices permission is missing");
        }
    }

    private void Found(ScanResult result)
    {
        if (!active || !monitor.Enabled)
            return;
        var packet = result.ScanRecord?.GetServiceData(Protocol);
        if (packet is not { Length: PacketLength } || packet[0] != Version)
            return;
        var id = Convert.ToHexString(packet.AsSpan(1));
        if (id != ownId && id != previousId)
            monitor.Record(DateTimeOffset.UtcNow, id);
    }

    private void Fail(string description)
    {
        Dispose();
        monitor.SetStatus(description);
    }

    private void StopAdvertisement()
    {
        if (advertisement is not { } listener)
            return;
        advertisement = null;
        advertiser.StopAdvertising(listener);
    }

    public void Dispose()
    {
        if (!active)
            return;
        active = false;
        if (rotation is not null)
        {
            main.RemoveCallbacks(rotation);
            rotation.Dispose();
            rotation = null;
        }
        try { StopAdvertisement(); }
        catch (Java.Lang.SecurityException) { /* Android revoked the permission. */ }
        if (scan is { } listener)
        {
            scan = null;
            try { scanner.StopScan(listener); }
            catch (Java.Lang.SecurityException) { /* Android revoked the permission. */ }
        }
    }

    private sealed class ScanListener(BleSession owner) : ScanCallback
    {
        public override void OnScanResult(ScanCallbackType callbackType, ScanResult? result)
        {
            if (result is not null)
                owner.Found(result);
        }

        public override void OnScanFailed(ScanFailure errorCode)
        {
            if (owner.active)
                owner.Fail($"BLE scan error: {errorCode}");
        }
    }

    private void AdvertisingStarted()
    {
        monitor.SetStatus("Running (BLE)");
        main.PostDelayed(rotation!, RotationMilliseconds);
    }

    private sealed class AdvertiseListener(BleSession owner) : AdvertiseCallback
    {
        public override void OnStartSuccess(AdvertiseSettings? settingsInEffect)
        {
            if (owner.active && owner.advertisement == this)
                owner.AdvertisingStarted();
        }

        public override void OnStartFailure(AdvertiseFailure errorCode)
        {
            if (owner.active && owner.advertisement == this)
                owner.Fail($"BLE advertising error: {errorCode}");
        }
    }
}
