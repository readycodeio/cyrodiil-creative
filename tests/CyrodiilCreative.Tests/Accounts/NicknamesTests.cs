using System.Text;
using CyrodiilCreative.Server.Accounts;
using CyrodiilCreative.Server.Islands;
using CyrodiilCreative.Tests.Fakes;

namespace CyrodiilCreative.Tests.Accounts;

// A nickname is whatever a player's game says: up to 256 bytes of anything.
public sealed class NicknamesTests
{
    [Theory]
    [InlineData("Valen", "Valen")]
    [InlineData("  Valen   Dreth \t", "Valen Dreth")]
    [InlineData("Dar-Ma", "Dar-Ma")]
    [InlineData("Jáuffre Ø", "Jáuffre Ø")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void A_plain_nickname_stays_as_it_is_with_its_spaces_made_one(string? said, string kept) =>
        Assert.Equal(kept, Nicknames.Clean(said));

    [Theory]
    [InlineData("Va\u0000l\u0007en\u007F\u0085", "Valen")]
    [InlineData("Va\nlen\r", "Valen")]
    [InlineData("Va​len‌‍⁠﻿", "Valen")]
    [InlineData("‮nelav‬", "nelav")]
    [InlineData("‪a‫b‭c⁦d⁧e⁨f⁩‎‏؜", "abcdef")]
    [InlineData("ㅤㅤ", "")]
    [InlineData("​ ‮ ", "")]
    public void Control_zero_width_and_direction_characters_are_taken_out(string said, string kept) =>
        Assert.Equal(kept, Nicknames.Clean(said));

    [Fact]
    public void A_long_nickname_is_cut_to_the_most_characters_with_an_ellipsis_last()
    {
        var exactly = new string('a', Nicknames.MostCharacters);

        Assert.Equal(exactly, Nicknames.Clean(exactly));
        Assert.Equal(new string('a', Nicknames.MostCharacters - 1) + "…", Nicknames.Clean(exactly + "b"));
        Assert.Equal(new string('a', Nicknames.MostCharacters - 1) + "…", Nicknames.Clean(new string('a', 256)));
        Assert.Equal(exactly, Nicknames.Clean(exactly + "   "));
    }

    // Counted in characters, not in the halves of one: an emoji is never cut in two.
    [Fact]
    public void A_long_nickname_of_characters_past_the_first_plane_is_cut_between_them()
    {
        var cut = Nicknames.Clean(string.Concat(Enumerable.Repeat("\U0001F600", 100)));

        Assert.Equal(Nicknames.MostCharacters, cut.EnumerateRunes().Count());
        Assert.DoesNotContain(cut.EnumerateRunes(), rune => rune == Rune.ReplacementChar);
        Assert.EndsWith("\U0001F600…", cut, StringComparison.Ordinal);
    }

    [Fact]
    public void A_cut_does_not_end_in_a_space_before_the_ellipsis()
    {
        var said = new string('a', Nicknames.MostCharacters - 2) + " bcd";

        Assert.Equal(new string('a', Nicknames.MostCharacters - 2) + "…", Nicknames.Clean(said));
    }

    // Where the server learns a nickname (IslandHost.LearnNicknames): cleaned before it is kept, written or sent.
    [Fact]
    public void A_visitor_keeps_the_nickname_their_game_says_cleaned_and_none_of_nothing()
    {
        var visitor = new Visitor(PlayerIds.Number(1), Guid.NewGuid());

        Assert.False(visitor.TryName("​‮ "));
        Assert.Equal("", visitor.Nickname);
        Assert.True(visitor.TryName("‮nitram‬" + new string('x', 40)));
        Assert.Equal("nitram" + new string('x', Nicknames.MostCharacters - 7) + "…", visitor.Nickname);
    }
}
