using System.Collections.Generic;
using System.Linq;
using Cairo;
using Sylvaren.Core.Runes;
using Sylvaren.FloorCircle;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace Sylvaren.Ritual;

public class GuiDialogRuneAtlas : GuiDialog
{
    const int Columns = 4;
    const double Cell = 110, Label = 22;

    public override string? ToggleKeyCombinationCode => null;

    public GuiDialogRuneAtlas(ICoreClientAPI capi, RuneAtlas atlas) : base(capi)
    {
        var entries = atlas.Entries().ToList();
        int rows = (entries.Count + Columns - 1) / Columns;
        var background = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
        background.BothSizing = ElementSizing.FitToChildren;
        var grid = ElementBounds.Fixed(0, GuiStyle.TitleBarHeight, Columns * Cell, rows * (Cell + Label));
        background.WithChildren(grid);
        var composer = capi.Gui.CreateCompo("sylvaren-runeatlas", ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle))
            .AddShadedDialogBG(background)
            .AddDialogTitleBar(Lang.Get("sylvaren:atlas-title"), () => TryClose())
            .BeginChildElements(background)
                .AddDynamicCustomDraw(grid, (ctx, _, bounds) => Draw(ctx, bounds, entries));
        for (int i = 0; i < entries.Count; i++)
            composer.AddStaticText(entries[i].Code, CairoFont.WhiteSmallText().WithOrientation(EnumTextOrientation.Center),
                ElementBounds.Fixed(i % Columns * Cell, GuiStyle.TitleBarHeight + i / Columns * (Cell + Label) + Cell, Cell, Label));
        SingleComposer = composer.EndChildElements().Compose();
    }

    static void Draw(Context ctx, ElementBounds bounds, List<(string Code, Figure Figure)> entries)
    {
        double scale = bounds.InnerWidth / (Columns * Cell), cell = Cell * scale, r = cell * 0.32;
        for (int i = 0; i < entries.Count; i++)
        {
            double x = (i % Columns + 0.5) * cell, y = i / Columns * (Cell + Label) * scale + cell / 2;
            RunePainter.DrawRune(ctx, x, y, r, 0, entries[i].Figure, r * 0.07 * Ink.Weight, RunePainter.PlaceSeed(i), LetterCircle.Guides);
        }
    }
}
