using OblivionMP.SDK.Serverside.References;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Fakes;

// The platform's hidden references as far as the mode uses them: a list a dimension, kept in memory, refusing as the
// platform does (an id of 0, one made at run time, a dimension with as many hidden as it takes).
internal sealed class FakeHiddenReferences : IHiddenReferences
{
    private readonly Dictionary<DimensionId, HashSet<uint>> _hidden = [];

    // How many one dimension takes here: a test sets it low to see what a full one does.
    public int Most { get; set; } = IHiddenReferences.MostPerDimension;

    // Every Hide and Show asked, in order: the dimension, the reference, and true for a Hide.
    public List<Asking> Asked { get; } = [];

    public bool Hide(DimensionId dimension, uint refId)
    {
        if (refId is 0 or >= 0xFF000000)
            throw new ArgumentException($"{refId:X8} is no reference of the game's files.", nameof(refId));

        if (!_hidden.TryGetValue(dimension, out var refs))
            _hidden[dimension] = refs = [];

        if (refs.Count >= Most && !refs.Contains(refId))
            throw new InvalidOperationException($"{dimension} has {Most} hidden already.");

        Asked.Add(new Asking(dimension, refId, Hidden: true));
        return refs.Add(refId);
    }

    public bool Show(DimensionId dimension, uint refId)
    {
        Asked.Add(new Asking(dimension, refId, Hidden: false));
        return _hidden.TryGetValue(dimension, out var refs) && refs.Remove(refId);
    }

    public int ShowAll(DimensionId dimension) => _hidden.Remove(dimension, out var refs) ? refs.Count : 0;

    public bool IsHidden(DimensionId dimension, uint refId) => _hidden.TryGetValue(dimension, out var refs) && refs.Contains(refId);

    public IReadOnlyCollection<uint> GetHidden(DimensionId dimension) => _hidden.TryGetValue(dimension, out var refs) ? refs : [];

    // A Hide or a Show asked: the dimension, the reference, and true for a Hide.
    public readonly record struct Asking(DimensionId Dimension, uint RefId, bool Hidden);
}
