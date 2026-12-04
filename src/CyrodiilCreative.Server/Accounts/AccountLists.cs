using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Storage;
using Microsoft.Extensions.Logging;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Accounts;

// What the server tells a game of its account's piece lists (CreativeContracts).
internal interface IAccountAnswers
{
    void Favourites(PlayerId to, string[] keys);

    void Recent(PlayerId to, string[] keys);

    void Refused(PlayerId to, BuildRefusal refusal);
}

// The piece lists (PieceLists) of the accounts connected, by player. They are read as the player joins, without the
// update thread waiting for the disk, and go to the game once a join, as it first asks for its island: the game keeps
// its copy through every load after, and a later copy sent over it could undo a star still on its way. Until they are
// read nothing changes them, as a list written then would write over the one on disk. Update thread only.
internal sealed class AccountLists(IslandStore store, PieceCatalogue catalogue, IAccountAnswers answers, ILogger logger)
{
    private sealed class Holder(Guid account, Task<PieceLists> reading)
    {
        public Guid Account { get; } = account;

        public Task<PieceLists> Reading { get; } = reading;

        // Null until read, and for good if the read failed.
        public PieceLists? Lists { get; set; }

        public bool Failed { get; set; }

        // The game asked for its island, and has been sent the lists or will be once they are read.
        public bool Asked { get; set; }

        public bool Sent { get; set; }
    }

    private readonly Dictionary<PlayerId, Holder> _held = [];

    public void Join(PlayerId player, Guid account) => _held[player] = new Holder(account, store.LoadAccount(account));

    public void Leave(PlayerId player) => _held.Remove(player);

    // The game asked for its island: the lists go to it now, or once read, the first time only.
    public void Ask(PlayerId player)
    {
        if (!_held.TryGetValue(player, out var holder))
            return;

        holder.Asked = true;
        Send(player, holder);
    }

    // Takes the reads that have come. Every tick.
    public void Update()
    {
        foreach (var (player, holder) in _held)
        {
            if (holder.Lists is not null || holder.Failed || !holder.Reading.IsCompleted)
                continue;

            if (!holder.Reading.IsCompletedSuccessfully)
            {
                holder.Failed = true;
                logger.LogError(holder.Reading.Exception, "[CyrodiilCreative] The piece lists of {Player} could not be read: they stay as they are on disk.", player);
                continue;
            }

            holder.Lists = WithoutGone(holder.Account, holder.Reading.Result);
            Send(player, holder);
        }
    }

    public void SetFavourite(PlayerId player, string? key, bool on)
    {
        if (!_held.TryGetValue(player, out var holder) || holder.Lists is not { } lists)
            return;

        // A piece goes in as the catalogue writes its key; one is taken out as the list holds it
        if (key is null || (on && !catalogue.TryNormalize(key, out key)))
        {
            Refuse(player, lists, BuildRefusal.UnknownPiece);
            return;
        }

        if (!lists.TrySetFavourite(key, on))
        {
            Refuse(player, lists, BuildRefusal.FavouritesFull);
            return;
        }

        store.SaveFavourites(holder.Account, lists.Favourites);
    }

    // A star the server did not take for a reason of its own (TooFast): the game starred at once, so it is given the
    // server's favourites again.
    public void RefuseFavourite(PlayerId player, BuildRefusal refusal)
    {
        if (_held.TryGetValue(player, out var holder) && holder.Lists is { } lists)
            Refuse(player, lists, refusal);
    }

    // The player placed these pieces: they go to the top of the account's recent pieces.
    public void Use(PlayerId player, IReadOnlyList<string> keys)
    {
        if (!_held.TryGetValue(player, out var holder) || holder.Lists is not { } lists || !lists.Use(keys))
            return;

        store.SaveRecent(holder.Account, lists.Recent);
        answers.Recent(player, [.. lists.Recent]);
    }

    // A piece the catalogue dropped since it was listed shows nowhere and could never be taken out: it goes.
    private PieceLists WithoutGone(Guid account, PieceLists read)
    {
        var lists = new PieceLists(read.Favourites.Where(catalogue.Holds), read.Recent.Where(catalogue.Holds));
        if (lists.Favourites.Count != read.Favourites.Count)
            store.SaveFavourites(account, lists.Favourites);

        if (lists.Recent.Count != read.Recent.Count)
            store.SaveRecent(account, lists.Recent);

        return lists;
    }

    private void Refuse(PlayerId player, PieceLists lists, BuildRefusal refusal)
    {
        answers.Refused(player, refusal);
        answers.Favourites(player, [.. lists.Favourites]);
    }

    private void Send(PlayerId player, Holder holder)
    {
        if (!holder.Asked || holder.Sent || holder.Lists is not { } lists)
            return;

        holder.Sent = true;
        answers.Favourites(player, [.. lists.Favourites]);
        answers.Recent(player, [.. lists.Recent]);
    }
}
