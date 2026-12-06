using OblivionMP.SDK;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Players;

// The view of the game's own camera. The player sees their character, as in a creative mode: the first time the
// character stands in the world after the game started, a view through its eyes goes to third person. After every later
// load the view the player last had comes back, should the game have put it in first person meanwhile. F5 while
// building goes through the game's three views in turn, as Minecraft's F5 does through its own: first person, third
// person, and third person from further back. The game keeps each as the player's choice (ICamera.SetView), the view it
// goes back to after a lock. After the third comes the mode's own view from above (Overview), which the keys add
// (BuildKeys), and from it F5 goes to first person again.
[Service]
internal sealed partial class CameraViews(ICamera camera, PawnWatch pawn)
{
    // The game puts its camera in a view of its own as a pawn comes: the view is looked at once it has settled.
    private const float SettleSeconds = 1f;

    // Frames a view the game keeps (a lock of its own, a change while the character gets up) is asked again before the
    // pawn is left as it is.
    private const int MostTries = 30;

    private static readonly CameraView[] InTurn = [CameraView.FirstPerson, CameraView.ThirdPerson, CameraView.ThirdPersonFar];

    // The pawn (PawnWatch.Number) whose view was seen to, and the view the player last had, none before the first pawn.
    private int _seenTo;
    private CameraView? _last;
    private int _tries;

    // The last of the game's three views: the next F5 goes up into the view from above.
    public bool IsFarthest => camera.View == CameraView.ThirdPersonFar;

    // F5: the next of the three views.
    public void Next()
    {
        var now = camera.View ?? CameraView.FirstPerson;
        camera.SetView(InTurn[(Array.IndexOf(InTurn, now) + 1) % InTurn.Length]);
    }

    private void Update()
    {
        if (!pawn.HasSettled(SettleSeconds) || camera.View is not { } view)
            return;

        if (_seenTo == pawn.Number)
        {
            _last = view;
            return;
        }

        var wanted = _last ?? CameraView.ThirdPerson;
        if (view == CameraView.FirstPerson && wanted != CameraView.FirstPerson && !camera.SetView(wanted) && ++_tries < MostTries)
            return;

        _seenTo = pawn.Number;
        _tries = 0;
        _last = camera.View ?? view;
    }
}
