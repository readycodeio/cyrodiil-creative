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

    public PlayerId Id { get; } = id;

    // The ReadyM account, which lasts where the player id is the session's.
    public Guid Account { get; } = account;

    // The pawn of the player's game the island was last sent for (the game's own count of them), 0 for none yet.
    public int Pawn { get; set; }

    // The island's ground stands in the player's game since that pawn came, so they may walk.
    public bool HasGround { get; set; }

    // The character is on its way to the island: null once it is there, or was given up on, or has not set out.
    public Arrival? Arrival { get; set; }

    // The character of that pawn reached the island.
    public bool HasArrived { get; set; }

    public AskBudget Changes { get; } = new(ChangesAtOnce, ChangesPerSecond);

    public AskBudget IslandAsks { get; } = new(IslandAsksAtOnce, IslandAsksPerSecond);
}
