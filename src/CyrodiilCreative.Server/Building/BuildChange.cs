using CyrodiilCreative.Server.Islands;

namespace CyrodiilCreative.Server.Building;

// One change of an island, made whole or not at all: what it did to each piece it touched. It is what the store writes,
// what the island's visitors are told, and what an undo takes back.
internal sealed record BuildChange(IReadOnlyList<PieceEdit> Edits)
{
    public IEnumerable<StandingPiece> Placed => Edits.Where(edit => edit.Before is null && edit.After is not null).Select(edit => edit.After!.Value);

    public IEnumerable<StandingPiece> Moved => Edits.Where(edit => edit.Before is not null && edit.After is not null).Select(edit => edit.After!.Value);

    public IEnumerable<long> Removed => Edits.Where(edit => edit.Before is not null && edit.After is null).Select(edit => edit.Before!.Value.Id);

    public BuildChange Reverse() => new(Edits.Select(edit => edit.Reverse()).ToList());
}
