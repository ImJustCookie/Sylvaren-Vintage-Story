using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.Common;

namespace Sylvaren.Tree;

// the game wants one picture per tile, we draw one per pattern
public class TextureSheets : ModSystem
{
    const string Folder = "textures/block/magictree/";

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
            var tile = new AssetLocation("sylvaren", $"{Folder}{sheet}/{name(i)}.png");
            api.Assets.Add(tile, new Asset(null, tile, new SheetTile(api.Assets, new("sylvaren", $"{Folder}{sheet}.png"), i)));
        }
    }

    static string Number(int i) => $"{i + 1}";

    // north-east-south-west, as in the magicwood block
    static string Faces(int i) => string.Join('-', new[] { 1, 2, 4, 8 }.Select(face => (i & face) != 0 ? "wood" : "bark"));
}
