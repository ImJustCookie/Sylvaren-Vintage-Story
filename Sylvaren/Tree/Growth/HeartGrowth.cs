using Sylvaren.Core.Trees;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace Sylvaren.Tree;

sealed class HeartGrowth(BlockEntityHeart heart)
{
    const int BuildEvery = 50, StepsAtOnce = 100, WaitForSomeone = 2000;

    double monthsOld, lastCountedDay, magicDay;
    bool isLookingForRoom;
    Queue<Step>? toBuild;
    long building;

    IWorldAccessor World => heart.Api.World;

    public int UnfinishedFrom { get; private set; }

    public bool IsMovingHeart { get; private set; }

    public double Magic { get; private set; }

    public Supply Supply
    {
        get => new(Magic, magicDay, Reserve.PerDay(heart.LitShare, heart.Height), Reserve.Most(heart.Height) - heart.Held);
        set => (Magic, magicDay) = (value.Left, value.Day);
    }

    public void Plant(Shape shape)
    {
        BeWhole(World.Calendar.TotalDays);
        Magic *= Reserve.ShareWhenPlanted;
        UnfinishedFrom = heart.Height;
        heart.MarkDirty();
        Build(shape.Rest);
    }

    public void BeWhole(double today) => (monthsOld, lastCountedDay, magicDay, Magic) = (Growth.MonthsAt(heart.Height), today, today, Reserve.Most(heart.Height));

    public void GoOnFrom(HeartGrowth before, int height, Shape shape)
    {
        (monthsOld, lastCountedDay, magicDay, Magic, UnfinishedFrom) = (before.monthsOld, before.lastCountedDay, before.magicDay, before.Magic, height);
        heart.MarkDirty();
        Build(shape.Rest);
    }

    public void Tend()
    {
        if (heart.Foot is not { } foot || !IsLandLoaded()) return;
        Garden.Watch(World, foot, heart.Height);
        if (isLookingForRoom || toBuild != null) return;
        double days = World.Calendar.TotalDays - lastCountedDay;
        if (UnfinishedFrom > 0) FindShape(heart.Height, UnfinishedFrom == heart.Height ? 0 : UnfinishedFrom, heart.Place, shape => Build(shape.Rest));
        else if (days is < 0 or >= 1) LiveThrough(days);
    }

    void LiveThrough(double days)
    {
        lastCountedDay += days;
        SaveQuietly();
        days = Math.Max(0, days);
        FindShape(heart.Height, 0, heart.Place, shape =>
        {
            var garden = heart.CountGarden();
            heart.ReadRunes();
            Supply = Supply.On(World.Calendar.TotalDays);
            int healable = Reserve.HealableIn(days, shape.BlocksOnceWhole);
            bool isWounded = shape.Rest.Count > healable;
            if (!isWounded) GetOlder(days / World.Calendar.DaysPerMonth * SylvarenConfig.TreeGrowthSpeedIn(World), garden);
            if (!isLookingForRoom) Heal(shape, healable);
            heart.MarkDirty();
        });
    }

    void Heal(Shape shape, int most)
    {
        (int healed, Magic) = Reserve.Heal(Magic, Math.Min(most, shape.Rest.Count), heart.Height, shape.BlocksOnceWhole);
        if (healed > 0) Build(shape.Rest.Take(healed));
    }

    void GetOlder(double months, Grove garden)
    {
        monthsOld = Growth.AgeAfter(monthsOld, months, garden.AgeingPace, heart.Height);
        SaveQuietly();
        if (Growth.HeightAt(monthsOld, garden.Richness, heart.Height) > heart.Height && Growth.NextStage(heart.Height) is { } next) FindShape(next.Height, heart.Height, null, shape => GrowTo(next.Height, shape));
    }

    void GrowTo(int height, Shape shape)
    {
        if (shape.IsTight || !Planting.IsStillFree(World, heart.Foot!, shape)) return;
        if (Planting.IsSomeoneIn(World, heart.Foot!, shape))
        {
            isLookingForRoom = true;
            heart.RegisterDelayedCallback(_ =>
            {
                isLookingForRoom = false;
                GrowTo(height, shape);
            }, WaitForSomeone);
            return;
        }
        IsMovingHeart = true;
        World.BlockAccessor.SetBlock(0, heart.Pos);
        Planting.SetTrunk(World, heart.Foot!, shape).GoOnFrom(heart, height, shape);
    }

    void FindShape(int height, int from, HeartPlace? place, Action<Shape> then)
    {
        isLookingForRoom = true;
        Shape.Find(heart.Api, new AethornBlocks(World, heart.Block.Variant["color"]), heart.Foot!, heart.Seed, height, from, place, (heart.Side.Normali.X, 0, heart.Side.Normali.Z), shape =>
        {
            isLookingForRoom = false;
            bool isStillThere = World.BlockAccessor.GetBlockEntity(heart.Pos) == heart;
            if (isStillThere) then(shape);
        });
    }

    void Build(IEnumerable<Step> steps)
    {
        toBuild = new(steps);
        building = heart.RegisterGameTickListener(_ =>
        {
            for (int n = 0; n < StepsAtOnce && toBuild.TryDequeue(out var step); n++) Planting.PlaceInBulk(World, heart.Foot!, step);
            World.BulkBlockAccessor.Commit();
            if (toBuild.Count > 0) return;
            heart.UnregisterGameTickListener(building);
            toBuild = null;
            if (IsLandLoaded()) UnfinishedFrom = 0;
            SaveQuietly();
        }, BuildEvery);
    }

    bool IsLandLoaded() => Land.IsLoaded(World.BlockAccessor, heart.Foot!, Grove.Reach(heart.Height));

    void SaveQuietly() => World.BlockAccessor.GetChunkAtBlockPos(heart.Pos)?.MarkModified();

    public void Save(ITreeAttribute tree)
    {
        tree.SetInt("from", UnfinishedFrom);
        tree.SetDouble("age", monthsOld);
        tree.SetDouble("counted", lastCountedDay);
        tree.SetDouble("magic", Magic);
        tree.SetDouble("magicday", magicDay);
    }

    public void Load(ITreeAttribute tree, IWorldAccessor world)
    {
        UnfinishedFrom = tree.GetInt("from");
        monthsOld = tree.GetDouble("age", Growth.MonthsAt(heart.Height));
        lastCountedDay = tree.GetDouble("counted", world.Calendar?.TotalDays ?? 0);
        Magic = tree.GetDouble("magic", Reserve.Most(heart.Height));
        magicDay = tree.GetDouble("magicday", lastCountedDay);
    }
}
