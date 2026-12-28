namespace Streetpass.App;

public sealed record Encounter(DateTimeOffset SeenAt, string Id);

public interface IEncounterMonitor
{
    bool Enabled { get; }
    string Status { get; }
    string BatteryStatus { get; }
    IReadOnlyList<Encounter> Encounters { get; }
    event Action? Changed;
    void SetEnabled(bool enabled);
    void OpenBatterySettings();
}
