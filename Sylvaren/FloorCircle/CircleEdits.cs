using ProtoBuf;

namespace Sylvaren.FloorCircle;

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class RuneEdit
{
    public int X, Y, Z;
    public int Place;
    public ushort Strokes;
    public uint Marks;
    public int Size = 1;
}

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class LineEdit
{
    public int X, Y, Z;
    public int A, B;
    public bool Remove;
}

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class SourceEdit
{
    public int X, Y, Z;
    public bool Backwards;
}
