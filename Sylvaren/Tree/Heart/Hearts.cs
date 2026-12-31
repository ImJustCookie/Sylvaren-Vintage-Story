using Vintagestory.API.Common;

namespace Sylvaren.Tree;

public class Hearts : ModSystem
{
    readonly HashSet<BlockEntityHeart> all = [];

    public event System.Action<BlockEntityHeart>? Added, Removed;

    public IReadOnlyCollection<BlockEntityHeart> All => all;

    public void Add(BlockEntityHeart heart)
    {
        if (all.Add(heart)) Added?.Invoke(heart);
    }

    public void Remove(BlockEntityHeart heart)
    {
        if (all.Remove(heart)) Removed?.Invoke(heart);
    }

    public BlockEntityHeart? Of(Bond bond) => all.FirstOrDefault(heart => heart.Foot is { } foot && bond.IsWith(foot));
}
