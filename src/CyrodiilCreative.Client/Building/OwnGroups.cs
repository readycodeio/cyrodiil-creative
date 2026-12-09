using System.Text.Json;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Network;
using CyrodiilCreative.Common.Pieces;
using Microsoft.Extensions.Logging;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// The account's saved groups as the server last told them (GroupsCopy), for the catalogue's Saved groups, and what the
// builder does with them: save what the precise tool has picked as a group, rename one, delete one, and take one in
// hand (BuildTool). A group's pieces are asked of the server the first time it is taken, and kept: they never change,
// and no other group is ever given its id. A group whose pieces come after the builder chose something else for the
// hand stays out of it (WantedGroup). After every new pawn the copy waits for the server again, which sends the list
// with the island. The server answers every save, renaming and deletion with the list; a save it made is said in a line
// for the builder.
[Service]
internal sealed partial class OwnGroups(RpcHandlers rpc, IslandWorld island, BuildTool tool, PreciseTool precise, ILogger logger)
{
    private readonly GroupsCopy _copy = new();

    // Each group's pieces as the server sent them, by its id: keys, and spots round the bottom centre.
    private readonly Dictionary<long, GroupPieces> _pieces = [];

    private readonly WantedGroup _wanted = new();

    public int Version => _copy.Version;

    // Something to tell the builder that is no refusal: a BuildNotice.
    public event Action<string>? Noticed;

    private void Start()
    {
        rpc.SavedGroupsArrived += OnGroups;
        rpc.GroupPiecesArrived += OnPieces;
        island.AskedAnew += OnAskedAnew;
    }

    private void Stop()
    {
        rpc.SavedGroupsArrived -= OnGroups;
        rpc.GroupPiecesArrived -= OnPieces;
        island.AskedAnew -= OnAskedAnew;
    }

    // What the precise tool has picked, kept under a name. The page offers it only for as many pieces as a group holds.
    // A piece the server has not named yet (a copy a moment old) cannot be named in a group either.
    public void Save(string name)
    {
        var ids = precise.Picked;
        if (!precise.IsOn || ids.Count is < GroupWire.LeastPieces or > GroupWire.MostPieces)
            return;

        if (ids.Any(id => id < 0))
        {
            Noticed?.Invoke(BuildNotice.NotYet);
            return;
        }

        var (bottom, size) = precise.MeasurePicked();
        rpc.SendSaveGroup(name, [.. ids], GroupWire.WriteShape(bottom, size), precise.LargestPicked() ?? "");
    }

    public void Rename(long group, string name) => rpc.SendRenameGroup(group, name);

    public void Delete(long group) => rpc.SendDeleteGroup(group);

    // A group into the builder's hand, at once when its pieces are here, else once the server has sent them.
    public void Take(long group)
    {
        if (!_copy.TryFind(group, out _))
            return;

        if (_pieces.ContainsKey(group))
        {
            _wanted.Forget();
            Hand(group);
            return;
        }

        _wanted.Want(group, tool.HandChoices);
        rpc.SendAskGroupPieces(group);
    }

    // For the page (GroupsCopy.Write).
    public void Write(Utf8JsonWriter json) => _copy.Write(json);

    private void OnGroups(long[]? ids, string[]? names, string[]? covers, float[]? numbers)
    {
        if (!GroupWire.TryRead(ids, names, covers, numbers, out var groups))
        {
            logger.LogError("[CyrodiilCreative] The server sent the saved groups in a form that does not read.");
            return;
        }

        if (_copy.Take(groups))
            Noticed?.Invoke(BuildNotice.GroupSaved);

        // The pieces of a group the list no longer holds go with it: this game deleted it, as the server tells the list to
        // the game that changed it alone. The platform has one player an account, so no other game of the account is
        // expected to delete one meanwhile.
        foreach (var gone in _pieces.Keys.Where(id => !_copy.TryFind(id, out _)).ToList())
            _pieces.Remove(gone);
    }

    private void OnPieces(long group, string[]? keys, float[]? numbers)
    {
        keys ??= [];
        if (!PieceWire.TryRead(numbers, keys.Length, out var spots))
        {
            logger.LogError("[CyrodiilCreative] The server sent the pieces of saved group #{Group} in a form that does not read.", group);
            return;
        }

        _pieces[group] = new GroupPieces(keys, spots);
        if (_wanted.Came(group, tool.HandChoices))
            Hand(group);
    }

    // As the group's card says it now: a group renamed since its pieces came is in hand under its new name.
    private void Hand(long group)
    {
        if (_copy.TryFind(group, out var header) && _pieces.TryGetValue(group, out var pieces))
            tool.TakeGroup(new HeldGroup(group, header.Value.Name, pieces.Keys, pieces.Spots, header.Value.Size));
    }

    // A new pawn: what the server told may be of another connection until it tells it again.
    private void OnAskedAnew()
    {
        _copy.Forget();
        _pieces.Clear();
        _wanted.Forget();
    }

    // A group's pieces as the server sent them: keys, and spots round the bottom centre.
    private readonly record struct GroupPieces(string[] Keys, PieceSpot[] Spots);
}

// The saved group the builder took in hand whose pieces are on their way (OwnGroups), and which of the builder's
// choices of the hand that was (BuildTool.HandChoices). When its pieces come it goes into the hand only if the builder
// has chosen nothing else for the hand since and not left building: a slot, the catalogue opened again, a piece taken
// with the crosshair all come after it and win.
internal sealed class WantedGroup
{
    private Wanted? _wanted;

    public void Want(long group, int choice) => _wanted = new Wanted(group, choice);

    public void Forget() => _wanted = null;

    // The pieces of a group came: whether it goes into the hand now. Once its pieces are here it is wanted no more.
    public bool Came(long group, int choice)
    {
        if (_wanted is not { } wanted || wanted.Group != group)
            return false;

        _wanted = null;
        return wanted.Choice == choice;
    }

    // A group by its id, and the builder's choice of the hand it was.
    private readonly record struct Wanted(long Group, int Choice);
}
