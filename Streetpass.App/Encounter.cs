namespace Streetpass.App;

public sealed record Encounter(DateTimeOffset SeenAt, string Id)
{
    public string DisplayId => DeviceIdCodec.Format(Id);
}