using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Common;

// What the two halves say to each other. Pieces are named by their catalogue key and stand in the island's own
// measures, so nothing here names a place in the world but the island's frame. A piece's stance travels as
// PieceWire.NumbersPerPiece numbers (PieceWire says which), the stances of several pieces one after the other.
//
// Tag: a number of the asking game's own, above 0, that comes back with the server's answer to that change, whether
// the server made it (PiecesPlaced, PiecesMoved, PiecesRemoved) or not (BuildRefused). Everyone else on the island
// hears of the change with tag 0, and so does the builder of a change an undo or a redo made.
[RpcContracts]
public static partial class CreativeContracts
{
    // The game asks for its island, for the pawn it has: a number of the game's own, another for each pawn (the player
    // joined, or a load ended). The server answers with IslandBegin, IslandPieces and IslandEnd, and for a pawn it had
    // not heard of brings the character to the island, flying, unless the player was on it already and went off it by
    // their own travel (LeftAway). A game asks again for the same pawn while the island has not come.
    [ClientToServer]
    public static partial void AskIsland(int pawn);

    // The island the player is on: its id, its frame (IslandFrame says which numbers), the location it stands at by its
    // key (IslandLocations), empty for from scratch, the most pieces it may hold, what this player is on it (an
    // IslandRole by number, as RoleOnIsland says it), and whether they may build on it now. Its pieces follow. What the
    // game shows of this island already stays until IslandEnd, which takes down what is no longer on it. Another island,
    // or this one somewhere else, and all of it goes at once.
    [ServerToClient]
    public static partial void IslandBegin(long island, float[] frame, string location, int mostPieces, int role, bool mayBuild);

    // A part of the island's pieces: each one's id, key and stance.
    [ServerToClient]
    public static partial void IslandPieces(long island, long[] ids, string[] keys, float[] numbers);

    // Every piece of the island has been sent.
    [ServerToClient]
    public static partial void IslandEnd(long island);

    // The weather the island is held in, by its key (the server's IslandWeathers), empty for the game's own. Sent after
    // IslandEnd, and to everyone on the island when its owner changes it.
    [ServerToClient]
    public static partial void IslandWeather(long island, string weather);

    // The island's owner holds it in a weather, by its key, or gives it back to the game's own (empty). Refused to
    // anyone else.
    [ClientToServer]
    public static partial void SetWeather(string weather);

    // The ground the island's slab is laid with, by its key (IslandGrounds), empty for the plain slab. Sent after
    // IslandWeather, and to everyone on the island when its owner changes it or a backup brings another back.
    [ServerToClient]
    public static partial void IslandGround(long island, string ground);

    // The island's owner lays its slab with a ground, by its key, or makes it plain again (empty). Refused to anyone
    // else, and for a key the server does not know (Malformed).
    [ClientToServer]
    public static partial void SetGround(string ground);

    // How many hours the island's sky is ahead of the world's clock (IslandHours), 0 for an island that goes by the
    // world's time. Sent after IslandGround, and to everyone on the island when its owner changes it. Each game
    // shows its own sky that far ahead.
    [ServerToClient]
    public static partial void IslandHour(long island, float shift);

    // The island's owner sets its time of day, by a key (IslandHours): it is that time on the island now, and its
    // day goes on from there. The empty key gives it the world's time again. Refused to anyone else, and for a key
    // the server does not know (Malformed).
    [ClientToServer]
    public static partial void SetHour(string hour);

    // The owner moves the island to another location, by its key, or back to from scratch (empty). Its pieces stay as
    // they stand from its origin, and where its arrivals stand is the location's own again. Everyone on it goes along:
    // their games load into the island's world made anew, and get the island with IslandBegin. Refused (BuildRefused,
    // tag 0) to anyone but the owner on their island (NotYours), for a key the server does not know (Malformed), on the
    // way to another island (OnTheWay) and too soon after a visit or a move (TooSoon).
    [ClientToServer]
    public static partial void SetLocation(string location);

    // A builder clears a reference of the game's own world (WorldRefs) at the location the island stands at: by its ref
    // id, and where the line through their screen hit it, in the island's own measures (three numbers). It is gone from
    // the island's world for everyone, kept with the island for that location, and the builder's undo brings it back.
    // The server cannot tell where a reference stands: it takes the game's word for where the line hit, and holds that
    // to the island's room. Refused (BuildRefused, tag 0) to anyone who may not build there (NotYours), for an id that
    // is none of the game's files (NotOfTheWorld), for a hit outside the island (OutsideIsland) and past
    // WorldRefs.MostCleared (ClearedFull). One cleared already changes nothing, and nothing is said.
    [ClientToServer]
    public static partial void ClearReference(long reference, float[] at);

