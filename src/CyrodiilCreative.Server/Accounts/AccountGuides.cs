using CyrodiilCreative.Common.Players;
using CyrodiilCreative.Server.Storage;
using Microsoft.Extensions.Logging;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Accounts;

// What the server tells a game of the guides its account has seen (CreativeContracts.GuidesSeen).
internal interface IGuideAnswers
{
    void ShowGuides(PlayerId to, string[] guides);
}

// The guides each connected account has seen (Guides), by player. They are read as the player joins, without the update
// thread waiting for the disk, and go to the game every time it asks for its island once read: the game counts what it
// was told as unread after every new pawn. A guide is only ever seen, never unseen, so one the game marks is written at
// once, read or not, and joins what is read. Each is written once a connection at most, so a game that says one over and
// over writes nothing more. Update thread only.
internal sealed class AccountGuides(IslandStore store, IGuideAnswers answers, ILogger logger)
{
    private sealed class Holder(Guid account, Task<IReadOnlyList<string>> reading)
    {
        public Guid Account { get; } = account;

        public Task<IReadOnlyList<string>> Reading { get; } = reading;

        // Null until read, and for good if the read failed.
        public HashSet<string>? Seen { get; set; }

        public bool Failed { get; set; }

        // The game asked for its island before the guides were read: they go to it once read.
        public bool Waiting { get; set; }

        // The guides the game marked seen in this connection.
        public HashSet<string> Marked { get; } = [];
    }

    private readonly Dictionary<PlayerId, Holder> _held = [];

    public void Join(PlayerId player, Guid account) => _held[player] = new Holder(account, store.LoadGuides(account));

    public void Leave(PlayerId player) => _held.Remove(player);

    // The game asked for its island: the guides go to it now, or once read.
    public void Ask(PlayerId player)
    {
        if (!_held.TryGetValue(player, out var holder))
            return;

        if (holder.Seen is not null)
            Send(player, holder);
        else
            holder.Waiting = !holder.Failed;
    }

    // Takes the reads that have come. Every tick.
    public void Update()
    {
        foreach (var (player, holder) in _held)
        {
            if (holder.Seen is not null || holder.Failed || !holder.Reading.IsCompleted)
                continue;

            if (!holder.Reading.IsCompletedSuccessfully)
            {
                holder.Failed = true;
                holder.Waiting = false;
                logger.LogError(holder.Reading.Exception, "[CyrodiilCreative] The guides {Player} has seen could not be read: the game shows none.", player);
                continue;
            }

            holder.Seen = [.. holder.Reading.Result, .. holder.Marked];
            if (holder.Waiting)
                Send(player, holder);
        }
    }

    // The player has seen a guide: written once, as the store keeps it for every machine. A name not of Guides is passed
    // over.
    public void See(PlayerId player, string? guide)
    {
        if (!Guides.IsKnown(guide) || !_held.TryGetValue(player, out var holder) || !holder.Marked.Add(guide!))
            return;

        if (holder.Seen?.Add(guide!) == false)
            return;

        store.SaveGuide(holder.Account, guide!, DateTimeOffset.UtcNow);
    }

    private void Send(PlayerId player, Holder holder)
    {
        holder.Waiting = false;
        answers.ShowGuides(player, [.. holder.Seen!.Order(StringComparer.Ordinal)]);
    }
}
