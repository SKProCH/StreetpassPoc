using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Streetpass.App;

public sealed partial class MainViewModel(IEncounterMonitor monitor) : ObservableObject
{
    [ObservableProperty] private string deviceIdPrefix = monitor.DeviceId[..DeviceIdCodec.PrefixLength];

    public string DeviceIdSuffix => monitor.DeviceId[DeviceIdCodec.PrefixLength..];
    public bool Enabled => monitor.Enabled;
    public string Status => monitor.Status;
    public string BatteryStatus => monitor.BatteryStatus;
    public IReadOnlyList<Encounter> Encounters => monitor.Encounters;

    public void Attach()
    {
        monitor.Changed += Refresh;
        Refresh();
    }

    public void Detach() => monitor.Changed -= Refresh;

    private void Refresh()
    {
        OnPropertyChanged(nameof(Enabled));
        OnPropertyChanged(nameof(Status));
        OnPropertyChanged(nameof(BatteryStatus));
        OnPropertyChanged(nameof(DeviceIdSuffix));
        OnPropertyChanged(nameof(Encounters));
    }

    [RelayCommand]
    private void Toggle() => monitor.SetEnabled(!Enabled);

    [RelayCommand]
    private void SaveDeviceId()
    {
        var prefix = DeviceIdCodec.FilterPrefix(DeviceIdPrefix);
        if (prefix.Length < DeviceIdCodec.PrefixLength)
            prefix += DeviceIdCodec.GenerateRandomPrefix(DeviceIdCodec.PrefixLength - prefix.Length);

        monitor.DeviceId = prefix + monitor.DeviceId[DeviceIdCodec.PrefixLength..];
        DeviceIdPrefix = monitor.DeviceId[..DeviceIdCodec.PrefixLength];
    }

    [RelayCommand]
    private void OpenBatterySettings() => monitor.OpenBatterySettings();
}