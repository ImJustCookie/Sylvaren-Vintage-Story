using Sylvaren.Core.Runes;
using Sylvaren.FloorCircle;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace Sylvaren;

public class SylvarenModSystem : ModSystem
{
    public WorldScript? Script { get; private set; }

    public override void Start(ICoreAPI api)
    {
        api.RegisterBlockEntityClass("sylvaren.Circle", typeof(BlockEntityCircle));
        api.RegisterCollectibleBehaviorClass("sylvaren.DrawCircle", typeof(DrawCircle));
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        api.Event.SaveGameLoaded += () => Script = new WorldScript(api.World.Seed);
    }
}
