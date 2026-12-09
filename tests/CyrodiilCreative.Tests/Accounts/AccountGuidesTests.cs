using CyrodiilCreative.Common.Players;
using CyrodiilCreative.Server.Accounts;
using CyrodiilCreative.Server.Storage;
using CyrodiilCreative.Tests.Fakes;
using Microsoft.Data.Sqlite;
using ReadyM.Api.Idents;

namespace CyrodiilCreative.Tests.Accounts;

public sealed class AccountGuidesTests : IDisposable, IGuideAnswers
{
    private static readonly PlayerId Ann = PlayerIds.Number(1);

    private static readonly Guid Account = Guid.NewGuid();

    private readonly TempFolder _folder = new();

    private readonly IslandStore _store;

    private readonly ListLogger _log = new();

    private readonly AccountGuides _guides;

    // What went to the games: to whom, and the guides seen.
    private readonly List<Answer> _answers = [];

    public AccountGuidesTests()
    {
        _store = new IslandStore(Path.Combine(_folder.Path, "islands.sqlite"), _log);
        _guides = new AccountGuides(_store, this, _log);
    }

    public void Dispose()
    {
        _store.Dispose();
        _folder.Dispose();
    }

    void IGuideAnswers.ShowGuides(PlayerId to, string[] guides) => _answers.Add(new Answer(to, guides));

    // Another hand empties the store's table of guides seen, between two of the store's jobs.
    private void ForgetEveryGuide()
    {
        using var connection = new SqliteConnection($"Data Source={_store.FilePath};Pooling=False");
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM account_guides";
        command.ExecuteNonQuery();
    }

    // The player joins, the store answers in its own time, and the next tick takes the answer.
    private void JoinAndRead()
    {
        _guides.Join(Ann, Account);
        _store.Flush();
        _guides.Update();
    }

    // The game counts what it was told as unread after every new pawn: it is told again with every island.
    [Fact]
    public void The_guides_go_to_the_game_once_read_and_with_every_island_it_asks_for()
    {
        _store.SaveGuide(Account, Guides.Welcome, DateTimeOffset.UtcNow);
        _guides.Join(Ann, Account);
        _guides.Ask(Ann);

        Assert.Empty(_answers);

        _store.Flush();
        _guides.Update();
        _guides.Update();

        var answer = Assert.Single(_answers);
        Assert.Equal(Ann, answer.To);
        Assert.Equal([Guides.Welcome], answer.Guides);

        _guides.Ask(Ann);

        Assert.Equal(2, _answers.Count);
    }

    [Fact]
    public void A_game_that_did_not_ask_is_sent_nothing_as_the_guides_are_read()
    {
        JoinAndRead();

        Assert.Empty(_answers);
    }

    [Fact]
    public async Task A_guide_seen_is_kept_on_disk_once_for_the_next_join_on_any_machine()
    {
        var at = new DateTimeOffset(2026, 12, 2, 12, 0, 0, TimeSpan.Zero);
        _store.SaveGuide(Account, Guides.Precise, at);
        _store.SaveGuide(Account, Guides.Precise, at.AddDays(1));
        JoinAndRead();

        _guides.See(Ann, Guides.Welcome);
        _guides.See(Ann, Guides.Welcome);
        _guides.See(Ann, "tutorial");
        _guides.See(Ann, null);
        _guides.Ask(Ann);

        Assert.Equal([Guides.Precise, Guides.Welcome], _answers.Single().Guides);
        _store.Flush();
        Assert.Equal([Guides.Precise, Guides.Welcome], await _store.LoadGuides(Account));
        Assert.Equal([Guides.Precise, Guides.Welcome], await _store.LoadGuides(Account));
        Assert.Empty(await _store.LoadGuides(Guid.NewGuid()));
    }

    // A guide is only ever seen, so one the game marks before the read is written at once and joins what is read: a
    // card closed in the first moment of a connection never shows again.
    [Fact]
    public async Task A_guide_seen_before_the_read_came_is_written_and_told_with_what_was_read()
    {
        _store.SaveGuide(Account, Guides.Precise, DateTimeOffset.UtcNow);
        _guides.Join(Ann, Account);
        _guides.Ask(Ann);

        _guides.See(Ann, Guides.Welcome);
        _store.Flush();
        _guides.Update();

        Assert.Equal([Guides.Precise, Guides.Welcome], _answers.Single().Guides);
        Assert.Equal([Guides.Precise, Guides.Welcome], await _store.LoadGuides(Account));
    }

    // Closing a card spends nothing of the budget of changes, which holds only while a game that says a guide over and
    // over writes it once a connection. Before the read has come only that guard knows the guide was said: the store's
    // own check of a row there already would hide a second write, so the row is taken out of the file between the asks,
    // and whatever is in it after was written again.
    [Fact]
    public async Task A_guide_said_over_and_over_before_the_read_came_is_written_once()
    {
        _guides.Join(Ann, Account);
        _guides.See(Ann, Guides.Welcome);
        _store.Flush();
        Assert.Equal([Guides.Welcome], await _store.LoadGuides(Account));

        ForgetEveryGuide();
        _guides.See(Ann, Guides.Welcome);
        _guides.See(Ann, Guides.Welcome);
        _store.Flush();

        Assert.Empty(await _store.LoadGuides(Account));
    }

    [Fact]
    public async Task A_player_who_left_is_sent_nothing_and_writes_nothing()
    {
        _guides.Join(Ann, Account);
        _guides.Ask(Ann);
        _guides.Leave(Ann);

        _store.Flush();
        _guides.Update();
        _guides.See(Ann, Guides.Welcome);
        _guides.Ask(Ann);

        Assert.Empty(_answers);
        Assert.Empty(await _store.LoadGuides(Account));
    }

    [Fact]
    public void The_guides_are_known_by_their_names_alone()
    {
        Assert.All(Guides.All, guide => Assert.True(Guides.IsKnown(guide)));
        Assert.False(Guides.IsKnown("Welcome"));
        Assert.False(Guides.IsKnown(""));
        Assert.False(Guides.IsKnown(null));
    }

    // What went to a game: to whom, and the guides seen.
    private readonly record struct Answer(PlayerId To, string[] Guides);
}
