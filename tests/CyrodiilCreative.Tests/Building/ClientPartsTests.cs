using System.Numerics;
using System.Text;
using System.Text.Json;
using CyrodiilCreative.Client.Building;
using CyrodiilCreative.Client.Islands;
using CyrodiilCreative.Client.Pages;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Islands;
using CyrodiilCreative.Common.Pieces;
using CyrodiilCreative.Common.Players;
using CyrodiilCreative.Tests.Fakes;
using OblivionMP.SDK;

namespace CyrodiilCreative.Tests.Building;

public sealed class ClientPartsTests
{
    [Fact]
    public void What_a_page_shows_is_handed_out_only_when_it_differs_from_what_it_has()
    {
        var page = new PageJson();
        void Write(int count)
        {
            var json = page.Begin();
            json.WriteStartObject();
            json.WriteNumber("count", count);
            json.WriteEndObject();
        }

        Write(1);
        Assert.True(page.TryEnd(out var first));
        Assert.Equal("{\"count\":1}", first);

        Write(1);
        Assert.False(page.TryEnd(out _));

        Write(250);
        Assert.True(page.TryEnd(out var grown));
        Assert.Equal("{\"count\":250}", grown);

        // Shorter than what it has, and a head of it: still another state.
        Write(2);
        Assert.True(page.TryEnd(out var shorter));
        Assert.Equal("{\"count\":2}", shorter);
    }

    [Fact]
    public void A_page_that_loaded_anew_is_handed_the_state_it_had()
    {
        var page = new PageJson();
        page.Begin().WriteStringValue("same");
        page.TryEnd(out _);

        page.Forget();
        page.Begin().WriteStringValue("same");

        Assert.True(page.TryEnd(out var again));
        Assert.Equal("\"same\"", again);
    }

    [Fact]
    public void What_is_picked_keeps_its_order_and_says_when_it_changed()
    {
        var picked = new PreciseSelection();
        picked.Add(5);
        picked.Add(7);
        picked.Add(5);
        var version = picked.Version;

        Assert.Equal([5, 7], picked.Ids);
        Assert.Equal(7, picked.Last);
        Assert.True(picked.Contains(5));

        // Nothing changed: the same number.
        picked.Add(7);
        Assert.False(picked.Remove(9));
        picked.Keep(_ => true);
        Assert.Equal(version, picked.Version);

        picked.Rename(5, 50);
        Assert.Equal([50, 7], picked.Ids);
        Assert.False(picked.Contains(5));
        Assert.NotEqual(version, picked.Version);

        picked.Keep(id => id != 7);
        Assert.Equal([50], picked.Ids);
        Assert.False(picked.Contains(7));

        picked.Replace([1, 2, 2]);
        Assert.Equal([1, 2], picked.Ids);

        picked.Clear();
        Assert.Null(picked.Last);
        Assert.Equal(0, picked.Count);
    }

    // The page is written every frame: what is picked is measured only when the pick or the island changed, and never
    // for a pick no group could hold.
    [Fact]
    public void What_is_picked_is_measured_only_after_a_change_and_only_while_a_group_could_hold_it()
    {
        var size = new PickMeasure();
        var measures = 0;
        Vector3 Measure()
        {
            measures++;
            return new Vector3(620f, 400f, 550f);
        }

        Assert.Equal(new Vector3(620f, 400f, 550f), size.SizeOf(14, pick: 3, island: 8, Measure));
        Assert.Equal(new Vector3(620f, 400f, 550f), size.SizeOf(14, pick: 3, island: 8, Measure));
        Assert.Equal(1, measures);

        size.SizeOf(14, pick: 3, island: 9, Measure);
        size.SizeOf(15, pick: 4, island: 9, Measure);
        Assert.Equal(3, measures);

        Assert.Null(size.SizeOf(1, pick: 5, island: 9, Measure));
        Assert.Null(size.SizeOf(GroupWire.MostPieces + 1, pick: 6, island: 9, Measure));
        Assert.NotNull(size.SizeOf(GroupWire.MostPieces, pick: 7, island: 9, Measure));
        Assert.Equal(4, measures);
    }

    [Fact]
    public void The_eye_is_where_two_lines_of_the_view_cross_not_where_one_starts()
    {
        var eye = new Vector3(-294_400f, 68_200f, 900f);
        var center = Vector3.Normalize(new Vector3(1f, 0.2f, -0.1f));
        var side = Vector3.Normalize(new Vector3(1f, 0.6f, -0.1f));

        // The game gives each line from a point a little way along it.
        var found = ScreenView.FindEye(eye + center * 10f, center, eye + side * 11f, side);

        Assert.Equal(eye.X, found.X, tolerance: 0.5f);
        Assert.Equal(eye.Y, found.Y, tolerance: 0.5f);
        Assert.Equal(eye.Z, found.Z, tolerance: 0.5f);
    }

