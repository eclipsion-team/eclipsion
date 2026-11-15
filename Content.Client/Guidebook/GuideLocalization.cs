using Robust.Shared.ContentPack;
using Robust.Shared.Utility;

namespace Content.Client.Guidebook;

// Eclipsion - /ServerInfo/Foo.xml -> /ServerInfo/_Locale/<culture>/Foo.xml when that file exists
public static class GuideLocalization
{
    private const string Root = "/ServerInfo/";

    public static ResPath Localize(ResPath path)
    {
        var text = path.ToString();
        if (!text.StartsWith(Root, StringComparison.Ordinal))
            return path;

        var culture = IoCManager.Resolve<ILocalizationManager>().DefaultCulture?.Name;
        if (string.IsNullOrEmpty(culture))
            return path;

        var localized = new ResPath($"{Root}_Locale/{culture}/{text[Root.Length..]}");
        return IoCManager.Resolve<IResourceManager>().ContentFileExists(localized) ? localized : path;
    }
}
