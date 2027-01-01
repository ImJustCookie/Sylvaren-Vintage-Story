using Sylvaren.Core.Book;
using Sylvaren.Tree;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;

namespace Sylvaren.Familiar;

public sealed class Skin(ICoreClientAPI capi, IDictionary<string, CompositeTexture> textures, string? colour) : ITexPositionSource
{
    public Size2i AtlasSize => capi.EntityTextureAtlas.Size;

    public TextureAtlasPosition this[string code]
    {
        get
        {
            var atlas = capi.EntityTextureAtlas;
            if (!textures.TryGetValue(code, out var texture) || texture.Baked == null) return atlas.UnknownTexturePosition;
            return colour != null && atlas.GetOrInsertTexture(new AssetLocation(texture.Base.Domain, texture.Base.Path + "-" + colour), out _, out var dyed, () => Dyed(texture.Base, colour))
                ? dyed : atlas.Positions[texture.Baked.TextureSubId];
        }
    }

    BakedBitmap Dyed(AssetLocation drawn, string colour)
    {
        using var skin = capi.Assets.Get(drawn.CopyWithPath("textures/" + drawn.Path + ".png")).ToBitmap(capi);
        var tint = BlockHeart.TintOf(capi.World, colour);
        return new() { Width = skin.Width, Height = skin.Height, TexturePixels = [.. skin.Pixels.Select(pixel => Dyed(pixel, (tint[0], tint[1], tint[2])))] };
    }

    static int Dyed(int argb, (double, double, double) tint)
    {
        var (r, g, b) = Dye.OfMark(((argb >> 16 & 255) / 255.0, (argb >> 8 & 255) / 255.0, (argb & 255) / 255.0), tint);
        return argb >> 24 << 24 | (int)Math.Round(r * 255) << 16 | (int)Math.Round(g * 255) << 8 | (int)Math.Round(b * 255);
    }
}