    [Fact]
    public void Lines_that_start_at_the_eye_or_do_not_cross_give_the_first_ones_start()
    {
        var eye = new Vector3(100f, 200f, 300f);

        Assert.Equal(eye, ScreenView.FindEye(eye, Vector3.UnitX, eye, Vector3.Normalize(new Vector3(1f, 1f, 0f))));
        Assert.Equal(eye, ScreenView.FindEye(eye, Vector3.UnitX, eye + Vector3.UnitY, Vector3.UnitX));
    }

    // After a load or a reconnect the island's id is the same, but the slots the server told before may not be.
    [Fact]
    public void The_backups_a_game_heard_count_for_the_island_it_shows_until_it_asks_for_the_island_anew()
    {
        var copy = new BackupsCopy();
        BackupSlot[] slots = [new(1, true, "Walls", "fog", 60, 940, 3), BackupSlot.Empty(2), BackupSlot.Empty(3)];
        copy.Take(island: 7, saved: 0, pieces: 12, slots, now: 1_000);

        var heard = Written(copy, islandShown: 7, now: 3_000);
        Assert.Contains("\"ready\":true", heard);
        Assert.Contains("\"note\":\"Walls\"", heard);
        Assert.Contains("\"age\":62", heard);
        Assert.Contains("\"ready\":false", Written(copy, islandShown: 8, now: 3_000));

        var version = copy.Version;
        copy.Forget();

        Assert.NotEqual(version, copy.Version);
        Assert.Equal("{\"ready\":false,\"saved\":0,\"pieces\":0,\"slots\":[]}", Written(copy, islandShown: 7, now: 3_000));

        copy.Take(island: 7, saved: 0, pieces: 12, slots, now: 4_000);
        Assert.Contains("\"ready\":true", Written(copy, islandShown: 7, now: 4_000));
    }

    // After a load or a reconnect the server says the groups again with the island; what it said before may be of
    // another connection.
    [Fact]
    public void The_groups_a_game_heard_count_until_it_asks_for_the_island_anew_and_a_new_one_says_it_was_saved()
    {
        var copy = new GroupsCopy();
        GroupHeader lamp = new(4, "Lamp", "StreetLamp01", 2, new Vector3(40.4f, 40f, 300f));
        GroupHeader bay = new(9, "Gatehouse bay", "NDGateHouse01", 14, new Vector3(620f, 400f, 550f));

        Assert.False(copy.Take([lamp]));
        Assert.Contains("\"ready\":true", Written(copy));
        Assert.Contains("{\"id\":4,\"name\":\"Lamp\",\"cover\":\"StreetLamp01\",\"pieces\":2,\"size\":[40,40,300]}", Written(copy));

        Assert.True(copy.Take([bay, lamp]));
        Assert.False(copy.Take([bay with { Name = "Gate" }, lamp]));
        Assert.True(copy.TryFind(9, out var found));
        Assert.Equal("Gate", found.Value.Name);

        var version = copy.Version;
        copy.Forget();

        Assert.NotEqual(version, copy.Version);
        Assert.Equal("{\"ready\":false,\"groups\":[]}", Written(copy));
        Assert.False(copy.TryFind(9, out _));

        // What the server says first after a new pawn is no save of the builder's
        Assert.False(copy.Take([bay, lamp]));
    }

