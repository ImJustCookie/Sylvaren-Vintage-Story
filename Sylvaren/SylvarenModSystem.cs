using Sylvaren.Chalk;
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
        api.RegisterBlockClass("sylvaren.Chalk", typeof(BlockChalk));
        api.RegisterBlockEntityClass("sylvaren.Chalk", typeof(BlockEntityChalk));
        api.RegisterBlockEntityClass("sylvaren.Circle", typeof(BlockEntityCircle));
        api.RegisterCollectibleBehaviorClass("sylvaren.DrawChalk", typeof(DrawChalk));
        api.Network.RegisterChannel(DrawChalk.Channel).RegisterMessageType<ChalkStroke>().RegisterMessageType<RuneEdit>().RegisterMessageType<LineEdit>().RegisterMessageType<SourceEdit>();
    }

    public override void StartServerSide(ICoreServerAPI api)
    {
        api.Event.SaveGameLoaded += () => Script = new WorldScript(api.World.Seed);
        api.Network.GetChannel(DrawChalk.Channel)
            .SetMessageHandler<ChalkStroke>(DrawChalk.Apply)
            .SetMessageHandler<RuneEdit>(EditCircle.Rune)
            .SetMessageHandler<LineEdit>(EditCircle.Line)
            .SetMessageHandler<SourceEdit>(EditCircle.Source);
        ChalkCommands.Register(api);
    }
}
