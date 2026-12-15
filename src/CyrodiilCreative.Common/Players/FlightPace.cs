namespace CyrodiilCreative.Common.Players;

// How fast a flyer chose to fly: a share, in percent, of both of the flight's speeds (FlightRules.Speed, and
// HurriedSpeed with Shift), picked by steps. Slow enough at the first for a look along a shelf, and at the last, with
// Shift, over the whole island in two seconds. It is the player's own and kept by their page: the server does not know
// it, as it does not move a flyer.
public static class FlightPace
{
    public const int Usual = 100;

    public static readonly int[] Steps = [25, 50, 75, Usual, 150, 200];

    // The next step up (direction above 0) or down, and the end itself at an end.
    public static int Step(int pace, int direction) =>
        Steps[Math.Clamp(Array.IndexOf(Steps, Nearest(pace)) + Math.Sign(direction), 0, Steps.Length - 1)];

    // The step a number from a page is nearest to: what is kept on a machine can be of another build, or anything.
    public static int Nearest(int pace) => Steps.MinBy(step => Math.Abs((long)step - pace));
}
