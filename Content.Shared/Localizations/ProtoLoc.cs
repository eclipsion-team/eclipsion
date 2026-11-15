using System.Diagnostics.CodeAnalysis;

namespace Content.Shared.Localizations;

// Eclipsion - text that prototypes keep straight in yml, looked up as proto-<type>-<id>-<field>
// en-US has no such keys so it gets the yml text like before
public static class ProtoLoc
{
    [return: NotNullIfNotNull(nameof(text))]
    public static string? Get(string type, string? id, string field, string? text)
    {
        if (text == null || string.IsNullOrEmpty(id))
            return text;

        // can be read off the main thread where there's no IoC
        var deps = IoCManager.Instance;
        if (deps == null || !deps.TryResolveType<ILocalizationManager>(out var loc))
            return text;

        return loc.TryGetString($"proto-{type}-{id}-{field}", out var value) ? value : text;
    }
}
