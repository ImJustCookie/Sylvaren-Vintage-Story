using ProtoBuf;

namespace Sylvaren.FloorCircle;

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class RuneEdit
{
    public const int Packet = 1;
    public int Place;
    public ushort Strokes;
    public uint Marks;
    public int Turn;
    public int Size = 1;
    public ushort Traced;
}

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class LineEdit
{
    public const int Packet = 2;
    public int A, B;
    public bool Remove;
}

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class RuneMove
{
    public const int Packet = 7;
    public int From, To;
}

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class TriggerEdit
{
    public const int Packet = 3;
    public bool Backwards;
}

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class SpellChoice
{
    public const int Packet = 4;
    public string? Code;
}
