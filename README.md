# StreetPass POC

Android 12+, C# / .NET 11 / Avalonia MVVM. Offline discovery between two phones using BLE advertising and scanning. The latest 200 encounters are stored in the private `encounters.json` file.

## Build

Requires .NET SDK 11, JDK 21, and the Android SDK. For non-standard locations, pass `-p:AndroidSdkDirectory=...` and `-p:JavaSdkDirectory=...`.

```sh
dotnet workload restore Streetpass.slnx
dotnet build Streetpass.slnx -c Debug
```

The signed debug APK is located under `Streetpass.Android/bin/Debug/` in the target platform subfolder.

## Testing on Two Phones

1. Install the APK on both phones. On each phone, enable “Background Discovery” and allow nearby devices and notifications. If necessary, disable battery optimization for the app.
2. Move the phones out of range and lock their screens, then bring them close together. Open the app and check for an encounter on both devices. Multiple packets with the same ID within two minutes must not create additional entries.
3. Repeat after a long idle period and after rebooting: first unlock both phones without opening the app. Check that old encounters remain and new ones are recorded in the background.
4. Test turning Bluetooth off and on, and the “Turn Off” notification action. After manually disabling the mode, rebooting must not start it again.

After Android force-stops the package, the app must be opened again. Firmware restrictions may interfere with auto-start or background BLE. A missing entry does not mean the phones were never near each other: a brief encounter may be missed. The temporary ID changes every 15 minutes; the journal does not link a phone’s old and new IDs.
