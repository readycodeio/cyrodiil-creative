using CyrodiilCreative.Common.Islands;

namespace CyrodiilCreative.Tests.Islands;

public sealed class BackupWireTests
{
    [Fact]
    public void The_slots_read_back_as_they_were_written_an_empty_one_as_empty()
    {
        BackupSlot[] slots = [new(1, true, "Walls finished", "clear", 172_800, 940, 480), BackupSlot.Empty(2), new(3, true, "", "", 0, 1, 0)];

        BackupWire.Write(slots, out var notes, out var weathers, out var numbers);

        Assert.True(BackupWire.TryRead(notes, weathers, numbers, out var read));
        Assert.Equal(slots, read);
    }

    [Fact]
    public void A_slot_not_written_goes_as_empty()
    {
        BackupWire.Write([new BackupSlot(2, true, "Roof", "", 60, 12, 0)], out var notes, out var weathers, out var numbers);

        BackupWire.TryRead(notes, weathers, numbers, out var read);

        Assert.Equal([BackupSlot.Empty(1), new BackupSlot(2, true, "Roof", "", 60, 12, 0), BackupSlot.Empty(3)], read);
    }

    // The platform may hand over an empty text as none at all.
    [Fact]
    public void A_note_or_a_weather_that_comes_as_none_reads_as_empty()
    {
        BackupWire.Write([new BackupSlot(1, true, "", "", 5, 2, 0)], out var notes, out var weathers, out var numbers);
        notes[0] = null!;
        weathers[0] = null!;

        Assert.True(BackupWire.TryRead(notes, weathers, numbers, out var read));
        Assert.Equal(new BackupSlot(1, true, "", "", 5, 2, 0), read[0]);
    }

    [Fact]
    public void A_message_that_does_not_add_up_does_not_read()
    {
        BackupWire.Write([], out var notes, out var weathers, out var numbers);

        Assert.False(BackupWire.TryRead(notes[..2], weathers, numbers, out _));
        Assert.False(BackupWire.TryRead(notes, null, numbers, out _));
        Assert.False(BackupWire.TryRead(notes, weathers, numbers[..^1], out _));
    }

    [Theory]
    [InlineData("  Walls finished ", true, "Walls finished")]
    [InlineData(null, true, "")]
    [InlineData("12345678901234567890123456789012", true, "12345678901234567890123456789012")]
    [InlineData("123456789012345678901234567890123", false, "123456789012345678901234567890123")]
    [InlineData("Two\nlines", false, "Two\nlines")]
    public void A_note_is_trimmed_and_none_longer_than_the_page_takes_or_with_a_line_break_is_taken(string? note, bool taken, string tidy)
    {
        Assert.Equal(taken, BackupWire.TryTidyNote(note, out var tidied));
        Assert.Equal(tidy, tidied);
    }
}
