using System.Numerics;
using CyrodiilCreative.Client.Building;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Network;
using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Players;
using OblivionMP.SDK;
using OblivionMP.SDK.Common.Archetypes.Mixins;
using OblivionMpCSharpMod.Input;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Players;

// A builder's flight. The server takes the character out of the game's physics, on the player's entity, and this moves
// it where the camera looks for as long as the server holds it so: the move keys along the view, Space up, Ctrl down,
// Shift faster. Ctrl held down onto the ground lands there, as in Minecraft. How fast, the flyer picks (FlightPace):
// Shift and the mouse wheel (BuildKeys), kept by the page from one session to the next.
//
// Space twice starts a flight (Toggle), and twice again brings the flyer down onto what is under it and has them walk.
// The player walks unless they chose to fly: a flight the server began (an arrival, a backup brought back, which puts
// everyone in flight) ends by itself once the island stands in this game, by the same descent.
//
// An arrival is no flight to the player: the server holds the character where it arrives, a step over the ground, only
// because the ground does not stand in this game yet. Until it does the keys move nothing, the page says the player is
// arriving, and Space twice makes it a flight of their own. So a player starts on foot, as the mode's default is.
// Where the island stands at a place of the game's world and its spot lies under the land, the one held there is
// brought up onto the land first.
//
// A player off the island (the game's map took them somewhere, or they flew) asks back onto it (ReturnToIsland): the
// server holds them in the air and writes the place, which from afar is a load of the game and a new pawn's arrival,
// and from near by neither. Until the server says they are back (Returned) the keys move nothing, as on an arrival, and
// then they are brought down to walk, whatever they did before they asked.
//
// A backup brought back puts everyone on the island in flight before its changes come, so that nobody falls through a
// floor that goes: a flight the player did not ask for that begins after the island stood is held until the island has
// risen again.
//
// The flyer faces the way the camera looks, so that in third person, and to everyone else, it flies ahead and not
// sideways: the game does not turn a character it does not move. Ctrl is taken from the game while the flight has the
// keys, or each press to go down would also toggle the game's crouch, and the flyer would land crouched.
[Service]
internal sealed partial class Flight(
    IPlayers players,
    ILocalCharacter character,
    ICamera camera,
    IInput input,
    GameMenus menus,
    IslandWorld island,
    PawnWatch pawn,
    RpcHandlers rpc,
    BuildTool tool)
{
    // A turn of the view smaller than this does not turn the flyer again, in degrees.
    private const float LeastTurnDegrees = 0.5f;

    // How long the flyer is held still after asking the server to walk, for its answer. A refusal (the server had not
    // heard that the ground stands) leaves them flying, the flight then theirs to end.
    private const float WalkAnswerSeconds = 2f;

    // A backup's word that it was brought back may come before the flight it began, by this long at most. A flight held
    // for the island's rising is let go after the longest of these at the latest.
    private const float BroughtBackBeforeSeconds = 10f;
    private const float HeldForRiseMostSeconds = 30f;

    // A return the server never answered is given up after this long, and the flight is the player's again.
    private const float ReturnMostSeconds = 15f;

    // The player chose to fly, with this pawn: the flight is theirs until they end it.
    private bool _chosen;

    // Being brought down to walk.
    private bool _descending;

    // The flight a backup began, held until the island has risen again: since when, and whether it was seen rising.
    private bool _heldForRise;
    private float _heldSince;
    private bool _sawRising;
    private float _broughtBackAt = float.MinValue;
    private bool _wasFlying;

    // When the player asked back onto the island, null while they do not wait for it.
    private float? _returnAskedAt;

    private readonly DownKey _down = new();

    // Ctrl is down for the wheel's sake (BuildKeys: Ctrl and the wheel turn what is in hand): no way down until it
    // comes up again.
    private bool _ctrlForWheel;

    // When the server was last asked to let the flyer walk, null while no answer is awaited.
    private float? _walkAskedAt;

    private int _pawnSeen;

    // The yaw the flyer was last turned to, null for none since the flight began.
    private float? _facing;

    // The binds that take Ctrl from the game while the flight has the keys.
    private readonly List<IDisposable> _ctrl = [];

    // How fast the player chose to fly, in percent of the flight's own speeds (FlightPace).
    public int Pace { get; private set; } = FlightPace.Usual;

    // The pace the page kept from an earlier session.
    public void SetPace(int pace) => Pace = FlightPace.Nearest(pace);

    // A step faster (direction above 0) or slower. False at an end, where nothing changes.
    public bool StepPace(int direction)
    {
        var next = FlightPace.Step(Pace, direction);
        if (next == Pace)
            return false;

        Pace = next;
        return true;
    }

    public bool IsFlying => players.LocalPlayer is { IsFrozen: true, IgnoresCollision: true };

    // Flying as the player knows it, with the keys moving them: by their own choice, or held up while a backup is
    // brought back. Not an arrival's wait for the ground, and not the way down to it, begun or about to begin.
    public bool IsAloft => IsFlying && !IsArriving && !IsComingDown;

    // Held where they arrived, by no choice of theirs, until the ground of this pawn's island stands in this game, or on
    // the way back onto the island.
    public bool IsArriving => IsFlying && (IsReturning || (!_chosen && !island.HasReportedGround && !_descending && _walkAskedAt is null));

    private bool IsReturning => _returnAskedAt is not null;

    // On the way down to walk: brought down, waiting for the server's word to walk, or held by no choice of theirs
    // over ground that stands, which the next update brings them down onto.
    private bool IsComingDown => _descending || _walkAskedAt is not null || (!_chosen && !_heldForRise && !IsReturning && MayWalk);

    // The island's ground stands in this game, the server has heard so, and the island does not rise again: a floor not
    // yet standing is air. Where the player's own travel left them off the island none of that is under them: the land
    // there came with the game's load.
    public bool MayWalk => IsLeftAway || (island.HasReportedGround && !island.Model.IsRising);

    private bool IsLeftAway => island.IsOff && pawn.InWorld && island.LeftAwayFor == pawn.Number;

    // The player asks back onto their island, from wherever they are. What they did with the flight until now ends.
    public void ReturnToIsland()
    {
        _returnAskedAt = Time.Elapsed;
        _chosen = false;
        _descending = false;
        _walkAskedAt = null;
        _heldForRise = false;
        rpc.SendReturnToIsland();
    }

    // Space twice: into the air, or, flying, down onto what is under the flyer and walking. During that descent, back
    // to flying. False when the flyer may not walk yet, and nothing changes.
    public bool Toggle()
    {
        // Held for an arrival: the server holds the character already, and the flight is the player's from here.
        if (IsArriving)
        {
            _returnAskedAt = null;
            _chosen = true;
            return true;
        }

        // Not flying, or asked to walk and not answered yet: to the air, and the flight is the player's.
        if (!IsFlying || _walkAskedAt is not null)
        {
            _chosen = true;
            _descending = false;
            _walkAskedAt = null;
            _heldForRise = false;
            rpc.SendSetFlying(true);
            return true;
        }

        if (_descending)
        {
            _descending = false;
            _chosen = true;
            return true;
        }

        if (!MayWalk)
            return false;

        _chosen = false;
        _descending = true;
        return true;
    }

    private void Start()
    {
        island.BroughtBack += OnBroughtBack;
        island.Refused += OnRefused;
        rpc.ReturnedArrived += OnReturned;
    }

    private void Stop()
    {
        island.BroughtBack -= OnBroughtBack;
        island.Refused -= OnRefused;
        rpc.ReturnedArrived -= OnReturned;
        GiveCtrlBack();
    }

    // The server has the character where arrivals stand: the next update brings it down to walk.
    private void OnReturned(int pawnNumber)
    {
        if (pawnNumber == pawn.Number)
            _returnAskedAt = null;
    }

    // A refusal does not say of what, and one who flew off the island may still be building: only what the server refuses
    // a return with ends the wait for it. Whoever flew goes on flying.
    private void OnRefused(BuildRefusal refusal)
    {
        if (!IsReturning || refusal is not (BuildRefusal.OnTheWay or BuildRefusal.TooSoon))
            return;

        _returnAskedAt = null;
        _chosen = IsFlying;
    }

    private void OnBroughtBack() => _broughtBackAt = Time.Elapsed;

    // Ctrl and a notch of the wheel: this press of Ctrl is no way down.
    public void KeepCtrlForWheel() => _ctrlForWheel = true;

    private void Update()
    {
        island.SeeCharacter(players.LocalMainCharacter?.Position);
        if (!input.IsKeyDown(ModifierKeys.Control))
            _ctrlForWheel = false;

        // Each pawn (a load, a visit) starts walking: a flight the server begins for it is not the player's choice.
        if (pawn.Number != _pawnSeen)
        {
            _pawnSeen = pawn.Number;
            _chosen = false;
            _descending = false;
            _walkAskedAt = null;
            _heldForRise = false;
            _returnAskedAt = null;
        }

        if (_returnAskedAt is { } returned && Time.Elapsed - returned >= ReturnMostSeconds)
        {
            _returnAskedAt = null;
            _chosen = IsFlying;
        }

        var flying = IsFlying;
        var began = flying && !_wasFlying;
        _wasFlying = flying;
        HoldCtrl(flying && pawn.InWorld && menus.HasGameKeys);
        if (!flying)
        {
            _descending = false;
            _walkAskedAt = null;
            _heldForRise = false;
            _facing = null;
            return;
        }

        // A flight the player did not ask for, begun after the island stood for this pawn: a backup being brought back,
        // where it is no way back onto the island.
        if (began && !_chosen && !IsReturning && island.HasReportedGround)
        {
            _heldForRise = true;
            _heldSince = Time.Elapsed;
            _sawRising = false;
        }

        if (_heldForRise)
        {
            _sawRising |= island.Model.IsRising;
            var risen = !island.Model.IsRising && (_sawRising || _broughtBackAt >= _heldSince - BroughtBackBeforeSeconds);
            if (risen || Time.Elapsed - _heldSince >= HeldForRiseMostSeconds)
                _heldForRise = false;
        }

        // Not in the view from above, whose camera is the mode's own and turns round the island, not with the flyer.
        if (!menus.IsPageBuilding && camera.Look is { } facing)
            Face(facing.Yaw);

        if (_walkAskedAt is { } asked)
        {
            if (Time.Elapsed - asked < WalkAnswerSeconds)
                return;

            // Still flying: the server refused. The flight is the player's, not asked again and again.
            _walkAskedAt = null;
            _chosen = true;
        }

        if (!_chosen && !_descending && !_heldForRise && !IsReturning && MayWalk)
        {
            _descending = true;
            RiseOntoLand();
        }

        // Brought down whatever has the keys: no key of the player's moves it.
        if (_descending)
        {
            if (MayWalk && pawn.InWorld)
                Descend();
            return;
        }

        // An arrival's wait for the ground is no flight: the keys move nothing until the player walks or chose to fly.
        if (IsArriving)
            return;

        // Under the catalogue, the chat's line or a menu of the game, and in the view from above, the keys are not the
        // flight's.
        if (!menus.HasGameKeys || camera.Look is not { } look)
            return;

        // Ctrl with Z or Y is an undo or a redo, not a way down. With Q or E it is a fine turn of what a builder has
        // in hand: with nothing to turn those are the game's own keys, and Ctrl still goes down. With Delete it clears
        // the island (BuildTool.PressClearKey), and with the wheel it turns what is in hand (KeepCtrlForWheel).
        var turning = tool is { IsOn: true, HasInHand: true } && (input.IsKeyDown(Key.Q) || input.IsKeyDown(Key.E));
        var chord = input.IsKeyDown(Key.Z) || input.IsKeyDown(Key.Y) || input.IsKeyDown(Key.DEL) || turning || _ctrlForWheel;
        var down = _down.Read(input.IsKeyDown(ModifierKeys.Control), chord, Time.Elapsed);
        var rise = (input.IsKeyDown(Key.SPACE) ? 1 : 0) - (down ? 1 : 0);
        var step = FlightRules.FindStep(look.Forward, look.Right, input.MoveAxis, rise, input.IsKeyDown(ModifierKeys.Shift), Time.DeltaTime, Pace);
        if (step == default)
            return;

        // Down onto the ground: the flyer lands there and walks, with the step cut where the ground is.
        if (rise < 0 && MayWalk && TryFindDescent(out var descent) && FlightRules.ReachesGround(descent, step))
        {
            character.MoveBy(step with { Z = -descent });
            _chosen = false;
            AskToWalk();
            return;
        }

        character.MoveBy(step);
    }

    // A frame's way down toward what is under the flyer, and walking once there. With nothing under it within reach
    // (the open sea) the flyer walks where it is, and falls.
    private void Descend()
    {
        if (!TryFindDescent(out var descent))
        {
            AskToWalk();
            return;
        }

        var step = FlightRules.FindDescentStep(descent, Time.DeltaTime);
        if (step > 0f)
            character.MoveBy(new Vector3(0f, 0f, -step));

        if (descent - step <= 0f)
            AskToWalk();
    }

    // One held at a location's spot that lies under the land is brought up onto it before the way down, which then
    // has nothing left to go: let go where they were held, they would fall out of the world (IslandModel.TryFindLandOver).
    private void RiseOntoLand()
    {
        if (players.LocalMainCharacter is not { } me || !island.Model.TryFindLandOver(me.Position, out var land))
            return;

        var rise = FlightRules.FindRise(me.Position.Z, land);
        if (rise > 0f)
            character.MoveBy(new Vector3(0f, 0f, rise));
    }

    // How far down the flyer goes to stand on what is under its feet: the island's ground or a piece on it.
    private bool TryFindDescent(out float descent)
    {
        descent = 0f;
        if (players.LocalMainCharacter is not { } me)
            return false;

        var feet = me.Position;
        var from = feet + new Vector3(0f, 0f, FlightRules.GroundLookHeight);
        if (camera.FindObstacle(from, feet - new Vector3(0f, 0f, FlightRules.LandingReach)) is not { } ground)
            return false;

        descent = FlightRules.FindDescent(feet.Z, ground.Z);
        return true;
    }

    private void Face(float yaw)
    {
        if (_facing is { } was && MathF.Abs(MathF.IEEERemainder(yaw - was, 360f)) < LeastTurnDegrees)
            return;

        if (character.TurnTo(yaw))
            _facing = yaw;
    }

    private void HoldCtrl(bool wanted)
    {
        if (wanted && _ctrl.Count == 0)
        {
            _ctrl.Add(input.RegisterKeyBind(Key.LEFT_CONTROL, static () => { }, KeySource.BeforeGame));
            _ctrl.Add(input.RegisterKeyBind(Key.RIGHT_CONTROL, static () => { }, KeySource.BeforeGame));
        }
        else if (!wanted && _ctrl.Count > 0)
        {
            GiveCtrlBack();
        }
    }

    private void GiveCtrlBack()
    {
        foreach (var bind in _ctrl)
            bind.Dispose();

        _ctrl.Clear();
    }

    private void AskToWalk()
    {
        _descending = false;
        _walkAskedAt = Time.Elapsed;
        rpc.SendSetFlying(false);
    }
}
