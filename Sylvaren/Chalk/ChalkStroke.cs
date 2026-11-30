using System.Collections.Generic;
using ProtoBuf;

namespace Sylvaren.Chalk;

[ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
public class ChalkStroke
{
    public const int MaxPoints = 128;

    public int Face;
    public int Depth;
    public bool RubOut;
    public bool Done;
    public List<int> Points = [];
}
