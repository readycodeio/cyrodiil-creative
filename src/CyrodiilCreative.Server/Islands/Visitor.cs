using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Islands;

// A player on the server, for as long as they are connected.
internal sealed class Visitor(PlayerId id, Guid account)
{
    public PlayerId Id { get; } = id;

    // The ReadyM account, which lasts where the player id is the session's.
    public Guid Account { get; } = account;

    // The island's ground stands in the player's game since its last load, so they may walk.
    public bool HasGround { get; set; }

    public bool IsFlying { get; set; }

    // The character is on its way to the island: how often it was put there, and when it is looked at next.
    public int ArrivalTries { get; set; }

    // How many looks in a row found the character on the island.
    public int ArrivalSightings { get; set; }

    public float? ArrivalCheckAt { get; set; }
}