    // The owner brings back every reference cleared at the location the island stands at, as one change, which their
    // undo takes back. Refused (NotYours) to anyone else, and (NothingToUndo) with none cleared there.
    [ClientToServer]
    public static partial void RestoreReferences();

    // How many references of the game's world the island stands without at its location, by its builders' doing: sent
    // after IslandHour, and to everyone on the island whenever it changes. What the location itself stands without
    // (IslandLocations.Without) is not counted.
    [ServerToClient]
    public static partial void IslandCleared(long island, int count);

    // How big the island is, by its key (IslandSizes), and its frame at that size (IslandFrame says which numbers): sent
    // after IslandCleared, and to everyone on the island when its owner changes it. The island keeps its middle and its
    // pieces, so a game that shows it lays another slab under them and takes nothing down.
    [ServerToClient]
    public static partial void IslandSized(long island, string size, float[] frame);

    // The owner makes the island smaller or larger, by a key. Refused to anyone else (NotYours), for a key the server
    // does not know (Malformed), and for a size some piece of the island would stand outside of (PiecesOutside).
    [ClientToServer]
    public static partial void SetSize(string size);

    // The island stands in an area the character is not in, and the platform's move of the player there did not bring
    // them: the player has to walk out into the open world, where the game asks again.
    [ServerToClient]
    public static partial void IslandOutOfReach();

    // The player travelled off the island by the game's own map, and the server leaves the character where that load
    // ended, for the pawn with this number: the game's own land is the ground there, so they walk and fly as they like.
    // The island stays theirs to build on, and ReturnToIsland brings them back to it.
    [ServerToClient]
    public static partial void LeftAway(int pawn);

    // The player, off the island they are on or anywhere on it, goes back to where its arrivals stand: through a load of
    // their game from afar, and at once from near by. Refused (BuildRefused, tag 0) on the way to another island
    // (OnTheWay) and too soon after a visit or the last return (TooSoon).
    [ClientToServer]
    public static partial void ReturnToIsland();

    // The character is back where the island's arrivals stand with no load of the game, for the pawn with this number.
    // After a return through a load the game asks for its island anew, and arrives as after any other.
    [ServerToClient]
    public static partial void Returned(int pawn);

    // New pieces, each by its key and stance.
    [ClientToServer]
    public static partial void PlacePieces(int tag, string[] keys, float[] numbers);

    // Pieces of the island, by id, each to its new stance.
    [ClientToServer]
    public static partial void MovePieces(int tag, long[] ids, float[] numbers);

    [ClientToServer]
    public static partial void RemovePieces(int tag, long[] ids);

    // The owner takes every piece off the island at once, as one change, which their undo takes back. Everything else of
    // the island stays: its place, weather, ground and what is cleared of the game's world. Refused (NotYours) to anyone
    // else. On an island with no piece nothing happens, and nothing is said.
    [ClientToServer]
    public static partial void RemoveAllPieces();

    // The builder's newest change on the island taken back, and a change taken back made again.
    [ClientToServer]
    public static partial void Undo();

    [ClientToServer]
    public static partial void Redo();

    // Pieces that stand on the island from now, to everyone on it.
    [ServerToClient]
    public static partial void PiecesPlaced(long island, int tag, long[] ids, string[] keys, float[] numbers);

    // Pieces that stand otherwise from now. To the asker also when the pieces stood as asked already: with no piece
    // then, as the answer to the tag.
    [ServerToClient]
    public static partial void PiecesMoved(long island, int tag, long[] ids, float[] numbers);

    [ServerToClient]
    public static partial void PiecesRemoved(long island, int tag, long[] ids);

    // The change with this tag was not made (0 for an undo or a redo): a BuildRefusal by name.
    [ServerToClient]
    public static partial void BuildRefused(int tag, string reason);

    // The island's ground stands in the player's game for this pawn, with its collision: from now the player may walk
    // on it.
    [ClientToServer]
    public static partial void ReportGround(int pawn);

    // Fly (true) or walk. Walking is refused until the ground stands.
    [ClientToServer]
    public static partial void SetFlying(bool flying);

    // The account's favourite pieces by key, the newest first (PieceLists). Sent as the game asks for its island, once
    // the server has read them, and again when the server refused a SetFavourite, so the game's copy is the server's.
    [ServerToClient]
    public static partial void AccountFavourites(string[] keys);

    // The pieces the account placed last, the last first: sent as the favourites are, and whenever a placing of the
    // account's own changes them. The server counts them from what it placed, so the game says nothing of it.
    [ServerToClient]
    public static partial void AccountRecent(string[] keys);

