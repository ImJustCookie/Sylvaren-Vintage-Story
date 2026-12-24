using System;
using System.Linq;
using Cairo;
using Sylvaren.Chalk;
using Sylvaren.Core.Circles;
using Sylvaren.Core.Runes;
using Sylvaren.Core.Spells;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Util;

namespace Sylvaren.FloorCircle;

public class GuiDialogCircle : GuiDialogBlockEntity
{
    const double Pane = 300, Gap = 15;

    int selected = Layout.Heart;
    bool picking;
    ElementBounds circleBounds = ElementBounds.Empty, runeBounds = ElementBounds.Empty;
    Drag? drag;
    int? linkingFrom, movingFrom, pressedDot;
    int linkingMark;
    bool removing;
    (double X, double Y) cursor, mouse;

    public GuiDialogCircle(ICoreClientAPI capi, BlockPos pos) : base(Lang.Get("sylvaren:circle-dialog-title"), pos, capi)
    {
        if (!IsDuplicate) Compose();
    }

    Circle Circle => capi.World.BlockAccessor.GetBlockEntity<BlockEntityCircle>(BlockEntityPosition)?.Circle ?? new Circle();

    bool Picking => Circle.Spell == null && Circle.IsBlank;

    void Compose()
    {
        picking = Picking;
        SingleComposer?.Dispose();
        var dialog = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle);
        var background = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
        background.BothSizing = ElementSizing.FitToChildren;
        circleBounds = ElementBounds.Fixed(0, GuiStyle.TitleBarHeight, Pane, Pane);
        runeBounds = circleBounds.RightCopy(Gap);
        background.WithChildren(circleBounds, runeBounds);

