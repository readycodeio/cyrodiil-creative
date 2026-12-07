using System.Numerics;
using CyrodiilCreative.Common.Islands;

namespace CyrodiilCreative.Common.Building;

// The camera of the view from above, as a city builder has it: it looks down at a point of the island's ground (the
// focus, in the island's own measures) from a way off, turned by a yaw and tilted by a pitch, both in degrees. The
// builder moves the focus over the ground, turns and tilts the view round it, and goes nearer or farther. Angles are
// the game's: a yaw of 0 looks along X, and grows to the right.
public readonly record struct OverviewRig(Vector3 Focus, float Yaw, float Pitch, float Distance)
{
    private const float DegreesPerRadian = 180f / MathF.PI;

    // How steeply the view looks down: never level, which would look past the island, and never straight down, where
    // ahead and to the side lose their meaning.
    public const float LeastPitch = 25f;
    public const float MostPitch = 85f;
    public const float StartPitch = 55f;

    // How far the camera stands from its focus, in centimetres.
    public const float LeastDistance = 400f;
    public const float MostDistance = 9000f;
    public const float StartDistance = 2400f;

    // One notch of the wheel goes this much nearer or farther.
    public const float ZoomStep = 1.15f;

    // The focus moves this share of the camera's distance a second, so a move feels the same close up and far out, and
    // faster with the hurry key.
    public const float PanShare = 0.9f;
    public const float HurriedPanShare = 2.4f;

    // A drag across the whole width of the screen turns the view this far, and one down its whole height tilts it this
    // far.
    public const float TurnDegrees = 240f;
    public const float TiltDegrees = 120f;

    // The turning and tilting keys held turn the view this far a second.
    public const float KeyTurnDegrees = 90f;
    public const float KeyTiltDegrees = 45f;

    // A hitch carries the focus no farther than this.
    public const float LongestStepSeconds = 0.1f;

    // The view as it begins: over a point of the ground, looking the way the builder looked.
    public static OverviewRig Over(Vector3 focus, float yaw) => new(focus with { Z = 0f }, yaw, StartPitch, StartDistance);

    // The way the view looks along the ground, and its right.
    public Vector3 Ahead => new(MathF.Cos(Yaw / DegreesPerRadian), MathF.Sin(Yaw / DegreesPerRadian), 0f);

    public Vector3 Right => new(-MathF.Sin(Yaw / DegreesPerRadian), MathF.Cos(Yaw / DegreesPerRadian), 0f);

    // Where the camera stands, in the island's own measures: behind its focus and over it.
    public Vector3 Eye
    {
        get
        {
            var pitch = Pitch / DegreesPerRadian;
            return Focus - Ahead * (MathF.Cos(pitch) * Distance) + Vector3.UnitZ * (MathF.Sin(pitch) * Distance);
        }
    }

    // The focus moved over the ground: push.X to the view's right, push.Y ahead, at most 1 long. It stays over the
    // island, as far past the slab's edge as a piece may stand.
    public OverviewRig Pan(Vector2 push, bool isHurried, float seconds, IslandShape shape)
    {
        if (push.LengthSquared() > 1f)
            push = Vector2.Normalize(push);

        var by = Distance * (isHurried ? HurriedPanShare : PanShare) * Math.Clamp(seconds, 0f, LongestStepSeconds);
        var moved = Focus + (Ahead * push.Y + Right * push.X) * by;
        var reach = shape.HalfSide + IslandShape.Overhang;
        return this with { Focus = new Vector3(Math.Clamp(moved.X, -reach, reach), Math.Clamp(moved.Y, -reach, reach), 0f) };
    }

    // The mouse dragged by these shares of the screen with the turning button held: the ground follows the hand, so a
    // drag to the right turns the view to the left, and a drag down tilts it to look from higher up.
    public OverviewRig Orbit(float across, float down) => this with
    {
        Yaw = MathF.IEEERemainder(Yaw - across * TurnDegrees, 360f),
        Pitch = Math.Clamp(Pitch + down * TiltDegrees, LeastPitch, MostPitch),
    };

    // The turning keys held for this long: turn above zero turns the view to the right, tilt above zero looks from
    // higher up. Each at most 1.
    public OverviewRig Turn(float turn, float tilt, float seconds)
    {
        var held = Math.Clamp(seconds, 0f, LongestStepSeconds);
        return this with
        {
            Yaw = MathF.IEEERemainder(Yaw + Math.Clamp(turn, -1f, 1f) * KeyTurnDegrees * held, 360f),
            Pitch = Math.Clamp(Pitch + Math.Clamp(tilt, -1f, 1f) * KeyTiltDegrees * held, LeastPitch, MostPitch),
        };
    }

    // The wheel turned by this many notches: above zero farther off, below it nearer.
    public OverviewRig Zoom(int notches) =>
        this with { Distance = Math.Clamp(Distance * MathF.Pow(ZoomStep, notches), LeastDistance, MostDistance) };
}
