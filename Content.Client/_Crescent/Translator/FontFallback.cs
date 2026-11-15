using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.RichText;
using Robust.Shared.Prototypes;

namespace Content.Client._Crescent.Translator;

// a lot of the [font=...] fonts (languages, paper, signatures) have no cyrillic and russian text came out blank,
// so every font tag gets noto behind it for the letters it doesn't have
public static class FontFallback
{
    private const string Regular = "/Fonts/NotoSans/NotoSans-Regular.ttf";
    private const string Bold = "/Fonts/NotoSans/NotoSans-Bold.ttf";
    private const string Italic = "/Fonts/NotoSans/NotoSans-Italic.ttf";
    private const string BoldItalic = "/Fonts/NotoSans/NotoSans-BoldItalic.ttf";

    private static readonly Dictionary<(string, int), Font> Cache = new();

    public static void Install()
    {
        var holder = IoCManager.Resolve<FontTagHijackHolder>();
        holder.Hijack = (id, size) => Get(id, size);
        holder.HijackUpdated();
    }

    // null when the prototype doesn't exist or is noto already
    public static Font? Get(string id, int size)
    {
        if (!IoCManager.Resolve<IPrototypeManager>().TryIndex<FontPrototype>(id, out var proto))
            return null;

        // noto already has it
        if (proto.Path.ToString().Contains("/NotoSans"))
            return null;

        if (Cache.TryGetValue((id, size), out var font))
            return font;

        var fallback = Regular;
        if (id.Contains("Bold") && id.Contains("Italic"))
            fallback = BoldItalic;
        else if (id.Contains("Bold"))
            fallback = Bold;
        else if (id.Contains("Italic"))
            fallback = Italic;

        var res = IoCManager.Resolve<IResourceCache>();
        font = new StackedFont(
            new VectorFont(res.GetResource<FontResource>(proto.Path), size),
            new VectorFont(res.GetResource<FontResource>(fallback), size));
        Cache[(id, size)] = font;
        return font;
    }
}
