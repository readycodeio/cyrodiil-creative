namespace CyrodiilCreative.Client.Islands;

// What a game asks of the server about the island's pieces (CreativeContracts).
internal interface IBuildLink
{
    void PlacePieces(int tag, string[] keys, float[] numbers);

    void MovePieces(int tag, long[] ids, float[] numbers);

    void RemovePieces(int tag, long[] ids);
}