        var composer = capi.Gui.CreateCompo("sylvaren-circle", dialog)
            .AddShadedDialogBG(background)
            .AddDialogTitleBar(DialogTitle, () => TryClose())
            .BeginChildElements(background)
                .AddInset(circleBounds)
                .AddDynamicCustomDraw(circleBounds, DrawCircle, "circle");
        if (picking) AddSpellGrid(composer);
        else composer.AddInset(runeBounds).AddDynamicCustomDraw(runeBounds, DrawRune, "rune");
        SingleComposer = composer.EndChildElements().Compose();
    }

    void AddSpellGrid(GuiComposer composer)
    {
        double slot = GuiElementPassiveItemSlot.unscaledSlotSize + GuiElementItemSlotGridBase.unscaledSlotPadding;
        var codes = Spell.All.Select(s => s.Code).ToList();
        var spells = codes.Select(code => new SkillItem { Code = new AssetLocation("sylvaren", code), Name = Lang.Get("sylvaren:spell-" + code) }.WithIcon(capi, SpellIcon)).ToList();
        var grid = ElementBounds.Fixed(runeBounds.fixedX, runeBounds.fixedY, Columns * slot, Math.Ceiling(spells.Count / (double)Columns) * slot);
        var name = ElementBounds.Fixed(runeBounds.fixedX, grid.fixedY + grid.fixedHeight + Gap, Pane, 30);
        composer
            .AddSkillItemGrid(spells, Columns, (int)Math.Ceiling(spells.Count / (double)Columns), index => Send(SpellChoice.Packet, new SpellChoice { Code = codes[index] }), grid, "spells")
            .AddDynamicText("", CairoFont.WhiteSmallishText(), name, "spellname");
        composer.GetSkillItemGrid("spells").OnSlotOver = index => composer.GetDynamicText("spellname").SetNewText(index >= 0 && index < spells.Count ? spells[index].Name : "");
    }

    const int Columns = 4;

    static void SpellIcon(Context ctx, int x, int y, float w, float h, double[] rgba)
    {
        ctx.SetSourceRGB(0, 1, 1);
        ctx.Arc(x + w / 2, y + h / 2, Math.Min(w, h) * 0.35, 0, Math.PI * 2);
        ctx.Fill();
    }

    public void Refresh()
    {
        if (Circle.Casts > 0) { TryClose(); return; }
        if (picking != Picking) { Compose(); return; }
        SingleComposer?.GetCustomDraw("circle")?.Redraw();
        SingleComposer?.GetCustomDraw("rune")?.Redraw();
    }

    static (double X, double Y) Local(ElementBounds bounds, double x, double y) => (x - bounds.absX, y - bounds.absY);

    int? PlaceUnder((double X, double Y) at)
    {
        double grid = Layout.Size / circleBounds.InnerWidth;
        return Layout.PlaceAt(at.X * grid, at.Y * grid);
    }

    (int Place, int Mark)? MarkUnder((double X, double Y) at)
    {
        double grid = Layout.Size / circleBounds.InnerWidth;
        var circle = Circle;
        (int, int)? best = null;
        double nearest = 1.5;
        for (int place = 0; place < Layout.Places; place++)
            for (int dot = 0; dot < Figure.RingDots; dot++)
            {
                if (!Bridges.IsExit(circle.FigureAt(place), dot)) continue;
                double d = Geometry.Distance((at.X * grid, at.Y * grid), Layout.DotCentre(place, dot, circle.SizeAt(place)));
                if (d < nearest) (best, nearest) = ((place, dot), d);
            }
        return best;
    }

    int? DotUnder((double X, double Y) at)
    {
        double c = runeBounds.InnerWidth / 2, r = runeBounds.InnerWidth * CirclePainter.PanelRuneRadius;
        return Layout.DotOnRune((at.X - c) / r, (at.Y - c) / r);
    }

    public override void OnMouseDown(MouseEvent args)
    {
        if (args.Button is not (EnumMouseButton.Left or EnumMouseButton.Right)) { base.OnMouseDown(args); return; }
        removing = args.Button == EnumMouseButton.Right;
        if (circleBounds.PointInside(args.X, args.Y))
        {
            cursor = Local(circleBounds, args.X, args.Y);
            if (CirclePainter.IsOnBorder(cursor.X, cursor.Y, circleBounds.InnerWidth)) Send(TriggerEdit.Packet, new TriggerEdit { Backwards = removing });
            else if (picking) { args.Handled = true; return; }
            else if (!removing && MarkUnder(cursor) is var (place, mark)) (linkingFrom, linkingMark) = (place, mark);
            else if (removing) linkingFrom = PlaceUnder(cursor);
            else if (PlaceUnder(cursor) is int picked)
            {
                selected = picked;
                if (!Circle.FigureAt(picked).IsEmpty && !Circle.IsAnchored(picked)) movingFrom = picked;
            }
        }
        else if (!picking && runeBounds.PointInside(args.X, args.Y))
        {
            cursor = Local(runeBounds, args.X, args.Y);
            if (CirclePainter.IsOnCross(cursor.X, cursor.Y, runeBounds.InnerWidth))
            {
                if (removing) { }
                else if (!Circle.FigureAt(selected).IsEmpty && !Circle.IsAnchored(selected)) SendRune(selected, default, 0, 1);
                else if (Circle.IsFresh) Send(SpellChoice.Packet, new SpellChoice());
                args.Handled = true;
                return;
            }
            if (Circle.IsAnchored(selected))
            {
                args.Handled = true;
                return;
            }
            drag = new Drag();
            pressedDot = DotUnder(cursor);
            if (pressedDot is int dot) drag.Over(dot);
        }
        else { base.OnMouseDown(args); return; }
        Refresh();
        args.Handled = true;
    }

    public override void OnMouseMove(MouseEvent args)
    {
        mouse = (args.X, args.Y);
        if (linkingFrom != null || movingFrom != null) cursor = Local(circleBounds, args.X, args.Y);
        else if (drag != null)
        {
            cursor = Local(runeBounds, args.X, args.Y);
            if (DotUnder(cursor) is int dot) drag.Over(dot);
        }
        else { base.OnMouseMove(args); return; }
        Refresh();
        args.Handled = true;
    }

    public override void OnMouseUp(MouseEvent args)
    {
        if (linkingFrom is int from)
        {
            linkingFrom = null;
            var to = PlaceUnder(Local(circleBounds, args.X, args.Y));
            if (to == from && !removing) selected = from;
            else if (to is int place && (removing ? Circle.HasLine(from, place) : Bridges.MarkTowards(from, place) == linkingMark && (Circle.HasLine(from, place) || Bridges.CanDraw(Circle, from, place))))
                Send(LineEdit.Packet, new LineEdit { A = from, B = place, Remove = removing });
        }
        else if (movingFrom is int origin)
        {
            movingFrom = null;
            if (PlaceUnder(Local(circleBounds, args.X, args.Y)) is int target && Circle.CanMove(origin, target))
            {
                selected = target;
                Send(RuneMove.Packet, new RuneMove { From = origin, To = target });
            }
        }
        else if (drag != null)
        {
            var figure = Circle.WrittenAt(selected);
            int traced = 0;
            if (drag.Dots.Count >= 2)
                foreach (var (a, b) in drag.Strokes())
                {
                    figure = removing ? figure.Without(a, b) : figure.With(a, b);
                    if (!removing) traced |= 1 << Figure.StrokeIndex(a, b)!.Value;
                }
            else if (pressedDot is int dot) figure = removing ? figure.WithMark(dot, Mark.None) : figure.WithNextMark(dot);
            drag = null;
            pressedDot = null;
            SendRune(selected, figure, Circle.TurnAt(selected), Circle.SizeAt(selected), traced);
        }
        else { base.OnMouseUp(args); return; }
        Refresh();
        args.Handled = true;
    }

    public override void OnMouseWheel(MouseWheelEventArgs args)
    {
        int? place = picking ? null
            : circleBounds.PointInside(mouse.X, mouse.Y) ? PlaceUnder(Local(circleBounds, mouse.X, mouse.Y))
            : runeBounds.PointInside(mouse.X, mouse.Y) ? selected : null;
        if (place is not int at || Circle.FigureAt(at).IsEmpty) { base.OnMouseWheel(args); return; }
        int step = Math.Sign(args.delta), turn = Circle.TurnAt(at), size = Circle.SizeAt(at);
        if (capi.Input.KeyboardKeyStateRaw[(int)GlKeys.ShiftLeft]) size = Math.Clamp(size + step, 1, Layout.MaxSize);
        else if (!Circle.IsAnchored(at)) turn = (turn + step + Figure.RingDots) % Figure.RingDots;
        SendRune(at, Circle.WrittenAt(at), turn, size);
        args.SetHandled(true);
    }

    void SendRune(int place, Figure written, int turn, int size, int traced = 0)
    {
        var ink = ChalkStick.Ink(capi.World.Player.InventoryManager.ActiveHotbarSlot);
        int again = traced & Circle.WrittenAt(place).Strokes;
        bool recolours = Enumerable.Range(0, Figure.StrokeCount).Any(s => (again & (1 << s)) != 0 && Circle.StrokeInk(place, s) != ink);
        if (recolours || written != Circle.WrittenAt(place) || turn != Circle.TurnAt(place) || size != Circle.SizeAt(place))
            Send(RuneEdit.Packet, new RuneEdit { Place = place, Strokes = written.Strokes, Marks = written.Marks, Turn = turn, Size = size, Traced = (ushort)traced });
    }

    void Send(int packet, object edit)
    {
        var ink = ChalkStick.Ink(capi.World.Player.InventoryManager.ActiveHotbarSlot);
        if (ink == null)
        {
            capi.TriggerIngameError(this, "nochalk", Lang.Get("sylvaren:circle-nochalk"));
            return;
        }
        if (!ink.Value.Magic)
        {
            capi.TriggerIngameError(this, "plainchalk", Lang.Get("sylvaren:circle-plainchalk"));
            return;
        }
        capi.Network.SendBlockEntityPacket(BlockEntityPosition, packet, SerializerUtil.Serialize(edit));
    }

    void DrawCircle(Context ctx, ImageSurface surface, ElementBounds bounds) =>
        CirclePainter.DrawCircle(ctx, bounds.InnerWidth, Circle, new CircleView(picking ? null : selected, linkingFrom, linkingMark, removing, cursor, Guides: true,
            MovingFrom: PlaceUnder(cursor) == movingFrom ? null : movingFrom));

    void DrawRune(Context ctx, ImageSurface surface, ElementBounds bounds) =>
        CirclePainter.DrawRune(ctx, bounds.InnerWidth, Circle.WrittenAt(selected), selected, drag, removing, cursor, cross: (!Circle.FigureAt(selected).IsEmpty && !Circle.IsAnchored(selected)) || Circle.IsFresh, locked: Circle.IsAnchored(selected),
            inks: new RuneInks((a, b) => Circle.StrokeInk(selected, a, b), dot => Circle.MarkInk(selected, dot), Circle.RuneInk(selected)));
}
