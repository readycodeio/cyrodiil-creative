using CyrodiilCreative.Server.Accounts;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Islands;

// A player on the server, for as long as they are connected.
internal sealed class Visitor(PlayerId id, Guid account)
{
    // A change a frame for a second at once, and half as fast for good: more than a builder's own hands ask.
    private const int ChangesAtOnce = 60;
    private const float ChangesPerSecond = 30f;

    // A game asks for its island once a pawn and again every few seconds while it has not come.
    private const int IslandAsksAtOnce = 3;
    private const float IslandAsksPerSecond = 0.5f;

    // A visit or the way home reads an island the update thread waits for, and has the game load: two at once, then one
    // in five seconds.
    private const int GoingsAtOnce = 2;
    private const float GoingsPerSecond = 0.2f;

    // The list of islands to visit, as the page shows it: a few at once, then one a second.
    private const int ListAsksAtOnce = 3;
    private const float ListAsksPerSecond = 1f;

    public PlayerId Id { get; } = id;

    // The ReadyM account, which lasts where the player id is the session's.
    public Guid Account { get; } = account;

    // The owner of the island the player is to be on: their own account, or the one they visit (IslandGate.Visit). Back
    // home or sent there, it is their own again.
    public Guid Island { get; set; } = account;

    // The nickname the player goes by, as the platform says it and cleaned (Nicknames.Clean): empty until their game
    // has said one with anything left of it.
    public string Nickname { get; private set; } = "";

    // When the platform was last asked for the nickname, by the server's clock.
    public float NicknameAskedAt { get; set; } = float.MinValue;

    // The player was put in another island's world: at their next pawn they arrive where that island's arrivals stand,
    // wherever their character stood. Until then their game shows the island they left, and they build nothing
    // (IslandBuilds, OnTheWay).
    public bool ChangedIsland { get; set; }

    // Why the player was sent home, and by whom: told once their game is home.
    public Dismissal? SentHome { get; set; }

    // The pawn of the player's game the island was last sent for (the game's own count of them), 0 for none yet.
    public int Pawn { get; set; }

    // The island's ground stands in the player's game since that pawn came, so they may walk.
    public bool HasGround { get; set; }

    // The character is on its way to the island: null once it is there, or was given up on, or has not set out.
    public Arrival? Arrival { get; set; }

    // The character of that pawn reached the island, or was left where its player's own travel took it.
    public bool HasArrived { get; set; }

    // The character has to be brought to the island: from the player's joining, a visit, the way home, the island's
    // move or a return on, until it was seen there. Once it was, a load that ends off the island is the player's own
    // travel, and nothing brings them back but they themselves (IslandHost.Return).
    public bool IsExpected { get; set; } = true;

    // The player asked back onto the island, and is told once they are there with no load (Returned).
    public bool IsReturning { get; set; }

    // The platform was asked to move the player to the area their island stands in, where the server found their
    // character in another (IslandHost.Arrive). Until they are seen in that area it is not asked again: a move that
    // does not bring them would otherwise load their game over and over.
    public bool Fetched { get; set; }

    // Takes the nickname the platform says, cleaned before anything keeps or sends it. False when nothing is left.
    public bool TryName(string? said)
    {
        var nickname = Nicknames.Clean(said);
        if (nickname.Length == 0)
            return false;

        Nickname = nickname;
        return true;
    }

    public AskBudget Changes { get; } = new(ChangesAtOnce, ChangesPerSecond);

    public AskBudget IslandAsks { get; } = new(IslandAsksAtOnce, IslandAsksPerSecond);

    public AskBudget Goings { get; } = new(GoingsAtOnce, GoingsPerSecond);

    public AskBudget ListAsks { get; } = new(ListAsksAtOnce, ListAsksPerSecond);
}