    // After a load or a reconnect the server says the access again with the island; what it said before may be of
    // another connection. A guest's own game hears no access and no co-builders of an island they do not own, but who
    // else is on it.
    [Fact]
    public void The_access_a_game_heard_counts_for_the_island_it_shows_until_it_asks_for_the_island_anew()
    {
        var copy = new AccessCopy();
        Assert.Equal("{\"ready\":false,\"access\":\"private\",\"arrival\":false,\"coBuildersAlone\":true,\"barred\":[],\"coBuilders\":[],\"peopleReady\":false,\"people\":[]}",
            Written(copy, islandShown: 7));

        Assert.True(copy.TakeAccess(7, AccessWire.Public, arrival: true, ["b5c0"], ["Griefer"]));
        Assert.Equal("{\"ready\":true,\"access\":\"public\",\"arrival\":true,\"coBuildersAlone\":true,\"barred\":[{\"account\":\"b5c0\",\"name\":\"Griefer\"}],\"coBuilders\":[],"
            + "\"peopleReady\":false,\"people\":[]}", Written(copy, islandShown: 7));

        Assert.True(copy.TakePeople(7, [2, 3], ["Martin", ""], [(long)IslandRole.CoBuilder, 9]));
        Assert.True(copy.TakeCoBuilders(7, ["a1"], ["Martin"], [1]));
        Assert.True(copy.TakeAccess(7, AccessWire.Public, arrival: true, ["b5c0"], ["Griefer"], coBuildersAlone: false));
        var written = Written(copy, islandShown: 7);
        Assert.Contains("\"coBuildersAlone\":false", written);
        Assert.Contains("\"people\":[{\"id\":2,\"name\":\"Martin\",\"role\":\"coBuilder\"},{\"id\":3,\"name\":\"\",\"role\":\"guest\"}]", written);
        Assert.Contains("\"coBuilders\":[{\"account\":\"a1\",\"name\":\"Martin\",\"online\":true}]", written);
        Assert.Contains("\"ready\":false", Written(copy, islandShown: 8));

        var version = copy.Version;
        Assert.False(copy.TakeAccess(7, AccessWire.Private, arrival: false, ["b5c0"], []));
        Assert.False(copy.TakePeople(7, [2], [], []));
        Assert.False(copy.TakePeople(7, [2], ["Martin"], []));
        Assert.False(copy.TakeCoBuilders(7, ["a1"], ["Martin"], []));
        Assert.Equal(version, copy.Version);

        copy.Forget();

        Assert.NotEqual(version, copy.Version);
        Assert.Contains("\"ready\":false", Written(copy, islandShown: 7));
        copy.TakeAccess(7, "open", arrival: false, null, null);
        Assert.Equal("{\"ready\":true,\"access\":\"private\",\"arrival\":false,\"coBuildersAlone\":true,\"barred\":[],\"coBuilders\":[],\"peopleReady\":false,\"people\":[]}",
            Written(copy, islandShown: 7));
    }

    // A guest is told who else is on the island, and nothing of its access.
    [Fact]
    public void A_guests_game_shows_who_else_is_on_the_island_without_its_access()
    {
        var copy = new AccessCopy();

        copy.TakePeople(7, [1], ["Valen"], [(long)IslandRole.Owner]);

        var written = Written(copy, islandShown: 7);
        Assert.Contains("\"ready\":false", written);
        Assert.Contains("\"peopleReady\":true,\"people\":[{\"id\":1,\"name\":\"Valen\",\"role\":\"owner\"}]", written);
    }

    // After a load or a reconnect the list of islands may be of another connection, or long gone: the page asks again.
    [Fact]
    public void The_islands_to_visit_a_game_heard_count_until_it_asks_for_the_island_anew()
    {
        var copy = new VisitsCopy();
        VisitWire.Write([new IslandCard("a1", "Valen", "fog", 1420, 3, true, true, false, "kvatch", true)], out var owners, out var names, out var weathers,
            out var locations, out var numbers);

        Assert.True(copy.TakeIslands(owners, names, weathers, locations, numbers));
        Assert.True(copy.TakePlayers([4], ["Martin"]));
        Assert.Equal("{\"ready\":true,\"islands\":[{\"owner\":\"a1\",\"name\":\"Valen\",\"weather\":\"fog\",\"location\":\"kvatch\",\"pieces\":1420,\"people\":3,"
            + "\"ownerHere\":true,\"ownerOnline\":true,\"invited\":true,\"coBuilder\":false}],\"players\":[{\"id\":4,\"name\":\"Martin\"}]}", Written(copy));

        var version = copy.Version;
        Assert.False(copy.TakeIslands(owners, names, weathers, locations, [1]));
        Assert.False(copy.TakePlayers([4, 5], ["Martin"]));
        Assert.Equal(version, copy.Version);

        copy.Forget();

        Assert.Equal("{\"ready\":false,\"islands\":[],\"players\":[]}", Written(copy));
        Assert.True(copy.TakeIslands(null, null, null, null, null));
        Assert.Contains("\"ready\":true,\"islands\":[]", Written(copy));
    }

