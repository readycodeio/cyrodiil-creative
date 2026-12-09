using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Server.Accounts;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Accounts;

public sealed class AccountListsTests : IDisposable, IAccountAnswers
{
    private const string Wall = "StoneWall01";

    private const string Brazier = "Brazier01";

    private static readonly PlayerId Ann = PlayerIds.Number(1);

    private static readonly Guid Account = Guid.NewGuid();

    private readonly TempFolder _folder = new();

    private readonly IslandStore _store;

    private readonly ListLogger _log = new();

    private readonly AccountLists _lists;

    // What went to the games: to whom, what, and the keys (or the refusal by name).
    private readonly List<Answer> _answers = [];

    public AccountListsTests()
    {
        _store = new IslandStore(Path.Combine(_folder.Path, "islands.sqlite"), _log);
        // The two pieces, and as many more as fill the favourites
        var catalogue = new PieceCatalogue([
            new PieceEntry(Wall, "/Game/Forms/worldobjects/static/StoneWall01.StoneWall01"),
            new PieceEntry(Brazier, "/Game/Forms/worldobjects/static/Brazier01.Brazier01"),
            .. Enumerable.Range(0, PieceLists.MostFavourites).Select(index => new PieceEntry($"Piece{index}", $"/Game/Piece{index}.Piece{index}")),
        ]);
        _lists = new AccountLists(_store, catalogue, this, _log);
    }

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    void IAccountAnswers.Favourites(PlayerId to, string[] keys) => _answers.Add(new Answer(to, nameof(IAccountAnswers.Favourites), keys));

    void IAccountAnswers.Recent(PlayerId to, string[] keys) => _answers.Add(new Answer(to, nameof(IAccountAnswers.Recent), keys));

    void IAccountAnswers.Refused(PlayerId to, BuildRefusal refusal) => _answers.Add(new Answer(to, refusal.ToString(), []));

    // The player joins, the store answers in its own time, and the next tick takes the answer.
    private void JoinAndRead()
    {
        _lists.Join(Ann, Account);
        _store.Flush();
        _lists.Update();
    }

    // The game keeps its copy through every load: a copy sent over it later could undo a star still on its way.
    [Fact]
    public void The_lists_go_to_the_game_once_a_join_when_read_and_asked_for_whichever_comes_first()
    {
        _store.SaveFavourites(Account, [Wall]);
        _lists.Join(Ann, Account);
        _lists.Ask(Ann);

        _store.Flush();
        _lists.Update();

        Assert.Equal([Ann, Ann], _answers.Select(answer => answer.To));
        Assert.Equal(["Favourites", "Recent"], _answers.Select(answer => answer.What));
        Assert.Equal([[Wall], []], _answers.Select(answer => answer.Keys));

        _answers.Clear();
        _lists.Update();
        _lists.Ask(Ann);

        Assert.Empty(_answers);
    }

    [Fact]
    public void A_star_refused_as_too_fast_gives_the_game_its_favourites_again()
    {
        _store.SaveFavourites(Account, [Wall]);
        JoinAndRead();

        _lists.RefuseFavourite(Ann, BuildRefusal.TooFast);

        Assert.Equal(["TooFast", "Favourites"], _answers.Select(answer => answer.What));
        Assert.Equal([[], [Wall]], _answers.Select(answer => answer.Keys));
    }

    // A piece the catalogue dropped since it was listed shows nowhere and could never be taken out.
    [Fact]
    public async Task Pieces_the_catalogue_no_longer_has_leave_the_lists_as_they_are_read()
    {
        _store.SaveFavourites(Account, [Wall, "Gone01"]);
        _store.SaveRecent(Account, ["Gone02", Brazier]);
        JoinAndRead();
        _lists.Ask(Ann);

        Assert.Equal([[Wall], [Brazier]], _answers.Select(answer => answer.Keys));
        _store.Flush();
        var onDisk = await _store.LoadAccount(Account);
        Assert.Equal([Wall], onDisk.Favourites);
        Assert.Equal([Brazier], onDisk.Recent);
    }

    [Fact]
    public async Task A_star_is_kept_on_disk_for_the_next_join()
    {
        JoinAndRead();

        _lists.SetFavourite(Ann, "stonewall01", on: true);
        _lists.SetFavourite(Ann, Brazier, on: true);
        _lists.SetFavourite(Ann, Brazier, on: false);

        Assert.Empty(_answers);
        _store.Flush();
        Assert.Equal([Wall], (await _store.LoadAccount(Account)).Favourites);
    }

    [Fact]
    public void A_star_the_server_refuses_gives_the_game_its_favourites_again()
    {
        _store.SaveFavourites(Account, Enumerable.Range(0, PieceLists.MostFavourites).Select(index => $"Piece{index}").ToList());
        JoinAndRead();

        _lists.SetFavourite(Ann, "NoSuchPiece", on: true);
        _lists.SetFavourite(Ann, Wall, on: true);

        Assert.Equal(["UnknownPiece", "Favourites", "FavouritesFull", "Favourites"], _answers.Select(answer => answer.What));
        Assert.Equal(PieceLists.MostFavourites, _answers[^1].Keys.Length);
    }

    [Fact]
    public async Task Pieces_placed_go_to_the_recent_pieces_on_disk_and_to_the_game()
    {
        JoinAndRead();

        _lists.Use(Ann, [Wall, Wall]);
        _lists.Use(Ann, [Brazier]);
        _lists.Use(Ann, [Brazier]);

        Assert.Equal([[Wall], [Brazier, Wall]], _answers.Select(answer => answer.Keys));
        _store.Flush();
        Assert.Equal([Brazier, Wall], (await _store.LoadAccount(Account)).Recent);
    }

    // A list written before the one on disk was read would write over it.
    [Fact]
    public async Task Nothing_changes_the_lists_before_they_are_read()
    {
        _store.SaveFavourites(Account, [Wall]);
        _lists.Join(Ann, Account);

        _lists.SetFavourite(Ann, Brazier, on: true);
        _lists.Use(Ann, [Brazier]);
        _store.Flush();

        Assert.Equal([Wall], (await _store.LoadAccount(Account)).Favourites);
        Assert.Empty((await _store.LoadAccount(Account)).Recent);
        Assert.Empty(_answers);
    }

    [Fact]
    public void A_player_who_left_is_sent_nothing()
    {
        _lists.Join(Ann, Account);
        _lists.Ask(Ann);
        _lists.Leave(Ann);

        _store.Flush();
        _lists.Update();
        _lists.Use(Ann, [Wall]);

        Assert.Empty(_answers);
    }

    // What went to a game: to whom, what, and the keys (or the refusal by name).
    private readonly record struct Answer(PlayerId To, string What, string[] Keys);
}
