using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Common;

// What the two halves say to each other. Pieces are named by their catalogue key and stand in the island's own
// measures, so nothing here names a place in the world but the island's frame. A piece's stance travels as
// PieceWire.NumbersPerPiece numbers (PieceWire says which), the stances of several pieces one after the other.
//
// Tag: a number of the asking game's own, above 0, that comes back with the server's answer to that change, whether
// the server made it (PiecesPlaced, PiecesMoved, PiecesRemoved) or not (BuildRefused). Everyone else on the island
// hears of the change with tag 0, and so does the builder of a change an undo or a redo made.
[RpcContracts]
public static partial class CreativeContracts
{
    // The game asks for its island, for the pawn it has: a number of the game's own, another for each pawn (the player
    // joined, or a load ended). The server answers with IslandBegin, IslandPieces and IslandEnd, and for a pawn it had
    // not heard of brings the character to the island, flying. A game asks again for the same pawn while the island
    // has not come.
    [ClientToServer]
    public static partial void AskIsland(int pawn);

    // The island the player is on: its id, its frame (IslandFrame says which numbers), the most pieces it may hold, and
    // whether this player may build on it. Its pieces follow. What the game shows of this island already stays until
    // IslandEnd, which takes down what is no longer on it. Another island, or this one somewhere else, and all of it
    // goes at once.
    [ServerToClient]
    public static partial void IslandBegin(long island, float[] frame, int mostPieces, bool mayBuild);

    // A part of the island's pieces: each one's id, key and stance.
    [ServerToClient]
    public static partial void IslandPieces(long island, long[] ids, string[] keys, float[] numbers);

    // Every piece of the island has been sent.
    [ServerToClient]
    public static partial void IslandEnd(long island);

    // The island stands in an area the character is not in, and the server cannot move a character to another area:
    // the player has to walk out into the open world, where the game asks again.
    [ServerToClient]
    public static partial void IslandOutOfReach();

    // New pieces, each by its key and stance.
    [ClientToServer]
    public static partial void PlacePieces(int tag, string[] keys, float[] numbers);

    // Pieces of the island, by id, each to its new stance.
    [ClientToServer]
    public static partial void MovePieces(int tag, long[] ids, float[] numbers);

    [ClientToServer]
    public static partial void RemovePieces(int tag, long[] ids);

    // The builder's newest change on the island taken back, and a change taken back made again.
    [ClientToServer]
    public static partial void Undo();

    [ClientToServer]
    public static partial void Redo();

    // Pieces that stand on the island from now, to everyone on it.
    [ServerToClient]
    public static partial void PiecesPlaced(long island, int tag, long[] ids, string[] keys, float[] numbers);

    // Pieces that stand otherwise from now. To the asker also when the pieces stood as asked already: with no piece
    // then, as the answer to the tag.
    [ServerToClient]
    public static partial void PiecesMoved(long island, int tag, long[] ids, float[] numbers);

    [ServerToClient]
    public static partial void PiecesRemoved(long island, int tag, long[] ids);

    // The change with this tag was not made (0 for an undo or a redo): a BuildRefusal by name.
    [ServerToClient]
    public static partial void BuildRefused(int tag, string reason);

    // The island's ground stands in the player's game for this pawn, with its collision: from now the player may walk
    // on it.
    [ClientToServer]
    public static partial void ReportGround(int pawn);

    // Fly (true) or walk. Walking is refused until the ground stands.
    [ClientToServer]
    public static partial void SetFlying(bool flying);
}
