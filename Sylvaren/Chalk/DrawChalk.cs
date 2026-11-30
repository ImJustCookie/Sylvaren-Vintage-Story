using System;
using System.Collections.Generic;
using Sylvaren.Core.Chalk;
using Sylvaren.FloorCircle;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Chalk;

public class DrawChalk(CollectibleObject collectible) : CollectibleBehavior(collectible)
{
    public const string Channel = "sylvaren";
    const double Reach = 7;
    const int SendEveryMs = 50;
    const int MaxPoints = 128;
    const string DrawingKey = "sylvaren:drawing";
    const string ToolModeKey = "toolMode";

    SkillItem[]? modes;

    // the local player's stroke, client only: drawn straight away, sent in batches
    static ChalkStroke? stroke;
    static bool moved;
    static long sentAt;

    public override void OnHeldInteractStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, bool firstEvent,
        ref EnumHandHandling handHandling, ref EnumHandling handling) => Begin(byEntity, blockSel, false, ref handHandling, ref handling);

    public override bool OnHeldInteractStep(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, ref EnumHandling handling) =>
        Step(byEntity, blockSel, false, ref handling);

    public override void OnHeldInteractStop(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, ref EnumHandling handling) =>
        End(byEntity, ref handling);

    public override bool OnHeldInteractCancel(float secondsUsed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel,
        EnumItemUseCancelReason cancelReason, ref EnumHandling handling)
    {
        End(byEntity, ref handling);
        return true;
    }

    public override void OnHeldAttackStart(ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel,
        ref EnumHandHandling handHandling, ref EnumHandling handling) => Begin(byEntity, blockSel, true, ref handHandling, ref handling);

    public override bool OnHeldAttackStep(float secondsPassed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSelection, EntitySelection entitySel, ref EnumHandling handling) =>
        Step(byEntity, blockSelection, true, ref handling);

    public override void OnHeldAttackStop(float secondsPassed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSel, EntitySelection entitySel, ref EnumHandling handling) =>
        End(byEntity, ref handling);

    public override bool OnHeldAttackCancel(float secondsPassed, ItemSlot slot, EntityAgent byEntity, BlockSelection blockSelection, EntitySelection entitySel,
        EnumItemUseCancelReason cancelReason, ref EnumHandling handling)
    {
        End(byEntity, ref handling);
        return true;
    }

    // each side keeps its own flag on the entity, so a hold we didn't start is left to the game
    static bool Drawing(EntityAgent byEntity) => byEntity.Attributes.GetBool(DrawingKey);

    void Begin(EntityAgent byEntity, BlockSelection? blockSel, bool rubOut, ref EnumHandHandling handHandling, ref EnumHandling handling)
    {
        bool onSurface = At(byEntity.World, blockSel) is not null;
        byEntity.Attributes.SetBool(DrawingKey, onSurface);
        if (!onSurface) return;
        handHandling = EnumHandHandling.PreventDefaultAction;
        handling = EnumHandling.PreventSubsequent;
        if (byEntity.World.Api is ICoreClientAPI) stroke = null;
        Continue(byEntity, blockSel, rubOut);
    }

    static bool Step(EntityAgent byEntity, BlockSelection? blockSel, bool rubOut, ref EnumHandling handling)
    {
        if (!Drawing(byEntity)) return false;
        handling = EnumHandling.PreventSubsequent;
        return Continue(byEntity, blockSel, rubOut);
    }

    // the last packet says the stroke is over, so the server can look for a circle
    static void End(EntityAgent byEntity, ref EnumHandling handling)
    {
        if (!Drawing(byEntity)) return;
        handling = EnumHandling.PreventSubsequent;
        byEntity.Attributes.SetBool(DrawingKey, false);
        if (byEntity.World.Api is not ICoreClientAPI capi || stroke == null) return;
        stroke.Done = true;
        moved = true;
        Send(capi);
        stroke = null;
    }

    static bool Continue(EntityAgent byEntity, BlockSelection? blockSel, bool rubOut)
    {
        if (byEntity.World.Api is not ICoreClientAPI capi) return true;
        var point = At(byEntity.World, blockSel);
        if (stroke != null && (point is not { } p || p.Face != stroke.Face || p.Depth != stroke.Depth))
        {
            Send(capi);
            stroke = null;
        }
        if (point is not { } at) return true;

        if (stroke == null) stroke = new ChalkStroke { Face = at.Face, Depth = at.Depth, RubOut = rubOut, Points = [at.U, at.V] };
        else if (stroke.Points[^2] != at.U || stroke.Points[^1] != at.V)
        {
            stroke.Points.Add(at.U);
            stroke.Points.Add(at.V);
        }
        else return true;

        moved = true;
        int reach = rubOut ? Eraser(capi.World.Player.InventoryManager.ActiveHotbarSlot) : 0;
        foreach (var (pos, fromU, fromV, toU, toV) in Segments(stroke, stroke.Points.Count - 2, reach))
            if (capi.World.BlockAccessor.GetBlockEntity<BlockEntityChalk>(pos) is { } chalk && chalk.Mark(Facing(stroke), fromU, fromV, toU, toV, rubOut, reach) > 0)
                capi.World.BlockAccessor.MarkBlockDirty(pos);
        if (capi.ElapsedMilliseconds - sentAt >= SendEveryMs || stroke.Points.Count >= MaxPoints) Send(capi);
        return true;
    }

    // the next packet starts where this one ended, so the line has no gaps
    static void Send(ICoreClientAPI capi)
    {
        if (stroke == null || !moved) return;
        capi.Network.GetChannel(Channel).SendPacket(stroke);
        sentAt = capi.ElapsedMilliseconds;
        moved = false;
        stroke = new ChalkStroke { Face = stroke.Face, Depth = stroke.Depth, RubOut = stroke.RubOut, Points = [stroke.Points[^2], stroke.Points[^1]] };
    }

    // the server's copy can be a little behind, so put back what hasn't been sent yet
    public static void Replay(BlockEntityChalk chalk)
    {
        if (stroke == null || chalk.Api is not ICoreClientAPI capi) return;
        int reach = stroke.RubOut ? Eraser(capi.World.Player.InventoryManager.ActiveHotbarSlot) : 0;
        foreach (var (pos, fromU, fromV, toU, toV) in Segments(stroke, 0, reach))
            if (pos == chalk.Pos) chalk.Mark(Facing(stroke), fromU, fromV, toU, toV, stroke.RubOut, reach);
    }

    // fine, broad, huge: how many voxels the eraser reaches past the line
    static int Eraser(ItemSlot? slot) => slot?.Itemstack?.Attributes.GetInt(ToolModeKey) switch
    {
        1 => 1,
        2 => 3,
        _ => 0,
    };

    public override void OnLoaded(ICoreAPI api)
    {
        base.OnLoaded(api);
        if (api is ICoreClientAPI capi) modes = [Mode(capi, "fine"), Mode(capi, "broad"), Mode(capi, "huge")];
    }

    // the game keeps loaded textures in its own cache, so nothing to dispose here
    static SkillItem Mode(ICoreClientAPI capi, string code)
    {
        var icon = new LoadedTexture(capi);
        capi.Render.GetOrLoadTexture(new AssetLocation("sylvaren", "textures/icons/chalk-" + code + ".png"), ref icon);
        return new SkillItem { Code = new AssetLocation("sylvaren", code), Name = Lang.Get("sylvaren:chalkmode-" + code) }.WithIcon(capi, icon);
    }

    public override SkillItem[] GetToolModes(ItemSlot slot, IClientPlayer forPlayer, BlockSelection blockSel) => modes ?? [];

    public override int GetToolMode(ItemSlot slot, IPlayer byPlayer, BlockSelection blockSelection) => slot.Itemstack?.Attributes.GetInt(ToolModeKey) ?? 0;

    public override void SetToolMode(ItemSlot slot, IPlayer byPlayer, BlockSelection blockSelection, int toolMode) =>
        slot.Itemstack?.Attributes.SetInt(ToolModeKey, toolMode);

    // the face is the side of the space where the drawn-on block is, so the floor is DOWN
    static (int Face, int Depth, int U, int V)? At(IWorldAccessor world, BlockSelection? blockSel)
    {
        if (blockSel == null || !world.BlockAccessor.GetBlock(blockSel.Position).SideSolid[blockSel.Face.Index]) return null;
        var cell = blockSel.Position.AddCopy(blockSel.Face);
        if (world.BlockAccessor.GetBlock(cell).Replaceable < 6000) return null;
        var face = blockSel.Face.Opposite;
        var (u, v) = InPlane(face, blockSel.Position.ToVec3d().Add(blockSel.HitPosition));
        return (face.Index, Depth(face, cell), u, v);
    }

    public static void Apply(IServerPlayer player, ChalkStroke received)
    {
        var slot = player.InventoryManager.ActiveHotbarSlot;
        if (received.Face is < 0 or > 5 || received.Points is not { Count: >= 2 and <= MaxPoints } || received.Points.Count % 2 != 0) return;
        if (slot?.Itemstack?.Collectible.Code.Path != "chalkstick") return;
        var face = Facing(received);
        var world = player.Entity.World;

        int changed = 0, reach = received.RubOut ? Eraser(slot) : 0;
        var touched = new HashSet<BlockEntityChalk>();
        foreach (var (pos, fromU, fromV, toU, toV) in Segments(received, 0, reach))
        {
            if (player.Entity.Pos.DistanceTo(pos.ToVec3d().Add(0.5, 0.5, 0.5)) > Reach) continue;
            if (!received.RubOut && new Scribble().Draw(fromU, fromV, toU, toV) == 0) continue;
            if (ChalkAt(world, pos, face, received.RubOut) is not { } chalk) continue;
            int marked = chalk.Mark(face, fromU, fromV, toU, toV, received.RubOut, reach);
            if (marked > 0) touched.Add(chalk);
            changed += marked;
        }
        foreach (var chalk in touched)
            if (!chalk.IsEmpty) chalk.MarkDirty(true);
        if (!received.RubOut && changed > 0 && player.WorldData.CurrentGameMode != EnumGameMode.Creative)
            slot.Itemstack.Collectible.DamageItem(world, player.Entity, slot, changed);

        if (!received.Done || received.RubOut || face != BlockFacing.DOWN || slot.Itemstack == null) return;
        var end = Cell(face, received.Depth, received.Points[^2] >> 4, received.Points[^1] >> 4);
        if (player.Entity.Pos.DistanceTo(end.ToVec3d().Add(0.5, 0.5, 0.5)) <= Reach)
            ChalkCircle.TryAt(player, slot, received.Depth, (received.Points[^2], received.Points[^1]));
    }

    // each piece of the line, for every block it or the eraser around it can touch, in that block's own voxels
    static IEnumerable<(BlockPos Pos, int FromU, int FromV, int ToU, int ToV)> Segments(ChalkStroke line, int start, int reach)
    {
        var points = line.Points;
        var face = Facing(line);
        for (int i = start; i < points.Count; i += 2)
        {
            int fromU = points[Math.Max(i - 2, 0)], fromV = points[Math.Max(i - 1, 1)], toU = points[i], toV = points[i + 1];
            if (Math.Abs(toU - fromU) > Scribble.Size || Math.Abs(toV - fromV) > Scribble.Size) yield break;
            for (int cu = (Math.Min(fromU, toU) - reach) >> 4; cu <= (Math.Max(fromU, toU) + reach) >> 4; cu++)
                for (int cv = (Math.Min(fromV, toV) - reach) >> 4; cv <= (Math.Max(fromV, toV) + reach) >> 4; cv++)
                    yield return (Cell(face, line.Depth, cu, cv), fromU - cu * 16, fromV - cv * 16, toU - cu * 16, toV - cv * 16);
        }
    }

    static BlockFacing Facing(ChalkStroke line) => BlockFacing.ALLFACES[line.Face];

    static BlockEntityChalk? ChalkAt(IWorldAccessor world, BlockPos pos, BlockFacing face, bool rubOut)
    {
        if (!world.BlockAccessor.GetBlock(pos.AddCopy(face)).SideSolid[face.Opposite.Index]) return null;
        if (world.BlockAccessor.GetBlockEntity<BlockEntityChalk>(pos) is { } chalk) return chalk;
        if (rubOut || world.BlockAccessor.GetBlock(pos).Replaceable < 6000 || world.GetBlock(new AssetLocation("sylvaren", "chalk")) is not { } block) return null;
        world.BlockAccessor.SetBlock(block.Id, pos);
        return world.BlockAccessor.GetBlockEntity<BlockEntityChalk>(pos);
    }

    // u, v as in ChalkShape: x/z on floors and ceilings, x/y on north and south walls, z/y on east and west
    static (int U, int V) InPlane(BlockFacing face, Vec3d at) => face.Axis switch
    {
        EnumAxis.Y => (Voxel(at.X), Voxel(at.Z)),
        EnumAxis.Z => (Voxel(at.X), Voxel(at.Y)),
        _ => (Voxel(at.Z), Voxel(at.Y)),
    };

    static int Voxel(double coordinate) => (int)Math.Floor(coordinate * 16);

    static int Depth(BlockFacing face, BlockPos cell) => face.Axis switch
    {
        EnumAxis.Y => cell.Y,
        EnumAxis.Z => cell.Z,
        _ => cell.X,
    };

    static BlockPos Cell(BlockFacing face, int depth, int cu, int cv) => face.Axis switch
    {
        EnumAxis.Y => new BlockPos(cu, depth, cv),
        EnumAxis.Z => new BlockPos(cu, cv, depth),
        _ => new BlockPos(depth, cv, cu),
    };
}
