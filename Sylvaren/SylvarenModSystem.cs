using Sylvaren.Core.Runes;
using Vintagestory.API.Common;
using Vintagestory.API.Server;

namespace Sylvaren;

public class SylvarenModSystem : ModSystem
{
    public WorldScript? Script { get; private set; }

    public override void StartServerSide(ICoreServerAPI api)
    {
        api.Event.SaveGameLoaded += () => Script = new WorldScript(api.World.Seed);
    }
}
