namespace CyrodiilCreative.Common.Building;

// The grid's key, G: tapped, the grid goes on or off as the key comes up. Held past a moment, the page shows the
// grid's sizes side by side for as long as the key stays down (the picker), and the key coming up closes it and turns
// nothing on or off. Times are seconds of one clock.
public struct GridKey
{
    // How long the key is held before the picker shows: longer than a tap, short enough that a hold answers at once.
    public const float PickAfterSeconds = 0.3f;

    // Since when the key is down, null while it is up.
    private float? _downAt;

    // The key was held long enough, and is still down: the sizes show.
    public bool IsPicking { get; private set; }

    // The key went down. Said again while it is down (a page's browser says a held key down again and again), it is
    // the same press.
    public void Press(float now) => _downAt ??= now;

    // A frame, with the key down or not as the machine says. True as a tap comes up: the grid goes on or off now. A
    // key that went down and came up between two frames was a tap, however long the frame took.
    public bool Advance(float now, bool isDown)
    {
        if (_downAt is not { } downAt)
            return false;

        if (isDown)
        {
            IsPicking |= now - downAt >= PickAfterSeconds;
            return false;
        }

        var tapped = !IsPicking;
        Release();
        return tapped;
    }

    // The key is no longer the tool's (a window took the keys, building ended): the picker closes, and nothing goes on
    // or off as the key comes up.
    public void Release()
    {
        _downAt = null;
        IsPicking = false;
    }
}
