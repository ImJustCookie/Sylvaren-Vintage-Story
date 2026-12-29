using System;
using System.Collections.Generic;
using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace Sylvaren.Chalk;

public static class ChalkCommands
{
    public const int DefaultRadius = 16, MaxRadius = 64;

    public static TextCommandResult Clear(ICoreServerAPI api, TextCommandCallingArgs args)
    {
        if (args.Caller.Pos is not { } at) return TextCommandResult.Error(Lang.GetL(args.LanguageCode, "sylvaren:command-nowhere"));
        int radius = (int)args[0];
        var found = ChalkAround(api, at.AsBlockPos, radius);
        foreach (var pos in found) api.World.BlockAccessor.SetBlock(0, pos);
        return TextCommandResult.Success(Lang.GetL(args.LanguageCode, "sylvaren:command-clearedchalk", found.Count, radius));
    }

    static List<BlockPos> ChalkAround(ICoreServerAPI api, BlockPos centre, int radius)
    {
        var found = new List<BlockPos>();
        int size = GlobalConstants.ChunkSize;
        for (int cx = (centre.X - radius) / size; cx <= (centre.X + radius) / size; cx++)
            for (int cy = (centre.Y - radius) / size; cy <= (centre.Y + radius) / size; cy++)
                for (int cz = (centre.Z - radius) / size; cz <= (centre.Z + radius) / size; cz++)
                    if (api.WorldManager.GetChunk(cx, cy, cz) is { } chunk)
                        found.AddRange(chunk.BlockEntities.Values.OfType<BlockEntityChalk>().Select(chalk => chalk.Pos)
                            .Where(pos => pos.HorDistanceSqTo(centre.X, centre.Z) <= radius * radius && Math.Abs(pos.Y - centre.Y) <= radius));
        return found;
    }
}
