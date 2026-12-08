namespace CyrodiilCreative.Server.Building;

// What a change did to one reference of the game's own world (WorldRefs), at the location the island stood at then:
// cleared, or with Cleared false brought back.
internal readonly record struct ClearEdit(string Location, uint RefId, bool Cleared)
{
    public ClearEdit Reverse() => this with { Cleared = !Cleared };
}
