using Content.Server._Crescent.Warfront;
using Content.Server.Administration;
using Content.Shared._Crescent.Factions;
using Content.Shared.Administration;
using Robust.Shared.Console;

namespace Content.Server._Crescent.FactionOps;

[AdminCommand(AdminFlags.Admin)]
public sealed class CampaignCommand : IConsoleCommand
{
    [Dependency] private readonly IEntitySystemManager _systems = default!;

    public string Command => "campaign";
    public string Description => "Pokes the outer war, faction operations and their clock.";

    public string Help =>
        "Usage: campaign <turn|reset|supply|intel|skip|duty|ship>\n" +
        "  turn                          - play one turn of the outer war now\n" +
        "  reset                         - put the outer war back to its starting map\n" +
        "  supply <faction> <amount>     - give (or take, negative) war supply\n" +
        "  intel <faction> <target> <n>  - set how much intel a faction has on another\n" +
        "  skip <minutes>                - push the campaign clock forward: operations, missions and turns" +
        "\n  duty <faction> <duty id>      - put a field duty on a faction's list now" +
        "\n  ship <sector> <vessel>        - put a warship in orbit over a sector, for its holder";

    public void Execute(IConsoleShell shell, string argStr, string[] args)
    {
        if (args.Length == 0)
        {
            shell.WriteLine(Help);
            return;
        }

        var warfront = _systems.GetEntitySystem<WarfrontSystem>();

        switch (args[0].ToLowerInvariant())
        {
            case "turn":
                warfront.ForceTurn();
                shell.WriteLine("Played a turn.");
                return;

            case "reset":
                warfront.ResetCampaign();
                shell.WriteLine("The outer war is back at its starting map.");
                return;

            case "supply":
                if (args.Length < 3 || !int.TryParse(args[2], out var supply))
                {
                    shell.WriteError("Usage: campaign supply <faction> <amount>");
                    return;
                }

                var faction = FactionDisplay.ResolveId(args[1]);
                if (!warfront.IsWarFaction(faction))
                {
                    shell.WriteError($"{args[1]} has no front.");
                    return;
                }

                warfront.AddSupply(faction, supply);
                shell.WriteLine($"{faction} now has {warfront.GetSupply(faction)} supply.");
                return;

            case "intel":
                if (args.Length < 4 || !int.TryParse(args[3], out var intel))
                {
                    shell.WriteError("Usage: campaign intel <faction> <target> <n>");
                    return;
                }

                _systems.GetEntitySystem<FactionOpsSystem>()
                    .SetIntel(FactionDisplay.ResolveId(args[1]), FactionDisplay.ResolveId(args[2]), intel);
                shell.WriteLine("Done.");
                return;

            case "skip":
                if (args.Length < 2 || !int.TryParse(args[1], out var minutes) || minutes <= 0)
                {
                    shell.WriteError("Usage: campaign skip <minutes>");
                    return;
                }

                _systems.GetEntitySystem<CampaignClockSystem>().Skip(minutes * 60L);
                shell.WriteLine($"Clock pushed {minutes} minutes on.");
                return;

            case "duty":
                if (args.Length < 3)
                {
                    shell.WriteError("Usage: campaign duty <faction> <duty id>");
                    return;
                }

                if (_systems.GetEntitySystem<FactionDutySystem>().Assign(args[1], args[2]))
                    shell.WriteLine($"{args[1]} now has {args[2]}.");
                else
                    shell.WriteError("No such faction doctrine or duty.");

                return;

            case "ship":
                if (args.Length < 3)
                {
                    shell.WriteError("Usage: campaign ship <sector> <vessel>");
                    return;
                }

                if (_systems.GetEntitySystem<WarfrontSystem>().AddShip(args[1], args[2]))
                    shell.WriteLine($"{args[2]} is over {args[1]}.");
                else
                    shell.WriteError("No such sector or vessel, or its orbit is full.");

                return;
        }

        shell.WriteLine(Help);
    }

    public CompletionResult GetCompletion(IConsoleShell shell, string[] args)
    {
        return args.Length == 1
            ? CompletionResult.FromOptions(new[] { "turn", "reset", "supply", "intel", "skip", "duty" })
            : CompletionResult.Empty;
    }
}
