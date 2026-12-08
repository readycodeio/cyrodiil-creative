using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using OblivionMP.SDK.Common.Archetypes.Mixins;
using OblivionMP.SDK.Common.Events;
using ReadyM.Api.Idents;
using ReadyM.Relay.Common.Oblivion;
using ReadyM.SDK.Archetypes.Core;
using ReadyM.SDK.Attributes;
using ReadyM.SDK.Events;
using ReadyM.SDK.Server.Entities;
using ReadyM.SDK.Server.Events;

namespace CyrodiilCreative.Server.Islands;

// The sky over each island in use: the weather its owner holds it in, on the area of the island's world its location
// is in (IslandSettings.SiteOf), from the
// moment that area comes into use and as the owner changes it. A game applies the area's weather over its own sky and
// rolls no other while it holds it. The game's own weather is put nowhere: an area that was held in one keeps it until
// the island's world is made anew, at the next visit.
[Service]
internal sealed partial class IslandSkies(IServerEvents events, IEntities entities, IslandLedger ledger, CreativeConfig config, ILogger logger)
{
    // The weather at once, not on its way.
    private const float WholeTransition = 1f;

    private void Start() => events.OnAreaCreated += OnAreaCreated;

    private void Stop() => events.OnAreaCreated -= OnAreaCreated;

    // The island's weather on its world's area, if anyone is in that area yet.
    public void Apply(IslandSession session)
    {
        if (session.World is not { } world)
            return;

        var id = new FullAreaId(world, AreaOf(session.Island));
        foreach (var area in entities.Query<Area>())
        {
            if (area.FullAreaId.Equals(id))
            {
                Apply(session.Island, area);
                return;
            }
        }
    }

    // The game of the area's master client says what its sky shows whenever that differs from the area's weather, and
    // the server would take it.
    [EventHandler(Stage.Validate)]
    public void CheckWeather(in WeatherChangeEvent change, EventContext context)
    {
        if (TryFindIsland(change.Area.FullAreaId, out var island) && IslandWeathers.Contradicts(island.Weather, change.WeatherFormId.Value))
            context.Cancel();
    }

    private void OnAreaCreated(Area area)
    {
        try
        {
            if (TryFindIsland(area.FullAreaId, out var island))
                Apply(island, area);
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "[CyrodiilCreative] The weather of {Area} could not be set.", area.FullAreaId);
        }
    }

    private bool TryFindIsland(FullAreaId id, [NotNullWhen(true)] out Island? island)
    {
        island = ledger.Sessions.TryFindIn(id.Dimension, out var session) && id.Area == AreaOf(session.Island) ? session.Island : null;
        return island is not null;
    }

    private AreaId AreaOf(Island island) => new(config.Island.SiteOf(island.Location).Area);

    private static void Apply(Island island, Area area)
    {
        if (!IslandWeathers.TryFindForm(island.Weather, out var form))
            return;

        area.SetWeatherFormId(new FormId(form));
        area.SetTransitionRatio(WholeTransition);
    }
}
