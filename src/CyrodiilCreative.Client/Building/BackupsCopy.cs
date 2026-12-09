using System.Text.Json;
using CyrodiilCreative.Common.Islands;

namespace CyrodiilCreative.Client.Building;

// The island's backups as the server last told them to this game (OwnBackups), and what the page is shown of them. The
// copy counts only for the island the game shows, and only once the server has told it since the game last asked for
// its island anew: after a load or a reconnect the island's id is the same, but the slots may not be, and the server
// sends them again with the island.
internal sealed class BackupsCopy
{
    private long _island;
    private int _saved;
    private int _pieces;
    private BackupSlot[] _slots = [];

    // When they came, in the system's milliseconds.
    private long _arrivedAt;

    // Counts every change, so the page is sent the backups again only when they changed.
    public int Version { get; private set; }

    // What the server said: saved is the slot it answers a save of, pieces how many the island holds now.
    public void Take(long island, int saved, int pieces, BackupSlot[] slots, long now)
    {
        _island = island;
        _saved = saved;
        _pieces = pieces;
        _slots = slots;
        _arrivedAt = now;
        Version++;
    }

    // The game asks for its island anew, a new pawn: until the server answers, what it said before may be of another
    // connection.
    public void Forget()
    {
        if (_island == 0)
            return;

        _island = 0;
        Version++;
    }

    // For the page: {ready, saved, pieces, slots: [{slot, saved, note, weather, age, pieces, changes}]}, ready once the
    // copy is of the island the game shows. An age counts on from when they came.
    public void Write(Utf8JsonWriter json, long islandShown, long now)
    {
        var ready = _island != 0 && _island == islandShown;
        var since = (now - _arrivedAt) / 1000;
        json.WriteStartObject();
        json.WriteBoolean("ready", ready);
        json.WriteNumber("saved", ready ? _saved : 0);
        json.WriteNumber("pieces", ready ? _pieces : 0);
        json.WriteStartArray("slots");
        foreach (var slot in ready ? _slots : [])
        {
            json.WriteStartObject();
            json.WriteNumber("slot", slot.Slot);
            json.WriteBoolean("saved", slot.Saved);
            json.WriteString("note", slot.Note);
            json.WriteString("weather", slot.Weather);
            json.WriteNumber("age", slot.Age + since);
            json.WriteNumber("pieces", slot.Pieces);
            json.WriteNumber("changes", slot.Changes);
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }
}
