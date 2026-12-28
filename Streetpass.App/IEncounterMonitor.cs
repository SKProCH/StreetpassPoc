namespace Streetpass.App;

public interface IEncounterMonitor
{
    bool Enabled { get; }
    string Status { get; }
    string BatteryStatus { get; }
    string DeviceId { get; set; }
    IReadOnlyList<Encounter> Encounters { get; }
    event Action? Changed;
    void SetEnabled(bool enabled);
    void OpenBatterySettings();
}