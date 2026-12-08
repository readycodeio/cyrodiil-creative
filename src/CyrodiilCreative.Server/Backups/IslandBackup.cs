using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Server.Building;
using CyrodiilCreative.Server.Islands;

namespace CyrodiilCreative.Server.Backups;

// A saved state of an island in one of its slots: its pieces as they stood, each under its own id, the weather it was
// held in and the ground its slab was laid with, under a note of its owner's. Nothing else of the island: bringing it back never changes who may be on
// the island or build on it.
internal sealed class IslandBackup(int slot, string note, string weather, DateTimeOffset savedAt, IEnumerable<StandingPiece> pieces,
    string ground = IslandGrounds.Plain)
{
    private readonly Dictionary<long, StandingPiece> _pieces = pieces.ToDictionary(piece => piece.Id);

    public int Slot { get; } = slot;

    public string Note { get; } = note;

    // An IslandWeathers key: the empty one for the game's own weather. A key this build does not know is taken for the
    // game's own, as the owner's pick of one is refused, so it is neither brought back nor shown as it was written.
    public string Weather { get; } = IslandWeathers.IsKnown(weather) ? weather : IslandWeathers.TheGames;

    // An IslandGrounds key, a key this build does not know taken for the plain slab, as the weather's.
    public string Ground { get; } = IslandGrounds.IsKnown(ground) ? ground : IslandGrounds.Plain;

    public DateTimeOffset SavedAt { get; } = savedAt;

    public int Count => _pieces.Count;

    public IReadOnlyCollection<StandingPiece> Pieces => _pieces.Values;

    // What bringing it back does to the island as it is now. Piece ids are never given twice, so a piece of the backup
    // is either on the island still, as itself and perhaps moved, or gone: the pieces the backup does not hold go, those
    // it holds that are gone stand again, and those that moved go back. A piece the same in both is left out.
    public BuildChange ChangeFrom(Island island)
    {
        var edits = new List<PieceEdit>();
        foreach (var piece in island.Pieces)
        {
            if (!_pieces.ContainsKey(piece.Id))
                edits.Add(new PieceEdit(piece, null));
        }

        foreach (var piece in _pieces.Values)
        {
            if (!island.TryFind(piece.Id, out var now))
                edits.Add(new PieceEdit(null, piece));
            else if (now != piece)
                edits.Add(new PieceEdit(now, piece));
        }

        return new BuildChange(edits);
    }
}
