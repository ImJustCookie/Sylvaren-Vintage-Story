using Sylvaren.Tree;
using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace Sylvaren.Book;

public sealed class BookClient
{
    const string HotKey = "sylvaren-book";

    readonly ICoreClientAPI capi;
    GuiDialogSpellBook? book;
    string? colour;

    public BookClient(ICoreClientAPI capi)
    {
        this.capi = capi;
        capi.Input.RegisterHotKey(HotKey, Lang.Get("sylvaren:hotkey-book"), GlKeys.L, HotkeyType.GUIOrOtherControls);
        capi.Input.SetHotKeyHandler(HotKey, _ => Toggle());
    }

    // it goes with the tree
    public void Close() => book?.TryClose();

    bool Toggle()
    {
        if (book?.IsOpened() == true) return book.TryClose();
        if (Bonds.BondOf(capi.World.Player.Entity) is not var (color, _))
        {
            capi.TriggerIngameError(this, "book", Lang.Get("sylvaren:book-nobond"));
            return true;
        }
        if (color != colour)
        {
            book?.Dispose();
            book = new GuiDialogSpellBook(capi, BlockHeart.TintOf(capi.World, color));
            colour = color;
        }
        return book!.TryOpen();
    }
}
