namespace CyrodiilCreative.Data;

// An island, one an account.
public sealed class IslandRow
{
    public long Id { get; set; }

    // The ReadyM account, as its GUID's "D" text.
    public string Owner { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }

    // The weather it is held in, by the server's key (IslandWeathers), empty for the game's own.
    public string Weather { get; set; } = "";

    // The ground its slab is laid with, by its key (IslandGrounds), empty for the plain slab.
    public string Ground { get; set; } = "";

    // How many hours its sky is ahead of the world's clock (IslandHours), 0 for the world's own time.
    public float HourShift { get; set; }

    // How big it is, by its key (IslandSizes), empty for the usual size, which every island made before sizes were has.
    public string Size { get; set; } = "";

    // The location it stands at, by its key (IslandLocations), empty for from scratch: every island made before
    // locations were stands so (its migration says so).
    public string Location { get; set; } = "";

    // Who may come onto it, by its key (AccessWire): "private", "invited" or "public".
    public string Access { get; set; } = "private";

    // Its co-builders build on it while its owner is away too, as they do unless the owner turns it off: every island
    // made before this was there does too (its migration says so).
    public bool CoBuildersAlone { get; set; } = true;

    // How many pieces stand on it, kept with every change of its pieces in the same transaction: the list of islands to
    // visit reads it, and counts no piece.
    public int PieceCount { get; set; }

    // Where arrivals stand, in the island's own measures, and the way they look (a yaw in degrees). All null: over the
    // middle of the slab.
    public float? ArrivalX { get; set; }

    public float? ArrivalY { get; set; }

    public float? ArrivalZ { get; set; }

    public float? ArrivalYaw { get; set; }
}

// An account the owner of an island barred from it, with the nickname it had then.
public sealed class IslandBarRow
{
    public long IslandId { get; set; }

    // The ReadyM account, as its GUID's "D" text.
    public string Account { get; set; } = "";

    public string Nickname { get; set; } = "";

    public DateTimeOffset BarredAt { get; set; }
}

// An account the owner of an island lets build on it, with the nickname it had then: while the owner is away too unless
// the island says otherwise (IslandRow.CoBuildersAlone).
public sealed class IslandCoBuilderRow
{
    public long IslandId { get; set; }

    // The ReadyM account, as its GUID's "D" text.
    public string Account { get; set; } = "";

    public string Nickname { get; set; } = "";

    public DateTimeOffset AddedAt { get; set; }
}

// A reference of the game's own world an island's builders cleared (Common's WorldRefs), at the location the island
// stood at then: the island stands without it whenever it stands there.
public sealed class IslandClearedRow
{
    public long IslandId { get; set; }

    // The location, by its key (IslandLocations), empty for from scratch.
    public string Location { get; set; } = "";

    // The reference's ref id in the game's files.
    public long RefId { get; set; }
}

// An account the server has seen, from its first connection on: the nickname it last went by (empty until its game has
// said one), for a name where its player is not connected, and what it did here in all.
public sealed class AccountRow
{
    // The ReadyM account, as its GUID's "D" text.
    public string Account { get; set; } = "";

    public string Nickname { get; set; } = "";

    public DateTimeOffset FirstSeen { get; set; }

    public DateTimeOffset LastSeen { get; set; }

    // How many times it connected, and for how long it was on its own island and on the islands of others: the two
    // together are all the time it was connected.
    public int Joins { get; set; }

    public long SecondsAtHome { get; set; }

    public long SecondsAway { get; set; }

    // The pieces it stood and took away by its own hand, on any island: an undo or a redo counts for neither.
    public long PiecesPlaced { get; set; }

    public long PiecesRemoved { get; set; }

    // The visits to other islands it made.
    public int Visits { get; set; }
}

// A piece of an island, by its catalogue key, in the island's own measures (PieceSpot).
public sealed class PieceRow
{
    public long Id { get; set; }

    public long IslandId { get; set; }

    public string Key { get; set; } = "";

    public float X { get; set; }

    public float Y { get; set; }

    public float Z { get; set; }

    public float Pitch { get; set; }

    public float Yaw { get; set; }

    public float Roll { get; set; }

    public float Scale { get; set; }

    public bool Collides { get; set; }
}

// A saved state of an island in one of its slots, 1 to 3: the note its owner gave it, the weather the island was held
// in, the ground its slab was laid with and when it was saved. Its pieces are BackupPieceRows, which are read with it and counted as they are read.
public sealed class BackupRow
{
    public long IslandId { get; set; }

    public int Slot { get; set; }

    public string Note { get; set; } = "";

    public string Weather { get; set; } = "";

    public string Ground { get; set; } = "";

    public DateTimeOffset SavedAt { get; set; }
}

// A piece as it stood when its island was saved: a copy of its PieceRow, under the same id.
public sealed class BackupPieceRow
{
    public long IslandId { get; set; }

    public int Slot { get; set; }

    public long Id { get; set; }

    public string Key { get; set; } = "";

    public float X { get; set; }

    public float Y { get; set; }

    public float Z { get; set; }

    public float Pitch { get; set; }

    public float Yaw { get; set; }

    public float Roll { get; set; }

    public float Scale { get; set; }

    public bool Collides { get; set; }
}

// A piece an account starred, at its place in the account's favourites (PieceLists), 0 the newest.
public sealed class FavouriteRow
{
    public string Account { get; set; } = "";

    public int Position { get; set; }

    public string Key { get; set; } = "";
}

// A piece an account placed, at its place in the account's recent pieces, 0 the last.
public sealed class RecentRow
{
    public string Account { get; set; } = "";

    public int Position { get; set; }

    public string Key { get; set; } = "";
}

// A guide an account has seen (the welcome, the precise tool's card, the checklist), and when it was first seen.
public sealed class AccountGuideRow
{
    // The ReadyM account, as its GUID's "D" text.
    public string Account { get; set; } = "";

    // By its name in Common's Guides.
    public string Guide { get; set; } = "";

    public DateTimeOffset SeenAt { get; set; }
}

// A group of pieces an account saved under a name, to stamp again on any island. What its card shows is kept here, so
// the account's list is read without the pieces: how many, the size in centimetres as the game measured the pieces'
// meshes, and the key of the piece whose picture shows it. Its pieces are SavedGroupPieceRows.
public sealed class SavedGroupRow
{
    // Given by the store (IslandStore.TakeNextGroupId), never twice.
    public long Id { get; set; }

    // The ReadyM account, as its GUID's "D" text.
    public string Account { get; set; } = "";

    public string Name { get; set; } = "";

    public int PieceCount { get; set; }

    public float SizeX { get; set; }

    public float SizeY { get; set; }

    public float SizeZ { get; set; }

    public string CoverKey { get; set; } = "";

    public DateTimeOffset SavedAt { get; set; }
}

// A piece of a saved group, at its place in the group, by its catalogue key, standing round the group's bottom centre:
// X, Y and Z are measured from there.
public sealed class SavedGroupPieceRow
{
    public long GroupId { get; set; }

    public int Position { get; set; }

    public string Key { get; set; } = "";

    public float X { get; set; }

    public float Y { get; set; }

    public float Z { get; set; }

    public float Pitch { get; set; }

    public float Yaw { get; set; }

    public float Roll { get; set; }

    public float Scale { get; set; }

    public bool Collides { get; set; }
}
