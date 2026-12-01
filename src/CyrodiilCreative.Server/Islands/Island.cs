namespace CyrodiilCreative.Server.Islands;

// One player's island as the server holds it while anyone is on it: whose it is and every piece standing on it.
// Update thread only.
internal sealed class Island(long id, Guid owner, IEnumerable<StandingPiece> pieces)
{
    private readonly Dictionary<long, StandingPiece> _pieces = pieces.ToDictionary(piece => piece.Id);

    public long Id { get; } = id;

    // The ReadyM account the island belongs to.
    public Guid Owner { get; } = owner;

    public int Count => _pieces.Count;

    public IReadOnlyCollection<StandingPiece> Pieces => _pieces.Values;

    public bool TryFind(long pieceId, out StandingPiece piece) => _pieces.TryGetValue(pieceId, out piece);

    // Stands the piece, in place of the one with its id if there is one.
    public void Stand(StandingPiece piece) => _pieces[piece.Id] = piece;

    public bool Remove(long pieceId) => _pieces.Remove(pieceId);
}
