using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Streetpass.App;

public sealed partial class MainViewModel(IEncounterMonitor monitor) : ObservableObject
{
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
        OnPropertyChanged(nameof(Encounters));
    }

    [RelayCommand]
    private void Toggle() => monitor.SetEnabled(!Enabled);

    [RelayCommand]
    private void OpenBatterySettings() => monitor.OpenBatterySettings();
}
