using System.Numerics;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Common.Building;
using OblivionMP.SDK;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// The view from above, as a city builder has it: a camera of the mode's own over the island, free of the character,
// which stands where it stood. The builder moves it over the ground, turns and tilts it and goes nearer or farther
// (OverviewRig), and builds with the mouse's cursor in place of the crosshair: the build tool aims where the cursor is
// (BuildTool.AimAt) and does there all it does at the crosshair.
//
// The page has the mouse and keys meanwhile, as in the precise tool, and says what the builder does with them
// (BuildOverlay): where the cursor is, which way the move keys push, a drag that turns the view, the wheel. The camera
// is the platform's (ICamera.Set): set anew whenever the view moved, and given back to the game's own as the view from
// above ends. A load takes it away with the pawn, and the view from above ends with it.
//
// The game draws the character for the view its own camera is in, under a camera set here too: its arms alone in first
// person. So from first person the game's camera is held in third person for as long as the view from above lasts
// (ICamera.LockView), and let go once the glide back down is through, while nobody looks through it.
[Service]
internal sealed partial class Overview(
    ICamera camera,
    IPlayers players,
    BuildTool tool,
    PreciseTool precise,
    IslandWorld island,
    PawnWatch pawn,
    GameMenus menus)
{
    // The line through the cursor reaches the ground from the camera's farthest and flattest stand.
    private const float Reach = 40_000f;

    // The view glides up from the game's camera, and back down to it.
    private const float GlideSeconds = 0.35f;

    private OverviewRig _rig;

    // The camera as it was last set, null until it was, and the pawn the view began with.
    private OverviewRig? _shown;
    private int _pawn;

    // The game's own view is held in third person for the view from above, and when the view from above ended, null
    // once the camera and the game's view were given back.
    private bool _viewLocked;
    private float? _leftAt;

    // F5 took the builder down: once the glide is through, the game's view goes on to first person.
    private bool _toFirstPerson;

    // Which way the move keys push now, to the view's right and ahead, and whether the hurry key is held.
    private Vector2 _push;
    private bool _isHurried;

    public bool IsOn { get; private set; }

    // Something the builder did that is heard: a BuildSound.
    public event Action<string>? Sounded;

    // U while building, or F5 from the farthest of the game's own views: up over where the character stands, looking
    // the way the builder looked. False when it cannot be now.
    public bool Enter()
    {
        if (IsOn || !tool.IsOn || precise.IsOn || !pawn.InWorld || !menus.HasGameKeys
            || island.Model is not { Frame: { } frame, MayBuild: true } || players.LocalMainCharacter is not { } me)
        {
            return false;
        }

        _rig = OverviewRig.Over(frame.ToLocal(me.Position), camera.Look?.Yaw ?? 0f).Pan(Vector2.Zero, isHurried: false, 0f, frame.Shape);
        _shown = null;
        _pawn = pawn.Number;
        _push = Vector2.Zero;
        _isHurried = false;
        _leftAt = null;
        _toFirstPerson = false;
        if (!_viewLocked && camera.View == CameraView.FirstPerson)
            _viewLocked = camera.LockView(CameraView.ThirdPerson);

        IsOn = true;
        tool.AimAt(Aim.ScreenMiddle, Aim.ScreenMiddle, Reach);
        Sounded?.Invoke(BuildSound.On);
        return true;
    }

    // F5 in the view from above: down, and on to the first of the game's views, as the round of F5 goes, once the
    // glide down is through (GiveBack): before that the view would glide into a character drawn as its arms alone. A
    // view held in third person for the view from above was first person before, and comes back as it is let go.
    public void LeaveToFirstPerson()
    {
        if (!IsOn)
            return;

        Leave();
        _toFirstPerson = !_viewLocked;
    }

    public void Leave()
    {
        if (!IsOn)
            return;

        IsOn = false;
        tool.EndRemove();
        tool.AimWithCrosshair();
        camera.Reset(GlideSeconds);
        _leftAt = Time.Elapsed;
        Sounded?.Invoke(BuildSound.Off);
    }

    // After the view from above. The platform gives a camera back only while the game has a controller to give it to,
    // and keeps it set otherwise: it is asked back again while it is still set. The game's own view is let go once the
    // glide down is through, so the game changes it while nobody looks through its camera.
    private void GiveBack()
    {
        if (_leftAt is not { } left)
            return;

        if (camera.IsSet)
        {
            // With no pawn the platform would look for one and say in the log that it found none, every frame.
            if (pawn.InWorld)
            {
                camera.Reset(GlideSeconds);
                _leftAt = Time.Elapsed;
            }

            return;
        }

        if (Time.Elapsed - left < GlideSeconds)
            return;

        Unlock();
        _leftAt = null;
        if (_toFirstPerson)
            camera.SetView(CameraView.FirstPerson);

        _toFirstPerson = false;
    }

    private void Unlock()
    {
        if (_viewLocked)
            camera.UnlockView();

        _viewLocked = false;
    }

    // Where the mouse's cursor is, in shares of the screen: the tool aims there.
    public void AimAt(float x, float y)
    {
        if (IsOn && float.IsFinite(x) && float.IsFinite(y))
            tool.AimAt(x, y, Reach);
    }

    // The move keys as they are held now: to the view's right, ahead, and whether in a hurry. Zero for none.
    public void Push(float right, float ahead, bool isHurried)
    {
        if (!float.IsFinite(right) || !float.IsFinite(ahead))
            return;

        _push = new Vector2(Math.Clamp(right, -1f, 1f), Math.Clamp(ahead, -1f, 1f));
        _isHurried = isHurried;
    }

    // The mouse dragged with the turning button held, by these shares of the screen.
    public void Orbit(float across, float down)
    {
        if (IsOn && float.IsFinite(across) && float.IsFinite(down))
            _rig = _rig.Orbit(Math.Clamp(across, -1f, 1f), Math.Clamp(down, -1f, 1f));
    }

    public void Zoom(int notches)
    {
        if (IsOn)
            _rig = _rig.Zoom(Math.Clamp(notches, -4, 4));
    }

    // Before the tool looks through the screen (its update), so it aims through the camera as it stands this frame.
    [UpdateOrder(15)]
    private void Update()
    {
        if (!IsOn)
        {
            GiveBack();
            return;
        }

        // Building ended, the island went, or a load took the camera with the pawn.
        if (!tool.IsOn || precise.IsOn || !pawn.InWorld || pawn.Number != _pawn || island.Model is not { Frame: { } frame, MayBuild: true })
        {
            Leave();
            return;
        }

        // Under a window of the page (the pieces, a guide) the keys are the window's.
        if (!menus.IsPageHolding && _push != Vector2.Zero)
            _rig = _rig.Pan(_push, _isHurried, Time.DeltaTime, frame.Shape);

        // Set anew as the view moved, and again should the game have taken the view for itself.
        if (_shown == _rig && camera.IsSet)
            return;

        if (camera.Set(frame.ToWorld(_rig.Eye), frame.ToWorld(_rig.Focus), _shown is null ? GlideSeconds : 0f))
            _shown = _rig;
    }

    // The mod stops: no frame comes after this one to wait for the glide in.
    private void Stop()
    {
        Leave();
        Unlock();
        _leftAt = null;
    }
}
