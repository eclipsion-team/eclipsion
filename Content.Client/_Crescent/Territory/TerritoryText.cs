using Content.Shared._Crescent.Territory;
using Content.Shared.Stacks;
using Robust.Shared.Prototypes;

namespace Content.Client._Crescent.Territory;

// names in the console states are written by the server, so in english
// look them up from the prototype here and they come out in the player's own language
public static class TerritoryText
{
    private static IPrototypeManager Proto => IoCManager.Resolve<IPrototypeManager>();

    public static string Capability(string? id, string fallback)
    {
        return id != null && Proto.TryIndex<PersistentPoiCapabilityPrototype>(id, out var proto)
            ? Loc.GetString(proto.Name)
            : fallback;
    }

    public static string CapabilityDescription(string? id, string fallback)
    {
        return id != null && Proto.TryIndex<PersistentPoiCapabilityPrototype>(id, out var proto)
            ? Loc.GetString(proto.Description)
            : fallback;
    }

    public static string Recipe(string? id, string fallback)
    {
        return id != null && Proto.TryIndex<PersistentPoiProductionRecipePrototype>(id, out var proto)
            ? Loc.GetString(proto.Name)
            : fallback;
    }

    public static string Outputs(string? recipe, string fallback)
    {
        if (recipe == null || !Proto.TryIndex<PersistentPoiProductionRecipePrototype>(recipe, out var proto))
            return fallback;

        var parts = new List<string>();
        foreach (var (item, count) in proto.Outputs)
        {
            var name = Proto.TryIndex(item, out var entity) ? entity.Name : item.Id;
            parts.Add(Loc.GetString("persistent-poi-production-output-entry", ("count", count), ("item", name)));
        }

        return string.Join(", ", parts);
    }

    public static string Material(string? id, string fallback)
    {
        if (id == null || !Proto.TryIndex<StackPrototype>(id, out var stack))
            return fallback;

        return Loc.TryGetString(stack.Name, out var name) ? name : stack.Name;
    }

    public static string Entity(string? id, string fallback)
    {
        return id != null && Proto.TryIndex<EntityPrototype>(id, out var proto) ? proto.Name : fallback;
    }
}
