using System.Runtime.InteropServices;
using Cairo;
using Sylvaren.Core.Book;
using Sylvaren.FloorCircle;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace Sylvaren.Book;

public sealed class BookArt : IDisposable
{
    public readonly ImageSurface Book, Ribbon, RunesRibbon, SmallRibbon, Move, Close, Vine, Seal, Imprint, Back, Next;
    public readonly PixelFont TitleFont, BodyFont;
    public readonly Ink.Colour Accent;

    static readonly (double, double, double) plum = (0x7a / 255.0, 0x3e / 255.0, 0x6e / 255.0);

    public BookArt(ICoreClientAPI capi, float[] tint)
    {
        var colour = ((double)tint[0], (double)tint[1], (double)tint[2]);
        ImageSurface Load(string name) => Image(capi, name);
        ImageSurface Dyed(string name) => RecolourEachPixel(Load(name), pixel => Dye.Of(pixel, colour));
        (Book, Ribbon, RunesRibbon, SmallRibbon, Move, Close) = (Load("book"), Dyed("ribbon"), Dyed("ribbon-runes"), Dyed("ribbon-small"), Load("icon-move"), Load("icon-close"));
        (Vine, Seal, Imprint, Back, Next) = (Dyed("vine"), Dyed("seal"), Load("seal-imprint"), Load("arrow-back"), Load("arrow-next"));
        var (r, g, b) = Dye.Of(plum, colour);
        Accent = new(r, g, b);
        (TitleFont, BodyFont) = (Font(capi, "font-title"), Font(capi, "font-body"));
    }

    static AssetLocation At(string file) => new("sylvaren", "textures/gui/book/" + file);

    static ImageSurface Image(ICoreClientAPI capi, string name) => Premultiplied(GuiElement.getImageSurfaceFromAsset(capi, At(name + ".png")));

    public static PixelFont Font(ICoreClientAPI capi, string name) => new(Image(capi, name), capi.Assets.Get(At(name + ".json")).ToText());

    // premultiplied, so a pixel goes through as it is
    static ImageSurface RecolourEachPixel(ImageSurface surface, System.Func<(double R, double G, double B), (double R, double G, double B)> change)
    {
        surface.Flush();
        var data = new byte[surface.Stride * surface.Height];
        Marshal.Copy(surface.DataPtr, data, 0, data.Length);
        for (int i = 0; i < data.Length; i += 4)
        {
            var (r, g, b) = change((data[i + 2] / 255.0, data[i + 1] / 255.0, data[i] / 255.0));
            (data[i + 2], data[i + 1], data[i]) = (Math.Min(data[i + 3], (byte)(r * 255)), Math.Min(data[i + 3], (byte)(g * 255)), Math.Min(data[i + 3], (byte)(b * 255)));
        }
        Marshal.Copy(data, 0, surface.DataPtr, data.Length);
        surface.MarkDirty();
        return surface;
    }

    // the game hands pngs over with straight alpha, cairo blends premultiplied; a channel above its alpha can only be straight
    static ImageSurface Premultiplied(ImageSurface surface)
    {
        surface.Flush();
        var data = new byte[surface.Stride * surface.Height];
        Marshal.Copy(surface.DataPtr, data, 0, data.Length);
        bool straight = false;
        for (int i = 0; i < data.Length && !straight; i += 4)
            straight = data[i] > data[i + 3] || data[i + 1] > data[i + 3] || data[i + 2] > data[i + 3];
        if (!straight) return surface;
        for (int i = 0; i < data.Length; i += 4)
            for (int c = 0; c < 3; c++) data[i + c] = (byte)(data[i + c] * data[i + 3] / 255);
        Marshal.Copy(data, 0, surface.DataPtr, data.Length);
        surface.MarkDirty();
        return surface;
    }

    public void Dispose()
    {
        foreach (var image in new[] { Book, Ribbon, RunesRibbon, SmallRibbon, Move, Close, Vine, Seal, Imprint, Back, Next }) image.Dispose();
        TitleFont.Dispose();
        BodyFont.Dispose();
    }
}
