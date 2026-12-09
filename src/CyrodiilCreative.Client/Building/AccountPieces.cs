using CyrodiilCreative.Client.Network;
using CyrodiilCreative.Common.Pieces;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// The account's piece lists (PieceLists) as the server sent them, for the catalogue's Favourites and Recently used. A
// star changes this copy at once and goes to the server, which sends its own favourites back only when it refuses one.
[Service]
internal sealed partial class AccountPieces(RpcHandlers rpc)
{
    public PieceLists Lists { get; private set; } = new();

    // The server has sent the lists. A star before that would go to lists the server has not read yet, and be lost.
    public bool HasArrived { get; private set; }

    // Counts every change, so the page is sent the lists again only when they changed.
    public int Version { get; private set; }

    private void Start()
    {
        rpc.AccountFavouritesArrived += OnFavourites;
        rpc.AccountRecentArrived += OnRecent;
    }

    private void Stop()
    {
        rpc.AccountFavouritesArrived -= OnFavourites;
        rpc.AccountRecentArrived -= OnRecent;
    }

    // A piece starred or not. False when the favourites are full: the star is not sent.
    public bool TrySetFavourite(string key, bool on)
    {
        if (!HasArrived)
            return true;

        if (!Lists.TrySetFavourite(key, on))
            return false;

        Version++;
        rpc.SendSetFavourite(key, on);
        return true;
    }

    private void OnFavourites(string[] keys)
    {
        Lists = new PieceLists(keys, Lists.Recent);
        HasArrived = true;
        Version++;
    }

    private void OnRecent(string[] keys)
    {
        Lists = new PieceLists(Lists.Favourites, keys);
        Version++;
    }
}
