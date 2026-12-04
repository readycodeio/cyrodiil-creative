using System.Text.Json;
using CyrodiilCreative.Common.Players;

namespace CyrodiilCreative.Client.Building;

// The guides the account has seen as the server last told this game (OwnGuides), and those this game marked seen since
// it started. The server's word counts only once it has said it since the game last asked for its island anew: after a
// load or a reconnect what it said before may be of another connection, and it says it again with the island. A guide is
// only ever seen, never unseen, so what the game marked stays seen whatever the server says after: an answer on its way
// as a card closed would show the card again.
internal sealed class GuidesCopy
{
    private readonly HashSet<string> _marked = [];

    private HashSet<string> _seen = [];

    public bool IsReady { get; private set; }

    // Counts every change, so the page is sent the guides again only when they changed.
    public int Version { get; private set; }

    public bool HasSeen(string guide) => _seen.Contains(guide);

    public void Take(string[] guides)
    {
        _seen = [.. guides, .. _marked];
        IsReady = true;
        Version++;
    }

    // A guide seen on this machine. True the first time: it then goes to the server.
    public bool Mark(string guide)
    {
        if (!Guides.IsKnown(guide) || !_marked.Add(guide))
            return false;

        _seen.Add(guide);
        Version++;
        return true;
    }

    // The game asks for its island anew: until the server answers, what it said before may be of another connection.
    public void Forget()
    {
        if (!IsReady)
            return;

        IsReady = false;
        _seen = [.. _marked];
        Version++;
    }

    // For the page: {ready, seen: [names]}.
    public void Write(Utf8JsonWriter json)
    {
        json.WriteStartObject();
        json.WriteBoolean("ready", IsReady);
        json.WriteStartArray("seen");
        foreach (var guide in _seen.Order(StringComparer.Ordinal))
            json.WriteStringValue(guide);

        json.WriteEndArray();
        json.WriteEndObject();
    }
}
