using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using OblivionMP.SDK;
using OblivionMP.SDK.Common.Props;

namespace CyrodiilCreative.Client.Building;

// A saved group as the builder holds it: its id and name, its pieces (each a key and its spot round the group's bottom
// centre, GroupStamp) and its size in centimetres.
internal sealed record HeldGroup(long Id, string Name, string[] Keys, PieceSpot[] Spots, Vector3 Size);

// A saved group in the builder's hand (BuildTool). Every piece of it hangs at the crosshair where it stands in the
// group, as a mesh without collision, which the game's line through the screen does not hit, so the aim never falls on
// the group itself. A box round the whole group says by its colour whether it may stand there. The lights and fires of
// a group of more than MostLit pieces do not show in the hand: each would light the world round it as it moves.
//
// Each mesh moved is two calls into the engine, so the group stays where it stands until the aim moves further than
// StillWithin or the group turns, and its meshes and its box move only then. Game thread only.
internal sealed class GroupHand(ILocalProps props, PieceCatalogue catalogue)
{
    private const int MostLit = 30;

    // How far the aim moves before the group follows it, in centimetres. The aim shifts by a hair every frame (the
    // height is the crosshair's own), and a group of 250 pieces that followed it would move 250 meshes a frame.
    public const float StillWithin = 0.5f;

    // Each piece that shows, by its place in the group, and its mesh.
    private readonly List<Ghost> _ghosts = [];

    // Where each piece stands on the island with the group where it stands now, written over as it moves.
    private PieceSpot[] _spots = [];

    // Where the group stands now: its bottom centre on the island and its turn. Null until it was stood somewhere.
    private Stance? _standing;

    private LocalPropHandle? _box;
    private OutlineBox _boxOf;
    private Stance _boxAt;

    // Where the meshes last showed: the bottom centre in the world and the turn. Null while they show nowhere.
    private Stance? _shownAt;

    public HeldGroup? Group { get; private set; }

    // How the group is turned round the upright line through its bottom centre, in degrees.
    public float Yaw { get; private set; }

    // The group's bottom centre on the island where it stands now: null until it was stood somewhere.
    public Vector3? At => _standing?.At;

    // Where each piece of the group stands on the island now, in the group's order: none until it was stood somewhere.
    public IReadOnlyList<PieceSpot> Spots => _standing is null ? [] : _spots;

    public void Take(HeldGroup group)
    {
        Hide();
        Group = group;
        Yaw = 0f;
        _spots = new PieceSpot[group.Spots.Length];
        _standing = null;
    }

    public void LetGo()
    {
        Hide();
        Group = null;
        _spots = [];
        _standing = null;
    }

    public void Turn(float by)
    {
        if (Group is not null)
            Yaw = BuildGrid.TurnBy(Yaw, by);
    }

    // The group with its bottom centre at a point of the island, each piece as GroupStamp stands it there. A point
    // within StillWithin of where it stands, at the same turn, leaves it there. False when it did not move.
    public bool StandAt(Vector3 at)
    {
        if (Group is not { } group)
            return false;

        if (_standing is { } standing && standing.Yaw == Yaw && Vector3.DistanceSquared(standing.At, at) < StillWithin * StillWithin)
            return false;

        GroupStamp.Stand(group.Spots, at, Yaw, _spots);
        _standing = new Stance(at, Yaw);
        return true;
    }

    // The group shown where it stands: its meshes made the first time, and moved only when it moved since.
    public void Show(IslandFrame frame, bool fits)
    {
        if (Group is not { } group || _standing is not { } standing)
            return;

        var world = frame.ToWorld(standing.At);
        if (_shownAt is null)
            Stand(frame, group);
        else if (_shownAt != new Stance(world, standing.Yaw))
        {
            foreach (var (index, handle) in _ghosts)
                props.Move(handle, frame.ToWorld(_spots[index].Position), _spots[index].Rotation);
        }

        _shownAt = new Stance(world, standing.Yaw);
        ShowBox(world, group.Size, standing.Yaw, fits);
    }

    public void Hide()
    {
        foreach (var (_, handle) in _ghosts)
            props.Remove(handle);

        _ghosts.Clear();
        if (_box is { } box)
            props.Remove(box);

        _box = null;
        _shownAt = null;
    }

    private void Stand(IslandFrame frame, HeldGroup group)
    {
        var lit = group.Keys.Length <= MostLit;
        for (var index = 0; index < group.Keys.Length; index++)
        {
            if (!catalogue.TryFind(group.Keys[index], out var entry) || (!lit && IsLit(entry)))
                continue;

            var spot = _spots[index];
            _ghosts.Add(new Ghost(index, props.Place(new Prop(entry.Asset, frame.ToWorld(spot.Position), spot.Rotation, spot.Scale), collides: false)));
        }
    }

    // The box goes with the group by a move, and only when the group moved. The game makes one anew only for another
    // colour: a box made each frame costs the game an actor and a line in its log each time.
    private void ShowBox(Vector3 world, Vector3 size, float yaw, bool fits)
    {
        var center = world + new Vector3(0f, 0f, size.Z / 2f);
        var shown = new OutlineBox(Vector3.Max(size / 2f, Vector3.One), fits);
        if (_box is { } box && shown == _boxOf)
        {
            if (_boxAt != new Stance(center, yaw))
                props.Move(box, center, new Vector3(0f, yaw, 0f));

            _boxAt = new Stance(center, yaw);
            return;
        }

        if (_box is { } old)
            props.Remove(old);

        var colour = fits ? OutlineColour.Fits : OutlineColour.Unfit;
        _box = props.PlaceBox(new BoxOutline(center, shown.Half, yaw, colour.Red, colour.Green, colour.Blue, Aim.OutlineThickness));
        _boxOf = shown;
        _boxAt = new Stance(center, yaw);
    }

    // A fire, or a light form of the game's, which lights what is round it.
    private static bool IsLit(PieceEntry entry) => entry.IsFlame || entry.Asset.Contains("/worldobjects/light/", StringComparison.OrdinalIgnoreCase);

    // A piece of the group that shows, by its place in the group, and its mesh.
    private readonly record struct Ghost(int Index, LocalPropHandle Handle);

    // A point and a turn round the upright line through it, in degrees.
    private readonly record struct Stance(Vector3 At, float Yaw);
}
