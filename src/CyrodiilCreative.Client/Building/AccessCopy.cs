using System.Text.Json;
using CyrodiilCreative.Common.Islands;

namespace CyrodiilCreative.Client.Building;

// Who may come to the island as the server last told its owner (OwnAccess), who builds on it with them, and who else is
// on it, for the access card in the catalogue's Islands tab and for the line that says who came. The copy counts only
// for the island the game shows, and only once the server has told it since the game last asked for its island anew:
// after a load or a reconnect the island's id is the same, but what the server said may be of another connection, and
// it says it again with the island. Who else is on the island is told to everyone on it, the rest to its owner alone.
internal sealed class AccessCopy
{
    private long _island;
    private string _access = AccessWire.Private;
    private bool _arrival;
    private bool _coBuildersAlone = true;
    private Barred[] _barred = [];

    private long _peopleOf;
    private Person[] _people = [];

    private long _coBuildersOf;
    private CoBuilder[] _coBuilders = [];

    // Counts every change, so the page is sent the access again only when it changed.
    public int Version { get; private set; }

    // False for lists that do not pair up, which change nothing. The platform hands over an array sent empty as none.
    public bool TakeAccess(long island, string access, bool arrival, string[]? barred, string[]? names, bool coBuildersAlone = true)
    {
        barred ??= [];
        names ??= [];
        if (barred.Length != names.Length)
            return false;

        _island = island;
        _access = AccessWire.TryRead(access, out var mode) ? AccessWire.Write(mode) : AccessWire.Private;
        _arrival = arrival;
        _coBuildersAlone = coBuildersAlone;
        _barred = [.. barred.Zip(names, (account, name) => new Barred(account ?? "", name ?? ""))];
        Version++;
        return true;
    }

    // A role this build does not know is a guest's.
    public bool TakePeople(long island, long[]? players, string[]? names, long[]? roles)
    {
        players ??= [];
        names ??= [];
        roles ??= [];
        if (players.Length != names.Length || players.Length != roles.Length)
            return false;

        _peopleOf = island;
        _people = new Person[players.Length];
        for (var index = 0; index < players.Length; index++)
            _people[index] = new Person(players[index], names[index] ?? "", VisitWire.TryReadRole(roles[index], out var role) ? role : IslandRole.Guest);

        Version++;
        return true;
    }

    public bool TakeCoBuilders(long island, string[]? accounts, string[]? names, long[]? online)
    {
        accounts ??= [];
        names ??= [];
        online ??= [];
        if (accounts.Length != names.Length || accounts.Length != online.Length)
            return false;

        _coBuildersOf = island;
        _coBuilders = new CoBuilder[accounts.Length];
        for (var index = 0; index < accounts.Length; index++)
            _coBuilders[index] = new CoBuilder(accounts[index] ?? "", names[index] ?? "", online[index] != 0);

        Version++;
        return true;
    }

    // The game asks for its island anew, a new pawn: until the server answers, what it said before may be of another
    // connection.
    public void Forget()
    {
        if (_island == 0 && _peopleOf == 0 && _coBuildersOf == 0)
            return;

        _island = 0;
        _peopleOf = 0;
        _coBuildersOf = 0;
        Version++;
    }

    // For the page: {ready, access, arrival, coBuildersAlone, barred: [{account, name}], coBuilders: [{account, name,
    // online}], peopleReady, people: [{id, name, role}]}: ready once the copy of the access is of the island the game shows, and
    // the co-builders with it; peopleReady once who else is on it is, for its owner and anyone else on it. A role is
    // "owner", "guest" or "coBuilder".
    public void Write(Utf8JsonWriter json, long islandShown)
    {
        var ready = _island != 0 && _island == islandShown;
        var peopleReady = _peopleOf != 0 && _peopleOf == islandShown;
        json.WriteStartObject();
        json.WriteBoolean("ready", ready);
        json.WriteString("access", ready ? _access : AccessWire.Private);
        json.WriteBoolean("arrival", ready && _arrival);
        json.WriteBoolean("coBuildersAlone", !ready || _coBuildersAlone);
        json.WriteStartArray("barred");
        foreach (var (account, name) in ready ? _barred : [])
        {
            json.WriteStartObject();
            json.WriteString("account", account);
            json.WriteString("name", name);
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteStartArray("coBuilders");
        foreach (var (account, name, online) in ready && _coBuildersOf == islandShown ? _coBuilders : [])
        {
            json.WriteStartObject();
            json.WriteString("account", account);
            json.WriteString("name", name);
            json.WriteBoolean("online", online);
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteBoolean("peopleReady", peopleReady);
        json.WriteStartArray("people");
        foreach (var (player, name, role) in peopleReady ? _people : [])
        {
            json.WriteStartObject();
            json.WriteNumber("id", player);
            json.WriteString("name", name);
            json.WriteString("role", RoleName(role));
            json.WriteEndObject();
        }

        json.WriteEndArray();
        json.WriteEndObject();
    }

    public static string RoleName(IslandRole role) => role switch
    {
        IslandRole.Owner => "owner",
        IslandRole.CoBuilder => "coBuilder",
        _ => "guest",
    };

    // An account kept off the island, by the nickname the server knows it by.
    private readonly record struct Barred(string Account, string Name);

    // Someone on the island: their player, their name and what they are there.
    private readonly record struct Person(long Player, string Name, IslandRole Role);

    // An account that builds on the island with its owner, and whether it is connected.
    private readonly record struct CoBuilder(string Account, string Name, bool Online);
}
