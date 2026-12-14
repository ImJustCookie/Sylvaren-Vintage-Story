using Vintagestory.API.Client;
using Vintagestory.API.Config;

namespace Sylvaren.Book;

public sealed class BookClient
{
    const string HotKey = "sylvaren-book";

    readonly ICoreClientAPI capi;
    GuiDialogSpellBook? open;

    public BookClient(ICoreClientAPI capi)
    {
        this.capi = capi;
        capi.Input.RegisterHotKey(HotKey, Lang.Get("sylvaren:hotkey-book"), GlKeys.L, HotkeyType.GUIOrOtherControls);
        capi.Input.SetHotKeyHandler(HotKey, _ => Toggle());
    }

    bool Toggle()
    {
        if (open?.IsOpened() == true) return open.TryClose();
        open = new GuiDialogSpellBook(capi);
        return open.TryOpen();
    }
}
