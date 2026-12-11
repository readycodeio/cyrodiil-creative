using OblivionMP.SDK;

namespace CyrodiilCreative.Tests.Fakes;

// The sky of the local player's game as a mod shifts it, kept in memory: how many hours ahead of the clock it is
// shown, and how often that was set.
internal sealed class FakeLocalSky : ILocalSky
{
    // The hours the sky is ahead of the game's clock, 0 for the game's own.
    public float Shift { get; private set; }

    public int Sets { get; private set; }

    public void ShiftHour(float hours)
    {
        Shift = hours;
        Sets++;
    }
}
