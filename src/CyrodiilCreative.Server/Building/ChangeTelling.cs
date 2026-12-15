using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Islands;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Building;

// A change of an island's pieces told to everyone on it, in parts a message carries (PieceWire.MostPerMessage): what
// goes first, then what stands, then what moves. A change can be the whole island at once: a backup brought back, every
// piece removed, or the undo of that. A change a game asked for by a tag is one of at most a message's pieces, so the
// tag is answered by the one part there is.
internal static class ChangeTelling
{
    // The tag goes to the builder who asked alone, and to everyone else IslandBuilds.NoTag.
    public static void Tell(this IBuildAnswers answers, IslandSession session, BuildChange change, PlayerId? builder = null, int tag = IslandBuilds.NoTag)
    {
        var island = session.Island.Id;
        var removed = change.Removed.Chunk(PieceWire.MostPerMessage).ToList();
        var placed = change.Placed.Chunk(PieceWire.MostPerMessage).Select(Write).ToList();
        var moved = change.Moved.Chunk(PieceWire.MostPerMessage).Select(Write).ToList();
        foreach (var visitor in session.Visitors)
        {
            var theirs = visitor == builder ? tag : IslandBuilds.NoTag;
            foreach (var part in removed)
                answers.Removed(visitor, island, theirs, part);

            foreach (var (ids, keys, numbers) in placed)
                answers.Placed(visitor, island, theirs, ids, keys, numbers);

            foreach (var (ids, _, numbers) in moved)
                answers.Moved(visitor, island, theirs, ids, numbers);
        }
    }

    private static Batch Write(StandingPiece[] pieces)
    {
        PieceBatch.Write(pieces, out var ids, out var keys, out var numbers);
        return new Batch(ids, keys, numbers);
    }

    // Pieces as a message carries them (PieceBatch): their ids, keys, and spots as numbers.
    private readonly record struct Batch(long[] Ids, string[] Keys, float[] Numbers);
}
