using System.Numerics;
using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Common.Players;
using OblivionMP.SDK;
using OblivionMP.SDK.Common.Archetypes.Mixins;
using OblivionMpCSharpMod.Input;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Players;

// A builder's flight. The server takes the character out of the game's physics, on the player's entity, and this moves
// it where the camera looks for as long as the server holds it so: the move keys along the view, Space up, Ctrl down,
// Shift faster.
[Service]
internal sealed partial class Flight(IPlayers players, ILocalCharacter character, ICamera camera, ILocalProps props, IInput input, GameMenus menus)
{
    // The middle of the screen, in shares of it: the line through it starts at the eyes.
    private const float Middle = 0.5f;

    public bool IsFlying => players.LocalPlayer is { IsFrozen: true, IgnoresCollision: true };

    // Down onto what is under the flyer, the island's ground or a piece on it, before the server gives the character
    // back to the game: thawed in the air it would fall, and cry out as it landed.
    public void Land()
    {
        if (!IsFlying || !props.TryTraceScreen(Middle, Middle, 1f, out var view))
            return;

        var eyes = view.Origin;
        if (camera.FindObstacle(eyes, eyes - new Vector3(0f, 0f, FlightRules.LandingReach)) is not { } ground)
            return;

        var descent = FlightRules.FindDescent(eyes.Z, ground.Z);
        if (descent > 0f)
            character.MoveBy(new Vector3(0f, 0f, -descent));
    }

    private void Update()
    {
        if (!IsFlying || camera.Look is not { } look)
            return;

        // Under the catalogue, the chat's line or a menu of the game the keys are not the flight's.
        if (menus.IsAnyOpen)
            return;

        var rise = (input.IsKeyDown(Key.SPACE) ? 1 : 0) - (input.IsKeyDown(ModifierKeys.Control) ? 1 : 0);
        var step = FlightRules.FindStep(look.Forward, look.Right, input.MoveAxis, rise, input.IsKeyDown(ModifierKeys.Shift), Time.DeltaTime);
        if (step != default)
            character.MoveBy(step);
    }
}
