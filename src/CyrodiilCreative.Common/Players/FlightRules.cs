using System.Numerics;

namespace CyrodiilCreative.Common.Players;

// A builder's flight, moved by the flyer's own game once a frame. Speeds in centimetres a second.
public static class FlightRules
{
    public const float Speed = 900f;

    public const float HurriedSpeed = 3200f;

    // Space pressed twice within this long starts a flight, or ends one, as in Minecraft's creative mode. The first
    // press is the game's own jump.
    public const float DoubleTapSeconds = 0.35f;

    // A flyer who goes back to walking is first brought down onto what is under it, at this speed: the game deals a
    // fall as it finds it, with the cry and the stagger of one even where no harm is taken. A character's position is
    // at its feet, and they are left this far over what is under them, so the game sets the character down by a drop
    // too short to count as a fall and never starts it inside the ground. What is under them is looked for from this
    // high over the feet, inside the character, so that a floor the feet touch is found and not looked through. Further
    // down than the reach nothing is looked for: over the open sea the flyer falls.
    public const float DescentSpeed = 2400f;
    public const float LandingGap = 15f;
    public const float GroundLookHeight = 90f;
    public const float LandingReach = 30_000f;

    // How far down a flyer goes to stand on what is under it: from the height of its feet to the ground's, both in
    // centimetres. Zero for a flyer that low already.
    public static float FindDescent(float feetZ, float groundZ) => MathF.Max(0f, feetZ - (groundZ + LandingGap));

    // How far up one goes to stand on land that lies over the feet, both heights in centimetres: to the same gap over
    // it a descent leaves. Zero for one over the land already.
    public static float FindRise(float feetZ, float landZ) => MathF.Max(0f, landZ + LandingGap - feetZ);

    // How far a flyer being brought down goes this frame, out of the descent still before it: all of it once that is
    // closer than a frame's way.
    public static float FindDescentStep(float descent, float seconds) => MathF.Min(MathF.Max(descent, 0f), DescentSpeed * Math.Clamp(seconds, 0f, LongestStepSeconds));

    // A flyer going down on its own key reaches the ground with this frame's step: it lands there, and walks.
    public static bool ReachesGround(float descent, Vector3 step) => step.Z < 0f && -step.Z >= descent;

    // Ctrl takes a flyer down only once it was held this long with neither Z nor Y: the Ctrl of an undo or a redo goes
    // down a moment before its letter, and would take the flyer down, or land them, on the way.
    public const float DownAfterSeconds = 0.2f;

    // A hitch, or the first frame after a load, carries a flyer no farther than this.
    public const float LongestStepSeconds = 0.1f;

    // Forward: the way the camera looks, pitch included. Right: to its right, level. Push: the move input, X to the
    // right and Y ahead, at most 1 long. Rise: 1 while the key for up is held, -1 for down, 0 for neither or both.
    // Pace: how fast the flyer chose to fly (FlightPace).
    public static Vector3 FindStep(Vector3 forward, Vector3 right, Vector2 push, int rise, bool isHurried, float seconds, int pace = FlightPace.Usual)
    {
        var speed = (isHurried ? HurriedSpeed : Speed) * pace / 100f;
        var way = forward * push.Y + right * push.X + Vector3.UnitZ * Math.Clamp(rise, -1, 1);
        if (way.LengthSquared() > 1f)
            way = Vector3.Normalize(way);
        return way * (speed * Math.Clamp(seconds, 0f, LongestStepSeconds));
    }
}

// Ctrl as a flyer's way down (FlightRules.DownAfterSeconds): down once held a moment, and not at all for the rest of a
// hold that was part of an undo or a redo.
public sealed class DownKey
{
    private float? _since;
    private bool _chord;

    // Ctrl held now, Z or Y held with it, at this time by a clock that goes forward. True while the flyer goes down.
    public bool Read(bool ctrl, bool letter, float now)
    {
        if (!ctrl)
        {
            _since = null;
            _chord = false;
            return false;
        }

        _since ??= now;
        _chord |= letter;
        return !_chord && now - _since.Value >= FlightRules.DownAfterSeconds;
    }
}

// Two presses of one key in quick succession, as a double click: the second of a pair counts, and a third right after
// it starts a new pair rather than making another.
public sealed class DoubleTap(float seconds)
{
    private float? _firstAt;

    // A press at this time, by a clock that goes forward. True for the second of a pair.
    public bool Press(float now)
    {
        if (_firstAt is { } first && now >= first && now - first <= seconds)
        {
            _firstAt = null;
            return true;
        }

        _firstAt = now;
        return false;
    }

    // A press that did not count (one heard while a page or a menu had the keys): the next one starts a pair anew.
    public void Forget() => _firstAt = null;
}
