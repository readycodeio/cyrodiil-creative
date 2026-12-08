namespace CyrodiilCreative.Common.Building;

// A turn key held: the press turns one step, and held on past a short wait the turning goes on by itself at a steady
// rate until the key comes up. Times are seconds of one clock. An arrow held on a setting of the photo mode goes on the
// same way (PhotoMode).
public struct HeldTurn
{
    // How long the key is held before the turning goes on by itself, and how long each further step takes.
    public const float AfterSeconds = 0.35f;
    public const float EverySeconds = 0.1f;

    // A hitch turns no more than this many steps at once.
    public const int MostStepsAtOnce = 3;

    // When the next step by itself is due.
    private float _nextAt;

    // The way the held key turns, 1 or -1, and 0 with no key held. Whether it turns by the fine step.
    public int Direction { get; private set; }

    public bool IsFine { get; private set; }

    // The key went down, and turned its one step.
    public void Press(int direction, bool isFine, float now)
    {
        Direction = Math.Sign(direction);
        IsFine = isFine;
        _nextAt = now + AfterSeconds;
    }

    public void Release() => Direction = 0;

    // A frame with the key still down: how many steps are due now.
    public int Advance(float now)
    {
        if (Direction == 0 || now < _nextAt)
            return 0;

        var steps = Math.Min(1 + (int)((now - _nextAt) / EverySeconds), MostStepsAtOnce);

        // After a hitch the steps not taken are let go, not made up for: the next one is a whole step from now.
        var next = _nextAt + steps * EverySeconds;
        _nextAt = next > now ? next : now + EverySeconds;
        return steps;
    }
}
