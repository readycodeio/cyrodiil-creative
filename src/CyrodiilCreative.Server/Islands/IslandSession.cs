using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Server.Backups;
using CyrodiilCreative.Server.Building;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Server.Islands;

// Why an island does not let an account on: it bars the account, it is private, it is by invitation and the account was
// not asked, or its owner is away and nothing lets the account on without them, it has as many on it as it takes, or it
// was never made.
internal enum EntryRefusal
{
    None = 0,
    Barred,
    Private,
    Invited,
    Crowded,
    NoIsland,
}

// An island in use: the island, its backups, the world of its own it stands in, and who is on it, each with their
// account. A builder's history lasts while they stay.
internal sealed class IslandSession(Island island, Task<IReadOnlyList<IslandBackup>>? backups = null)
{
    private readonly Dictionary<PlayerId, BuildHistory> _histories = [];

    private readonly Dictionary<PlayerId, Guid> _visitors = [];

    public Island Island { get; } = island;

    // The island's backups, as the store reads them (none, when nothing reads them).
    public BackupShelf Backups { get; } = new(backups ?? Task.FromResult<IReadOnlyList<IslandBackup>>([]));

    // The platform's dimension the island stands in, once its first visitor was put in one (IslandWorlds).
    public DimensionId? World { get; set; }

    // The accounts the owner invited onto the island whose invitation still waits (IslandAccess.Invite): while it is by
    // invitation, they may come as long as the owner is on it. An invitation that ends takes its account out.
    public HashSet<Guid> Asked { get; } = [];

    // The players on the island who stay on it as invited though nothing lets their account on any more: their
    // invitation ended, or they were no longer let build, while they were on it (LetStay). Each only until they leave the
    // island: one who comes back, or whose game reconnects, is let on as anyone is.
    private readonly HashSet<PlayerId> _staying = [];

    // Changes of more pieces than one message carries, every piece removed or that taken back, on this island: two at
    // once, so a clearing and its undo, and then one in five seconds. Each is written piece by piece, and the read of an
    // island as its first visitor comes, which the update thread waits for, waits behind that.
    public AskBudget WholeChanges { get; } = new(atOnce: 2, perSecond: 0.2f);

    public IReadOnlyCollection<PlayerId> Visitors => _visitors.Keys;

    public bool IsEmpty => _visitors.Count == 0;

    // The island's owner is on it.
    public bool OwnerIsHere => _visitors.ContainsValue(Island.Owner);

    // Everyone on the island but its owner.
    public IEnumerable<PlayerId> Guests => _visitors.Where(each => each.Value != Island.Owner).Select(each => each.Key);

    // As many others as the island takes are on it: the owner's place is always kept.
    public bool IsFull => _visitors.Count(each => each.Value != Island.Owner) >= VisitWire.MostGuests;

    // The island's owner builds on it, and a co-builder: while the owner is on it, or at any time when the island lets its
    // co-builders build alone.
    public bool MayBuild(Guid account) =>
        account == Island.Owner || (Island.CoBuilders.ContainsKey(account) && (OwnerIsHere || Island.CoBuildersAlone));

    public IslandRole RoleOf(Guid account) =>
        account == Island.Owner ? IslandRole.Owner : Island.CoBuilders.ContainsKey(account) ? IslandRole.CoBuilder : IslandRole.Guest;

    // Whether a player of this account may come onto the island: its owner always, a barred account never, anyone else
    // while it is public; while it is by invitation, one the owner invited while the owner is on it, and a co-builder
    // while the owner is on it or at any time when the island lets its co-builders build alone.
    public bool Admits(Guid account) => Admits(Island, account, OwnerIsHere, Asked.Contains(account));

    // Whether this player, of this account, who is on the island, may stay: as Admits, but the owner's leaving sends
    // nobody home, and one let stay as invited (LetStay) counts as invited. A change of access or a bar does send home,
    // by this.
    public bool Keeps(PlayerId visitor, Guid account) =>
        Admits(Island, account, ownerIsHere: true, Asked.Contains(account) || _staying.Contains(visitor));

    // Every player of this account on the island stays on it as invited, until they leave it.
    public void LetStay(Guid account)
    {
        foreach (var (visitor, each) in _visitors)
        {
            if (each == account)
                _staying.Add(visitor);
        }
    }

    // Admits, of an island nobody is on: its owner is not on it, so by invitation lets nobody else on but co-builders, and
    // those only when the island lets them build alone.
    public static bool AdmitsOnto(Island island, Guid account) => Admits(island, account, ownerIsHere: false, asked: false);

    // Why an account the island does not let on is not: barred, else the island's access.
    public static EntryRefusal Why(Island island, Guid account)
    {
        if (island.Bars.ContainsKey(account))
            return EntryRefusal.Barred;

        return island.Access == AccessMode.Invited ? EntryRefusal.Invited : EntryRefusal.Private;
    }

    // Why a player sent home from an island that no longer lets them on is home, as they are told it: barred, as the
    // owner sending them; else the island's access.
    public static HomeReason HomeReasonOf(EntryRefusal refusal) => refusal switch
    {
        EntryRefusal.Barred => HomeReason.SentHome,
        EntryRefusal.Invited => HomeReason.MadeInvited,
        _ => HomeReason.MadePrivate,
    };

    public static HomeReason Refusal(Island island, Guid account) => HomeReasonOf(Why(island, account));

    private static bool Admits(Island island, Guid account, bool ownerIsHere, bool asked)
    {
        if (account == island.Owner)
            return true;

        if (island.Bars.ContainsKey(account))
            return false;

        return island.Access switch
        {
            AccessMode.Public => true,
            AccessMode.Invited => island.CoBuilders.ContainsKey(account) ? ownerIsHere || island.CoBuildersAlone : ownerIsHere && asked,
            _ => false,
        };
    }

    public bool TryFindAccount(PlayerId visitor, out Guid account) => _visitors.TryGetValue(visitor, out account);

    // A player of this account is on the island.
    public bool Holds(Guid account) => _visitors.ContainsValue(account);

    public void Add(PlayerId visitor, Guid account) => _visitors[visitor] = account;

    public void Remove(PlayerId visitor)
    {
        _visitors.Remove(visitor);
        _histories.Remove(visitor);
        _staying.Remove(visitor);
    }

    public BuildHistory HistoryOf(PlayerId visitor) =>
        _histories.TryGetValue(visitor, out var history) ? history : _histories[visitor] = new BuildHistory();

    // Every builder's undo and redo end: the island was changed under them (a backup brought back), and their steps
    // would take back or make again what is no longer there.
    public void ForgetHistories() => _histories.Clear();
}
