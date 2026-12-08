using CyrodiilCreative.Common.Pieces;
using OblivionMP.SDK;

namespace CyrodiilCreative.Client.Islands;

// A piece's box round its origin at a size. The game is asked for a mesh's box once, at its own size: the box at
// another size is that one scaled. An effect (a fire or another) has no mesh, and the box a fire's flames burn in stands
// for it.
internal sealed class PieceMeasures(ILocalProps props, PieceCatalogue catalogue)
{
    private readonly Dictionary<string, PieceBox> _atOwnSize = [];

    // False for a key the catalogue does not hold, a mesh the game cannot measure, or while there is no world.
    public bool TryMeasure(string key, float scale, out PieceBox box)
    {
        box = default;
        if (!catalogue.TryFind(key, out var entry))
            return false;

        if (entry.IsEffect)
        {
            box = FlameShape.Box.Scaled(scale);
            return true;
        }

        if (!_atOwnSize.TryGetValue(entry.Asset, out var own))
        {
            // No world yet is no answer to keep.
            if (!props.TryMeasure(entry.Asset, 1f, out var bounds))
                return false;

            own = new PieceBox(bounds.Min, bounds.Max);
            _atOwnSize[entry.Asset] = own;
        }

        box = own.Scaled(scale);
        return true;
    }
}
