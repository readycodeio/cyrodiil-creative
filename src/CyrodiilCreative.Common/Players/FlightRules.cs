using System.Numerics;

namespace CyrodiilCreative.Common.Players;

// A builder's flight, moved by the flyer's own game once a frame. Speeds in centimetres a second.
public static class FlightRules
{
    public const float Speed = 900f;

    // A flyer who goes back to walking is set down first: the game deals a fall as it finds it, with the cry and the
    // stagger of one even where no harm is taken. The eyes are taken to be this high over the feet, a little more than
    // any character's are, and the feet are left this far over what is under them, so the game sets the character down
    // by a drop too short to count as a fall and never starts it inside the ground. Further down than the reach
    // nothing is looked for: over the open sea the flyer falls as before.
    public const float EyeHeight = 190f;
    public const float LandingGap = 15f;
    public const float LandingReach = 30_000f;

    // How far down a flyer goes to stand on what is under it: from the eyes' height to the ground's, both in
    // centimetres. Zero for a flyer that low already.
    public static float FindDescent(float eyeZ, float groundZ) => MathF.Max(0f, eyeZ - (groundZ + EyeHeight + LandingGap));

    public const float HurriedSpeed = 3200f;

    // A hitch, or the first frame after a load, carries a flyer no farther than this.
    public const float LongestStepSeconds = 0.1f;

    // Forward: the way the camera looks, pitch included. Right: to its right, level. Push: the move input, X to the
    // right and Y ahead, at most 1 long. Rise: 1 while the key for up is held, -1 for down, 0 for neither or both.
    public static Vector3 FindStep(Vector3 forward, Vector3 right, Vector2 push, int rise, bool isHurried, float seconds)
    {
        var speed = isHurried ? HurriedSpeed : Speed;
        var way = forward * push.Y + right * push.X + Vector3.UnitZ * Math.Clamp(rise, -1, 1);
        if (way.LengthSquared() > 1f)
            way = Vector3.Normalize(way);
        return way * (speed * Math.Clamp(seconds, 0f, LongestStepSeconds));
    }
}
