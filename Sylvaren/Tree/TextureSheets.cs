using System.Linq;
using SkiaSharp;
using Vintagestory.API.Common;

namespace Sylvaren.Tree;

// the game wants one picture per tile, we draw one per pattern
public class TextureSheets : ModSystem
{
    const string Folder = "textures/block/aethorn/";
    const int Size = 32;

    public override bool ShouldLoad(EnumAppSide side) => side == EnumAppSide.Client;

    public override void AssetsLoaded(ICoreAPI api)
    {
        Cut(api, "bark", 64, Number);
        Cut(api, "wood", 32, Number);
        Cut(api, "rings", 36, Number);
        Cut(api, "edge", 16, Faces);
    }

    static void Cut(ICoreAPI api, string sheet, int count, System.Func<int, string> name)
    {
        for (int i = 0; i < count; i++)
        {
            int index = i;
            MadePicture.Add(api.Assets, new("sylvaren", $"{Folder}{sheet}/{name(i)}.png"), new("sylvaren", $"{Folder}{sheet}.png"), whole => Tile(whole, index));
        }
    }

    static SKBitmap Tile(SKBitmap whole, int index)
    {
        int across = whole.Width / Size;
        var tile = new SKBitmap();
        whole.ExtractSubset(tile, SKRectI.Create(index % across * Size, index / across * Size, Size, Size));
        return tile;
    }

    static string Number(int i) => $"{i + 1}";

    // north-east-south-west, as in the aethornwood block
    static string Faces(int i) => string.Join('-', new[] { 1, 2, 4, 8 }.Select(face => (i & face) != 0 ? "wood" : "bark"));
}