    // A piece starred (true) or not, by key. Refused (BuildRefused, tag 0) for a key the catalogue does not list and for
    // a star past the most favourites.
    [ClientToServer]
    public static partial void SetFavourite(string key, bool on);

    // The owner's game asks for the island's backups as its catalogue opens, for how each slot differs from the island
    // then. The server answers with IslandBackups, and answers nobody but the owner.
    [ClientToServer]
    public static partial void AskBackups();

    // The island's backups, to its owner: with the island, as the owner's game asks, and after every save, emptying and
    // bringing back. Saved: the slot this answers a save of, 0 for none. Pieces: how many the island holds now. Each
    // slot's note, weather and numbers as BackupWire writes them.
    [ServerToClient]
    public static partial void IslandBackups(long island, int saved, int pieces, string[] notes, string[] weathers, long[] numbers);

    // The island as it is now saved in a slot, 1 to BackupWire.Slots, in place of what the slot held, under a note of at
    // most BackupWire.LongestNote characters. Refused (BuildRefused, tag 0) to anyone but the owner, for an island with
    // no pieces, and within five seconds of the last save on the island (TooSoon).
    [ClientToServer]
    public static partial void SaveBackup(int slot, string note);

    [ClientToServer]
    public static partial void ClearBackup(int slot);

    // The island as a slot holds it: what it does not hold is taken away, what it holds stands again where it stood,
    // and the weather is its own again. Everyone on the island is put in flight first, then hears it as PiecesRemoved,
    // PiecesPlaced and PiecesMoved with tag 0 and IslandBroughtBack last. Every builder's undo and redo end. Refused
    // within ten seconds of the last one on the island (TooSoon), and for a slot with a piece where the island, made
    // smaller since, has no room (BackupOutside).
    [ClientToServer]
    public static partial void BringBackBackup(int slot);

    // A backup was brought back on the island: every change of it has been sent, and building waits until its pieces
    // stand.
    [ServerToClient]
    public static partial void IslandBroughtBack(long island);

    // The account's saved groups, the newest first, without their pieces: each one's id, name, cover (the key of the
    // piece whose picture shows it) and numbers as GroupWire writes them. Sent as the game asks for its island, once the
    // server has read them, and after every save, renaming and deletion.
    [ServerToClient]
    public static partial void SavedGroups(long[] ids, string[] names, string[] covers, float[] numbers);

    // Pieces of the island the builder is on, by id, kept as a group of the account's under a name: the server reads
    // them from the island. Shape: the group's bottom centre on the island and its size, as the game measures the
    // pieces' meshes (GroupWire.WriteShape). Cover: the key of the piece whose picture shows the group. Refused
    // (BuildRefused, tag 0) to anyone who may not build there, for fewer than GroupWire.LeastPieces or more than
    // GroupWire.MostPieces, past GroupWire.MostGroups, and within two seconds of the account's last save (TooSoon).
    [ClientToServer]
    public static partial void SaveGroup(string name, long[] ids, float[] shape, string cover);

    [ClientToServer]
    public static partial void RenameGroup(long group, string name);

    // The group goes from the account's list. The pieces stamped from it stay where they stand.
    [ClientToServer]
    public static partial void DeleteGroup(long group);

    // The game asks for a group's pieces as the builder first takes it in hand. The server answers with GroupPieces,
    // or refuses (BuildRefused, tag 0) a group the account does not have.
    [ClientToServer]
    public static partial void AskGroupPieces(long group);

    // A saved group's pieces: each one's key and its stance round the group's bottom centre (PieceWire). A piece the
    // catalogue no longer has is left out. The game stamps them with PlacePieces, as one placing.
    [ServerToClient]
    public static partial void GroupPieces(long group, string[] keys, float[] numbers);

    // Who may come to the island, to its owner: with the island, and after every change of it. Access: an AccessWire
    // key. Arrival: whether the owner set where arrivals stand, else over the middle of the slab. The accounts barred,
    // the newest bar first, each as its GUID's text, and the nickname each was last seen with. Whether its co-builders
    // come and build while the owner is away (SetCoBuildersAlone).
    [ServerToClient]
    public static partial void IslandAccess(long island, string access, bool arrival, string[] barred, string[] names, bool coBuildersAlone);

    // Who else is on the island, to everyone on it: with the island, and whenever someone comes, goes, is first named or
    // is let build or no longer. Each by the platform's number for the player (PlayerId.RawValue), their nickname, empty
    // while the server does not know it yet, and what they are on it (an IslandRole by number).
    [ServerToClient]
    public static partial void IslandPeople(long island, long[] players, string[] names, long[] roles);

