using System.Numerics;

namespace CyrodiilCreative.Common.Building;

// Where a point of the world shows on the screen, worked out here instead of asked of the game: one such question is a
// call into the engine, and a gizmo's ring or a box drawn round an island's pieces would ask hundreds a frame. A view
// is the eye and three of its lines, through the middle of the screen, through a point to the side of it and through a
// point below it: together they say which way the view looks, which way its right and its down are, and how wide it
// opens. Every other point follows from them.
//
// Points of the screen are shares of it: 0,0 its top left, 1,1 its bottom right.
public readonly record struct ScreenView(Vector3 Eye, Vector3 Forward, Vector3 Right, Vector3 Down, float TanRight, float TanDown)
{
    private const float Middle = 0.5f;

    // Nearer than this to the eye, or behind it, a point is not on the screen.
    private const float Nearest = 1f;

    private const float Tiny = 1e-6f;

    // Center: the view's line through the middle of the screen. Side: its line through the point sideShare of the
    // screen's width right of the middle. Below: through the point belowShare of its height under the middle. False
    // when the three do not make a view, two of them being one line.
    public static bool TryMake(Vector3 eye, Vector3 center, Vector3 side, float sideShare, Vector3 below, float belowShare, out ScreenView view)
    {
        view = default;
        if (center.LengthSquared() < Tiny || !(sideShare > 0f) || !(belowShare > 0f))
            return false;

        var forward = Vector3.Normalize(center);
        float sideDepth = Vector3.Dot(side, forward), belowDepth = Vector3.Dot(below, forward);
        var across = side - forward * sideDepth;
        var under = below - forward * belowDepth;
        if (sideDepth < Tiny || belowDepth < Tiny || across.LengthSquared() < Tiny || under.LengthSquared() < Tiny)
            return false;

        // A line a share of the screen from the middle leans by that share of the whole half opening.
        view = new ScreenView(eye, forward, Vector3.Normalize(across), Vector3.Normalize(under),
            across.Length() / sideDepth * (Middle / sideShare), under.Length() / belowDepth * (Middle / belowShare));
        return true;
    }

    // Where two of the view's lines cross: the eye. The game gives a line of the screen from a point a little way in
    // front of the eye, another point for each line, so the eye is where the lines meet and not where one starts. Each
    // line is a point on it and the way it goes. Two lines that are one give the first one's point.
    public static Vector3 FindEye(Vector3 centerFrom, Vector3 center, Vector3 sideFrom, Vector3 side)
    {
        if (center.LengthSquared() < Tiny || side.LengthSquared() < Tiny)
            return centerFrom;

        var first = Vector3.Normalize(center);
        var second = Vector3.Normalize(side);
        var lean = Vector3.Dot(first, second);
        var apart = 1f - lean * lean;
        if (apart < Tiny)
            return centerFrom;

        var between = centerFrom - sideFrom;
        return centerFrom + first * ((lean * Vector3.Dot(second, between) - Vector3.Dot(first, between)) / apart);
    }

    // False for a point behind the view or at the eye.
    public bool TryProject(Vector3 point, out Vector2 screen)
    {
        var to = point - Eye;
        var depth = Vector3.Dot(to, Forward);
        if (depth < Nearest || TanRight < Tiny || TanDown < Tiny)
        {
            screen = default;
            return false;
        }

        screen = new Vector2(
            Middle + Middle * Vector3.Dot(to, Right) / depth / TanRight,
            Middle + Middle * Vector3.Dot(to, Down) / depth / TanDown);
        return true;
    }
}
