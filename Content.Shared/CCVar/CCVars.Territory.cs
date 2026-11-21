using Robust.Shared.Configuration;

namespace Content.Shared.CCVar;

public sealed partial class CCVars
{
    // hostile hunters now and then drop onto held territories
    public static readonly CVarDef<bool> TerritoryRaidsEnabled =
        CVarDef.Create("territory.raids_enabled", true, CVar.SERVERONLY);

    // minutes between raids on one territory, picked at random between these
    public static readonly CVarDef<float> TerritoryRaidIntervalMin =
        CVarDef.Create("territory.raid_interval_min", 45f, CVar.SERVERONLY);

    public static readonly CVarDef<float> TerritoryRaidIntervalMax =
        CVarDef.Create("territory.raid_interval_max", 90f, CVar.SERVERONLY);

    // no raids this many minutes into a round
    public static readonly CVarDef<float> TerritoryRaidGrace =
        CVarDef.Create("territory.raid_grace", 20f, CVar.SERVERONLY);
}
