namespace CyrodiilCreative.Server.Islands;

// How much a game may ask of the server: so many asks at once, and so many more for each second since. A game that
// asks faster is not answered, so one game cannot keep the update thread and the store busy for everyone.
internal sealed class AskBudget(int atOnce, float perSecond)
{
    private float _left = atOnce;

    private float? _spentAt;

    public bool TrySpend(float now)
    {
        if (_spentAt is { } last)
            _left = MathF.Min(atOnce, _left + MathF.Max(0f, now - last) * perSecond);

        _spentAt = now;
        if (_left < 1f)
            return false;

        _left -= 1f;
        return true;
    }
}
