using System.Text.Json;
using System.Text.Json.Serialization;
using Android.Util;
using Streetpass.App;

namespace Streetpass.Android;

internal sealed class EncounterJournal
{
    private const int Capacity = 200;
    private static readonly TimeSpan DuplicateWindow = TimeSpan.FromMinutes(2);
    private readonly string path;
    private List<Encounter> entries = [];

    public EncounterJournal(string path)
    {
        this.path = path;
        try
        {
            using var stream = File.OpenRead(path);
            var loaded = JsonSerializer.Deserialize(stream, JournalJson.Default.ListEncounter) ?? [];
            entries = loaded.Where(e => DeviceIdCodec.IsValid(e.Id)).ToList();
        }
        catch (FileNotFoundException)
        {
            // No encounters yet.
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            Error = "Could not read the encounter journal";
            Log.Warn("Streetpass", ex.ToString());
        }
    }

    public string? Error { get; private set; }
    public IReadOnlyList<Encounter> Entries => entries;

    public bool Record(DateTimeOffset seenAt, string id)
    {
        foreach (var entry in entries)
        {
            if (entry.Id == id && (seenAt - entry.SeenAt).Duration() < DuplicateWindow)
                return false;
        }

        var next = new List<Encounter>(Math.Min(entries.Count + 1, Capacity)) { new(seenAt, id) };
        for (var i = 0; i < entries.Count && next.Count < Capacity; i++)
            next.Add(entries[i]);

        var temporary = path + ".tmp";
        try
        {
            using (var stream = File.Create(temporary))
            {
                JsonSerializer.Serialize(stream, next, JournalJson.Default.ListEncounter);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporary, path, overwrite: true);
            entries = next;
            Error = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Error = "Could not save the encounter";
            Log.Warn("Streetpass", ex.ToString());
        }

        return true;
    }
}

[JsonSerializable(typeof(List<Encounter>))]
internal sealed partial class JournalJson : JsonSerializerContext;