using ProtoBuf;
using Vintagestory.API.Util;

namespace Sylvaren;

public static class Incoming
{
    public static T? Read<T>(byte[] data) where T : class
    {
        try
        {
            return SerializerUtil.Deserialize<T>(data);
        }
        catch (Exception e) when (e is ProtoException or InvalidOperationException or EndOfStreamException)
        {
            return null;
        }
    }
}
