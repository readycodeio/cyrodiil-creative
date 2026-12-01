using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Common;

// What the two halves say to each other. Pieces are named by their catalogue key and stand in the island's own
// measures (PieceWire: seven numbers a piece), so nothing here names a place in the world but the island's frame.
[RpcContracts]
public static partial class CreativeContracts
{
    // The game has a new pawn (the player joined, or a load ended) and holds nothing of an island: the server answers
    // with IslandBegin, IslandPieces and IslandEnd, and brings the character to the island, flying.
    [ClientToServer]
    public static partial void AskIsland();

    // The island the player is on from now: its id, its frame (IslandFrame: six numbers), the most pieces it may hold,
    // and whether this player may build on it. Whatever the game showed of an island before goes.
    [ServerToClient]
    public static partial void IslandBegin(long island, float[] frame, int mostPieces, bool mayBuild);

    // A part of the island's pieces: each one's id and key, and its seven numbers.
    [ServerToClient]
    public static partial void IslandPieces(long island, long[] ids, string[] keys, float[] numbers);

    // Every piece of the island has been sent.
    [ServerToClient]
    public static partial void IslandEnd(long island);

    // The island stands in an area the character is not in, and the server cannot move a character to another area:
    // the player has to walk out into the open world, where the game asks again.
    [ServerToClient]
    public static partial void IslandOutOfReach();

    // New pieces, each by its key and seven numbers. Tag: a number of the game's own that comes back with the answer,
    // PiecesPlaced or BuildRefused.
    [ClientToServer]
    public static partial void PlacePieces(int tag, string[] keys, float[] numbers);

    // Pieces of the island, by id, each to its new seven numbers.
    [ClientToServer]
    public static partial void MovePieces(int tag, long[] ids, float[] numbers);

    [ClientToServer]
    public static partial void RemovePieces(int tag, long[] ids);

    // The builder's newest change on the island taken back, and a change taken back made again.
    [ClientToServer]
    public static partial void Undo();

    [ClientToServer]
    public static partial void Redo();

    // Pieces that stand on the island from now, to everyone on it. Tag: the asker's own, 0 for everyone else and for
    // pieces an undo stood again.
    [ServerToClient]
    public static partial void PiecesPlaced(long island, int tag, long[] ids, string[] keys, float[] numbers);

    [ServerToClient]
    public static partial void PiecesMoved(long island, long[] ids, float[] numbers);

    [ServerToClient]
    public static partial void PiecesRemoved(long island, long[] ids);

    // The change with this tag was not made (0 for an undo or a redo): a BuildRefusal by name.
    [ServerToClient]
    public static partial void BuildRefused(int tag, string reason);

    // The island's ground stands in the player's game, with its collision: from now the player may walk on it.
    [ClientToServer]
    public static partial void ReportGround();

    // Fly (true) or walk. Walking is refused until the ground stands.
    [ClientToServer]
    public static partial void SetFlying(bool flying);
}
