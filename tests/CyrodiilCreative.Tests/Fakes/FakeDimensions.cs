using ReadyM.Api.Idents;
using ReadyM.SDK.Entities;
using ReadyM.SDK.Server.Dimensions;

namespace CyrodiilCreative.Tests.Fakes;

// The platform's dimensions as far as the mode uses them: made with a number never given again, deleted or being
// deleted at a test's word, and refusing as the platform does.
internal sealed class FakeDimensions : IDimensions
{
    private readonly HashSet<DimensionId> _live = [];

    private readonly HashSet<DimensionId> _deleting = [];

    private readonly Dictionary<PlayerId, DimensionId> _of = [];

    private int _last;

    public List<DimensionOptions> Created { get; } = [];

    // Players the platform does not know: not connected.
    public HashSet<PlayerId> Unknown { get; } = [];

    public void Remove(DimensionId id) => _live.Remove(id);

    public void StartDeleting(DimensionId id) => _deleting.Add(id);

    public bool Exists(DimensionId id) => id.IsMain || _live.Contains(id);

    public bool TryFind(string name, out DimensionId id) => throw new NotSupportedException();

    public DimensionId Create(DimensionOptions options)
    {
        var id = new DimensionId(++_last);
        _live.Add(id);
        Created.Add(options);
        return id;
    }

    public List<DimensionId> Deleted { get; } = [];

    public void Delete(DimensionId id)
    {
        _live.Remove(id);
        Deleted.Add(id);
    }

    public DimensionId GetPlayerDimension(PlayerId player) => _of.GetValueOrDefault(player, DimensionId.Main);

    public DimensionId GetCurrentDimension(PlayerId player) => throw new NotSupportedException();

    public DimensionId GetEntityDimension(EntityHandle entity) => throw new NotSupportedException();

    public bool IsEntityOriginDimension(EntityHandle entity, DimensionId dimension) => throw new NotSupportedException();

    public FullAreaId ResolveArea(DimensionId from, AreaId area) => throw new NotSupportedException();

    public void SetPlayerDimension(PlayerId player, DimensionId id)
    {
        if (!Exists(id))
            throw new KeyNotFoundException($"{id} is not live.");
        if (_deleting.Contains(id))
            throw new InvalidOperationException($"{id} is being deleted.");
        if (Unknown.Contains(player))
            throw new KeyNotFoundException($"{player} is not connected.");

        _of[player] = id;
    }
}
