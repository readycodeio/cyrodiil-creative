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

    public int Placements { get; private set; }

    // What the game would measure of an asset, at its own size: none for an asset a test gave no box.
    public Dictionary<string, PropBounds> Bounds { get; } = [];

    public int Measurements { get; private set; }

    // Whether a solid mesh has its actor yet: the game stands none for some seconds after a load.
    public bool SolidsStand { get; set; } = true;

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
        if (Lights.Remove(prop))
            return;

        if (!Standing.Remove(prop))
            throw new ArgumentException("Not placed here, or removed already.", nameof(prop));

        Collides.Remove(prop);
    }

    public bool TryLocate(LocalPropHandle prop, out Vector3 position, out Vector3 rotation)
    {
        if (!Standing.TryGetValue(prop, out var standing))
            throw new ArgumentException("Not placed here, or removed already.", nameof(prop));

        position = standing.Position;
        rotation = standing.Rotation;
        return !Collides[prop] || SolidsStand;
    }

    public void Highlight(LocalPropHandle prop, bool highlighted)
    {
        if (!Standing.ContainsKey(prop))
            throw new ArgumentException("Not placed here, or removed already.", nameof(prop));
    }

    public LocalPropHandle PlaceBox(BoxOutline box) => throw new NotSupportedException();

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

    public bool TryTraceScreen(float screenX, float screenY, float maxDistance, out ScreenTrace trace) => throw new NotSupportedException();

    public void DrawPicture(string asset, float scale, int size, Action<byte[]?> drawn) => throw new NotSupportedException();

    public bool TryFindGround(float x, float y, float fromZ, float depth, out float groundZ) => throw new NotSupportedException();

    public bool TryListParts(string asset, out IReadOnlyList<PropPart> parts) => throw new NotSupportedException();
}
