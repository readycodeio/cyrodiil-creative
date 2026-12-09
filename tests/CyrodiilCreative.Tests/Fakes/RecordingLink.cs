using CyrodiilCreative.Client.Islands;

namespace CyrodiilCreative.Tests.Fakes;

// What a game asked of the server, kept in the order it asked.
internal sealed class RecordingLink : IBuildLink
{
    public List<PlaceAsk> Placed { get; } = [];

    public List<MoveAsk> Moved { get; } = [];

    public List<RemoveAsk> Removed { get; } = [];

    public void PlacePieces(int tag, string[] keys, float[] numbers) => Placed.Add(new PlaceAsk(tag, keys, numbers));

    public void MovePieces(int tag, long[] ids, float[] numbers) => Moved.Add(new MoveAsk(tag, ids, numbers));

    public void RemovePieces(int tag, long[] ids) => Removed.Add(new RemoveAsk(tag, ids));

    // A placement asked: its tag, the pieces' keys and their spots as numbers.
    public readonly record struct PlaceAsk(int Tag, string[] Keys, float[] Numbers);

    // A move asked: its tag, the pieces' ids and their spots as numbers.
    public readonly record struct MoveAsk(int Tag, long[] Ids, float[] Numbers);

    // A removal asked: its tag and the pieces' ids.
    public readonly record struct RemoveAsk(int Tag, long[] Ids);
}
