using System.Text.Json;
using CyrodiilCreative.Common.Islands;

namespace CyrodiilCreative.Client.Building;

// The islands the player may visit and the other players connected, as the server last told this game (OwnVisits),
// for the Islands tab's Visit islands and the access card's invitations. The copy counts only once the server has told
// it since the game last asked for its island anew: after a load or a reconnect what it said may be of another
// connection, or long gone, and the page asks again.
internal sealed class VisitsCopy
{
    private IslandCard[] _islands = [];

    private Connected[] _players = [];

    public bool IsReady { get; private set; }

    public IReadOnlyList<IslandCard> Islands => _islands;

    // Counts every change, so the page is sent the islands again only when they changed.
    public int Version { get; private set; }

    // False for lists that do not pair up, which change nothing. The platform hands over an array sent empty as none.
    public bool TakeIslands(string[]? owners, string[]? names, string[]? weathers, string[]? locations, long[]? numbers)
    {
        if (!VisitWire.TryRead(owners, names, weathers, locations, numbers, out var cards))
            return false;

        _islands = cards;
        IsReady = true;
        Version++;
        return true;
    }

    public bool TakePlayers(long[]? players, string[]? names)
    {
        players ??= [];
        names ??= [];
        if (players.Length != names.Length)
            return false;

        _players = [.. players.Zip(names, (player, name) => new Connected(player, name ?? ""))];
        Version++;
        return true;
    }

    // The game asks for its island anew, a new pawn: what the server said before may be of another connection.
    public void Forget()
    {
        if (!IsReady && _players.Length == 0)
            return;

        IsReady = false;
        _islands = [];
        _players = [];
        Version++;
    }

    // For the page: {ready, islands: [{owner, name, weather, location, pieces, people, ownerHere, ownerOnline, invited,
    // coBuilder}], players: [{id, name}]}.
    public void Write(Utf8JsonWriter json)
    {
        json.WriteStartObject();
        json.WriteBoolean("ready", IsReady);
        json.WriteStartArray("islands");
        foreach (var card in _islands)
        {
            json.WriteStartObject();
            json.WriteString("owner", card.Owner);
            json.WriteString("name", card.Name);
            json.WriteString("weather", card.Weather);
            json.WriteString("location", card.Location);
            json.WriteNumber("pieces", card.Pieces);
            json.WriteNumber("people", card.People);
            json.WriteBoolean("ownerHere", card.OwnerHere);
            json.WriteBoolean("ownerOnline", card.OwnerOnline);
            json.WriteBoolean("invited", card.Invited);
            json.WriteBoolean("coBuilder", card.CoBuilder);
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteStartArray("players");
        foreach (var (player, name) in _players)
        {
            json.WriteStartObject();
            json.WriteNumber("id", player);
            json.WriteString("name", name);
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }

    // A player connected, by their number and their name.
    private readonly record struct Connected(long Player, string Name);
}

// What a player hears as what they are on an island changes: a co-builder is told when they may build there and when
// they may not, by the owner's name. Nothing is said again for the same island after a load, nor of one's own island.
internal sealed class RoleWatch
{
    private long _island;

    private Standing? _last;

    // The BuildNotice to say for what the server says now, null for none.
    public string? Take(long island, IslandRole role, bool mayBuild)
    {
        var before = island == _island ? _last : null;
        _island = island;
        _last = new Standing(role, mayBuild);
        if (before == _last)
            return null;

        if (role == IslandRole.CoBuilder)
        {
            if (mayBuild)
                return BuildNotice.MayBuildHere;

            return before is { Role: IslandRole.CoBuilder, MayBuild: true } ? BuildNotice.OwnerLeft : BuildNotice.OwnerAway;
        }

        return before is { Role: IslandRole.CoBuilder } && role == IslandRole.Guest ? BuildNotice.NoLongerBuilding : null;
    }

    // What the player is on the island, and whether they may build there.
    private readonly record struct Standing(IslandRole Role, bool MayBuild);
}
