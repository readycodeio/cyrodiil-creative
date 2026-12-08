namespace CyrodiilCreative.Common.Players;

// What a new builder meets once for each account (docs/plans/07-first-steps.md), by the names the store, the server, the
// game and the page share. A guide seen is seen for good, on every machine.
public static class Guides
{
    // The card as an owner first arrives on their own island.
    public const string Welcome = "welcome";

    // The card as the precise tool is first opened.
    public const string Precise = "precise";

    // The checklist under the island card, all of it done.
    public const string Checklist = "checklist";

    // The choice of where to build, as an owner first arrives on an island with no pieces (IslandLocations).
    public const string Location = "location";

    public static IReadOnlyList<string> All { get; } = [Welcome, Precise, Checklist, Location];

    public static bool IsKnown(string? guide) => guide is not null && All.Contains(guide, StringComparer.Ordinal);
}
