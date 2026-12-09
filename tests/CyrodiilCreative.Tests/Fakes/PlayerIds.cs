using LiteNetLib.Utils;
using ReadyM.Api.Idents;
using ReadyM.Api.Serialization;

namespace CyrodiilCreative.Tests.Fakes;

internal static class PlayerIds
{
    // A player id is the platform's to make: read here as it comes over the wire.
    public static PlayerId Number(ushort number)
    {
        var writer = new NetDataWriter();
        new VarUShort(number).Serialize(writer);
        var id = default(PlayerId);
        id.Deserialize(new NetDataReader(writer));
        return id;
    }
}
