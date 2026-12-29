namespace Sylvaren.Core.Chalk;

// vanilla dye order, without white dye
public enum ChalkColour : byte { White, Blue, Red, Yellow, Purple, Woad, Green, Orange, Black, Gray, Pink }

public readonly record struct ChalkInk(bool Magic, ChalkColour Colour)
{
    const byte MagicBit = 0x80;

    public static readonly ChalkInk MagicWhite = new(true, ChalkColour.White);

    static readonly (double R, double G, double B)[] dyes =
    [
        (0.95, 0.95, 0.95), (0.22, 0.30, 0.53), (0.71, 0.15, 0.26), (0.71, 0.68, 0.15), (0.38, 0.22, 0.53), (0.14, 0.40, 0.44),
        (0.26, 0.53, 0.22), (0.71, 0.26, 0.15), (0.11, 0.11, 0.11), (0.33, 0.33, 0.33), (0.71, 0.15, 0.47),
    ];

    public static readonly ChalkColour[] Colours = Enum.GetValues<ChalkColour>();

    public (double R, double G, double B) Rgb => dyes[(int)Colour];

    public string Kind => Magic ? "magic" : "plain";

    public string ColourCode => Colour.ToString().ToLowerInvariant();

    public byte ToByte() => (byte)((Magic ? MagicBit : 0) | (byte)Colour);

    public static ChalkInk? FromByte(byte value)
    {
        var colour = value & ~MagicBit;
        return colour < Colours.Length ? new((value & MagicBit) != 0, (ChalkColour)colour) : null;
    }

    public static ChalkInk MostUsedOr(IEnumerable<ChalkInk> inks, ChalkInk closing)
    {
        var counts = inks.GroupBy(i => i).ToDictionary(g => g.Key, g => g.Count());
        if (counts.Count == 0) return closing;
        int most = counts.Values.Max();
        return counts.GetValueOrDefault(closing) == most ? closing : counts.Where(c => c.Value == most).Select(c => c.Key).OrderBy(i => i.ToByte()).First();
    }

    public static ChalkInk? FromCodes(string kind, string colour) => kind is not ("plain" or "magic") ? null :
        Colours.Where(c => c.ToString().Equals(colour, StringComparison.OrdinalIgnoreCase)).Select(c => (ChalkInk?)new ChalkInk(kind == "magic", c)).FirstOrDefault();
}
