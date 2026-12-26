using System.Collections.Generic;
using SkiaSharp;
using Vintagestory.API.Common;

namespace Sylvaren.Tree;

// one square of a sheet, cut when the game asks for it
sealed class SheetTile(IAssetManager assets, AssetLocation sheet, int index) : IAssetOrigin
{
    const int Size = 32;

    public string OriginPath => sheet.ToString();

    public void LoadAsset(IAsset asset)
    {
        using var whole = SKBitmap.Decode(assets.Get(sheet).Data);
        using var tile = new SKBitmap();
        int across = whole.Width / Size;
        whole.ExtractSubset(tile, SKRectI.Create(index % across * Size, index / across * Size, Size, Size));
        using var png = tile.Encode(SKEncodedImageFormat.Png, 100);
        asset.Data = png.ToArray();
    }

    public bool TryLoadAsset(IAsset asset)
    {
        LoadAsset(asset);
        return true;
    }

    public List<IAsset> GetAssets(AssetCategory category, bool shouldLoad = true) => [];

    public List<IAsset> GetAssets(AssetLocation baseLocation, bool shouldLoad = true) => [];

    public bool IsAllowedToAffectGameplay() => false;
}
