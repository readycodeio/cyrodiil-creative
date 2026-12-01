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

    private readonly Dictionary<string, string> _drawn = new(StringComparer.OrdinalIgnoreCase);

    private readonly HashSet<string> _failed = new(StringComparer.OrdinalIgnoreCase);

    private readonly Queue<string> _waiting = new();

    // A picture is being drawn: the next waits for it.
    private bool _drawing;

    // A picture is there: the piece's key, and the picture.
    public event Action<string, string>? Drawn;

    // The page shows a piece and has no picture of it.
    public void Ask(string key)
    {
        if (!island.Catalogue.TryNormalize(key, out var known) || _failed.Contains(known) || _waiting.Contains(known))
            return;

        if (_drawn.TryGetValue(known, out var picture))
            Drawn?.Invoke(known, picture);
        else
            _waiting.Enqueue(known);
    }

    private void Update()
    {
        if (_drawing || !pawn.HasSettled(SettleSeconds) || !_waiting.TryDequeue(out var key) || !island.Catalogue.TryFindAsset(key, out var asset))
            return;

        _drawing = true;
        props.DrawPicture(asset, 1f, Size, png =>
        {
            _drawing = false;
            if (png is null)
            {
                _failed.Add(key);
                logger.LogWarning("[CyrodiilCreative] No picture could be drawn of the piece {Piece} ({Asset}).", key, asset);
                return;
            }

            var picture = DataUrl + Convert.ToBase64String(png);
            _drawn[key] = picture;
            Drawn?.Invoke(key, picture);
        });
    }
}