    // A co-builder hears when they may build and when it waits for the owner, once each time it changes, and nothing of
    // the same island after a load nor of their own.
    [Fact]
    public void A_co_builder_is_told_when_building_comes_and_goes_with_the_owner_and_not_again_after_a_load()
    {
        var watch = new RoleWatch();

        Assert.Null(watch.Take(1, IslandRole.Owner, mayBuild: true));
        Assert.Equal(BuildNotice.MayBuildHere, watch.Take(7, IslandRole.CoBuilder, mayBuild: true));
        Assert.Null(watch.Take(7, IslandRole.CoBuilder, mayBuild: true));
        Assert.Equal(BuildNotice.OwnerLeft, watch.Take(7, IslandRole.CoBuilder, mayBuild: false));
        Assert.Equal(BuildNotice.MayBuildHere, watch.Take(7, IslandRole.CoBuilder, mayBuild: true));
        Assert.Equal(BuildNotice.NoLongerBuilding, watch.Take(7, IslandRole.Guest, mayBuild: false));
        Assert.Null(watch.Take(7, IslandRole.Guest, mayBuild: false));
        Assert.Equal(BuildNotice.OwnerAway, watch.Take(8, IslandRole.CoBuilder, mayBuild: false));
        Assert.Null(watch.Take(9, IslandRole.Guest, mayBuild: false));
    }

    // After a load or a reconnect the server says the guides again with the island; what it said before may be of another
    // connection. What this game marked seen stays seen whatever the server says after: an answer that was on its way as
    // the card closed would show it again.
    [Fact]
    public void The_guides_a_game_heard_count_until_it_asks_for_the_island_anew_and_what_it_marked_stays_seen()
    {
        var copy = new GuidesCopy();
        Assert.Equal("{\"ready\":false,\"seen\":[]}", Written(copy));

        copy.Take([Guides.Precise]);
        Assert.Equal("{\"ready\":true,\"seen\":[\"precise\"]}", Written(copy));

        Assert.True(copy.Mark(Guides.Welcome));
        Assert.False(copy.Mark(Guides.Welcome));
        Assert.False(copy.Mark("tutorial"));
        copy.Take([Guides.Precise]);
        Assert.Equal("{\"ready\":true,\"seen\":[\"precise\",\"welcome\"]}", Written(copy));

        var version = copy.Version;
        copy.Forget();

        Assert.NotEqual(version, copy.Version);
        Assert.Equal("{\"ready\":false,\"seen\":[\"welcome\"]}", Written(copy));
        Assert.False(copy.HasSeen(Guides.Precise));

        copy.Take([]);
        Assert.True(copy.HasSeen(Guides.Welcome));
    }

    // The welcome rises with the game's sound of a new place found the first time, where the view is; shown again from
    // the catalogue's "?" it rises with none, and the precise tool's card never has one.
    [Fact]
    public void Only_the_welcome_rising_the_first_time_plays_the_sound()
    {
        var props = new FakeLocalProps { Screen = default(ScreenTrace) with { Origin = new Vector3(10f, 20f, 30f) } };
        var sounds = new HeardSounds();
        var rpc = new CyrodiilCreative.Client.Network.RpcHandlers(new ListLogger());
        var island = new IslandWorld(props, new FakeLocalSky(), new CyrodiilCreative.Client.PawnWatch(new NoPlayers()), rpc, new ListLogger());
        var guides = new OwnGuides(rpc, island, props, sounds);

        guides.Rose(Guides.Welcome, again: true);
        guides.Rose(Guides.Precise, again: false);
        Assert.Empty(sounds.Played);

        guides.Rose(Guides.Welcome, again: false);

        var played = Assert.Single(sounds.Played);
        Assert.EndsWith("ui_hud_area_new", played.Event);
        Assert.Equal(new Vector3(10f, 20f, 30f), played.At);
    }

    private static string Written(GuidesCopy copy)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
            copy.Write(json);

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    private static string Written(VisitsCopy copy)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
            copy.Write(json);

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    private static string Written(AccessCopy copy, long islandShown)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
            copy.Write(json, islandShown);

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    private static string Written(GroupsCopy copy)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
            copy.Write(json);

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    private static string Written(BackupsCopy copy, long islandShown, long now)
    {
        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
            copy.Write(json, islandShown, now);

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    [Fact]
    public void A_step_of_the_grid_is_a_share_of_a_tile_and_an_angle_a_step_on_stays_within_a_turn()
    {
        Assert.Equal(BuildGrid.TileCentimetres / 4f, BuildGrid.StepCentimetres(4, whenOff: 10f));
        Assert.Equal(10f, BuildGrid.StepCentimetres(0, whenOff: 10f));
        Assert.Equal(0f, BuildGrid.TurnBy(345f, 15f));
        Assert.Equal(345f, BuildGrid.TurnBy(0f, -15f));
        Assert.Equal(15f, BuildGrid.TurnBy(7f, 15f));
    }
}
