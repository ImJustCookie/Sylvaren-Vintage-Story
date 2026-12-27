using System;
using System.Linq;
using System.Text;
using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;
using Vintagestory.API.Util;

namespace Sylvaren.Tree;

// takes root in a few days or withers, then becomes a small tree
public class BlockEntityCutting : BlockEntity
{
    const int LookEvery = 5000;
    const float TooCold = 5;

    double planted, nextTry;
    bool isRooted, isSprouting;

    public override void Initialize(ICoreAPI api)
    {
        base.Initialize(api);
        if (api.Side == EnumAppSide.Server) RegisterGameTickListener(_ => Look(), LookEvery);
    }

    public override void OnBlockPlaced(ItemStack? byItemStack = null)
    {
        base.OnBlockPlaced(byItemStack);
        planted = Api.World.Calendar.TotalDays;
        MarkDirty();
    }

    void Look()
    {
        double today = Api.World.Calendar.TotalDays;
        if (isSprouting || today < planted + Cutting.DaysToRoot || !Land.IsLoaded(Api.World.BlockAccessor, Pos, Grove.Reach(0))) return;
        if (!isRooted) TakeRoot();
        else if (today >= Math.Max(nextTry, planted + DaysToSprout) && !IsCold() && !IsSomeoneNear()) Sprout(today);
    }

    void TakeRoot()
    {
        if (SylvarenConfig.CuttingsWitherIn(Api.World) && Api.World.Rand.NextDouble() >= Cutting.Chance(Garden.Around(Api.World, Pos, 0)))
        {
            Api.World.BlockAccessor.BreakBlock(Pos, null, 0);
            return;
        }
        isRooted = true;
        MarkDirty();
    }

    void Sprout(double today)
    {
        isSprouting = true;
        int seed = Api.World.Rand.Next(int.MaxValue);
        // it stays where there is no room, and tries again the next day
        Planting.Plant((ICoreServerAPI)Api, seed, Growth.Heights.First(), Block.Variant["color"], Pos.Copy(), () => (isSprouting, nextTry) = (false, today + 1));
    }

    // as long as the world wants for its saplings
    double DaysToSprout => Growth.AgeOf(Growth.Heights.First()) * Api.World.Calendar.DaysPerMonth * Api.World.Config.GetString("saplingGrowthRate").ToFloat(1);

    bool IsCold() => Api.World.BlockAccessor.GetClimateAt(Pos, EnumGetClimateMode.NowValues)?.Temperature < TooCold;

    bool IsSomeoneNear() => Api.World.AllOnlinePlayers.Any(player => player.Entity?.Pos.DistanceTo(Pos.ToVec3d().Add(0.5, 0, 0.5)) < 1.5);

    public override void GetBlockInfo(IPlayer forPlayer, StringBuilder dsc)
    {
        base.GetBlockInfo(forPlayer, dsc);
        dsc.AppendLine(Lang.Get(isRooted ? "sylvaren:cutting-rooted" : "sylvaren:cutting-new"));
    }

    public override void ToTreeAttributes(ITreeAttribute tree)
    {
        base.ToTreeAttributes(tree);
        tree.SetDouble("planted", planted);
        tree.SetBool("rooted", isRooted);
    }

    public override void FromTreeAttributes(ITreeAttribute tree, IWorldAccessor worldAccessForResolve)
    {
        base.FromTreeAttributes(tree, worldAccessForResolve);
        planted = tree.GetDouble("planted");
        isRooted = tree.GetBool("rooted");
    }
}
