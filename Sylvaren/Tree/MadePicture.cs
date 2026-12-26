using System.Collections.Generic;
using SkiaSharp;
using Vintagestory.API.Common;
using Vintagestory.Common;

namespace Sylvaren.Tree;

// a picture made out of another one when the game asks for it
sealed class MadePicture(IAssetManager assets, AssetLocation from, System.Func<SKBitmap, SKBitmap> make) : IAssetOrigin
{
    public string OriginPath => from.ToString();

    public static void Add(IAssetManager assets, AssetLocation at, AssetLocation from, System.Func<SKBitmap, SKBitmap> make) => assets.Add(at, new Asset(null, at, new MadePicture(assets, from, make)));

    public void LoadAsset(IAsset asset)
    {
        using var whole = SKBitmap.Decode(assets.Get(from).Data);
        using var made = make(whole);
        using var png = made.Encode(SKEncodedImageFormat.Png, 100);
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
