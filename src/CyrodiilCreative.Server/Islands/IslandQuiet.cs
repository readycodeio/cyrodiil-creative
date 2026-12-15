using Microsoft.Extensions.Logging;
using OblivionMP.SDK.Common.Archetypes;
using OblivionMP.SDK.Common.Archetypes.Mixins;
using OblivionMP.SDK.Serverside.World;
using ReadyM.Relay.Common.Oblivion.ECS.Values.Scripting;
using ReadyM.SDK.Attributes;
using ReadyM.SDK.Server.Entities;

namespace CyrodiilCreative.Server.Islands;

// Nobody of the game's own lives on an island, and no quest runs (CreativeConfig.NoNpcs and NoQuests): a builder is
// alone with their guests.
//
// An island's world is not seeded, so the server puts no people in it, and still they come by two ways: the game of
// whoever loads a cell reports the people and creatures it finds there, and the server makes one of each
// (WorldRefs.OnActorDiscovered); and it rolls the creatures of the spawn points that game reports, which nothing says.
// So the first are put away as the server makes them, and the worlds in use are looked over a few times a second for
// the rest, and for one a script of the game's brought back. Put away is the game's own disabled state
// (Presence.IsDisabled), which every game follows: no body, no AI. A game shows one it found itself until the
// server's word is back, at the edge of what it has loaded or under the load's black screen.
//
// Left as they are: what a player summons, which is no Npc to the platform, and an NPC the server itself stood
// (IPlacedNpcs), which is frozen, as none of the game's own ever is.
[Service]
internal sealed partial class IslandQuiet(IEntities entities, WorldRefs refs, IslandLedger ledger, CreativeConfig config, ILogger logger)
{
    private const float LookEverySeconds = 0.25f;

    private float _lookedAt = float.MinValue;

    private bool _questsStopped;

    // A look that threw is said once: it comes again a few times a second.
    private bool _saidFailed;

    private void Start() => refs.OnActorDiscovered += OnActorDiscovered;

    private void Stop() => refs.OnActorDiscovered -= OnActorDiscovered;

    private void Update()
    {
        if (Time.Elapsed - _lookedAt < LookEverySeconds)
            return;

        _lookedAt = Time.Elapsed;
        try
        {
            StopQuests();
            if (!config.NoNpcs)
                return;

            foreach (var session in ledger.Sessions.All)
            {
                if (session.World is not { } world)
                    continue;

                foreach (var npc in entities.Query<Npc>().InDimension(world))
                    PutAway(npc);
            }
        }
        catch (Exception exception)
        {
            if (!_saidFailed)
                logger.LogError(exception, "[CyrodiilCreative] The islands could not be looked over for people. Said once.");

            _saidFailed = true;
        }
    }

    // One rule for the whole server, which the platform saves with its world and sends to each game before that loads
    // its own: no game runs the script of any quest, so none starts, says anything or moves on by itself. What a
    // player's save has in its journal already stays there. Written either way, so a server turned back to quests has
    // them again.
    private void StopQuests()
    {
        if (_questsStopped)
            return;

        entities.World.As<ScriptPolicyDefault>().Quests = config.NoQuests ? QuestScriptPolicy.Block : QuestScriptPolicy.Run;
        _questsStopped = true;
        if (config.NoQuests)
            logger.LogInformation("[CyrodiilCreative] No quest of the game's runs its script.");
    }

    private void OnActorDiscovered(Npc npc)
    {
        if (config.NoNpcs)
            PutAway(npc);
    }

    private static void PutAway(Npc npc)
    {
        if (!npc.IsDisabled && !npc.IsFrozen)
            npc.IsDisabled = true;
    }
}
