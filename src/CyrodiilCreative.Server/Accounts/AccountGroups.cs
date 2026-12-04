using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Server.Storage;
using Microsoft.Extensions.Logging;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Accounts;

// A piece of a saved group: its key and its stance round the group's bottom centre (GroupStamp).
internal readonly record struct GroupPiece(string Key, PieceSpot Spot);

// What the server tells a game of its account's saved groups (CreativeContracts).
internal interface IGroupAnswers
{
    void ShowGroups(PlayerId to, IReadOnlyList<GroupHeader> groups);

    void GroupPieces(PlayerId to, long group, IReadOnlyList<GroupPiece> pieces);

    void Refused(PlayerId to, BuildRefusal refusal);
}

// The saved groups (GroupWire) of the accounts connected, by player. The list, without the pieces, is read as the player
// joins, without the update thread waiting for the disk, and goes to the game each time it asks for its island, so a
// game that loaded or connected anew has it again, and after every save, renaming and deletion. A group's pieces are
// read the same way when the game asks for them, as the builder first takes the group in hand: the server holds them
// only on disk. A save reads the pieces from the island the builder is on, so a game cannot make one up. Until the list
// is read nothing changes it, as a list written then would not hold what the read brings. Stamping a group is a placing
// as any other (PlacePieces), which the island's rules and room decide. Update thread only.
internal sealed class AccountGroups(IslandStore store, IslandSessions sessions, PieceCatalogue catalogue, IGroupAnswers answers, ILogger logger,
    Func<DateTimeOffset>? clock = null)
{
    // The least time between two saves of an account. Each writes up to GroupWire.MostPieces rows on the store's
    // thread, which the read of an island as its first visitor comes waits behind.
    public static readonly TimeSpan SaveWait = TimeSpan.FromSeconds(2);

    // The most reads of a group's pieces a game may have waiting at once: a builder takes one group in hand at a time.
    public const int MostReadsWaiting = 4;

    private sealed class Holder(Guid account, Task<IReadOnlyList<GroupHeader>> reading)
    {
        public Guid Account { get; } = account;

        public Task<IReadOnlyList<GroupHeader>> Reading { get; } = reading;

        // Null until read, and for good if the read failed. The newest first.
        public List<GroupHeader>? Groups { get; set; }

        public bool Failed { get; set; }

        // The game asked for its island: it is sent the list once read.
        public bool Asked { get; set; }

        public DateTimeOffset? LastSavedAt { get; set; }
    }

    private sealed record PiecesRead(PlayerId Player, long Group, Task<IReadOnlyList<GroupPiece>?> Reading);

    private readonly Func<DateTimeOffset> _clock = clock ?? (() => DateTimeOffset.UtcNow);

    private readonly Dictionary<PlayerId, Holder> _held = [];

    private readonly List<PiecesRead> _reads = [];

    public void Join(PlayerId player, Guid account) => _held[player] = new Holder(account, store.LoadGroups(account));

    public void Leave(PlayerId player)
    {
        _held.Remove(player);
        _reads.RemoveAll(read => read.Player == player);
    }

    // The game asked for its island: the list goes to it now, or once read.
    public void Ask(PlayerId player)
    {
        if (!_held.TryGetValue(player, out var holder))
            return;

        holder.Asked = true;
        if (holder.Groups is { } groups)
            answers.ShowGroups(player, groups);
    }

    // Takes the reads that have come. Every tick.
    public void Update()
    {
        foreach (var (player, holder) in _held)
        {
            if (holder.Groups is not null || holder.Failed || !holder.Reading.IsCompleted)
                continue;

            if (!holder.Reading.IsCompletedSuccessfully)
            {
                holder.Failed = true;
                logger.LogError(holder.Reading.Exception, "[CyrodiilCreative] The saved groups of {Player} could not be read: they stay as they are on disk.", player);
                continue;
            }

            holder.Groups = [.. holder.Reading.Result];
            if (holder.Asked)
                answers.ShowGroups(player, holder.Groups);
        }

        if (_reads.Count == 0)
            return;

        foreach (var read in _reads.Where(read => read.Reading.IsCompleted).ToList())
        {
            _reads.Remove(read);
            if (!read.Reading.IsCompletedSuccessfully)
            {
                logger.LogError(read.Reading.Exception, "[CyrodiilCreative] The pieces of saved group #{Group} could not be read.", read.Group);
                answers.Refused(read.Player, BuildRefusal.GroupsUnread);
            }
            else if (read.Reading.Result is { } pieces)
            {
                // A piece the catalogue dropped since the group was saved would have the whole stamp refused.
                answers.GroupPieces(read.Player, read.Group, [.. pieces.Where(piece => catalogue.Holds(piece.Key))]);
            }
            else
            {
                answers.Refused(read.Player, BuildRefusal.NoSuchGroup);
            }
        }
    }

    // Pieces of the island the player is on, by id, kept as a group under a name. Bottom and size are the game's
    // measure of the pieces' meshes (GroupWire.TryReadShape): the pieces are kept round the bottom, and the size shows
    // on the group's card. The cover is the key of one of the pieces, the first piece's when it names none of them.
    public void Save(PlayerId player, string? name, long[]? ids, float[]? shape, string? cover)
    {
        if (!TryFindRead(player, out var holder, out var groups))
            return;

        if (!GroupWire.TryTidyName(name, out var tidy) || ids is null || !GroupWire.TryReadShape(shape, out var bottom, out var size)
            || ids.Length < GroupWire.LeastPieces || ids.Distinct().Count() != ids.Length)
        {
            answers.Refused(player, BuildRefusal.Malformed);
            return;
        }

        if (ids.Length > GroupWire.MostPieces)
        {
            answers.Refused(player, BuildRefusal.TooMany);
            return;
        }

        if (!sessions.TryFind(player, out var session) || !session.MayBuild(holder.Account))
        {
            answers.Refused(player, BuildRefusal.NotYours);
            return;
        }

        var pieces = new List<GroupPiece>(ids.Length);
        foreach (var id in ids)
        {
            if (!session.Island.TryFind(id, out var piece))
            {
                answers.Refused(player, BuildRefusal.NoSuchPiece);
                return;
            }

            var round = GroupStamp.FromBottom(piece.Spot, bottom);
            if (!round.IsSound)
            {
                answers.Refused(player, BuildRefusal.Malformed);
                return;
            }

            pieces.Add(new GroupPiece(piece.Key, round));
        }

        if (groups.Count >= GroupWire.MostGroups)
        {
            answers.Refused(player, BuildRefusal.GroupsFull);
            return;
        }

        var now = _clock();
        if (holder.LastSavedAt is { } last && now - last < SaveWait)
        {
            answers.Refused(player, BuildRefusal.TooSoon);
            return;
        }

        holder.LastSavedAt = now;
        var coverKey = pieces.Select(piece => piece.Key).FirstOrDefault(key => string.Equals(key, cover, StringComparison.OrdinalIgnoreCase)) ?? pieces[0].Key;
        var group = new GroupHeader(store.TakeNextGroupId(), tidy, coverKey, pieces.Count, size);
        groups.Insert(0, group);
        store.SaveGroup(holder.Account, group, pieces, now);
        answers.ShowGroups(player, groups);
    }

    public void Rename(PlayerId player, long group, string? name)
    {
        if (!TryFindRead(player, out var holder, out var groups))
            return;

        if (!GroupWire.TryTidyName(name, out var tidy))
        {
            answers.Refused(player, BuildRefusal.Malformed);
            return;
        }

        var at = groups.FindIndex(each => each.Id == group);
        if (at < 0)
        {
            answers.Refused(player, BuildRefusal.NoSuchGroup);
            return;
        }

        groups[at] = groups[at] with { Name = tidy };
        store.RenameGroup(holder.Account, group, tidy);
        answers.ShowGroups(player, groups);
    }

    // The group goes from the list. The pieces stamped from it stay on the islands they stand on.
    public void Delete(PlayerId player, long group)
    {
        if (!TryFindRead(player, out var holder, out var groups))
            return;

        if (groups.RemoveAll(each => each.Id == group) == 0)
        {
            answers.Refused(player, BuildRefusal.NoSuchGroup);
            return;
        }

        store.DeleteGroup(holder.Account, group);
        answers.ShowGroups(player, groups);
    }

    // The game asks for a group's pieces: they go to it once read. A read already waiting for the group is not asked
    // twice, and past MostReadsWaiting the game is told it asks too fast.
    public void AskPieces(PlayerId player, long group)
    {
        if (!TryFindRead(player, out var holder, out var groups))
            return;

        if (!groups.Exists(each => each.Id == group))
        {
            answers.Refused(player, BuildRefusal.NoSuchGroup);
            return;
        }

        var waiting = _reads.Where(read => read.Player == player).ToList();
        if (waiting.Exists(read => read.Group == group))
            return;

        if (waiting.Count >= MostReadsWaiting)
        {
            answers.Refused(player, BuildRefusal.TooFast);
            return;
        }

        _reads.Add(new PiecesRead(player, group, store.LoadGroupPieces(holder.Account, group)));
    }

    // The player's groups, once read. The game hears why not.
    private bool TryFindRead(PlayerId player, out Holder holder, out List<GroupHeader> groups)
    {
        groups = null!;
        if (!_held.TryGetValue(player, out holder!))
            return false;

        if (holder.Groups is { } read)
        {
            groups = read;
            return true;
        }

        answers.Refused(player, BuildRefusal.GroupsUnread);
        return false;
    }
}