    // The owner lets the island be private, by invitation or public (an AccessWire key). Everyone on it the new one
    // does not let on is sent home (SentHome). Refused (BuildRefusal, tag 0) to anyone but the owner.
    [ClientToServer]
    public static partial void SetAccess(string access);

    // A player on the owner's island, by their number, goes to their own island. Refused (NotOnIsland) for one who is
    // not on it.
    [ClientToServer]
    public static partial void SendHome(long player);

    // The same, and their account may not come onto the island again until the owner takes the bar back. Refused past
    // AccessWire.MostBars (BarsFull).
    [ClientToServer]
    public static partial void Bar(long player);

    // A bar taken back, by the account's GUID text as IslandAccess said it.
    [ClientToServer]
    public static partial void Unbar(string account);

    // Arrivals stand where the owner's character stands now, which has to be on or over the island (ArrivalOutside),
    // and look along the yaw: the way the owner's view looks, in degrees. The server reads where the character stands.
    [ClientToServer]
    public static partial void SetArrival(float yaw);

    // Arrivals stand over the middle of the slab again.
    [ClientToServer]
    public static partial void ResetArrival();

    // The player was sent to their own island by the owner of the one they were on (the owner's nickname, empty when
    // the server did not know it), for a HomeReason by name. Sent once their game has its own island again.
    [ServerToClient]
    public static partial void SentHome(string owner, string reason);

    // What the player is on the island they are on: its owner's nickname (empty while the server does not know it), an
    // IslandRole by number, and whether they may build there now. With the island, and whenever one of them changes: a
    // co-builder of an island that does not let them build alone builds only while the owner is on it.
    [ServerToClient]
    public static partial void RoleOnIsland(long island, string owner, int role, bool mayBuild);

    // The game asks for the islands it may visit, as the page shows them. The server answers with IslandList and
    // OnlinePlayers once it has read them, and refuses (IslandsUnread) when it could not.
    [ClientToServer]
    public static partial void AskIslands();

    // The islands the player may visit, in the order they are shown: the invitations first, then the islands they build
    // on whose owner is connected or that let them build alone, then those open to anyone. Each as VisitWire writes an IslandCard.
    [ServerToClient]
    public static partial void IslandList(string[] owners, string[] names, string[] weathers, string[] locations, long[] numbers);

    // The other players connected, by their number and nickname: whom the owner may invite.
    [ServerToClient]
    public static partial void OnlinePlayers(long[] players, string[] names);

    // The player goes to the island of this owner (the account's GUID text, as IslandList said it), if it lets them on:
    // their game then loads into its world. Refused (BuildRefused, tag 0) as IslandClosed, IslandCrowded, NoSuchIsland or
    // IslandUnread, and they stay where they are.
    [ClientToServer]
    public static partial void Visit(string owner);

    // The player goes back to their own island.
    [ClientToServer]
    public static partial void GoHome();

    // The owner, on their island, asks a connected player onto it, by their number: the invitation waits in that player's
    // list for VisitWire.InvitationSeconds. Refused for a private island (IslandPrivate) and one not connected
    // (NotOnline).
    [ClientToServer]
    public static partial void Invite(long player);

    // To the player invited: by whom (the owner's account text and nickname).
    [ServerToClient]
    public static partial void Invited(string owner, string name);

    // The owner lets a player on the island build on it, or no longer, by their number, as Bar names one. Refused past
    // VisitWire.MostCoBuilders (CoBuildersFull) and for one not on the island (NotOnIsland).
    [ClientToServer]
    public static partial void SetCoBuilder(long player, bool on);

    // The owner lets the island's co-builders come and build while the owner is away (as a new island does), or only
    // while the owner is on it. Refused (NotYours) to anyone but the owner on their island.
    [ClientToServer]
    public static partial void SetCoBuildersAlone(bool alone);

    // A co-builder taken off the island's list, by the account's GUID text as IslandCoBuilders said it: one not connected
    // too.
    [ClientToServer]
    public static partial void RemoveCoBuilder(string account);

    // The island's co-builders, to its owner: with the island, after every change, and whenever one connects or leaves.
    // Each by the account's GUID text, the nickname it was last seen with, and 1 while connected, else 0.
    [ServerToClient]
    public static partial void IslandCoBuilders(long island, string[] accounts, string[] names, long[] online);

    // The guides the account has seen, by their Guides names: sent as the game asks for its island, once the server has
    // read them. The game counts what it was told as unread after every new pawn.
    [ServerToClient]
    public static partial void GuidesSeen(string[] guides);

    // The player has seen a guide (a Guides name), for good and on every machine. A name the server does not know is
    // passed over, and so is one seen already.
    [ClientToServer]
    public static partial void SeenGuide(string guide);
}
