using CyrodiilCreative.Client.Islands;

namespace CyrodiilCreative.Tests.Fakes;

// What a game asked of the server, kept in the order it asked.
internal sealed class RecordingLink : IBuildLink
{
    public List<(int Tag, string[] Keys, float[] Numbers)> Placed { get; } = [];

    public List<(int Tag, long[] Ids, float[] Numbers)> Moved { get; } = [];

    public List<(int Tag, long[] Ids)> Removed { get; } = [];

    public void PlacePieces(int tag, string[] keys, float[] numbers) => Placed.Add((tag, keys, numbers));

    public void MovePieces(int tag, long[] ids, float[] numbers) => Moved.Add((tag, ids, numbers));

    public void RemovePieces(int tag, long[] ids) => Removed.Add((tag, ids));
}
