namespace CyrodiilCreative.Common.Players;

// A player in view, and whether they fly (TakeOffs).
public readonly record struct Sighting<TPlayer>(TPlayer Player, bool Flying);
