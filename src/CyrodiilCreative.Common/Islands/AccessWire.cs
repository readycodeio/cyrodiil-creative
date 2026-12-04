namespace CyrodiilCreative.Common.Islands;

// Who may come onto an island besides its owner: nobody, those the owner asked while the owner is on it, or anyone.
// A barred account never.
public enum AccessMode
{
    Private,
    Invited,
    Public,
}

// Why a guest was sent to their own island: its owner sent them (Send home, or a bar), or made the island private, or
// by invitation. Sent by name; the game says each in a line with the owner's nickname.
public enum HomeReason
{
    SentHome = 1,
    MadePrivate = 2,
    MadeInvited = 3,
}

// An island's access as the messages carry it and the store keeps it: a mode by its key, and how many accounts an
// island keeps barred.
public static class AccessWire
{
    public const string Private = "private";

    public const string Invited = "invited";

    public const string Public = "public";

    // The most accounts an island keeps barred: each bar is a row of the store, and the owner's list shows them all.
    public const int MostBars = 100;

    public static string Write(AccessMode mode) => mode switch
    {
        AccessMode.Invited => Invited,
        AccessMode.Public => Public,
        _ => Private,
    };

    // False for a key this build does not know.
    public static bool TryRead(string? key, out AccessMode mode)
    {
        switch (key)
        {
            case Private:
                mode = AccessMode.Private;
                return true;
            case Invited:
                mode = AccessMode.Invited;
                return true;
            case Public:
                mode = AccessMode.Public;
                return true;
            default:
                mode = AccessMode.Private;
                return false;
        }
    }
}
