using Cairo;
using Sylvaren.Book;
using Sylvaren.Core.Runes;
using Sylvaren.FloorCircle;
using Vintagestory.API.Client;

namespace Sylvaren.Meditation;

sealed class VisionCards(ICoreClientAPI capi) : IDisposable
{
    public const int Width = 84, Height = 100;
    const int RuneSize = 64;
    readonly Dictionary<string, LoadedTexture> cards = [];
    readonly PixelFont font = BookArt.Font(capi, "font-body");

    public LoadedTexture? Of(string rune) => cards.GetValueOrDefault(rune);

    public void Draw(string rune, Figure figure)
    {
        if (!cards.ContainsKey(rune)) cards[rune] = DrawnLikeInTheBook(rune, figure);
    }

    LoadedTexture DrawnLikeInTheBook(string rune, Figure figure)
    {
        using var surface = new ImageSurface(Format.Argb32, Width, Height);
        using (var ctx = new Context(surface))
        {
            double centre = Width / 2.0;
            RunePainter.DrawFlat(ctx, centre, 4 + RuneSize / 2, RuneSize * 0.4, 2, figure, 3, LetterCircle.Bold, new(1, 1, 1));
            ctx.SetSourceRGBA(1, 1, 1, 0.95);
            font.DrawFromTop(ctx, rune, Math.Round((centre - font.WidthInBookPixels(rune) / 2) / 2) * 2, RuneSize + 10);
        }
        var texture = new LoadedTexture(capi);
        capi.Gui.LoadOrUpdateCairoTexture(surface, false, ref texture);
        return texture;
    }

    public void Dispose()
    {
        font.Dispose();
        foreach (var texture in cards.Values) texture.Dispose();
    }
}
