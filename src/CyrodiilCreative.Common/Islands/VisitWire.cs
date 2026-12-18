namespace CyrodiilCreative.Common.Islands;

// What a player is on the island they stand on: its owner, a guest who looks around, or a co-builder, who builds while
// the owner is on it. Sent as its number.
public enum IslandRole
{
    Owner = 0,
    Guest = 1,
    CoBuilder = 2,
}

// An island in the list of islands to visit (IslandList): whose it is (the owner's account as its GUID's text and
// their nickname), the weather it is held in, how many pieces stand on it and how many players are on it, whether its
// owner is on it, why it is listed for the player who asked: invited, a co-builder of it, or for anyone, the location
// it stands at, by its key (IslandLocations), empty for from scratch, and whether its owner is connected at all: an
// owner who is not on their island is on another one, or not on the server.
public readonly record struct IslandCard(string Owner, string Name, string Weather, int Pieces, int People, bool OwnerHere, bool Invited, bool CoBuilder,
    string Location = IslandLocations.Scratch, bool OwnerOnline = false);

// Visiting as the messages carry it, and the rules both halves hold to.
public static class VisitWire
{
    // The most players on an island: its owner, whose place is always kept, and 31 others. Nothing of the platform's
    // asks for a low number: an island is a world of its own and takes as many as any area does. This one keeps the
    // list of who is on an island a length a panel shows, and lets an island's 16 co-builders (MostCoBuilders) and
    // as many guests be on it together.
    public const int MostOnIsland = 32;

    public const int MostGuests = MostOnIsland - 1;

    // The most co-builders an island keeps.
    public const int MostCoBuilders = 16;

    // The most pieces a co-builder moves or removes in one change, and so picks in the precise tool: the owner's undo
    // does not take a co-builder's change back.
    public const int MostPickedByCoBuilder = 20;

    // How long an invitation waits in the invited player's list, in seconds.
    public const int InvitationSeconds = 300;

    // How long the invited player's line stays over the game, in seconds.
    public const int InvitationLineSeconds = 20;

    // An island of an owner who is not connected is listed for anyone only with at least this many pieces, and at most
    // this many islands are listed for anyone.
    public const int LeastPiecesListed = 10;

    public const int MostListed = 50;

    public const int NumbersPerCard = 3;

    private const long OwnerHereFlag = 1;
    private const long InvitedFlag = 2;
    private const long CoBuilderFlag = 4;
    private const long OwnerOnlineFlag = 8;

    // A person on an island as IslandPeople carries them: guest, co-builder or owner.
    public static bool TryReadRole(long number, out IslandRole role)
    {
        role = (IslandRole)number;
        return number is >= (long)IslandRole.Owner and <= (long)IslandRole.CoBuilder;
    }

    // The cards in their order: an owner, a name, a weather and a location each, and three numbers: pieces, people,
    // flags.
    public static void Write(IReadOnlyList<IslandCard> cards, out string[] owners, out string[] names, out string[] weathers, out string[] locations,
        out long[] numbers)
    {
        owners = new string[cards.Count];
        names = new string[cards.Count];
        weathers = new string[cards.Count];
        locations = new string[cards.Count];
        numbers = new long[cards.Count * NumbersPerCard];
        for (var index = 0; index < cards.Count; index++)
        {
            var card = cards[index];
            var at = index * NumbersPerCard;
            owners[index] = card.Owner;
            names[index] = card.Name;
            weathers[index] = card.Weather;
            locations[index] = card.Location;
            numbers[at] = card.Pieces;
            numbers[at + 1] = card.People;
            numbers[at + 2] = (card.OwnerHere ? OwnerHereFlag : 0) | (card.Invited ? InvitedFlag : 0) | (card.CoBuilder ? CoBuilderFlag : 0)
                | (card.OwnerOnline ? OwnerOnlineFlag : 0);
        }
    }

    // False unless there is a name, a weather, a location and three numbers for each owner. The platform hands over an
    // array sent empty as none at all, and may hand over an empty text as none.
    public static bool TryRead(string[]? owners, string[]? names, string[]? weathers, string[]? locations, long[]? numbers, out IslandCard[] cards)
    {
        owners ??= [];
        names ??= [];
        weathers ??= [];
        locations ??= [];
        numbers ??= [];
        cards = [];
        if (names.Length != owners.Length || weathers.Length != owners.Length || locations.Length != owners.Length
            || numbers.Length != owners.Length * NumbersPerCard)
            return false;

        cards = new IslandCard[owners.Length];
        for (var index = 0; index < owners.Length; index++)
        {
            var at = index * NumbersPerCard;
            var flags = numbers[at + 2];
            cards[index] = new IslandCard(owners[index] ?? "", names[index] ?? "", weathers[index] ?? "", (int)Math.Clamp(numbers[at], 0, int.MaxValue),
                (int)Math.Clamp(numbers[at + 1], 0, MostOnIsland), (flags & OwnerHereFlag) != 0, (flags & InvitedFlag) != 0, (flags & CoBuilderFlag) != 0,
                locations[index] ?? IslandLocations.Scratch, (flags & OwnerOnlineFlag) != 0);
        }

        return true;
    }
}
