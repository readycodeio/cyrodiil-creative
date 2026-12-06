using System.Numerics;
using CyrodiilCreative.Common.Players;
using OblivionMP.SDK;
using OblivionMP.SDK.Common.Archetypes.Mixins;
using ReadyM.Api.Idents;
using ReadyM.SDK.Archetypes.Core;
using ReadyM.SDK.Attributes;
using ReadyM.SDK.Client.Entities;

namespace CyrodiilCreative.Client.Players;

// What a flight begins with, to the eye: as anyone on the island takes off, a swirl of dust and feathers at their feet,
// the game's own effect of a Feather spell landing on someone. Every game plays it for itself, for each character it
// sees take off, its own included: the platform's effects are one game's own (IVisualEffects), and who flies is the
// server's word, which every game on the island has (a flyer is frozen and out of the game's collision, PlayerPhysics).
//
// It plays at a point and stays there: the platform has no effect that follows a character, so nothing is drawn on a
// flyer for as long as the flight lasts.
[Service]
internal sealed partial class FlightEffects(IPlayers players, IEntities entities, IVisualEffects effects, PawnWatch pawn)
{
    // The Feather spell's hit: dust that swirls out along the ground and feathers that rise from it.
    private const string TakeOff = "/Game/Art/FX/Magic/Alteration/NS_Spell_Feather_HitEffect.NS_Spell_Feather_HitEffect";

    // How long it plays before the platform stops it: the game's spell effects do not all end by themselves.
    private const float Seconds = 3f;

    // A character's place is its middle: its feet are this far under it.
    private const float FeetUnderMiddle = 90f;

    // Who flies is looked at this often. A take-off seen a moment late is a take-off still.
    private const float EverySeconds = 0.1f;

    // A second on foot, at ten looks a second, before a flight counts as taken off: one who comes onto the island is on
    // foot for less than that before the server holds them where they arrive.
    private const int SettledAfterLooks = 10;

    private readonly TakeOffs<PlayerId> _takeOffs = new(SettledAfterLooks);
    private readonly List<(PlayerId Player, bool Flying)> _seen = [];
    private readonly List<PlayerId> _took = [];
    private readonly Dictionary<PlayerId, Vector3> _places = [];
    private readonly HashSet<PlayerId> _flyers = [];

    private int _pawn;
    private float _lookedAt;

    private void Update()
    {
        if (!pawn.InWorld)
            return;

        // After a load every character is new to this game, and the island's own arrival is no take-off.
        if (pawn.Number != _pawn)
        {
            _pawn = pawn.Number;
            _takeOffs.Forget();
        }

        if (Time.Elapsed - _lookedAt < EverySeconds)
            return;

        _lookedAt = Time.Elapsed;

        _flyers.Clear();
        foreach (var player in entities.Query<Player>())
        {
            if (player is { IsFrozen: true, IgnoresCollision: true })
                _flyers.Add(player.PlayerId);
        }

        _seen.Clear();
        _places.Clear();
        foreach (var character in players.AreaPlayers)
        {
            _seen.Add((character.PlayerId, _flyers.Contains(character.PlayerId)));
            _places[character.PlayerId] = character.Position;
        }

        _takeOffs.See(_seen, _took);
        foreach (var player in _took)
            effects.Play(TakeOff, _places[player] - Vector3.UnitZ * FeetUnderMiddle, Vector3.Zero, 1f, Seconds);
    }
}
