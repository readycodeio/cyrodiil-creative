using CyrodiilCreative.Client.Islands;
using Microsoft.Extensions.Logging;
using OblivionMP.SDK;
using ReadyM.SDK.Attributes;

namespace CyrodiilCreative.Client.Building;

// Pictures of the pieces the asset catalog has none of (the parts of the house kits, which are no forms of the game's),
// drawn by this game from each piece's own mesh: one at a time, as the page asks for them, each once a session. The
// page gets each as a PNG data URL.
[Service]
internal sealed partial class PiecePictures(ILocalProps props, IslandWorld island, PawnWatch pawn, ILogger logger)
{
    private const int Size = 192;
    private const string DataUrl = "data:image/png;base64,";

    // The game draws a picture only in the world, a moment after the character is in it.
    private const float SettleSeconds = 1f;

    // A picture the game has not answered for after this long is given up on, so the others are drawn.
    private const float DrawPatienceSeconds = 15f;

    private readonly Dictionary<string, string> _drawn = [];

    private readonly HashSet<string> _failed = [];

    private readonly Queue<string> _waiting = new();

    // The picture being drawn, which the next waits for: its piece, the pawn it was begun for and when.
    private Drawing? _drawing;

    // A picture is there: the piece's key, and the picture.
    public event Action<string, string>? Drawn;

    // The page shows a piece and has no picture of it.
    public void Ask(string key)
    {
        if (!island.Catalogue.TryNormalize(key, out var known) || _failed.Contains(known) || _waiting.Contains(known) || _drawing?.Key == known)
            return;

        if (_drawn.TryGetValue(known, out var picture))
            Drawn?.Invoke(known, picture);
        else
            _waiting.Enqueue(known);
    }

    private void Update()
    {
        if (_drawing is { } stuck && Time.Elapsed - stuck.Since >= DrawPatienceSeconds)
            Fail(stuck.Key, "the game did not answer");

        if (_drawing is not null || !pawn.HasSettled(SettleSeconds) || !_waiting.TryDequeue(out var key))
            return;

        if (!island.Catalogue.TryFindAsset(key, out var asset))
        {
            _failed.Add(key);
            return;
        }

        var begun = new Drawing(key, pawn.Number, Time.Elapsed);
        _drawing = begun;
        props.DrawPicture(asset, 1f, Size, png =>
        {
            // An answer to a picture given up on is no longer waited for.
            if (_drawing != begun)
                return;

            _drawing = null;
            if (png is not null)
            {
                var picture = DataUrl + Convert.ToBase64String(png);
                _drawn[key] = picture;
                Drawn?.Invoke(key, picture);
            }
            else if (pawn.Number != begun.Pawn)
            {
                // The world went before it was drawn (a load): it is drawn in the next.
                _waiting.Enqueue(key);
            }
            else
            {
                Fail(key, "the game drew none");
            }
        });
    }

    private void Fail(string key, string why)
    {
        _drawing = null;
        _failed.Add(key);
        logger.LogWarning("[CyrodiilCreative] No picture of the piece {Piece}: {Why}.", key, why);
    }

    // A picture being drawn: its piece, the pawn it was begun for and when.
    private readonly record struct Drawing(string Key, int Pawn, float Since);
}
