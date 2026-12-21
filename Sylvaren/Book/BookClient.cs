using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace Sylvaren.Book;

public sealed class BookClient
{
    const string HotKey = "sylvaren-book";

    readonly ICoreClientAPI capi;
    GuiDialogSpellBook? book;

    public BookClient(ICoreClientAPI capi)
    {
        this.capi = capi;
        capi.Input.RegisterHotKey(HotKey, Lang.Get("sylvaren:hotkey-book"), GlKeys.L, HotkeyType.GUIOrOtherControls);
        capi.Input.SetHotKeyHandler(HotKey, _ => Toggle());
    }

    bool Toggle()
    {
        book ??= new GuiDialogSpellBook(capi);
        return book.IsOpened() ? book.TryClose() : book.TryOpen();
    }
}
