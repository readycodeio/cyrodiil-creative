using System.Text;
using System.Text.Json;
using CyrodiilCreative.Client.Building;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Client.Players;
using CyrodiilCreative.Common.Players;
using CyrodiilCreative.Tests.Fakes;
using OblivionMP.SDK;
using OblivionMP.SDK.Common.ScreenFilters;
using PawnWatch = CyrodiilCreative.Client.PawnWatch;
using RpcHandlers = CyrodiilCreative.Client.Network.RpcHandlers;

namespace CyrodiilCreative.Tests.Players;

// The photo mode made as the game makes it, with the platform's filter kept and not drawn: what goes over the game as
// the mode comes, changes and goes. Its keys are BuildKeys's, and what a filter looks like is the game's to show.
public sealed class PhotoModeTests
{
    // The platform's filter: every filter set in turn, null for a picture given back.
    private sealed class KeptFilter : IScreenFilter
    {
        public List<ScreenFilter?> Set { get; } = [];

        void IScreenFilter.Set(ScreenFilter filter) => Set.Add(filter);

        public void Clear() => Set.Add(null);
    }

    private readonly KeptFilter _filter = new();

    private readonly BuildTool _tool;

    private readonly PhotoMode _photo;

    public PhotoModeTests()
    {
        var props = new FakeLocalProps();
        var pawn = new PawnWatch(new NoPlayers());
        var island = new IslandWorld(props, new FakeLocalSky(), pawn, new RpcHandlers(new ListLogger()), new ListLogger());
        _tool = new BuildTool(props, new IdleInput(), island, pawn, new GameMenus(new ClosedChat()));
        _photo = new PhotoMode(_filter, new IdleInput(), _tool, island, pawn);
    }

    private static JsonElement Read(Action<Utf8JsonWriter> write)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
            write(json);

