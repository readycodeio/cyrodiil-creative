using System.Numerics;
using OblivionMP.SDK;
using OblivionMP.SDK.Common.Archetypes;
using OblivionMP.SDK.Common.Props;

namespace CyrodiilCreative.Tests.Fakes;

// The game's local props, kept in memory: what stands, where, and how often anything was placed.
internal sealed class FakeLocalProps : ILocalProps
{
    private ulong _lastHandle;

    public Dictionary<LocalPropHandle, Prop> Standing { get; } = [];

    public Dictionary<LocalPropHandle, bool> Collides { get; } = [];

    public Dictionary<LocalPropHandle, PropLight> Lights { get; } = [];

    // The outlines drawn, and where each was last moved to.
    public Dictionary<LocalPropHandle, Outline> Boxes { get; } = [];

    // The surfaces props are drawn in, in place of their meshes' own materials.
    public Dictionary<LocalPropHandle, PropSurface> Surfaces { get; } = [];

    public int Moves { get; private set; }

    public int Placements { get; private set; }

    // What the game would measure of an asset, at its own size: none for an asset a test gave no box.
    public Dictionary<string, PropBounds> Bounds { get; } = [];

    public int Measurements { get; private set; }

    // Whether a solid mesh has its actor yet: the game stands none for some seconds after a load.
    public bool SolidsStand { get; set; } = true;

    // Props the platform has not raised yet, whatever they are.
    public HashSet<LocalPropHandle> NotRisen { get; } = [];

    // What the line through the screen finds, wherever it is drawn: for a test that gave one. Asked with none, the
    // fake throws, as it did before any test gave one.
    public ScreenTrace? Screen { get; set; }

    public IEnumerable<Prop> StandingAs(string asset) => Standing.Values.Where(prop => prop.Asset == asset);

    public LocalPropHandle Place(Prop prop, bool collides)
    {
        var handle = new LocalPropHandle(++_lastHandle);
        Standing[handle] = prop;
        Collides[handle] = collides;
        Placements++;
        return handle;
    }

    public void Move(LocalPropHandle prop, Vector3 position, Vector3 rotation)
    {
        Moves++;
        if (Boxes.TryGetValue(prop, out var box))
        {
            Boxes[prop] = box with { MovedTo = position };
            return;
        }

        if (Lights.TryGetValue(prop, out var light))
        {
            Lights[prop] = light with { Position = position };
            return;
        }

        if (!Standing.TryGetValue(prop, out var standing))
            throw new ArgumentException("Not placed here, or removed already.", nameof(prop));

        Standing[prop] = standing with { Position = position, Rotation = rotation };
    }

    public void Remove(LocalPropHandle prop)
    {
        if (Lights.Remove(prop) || Boxes.Remove(prop))
            return;

        if (!Standing.Remove(prop))
            throw new ArgumentException("Not placed here, or removed already.", nameof(prop));

        Collides.Remove(prop);
        Surfaces.Remove(prop);
    }

    public void SetSurface(LocalPropHandle prop, PropSurface surface)
    {
        if (!Standing.ContainsKey(prop))
            throw new ArgumentException("Not placed here, or removed already.", nameof(prop));

        Surfaces[prop] = surface;
    }

    public void ClearSurface(LocalPropHandle prop)
    {
        if (!Standing.ContainsKey(prop))
            throw new ArgumentException("Not placed here, or removed already.", nameof(prop));

        Surfaces.Remove(prop);
    }

    public bool TryLocate(LocalPropHandle prop, out Vector3 position, out Vector3 rotation)
    {
        if (!Standing.TryGetValue(prop, out var standing))
            throw new ArgumentException("Not placed here, or removed already.", nameof(prop));

        position = standing.Position;
        rotation = standing.Rotation;
        return !NotRisen.Contains(prop) && (!Collides[prop] || SolidsStand);
    }

    public void Highlight(LocalPropHandle prop, bool highlighted)
    {
        if (!Standing.ContainsKey(prop))
            throw new ArgumentException("Not placed here, or removed already.", nameof(prop));
    }

    public void SetPickable(LocalPropHandle prop, bool pickable) => throw new NotSupportedException();

    public LocalPropHandle PlaceBox(BoxOutline box)
    {
        var handle = new LocalPropHandle(++_lastHandle);
        Boxes[handle] = new Outline(box, null);
        return handle;
    }

    public LocalPropHandle PlaceFill(BoxFill fill) => throw new NotSupportedException();

    public LocalPropHandle PlaceLight(PropLight light)
    {
        var handle = new LocalPropHandle(++_lastHandle);
        Lights[handle] = light;
        return handle;
    }

    public LocalPropHandle PlaceLine(PropLine line) => throw new NotSupportedException();

    public void MoveLine(LocalPropHandle line, Vector3 from, Vector3 to) => throw new NotSupportedException();

    public bool AttachTo(LocalPropHandle prop, MainCharacter character, CharacterMesh mesh, string socket, Vector3 offset, Vector3 rotation) =>
        throw new NotSupportedException();

    public PropRest FindRest(Prop prop, Vector3 from, float maxDrop, out Vector3 rest) => throw new NotSupportedException();

    public PropRest FindPreciseRest(Prop prop, Vector3 from, float maxDrop, float maxTilt, out PreciseRest rest) =>
        throw new NotSupportedException();

    public bool TryMeasure(string asset, float scale, out PropBounds bounds)
    {
        Measurements++;
        if (!Bounds.TryGetValue(asset, out var own))
        {
            bounds = default;
            return false;
        }

        bounds = new PropBounds(own.Min * scale, own.Max * scale);
        return true;
    }

    public bool TryTraceScreen(float screenX, float screenY, float maxDistance, out ScreenTrace trace)
    {
        trace = Screen ?? throw new NotSupportedException();
        return true;
    }

    public void DrawPicture(string asset, float scale, int size, Action<byte[]?> drawn) => throw new NotSupportedException();

    // How high the game's own land lies, wherever it is asked for: none while the game has no landscape there.
    public float? Land { get; set; }

    public bool TryFindGround(float x, float y, float fromZ, float depth, out float groundZ)
    {
        groundZ = Land ?? 0f;
        return Land is { } land && land <= fromZ && land >= fromZ - depth;
    }

    public bool TryListParts(string asset, out IReadOnlyList<PropPart> parts) => throw new NotSupportedException();

    // An outline drawn, and where it was last moved to.
    public readonly record struct Outline(BoxOutline Box, Vector3? MovedTo);
}
