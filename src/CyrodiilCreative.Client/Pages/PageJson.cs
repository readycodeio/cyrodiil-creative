using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;

namespace CyrodiilCreative.Client.Pages;

// One part of what a page shows, as JSON. It is written anew every frame, into the one buffer, and handed out only when
// it differs from what was handed out last: a frame in which nothing changed sends nothing and makes no garbage.
internal sealed class PageJson
{
    private readonly ArrayBufferWriter<byte> _written = new();

    private readonly Utf8JsonWriter _json;

    private byte[] _sent = [];

    // How much of the sent bytes is what was handed out last: below 0 when the page has nothing.
    private int _sentLength = -1;

    public PageJson() => _json = new Utf8JsonWriter(_written);

    public Utf8JsonWriter Begin()
    {
        _written.ResetWrittenCount();
        _json.Reset(_written);
        return _json;
    }

    // What was written since Begin, when it is not what was handed out last.
    public bool TryEnd([NotNullWhen(true)] out string? changed)
    {
        _json.Flush();
        var written = _written.WrittenSpan;
        if (_sentLength >= 0 && written.SequenceEqual(_sent.AsSpan(0, _sentLength)))
        {
            changed = null;
            return false;
        }

        if (_sent.Length < written.Length)
            _sent = new byte[written.Length * 2];

        written.CopyTo(_sent);
        _sentLength = written.Length;
        changed = Encoding.UTF8.GetString(written);
        return true;
    }

    // The page loaded anew and has nothing: the next that is written is handed out whatever it is.
    public void Forget() => _sentLength = -1;
}