        return JsonDocument.Parse(Encoding.UTF8.GetString(buffer.ToArray())).RootElement;
    }

    [Fact]
    public void The_mode_puts_its_look_over_the_game_and_gives_the_picture_back_as_it_is_left()
    {
        var heard = new List<string>();
        _photo.Sounded += heard.Add;

        _photo.Enter();

        Assert.True(_photo.IsOn);
        Assert.True(_tool.IsSetAside);
        Assert.Equal([new ScreenFilter()], _filter.Set);

        _photo.Leave();

        Assert.False(_photo.IsOn);
        Assert.False(_tool.IsSetAside);
        Assert.Null(_filter.Set[^1]);
        Assert.Equal([BuildSound.On, BuildSound.Off], heard);

        // Left already: nothing is given back twice.
        _photo.Leave();
        Assert.Equal(2, _filter.Set.Count);
    }

    [Fact]
    public void An_arrow_changes_what_is_over_the_game_and_one_at_the_end_of_a_setting_changes_nothing()
    {
        _photo.Enter();

        _photo.Change(-1, now: 0f);
        Assert.Equal("portrait", _photo.Shot.Look);
        Assert.Equal(_photo.Shot.ToFilter(), _filter.Set[^1]);

        _photo.StepRow(1);
        Assert.Equal(PhotoRow.Vignette, _photo.Row);
        _photo.Change(1, now: 1f);
        Assert.Equal(0.4f, _filter.Set[^1]?.Vignette);

        _photo.StepRow(1);
        var sets = _filter.Set.Count;
        _photo.Change(-1, now: 2f);

        Assert.Equal(PhotoRow.Grain, _photo.Row);
        Assert.Equal(sets, _filter.Set.Count);
    }

    [Fact]
    public void Backspace_brings_the_looks_own_settings_back_and_leaves_the_aperture_of_a_focus_that_went()
    {
        _photo.Enter();
        _photo.StepRow(1);
        _photo.StepRow(1);
        _photo.StepRow(1);
        _photo.Change(1, now: 0f);
        _photo.StepRow(1);
        Assert.Equal(PhotoRow.Aperture, _photo.Row);
        Assert.True(_photo.Shot.IsChanged);

        _photo.Reset();

        Assert.Equal(PhotoShot.Of(PhotoLooks.First), _photo.Shot);
        Assert.Equal(new ScreenFilter(), _filter.Set[^1]);
        Assert.Equal(PhotoRow.Focus, _photo.Row);

        // The look as it comes: nothing to bring back.
        var sets = _filter.Set.Count;
        _photo.Reset();
        Assert.Equal(sets, _filter.Set.Count);
    }

    [Fact]
    public void What_was_picked_is_over_the_game_again_the_next_time()
    {
        _photo.Enter();
        _photo.Change(1, now: 0f);
        _photo.StepRow(1);
        _photo.Change(1, now: 1f);
        var left = _photo.Shot;
        _photo.Leave();

        _photo.Enter();

        Assert.Equal(left, _photo.Shot);
        Assert.Equal(PhotoRow.Vignette, _photo.Row);
        Assert.Equal(left.ToFilter(), _filter.Set[^1]);
    }

    [Fact]
    public void Nothing_changes_while_the_mode_is_off()
    {
        _photo.Change(1, now: 0f);
        _photo.StepRow(1);
        _photo.Reset();

        Assert.Equal(PhotoShot.Of(PhotoLooks.First), _photo.Shot);
        Assert.Equal(PhotoRow.Look, _photo.Row);
        Assert.Empty(_filter.Set);
    }

    [Fact]
    public void The_page_is_told_the_row_and_the_shot_while_the_mode_is_on()
    {
        Assert.Equal("{\"on\":false}", Read(_photo.Write).GetRawText());

        _photo.Enter();
        _photo.Change(-1, now: 0f);
        _photo.StepRow(-1);
        var state = Read(_photo.Write);

        Assert.True(state.GetProperty("on").GetBoolean());
        Assert.Equal("aperture", state.GetProperty("row").GetString());
        Assert.Equal("portrait", state.GetProperty("look").GetString());
        Assert.Equal(0.3f, state.GetProperty("vignette").GetSingle());
        Assert.Equal(0f, state.GetProperty("grain").GetSingle());
        Assert.Equal(300f, state.GetProperty("focus").GetSingle());
        Assert.Equal(1.4f, state.GetProperty("aperture").GetSingle());
        Assert.Equal(0.4f, state.GetProperty("focusAt").GetSingle());
        Assert.Equal(0.1f, state.GetProperty("apertureAt").GetSingle());
        Assert.False(state.GetProperty("changed").GetBoolean());
    }

    [Fact]
    public void The_page_is_told_every_look_with_the_numbers_its_picture_is_drawn_from()
    {
        var looks = Read(PhotoMode.WriteLooks).EnumerateArray().ToList();

        Assert.Equal(PhotoLooks.All.Select(look => look.Key), looks.Select(look => look.GetProperty("key").GetString()));

        // A part left to the game is said as it is drawn.
        var natural = looks[0];
        Assert.Equal(1f, natural.GetProperty("saturation").GetSingle());
        Assert.Equal(1f, natural.GetProperty("contrast").GetSingle());
        Assert.Equal([1f, 1f, 1f], natural.GetProperty("tint").EnumerateArray().Select(share => share.GetSingle()));
        Assert.Equal(0f, natural.GetProperty("vignette").GetSingle());
        Assert.Equal(0f, natural.GetProperty("grain").GetSingle());
        Assert.Equal(0f, natural.GetProperty("focus").GetSingle());

        var oldFilm = looks.Single(look => look.GetProperty("key").GetString() == "oldfilm");
        Assert.Equal(0.3f, oldFilm.GetProperty("saturation").GetSingle());
        Assert.Equal(0.7f, oldFilm.GetProperty("vignette").GetSingle());
        Assert.Equal(0.6f, oldFilm.GetProperty("grain").GetSingle());
        Assert.Equal(300f, looks[^1].GetProperty("focus").GetSingle());
    }
}
