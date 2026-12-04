using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Client.Building;

// The account's saved groups as the server last told this game (OwnGroups), and what the page is shown of them. The
// copy counts only once the server has told them since the game last asked for its island anew: after a load or a
// reconnect what it said before may be of another connection, and it says them again with the island.
internal sealed class GroupsCopy
{
    private GroupHeader[] _groups = [];

    public bool IsReady { get; private set; }

    public IReadOnlyList<GroupHeader> Groups => _groups;

    // Counts every change, so the page is sent the groups again only when they changed.
    public int Version { get; private set; }

    // What the server said, the newest first. True when it holds a group the copy did not have before, while the copy
    // counted: one the builder has just saved.
    public bool Take(GroupHeader[] groups)
    {
        var added = IsReady && groups.Any(group => !_groups.Any(known => known.Id == group.Id));
        _groups = groups;
        IsReady = true;
        Version++;
        return added;
    }

    // The game asks for its island anew: until the server answers, what it said before may be of another connection.
    public void Forget()
    {
        if (!IsReady)
            return;

        IsReady = false;
        _groups = [];
        Version++;
    }

    public bool TryFind(long id, [NotNullWhen(true)] out GroupHeader? group)
    {
        group = null;
        foreach (var each in _groups)
        {
            if (each.Id == id)
            {
                group = each;
                return true;
            }
        }

        return false;
    }

    // For the page: {ready, groups: [{id, name, cover, pieces, size: [x, y, z]}]}, the size in centimetres.
    public void Write(Utf8JsonWriter json)
    {
        json.WriteStartObject();
        json.WriteBoolean("ready", IsReady);
        json.WriteStartArray("groups");
        foreach (var group in _groups)
        {
            json.WriteStartObject();
            json.WriteNumber("id", group.Id);
            json.WriteString("name", group.Name);
            json.WriteString("cover", group.Cover);
            json.WriteNumber("pieces", group.Pieces);
            json.WriteStartArray("size");
            json.WriteNumberValue(MathF.Round(group.Size.X));
            json.WriteNumberValue(MathF.Round(group.Size.Y));
            json.WriteNumberValue(MathF.Round(group.Size.Z));
            json.WriteEndArray();
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }
}
