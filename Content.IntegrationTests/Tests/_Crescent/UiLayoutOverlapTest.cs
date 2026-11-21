using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Client._Crescent.FactionOps;
using Content.Client._Crescent.FactionPortal;
using Content.Client._Crescent.Retinue;
using Content.Client._Crescent.Warfront;
using Content.IntegrationTests.Pair;
using Content.Server._Crescent.FactionOps;
using Content.Server._Crescent.Warfront;
using Content.Shared._Crescent.Economy;
using Content.Shared._Crescent.FactionOps;
using Content.Shared._Crescent.HullrotFaction;
using Content.Shared._Crescent.Retinue;
using Content.Shared._Crescent.Warfront;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Content.Client._Crescent.LagMonitor;
using Content.Client._Crescent.NpcSquad;
using Content.Client._Crescent.Territory;
using Content.Shared._Crescent.FactionPortal;
using Content.Shared._Crescent.LagMonitor;
using Content.Shared._Crescent.NpcSquad;
using Content.Shared._Crescent.Territory;
using Content.Shared.Bank.Components;
using Content.Shared.Localizations;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Localization;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Crescent;

// opens our windows with long sample text and looks for text that spills over other controls
[TestFixture]
public sealed class UiLayoutOverlapTest
{
    private const string LongName = "Very Long Name Of Something Important Mk II";

    [Test]
    public async Task LagMonitorWindow()
    {
        await Run(() =>
        {
            var sample = new LagSample
            {
                Time = DateTime.Now,
                Load = 1f,
                TickRate = 0.2f,
                TargetTickRate = 30,
                TickMs = 5314.6f,
                GcPauseMs = 540,
                Gen2 = 1,
                Players = 64,
                Entities = 92267,
                Grids = 136,
                Npcs = 192,
                ActiveNpcs = 186,
                AwakeBodies = 2837,
                Drones = 19,
                MonitorMs = 0.278f,
            };
            for (var i = 0; i < 15; i++)
            {
                sample.Systems.Add(new LagEntry("WorldControllerSystem" + i, 3935.52f));
                sample.Parts.Add(new LagEntry("PVS Serialize States" + i, 199.24f));
            }

            var state = new LagMonitorEuiState
            {
                Enabled = true,
                Current = sample,
                Peak = sample,
                LoadHistory = Enumerable.Range(0, 120).Select(i => i / 100f).ToArray(),
                Findings =
                {
                    Loc.GetString("lag-monitor-finding-cpu", ("load", 100), ("tps", "0.2"), ("target", 30),
                        ("cause", "WorldControllerSystem 3935 ms, NodeGroupSystem 424 ms, PhysicsSystem 209 ms")),
                    Loc.GetString("lag-monitor-finding-ok"),
                },
            };
            for (var i = 0; i < 5; i++)
            {
                state.Hitches.Add(new LagHitch
                {
                    Time = DateTime.Now,
                    Ms = 5300,
                    Top = { new("WorldControllerSystem", 3935), new("NodeGroupSystem", 424), new("PhysicsSystem", 209) },
                });
                state.Pings.Add(new LagPing(LongName, 300));
            }

            var window = new LagMonitorWindow();
            window.UpdateState(state);
            return window;
        });
    }

    [Test]
    public async Task DroneBayWindow()
    {
        await Run(() =>
        {
            var state = new TerritoryDroneBayState
            {
                Owner = "IND1",
                Level = 3,
                Powered = true,
                CanCommand = true,
                Bought = 2,
                Limit = 4,
                AttackRange = 1500,
                Payment = Payment(),
            };
            for (var i = 0; i < 3; i++)
            {
                state.Hulls.Add(new TerritoryDroneBayHull { Id = "hull" + i, Name = LongName, Price = 1234567 });
                state.Targets.Add(new TerritoryDroneTarget { Target = new NetEntity(100 + i), Name = LongName, Faction = "IND2", Distance = 1499 });
                state.Drones.Add(new TerritoryDroneEntry
                {
                    Drone = new NetEntity(200 + i),
                    Name = LongName,
                    Bought = i == 0,
                    Order = (TerritoryDroneOrder) i,
                    Target = LongName,
                    Engaging = true,
                    Distance = 1499,
                    Integrity = 50,
                });
            }

            var window = new TerritoryDroneBayWindow();
            window.UpdateState(state);
            return window;
        });
    }

    [Test]
    public async Task RecruitmentWindow()
    {
        await Run(() =>
        {
            var window = new TerritoryRecruitmentWindow();
            window.UpdateState(new TerritoryRecruitmentState
            {
                Owner = "IND1",
                Level = 3,
                Powered = true,
                Roles = { "Rifleman", "Breacher", "Shocktrooper", "Marksman", "Machinegunner" },
                EscortSurcharge = 500,
                Garrison = 1,
                GarrisonLimit = 3,
                Escorts = 1,
                EscortLimit = 2,
                SquadRoom = 1,
                Payment = Payment(),
            });
            return window;
        });
    }

    [Test]
    public async Task AdministrationWindow()
    {
        await Run(() =>
        {
            var window = new PersistentPoiAdministrationWindow();
            window.Panel.UpdateState(Administration());
            return window;
        });
    }

    private static PersistentPoiAdministrationState Administration()
    {
        var state = new PersistentPoiAdministrationState
        {
            Owner = "IND1",
            RegionName = LongName,
            Level = 2,
            MaxLevel = 3,
            CustomName = LongName,
            CanUpgrade = true,
            HasSilo = true,
            HasDrones = true,
            Independent = true,
            FounderName = LongName,
            MaxMembers = 4,
        };
        foreach (var category in Enum.GetValues<PersistentPoiWorksCategory>())
        {
            state.Limits.Add(new PersistentPoiLimitState { Category = category, Used = 12, Limit = 20, NextLimit = 30 });
        }

        for (var i = 0; i < 4; i++)
        {
            state.NextLevelCost.Add(new PersistentPoiCostState { MaterialId = "Steel", Material = LongName, Deposited = 12345, Required = 50000, InSilo = 99999 });
            state.Members.Add(new PersistentPoiMemberState { Name = LongName, CoOwner = i == 0 });
            state.Candidates.Add(new PersistentPoiCandidateState { Body = new NetEntity(300 + i), Name = LongName });
        }

        return state;
    }

    [Test]
    public async Task ProductionWindow()
    {
        await Run(() =>
        {
            var window = new PersistentPoiProductionWindow();
            window.Panel.UpdateState(Production());
            return window;
        });
    }

    // the mainframe's Territories tab
    [Test]
    public async Task TerritoryConsolePanel()
    {
        await Run(() =>
        {
            var state = new TerritoryConsoleState
            {
                Faction = "DSM",
                CanHoldTerritory = true,
                Selected = "region0",
                Administration = Administration(),
                Production = Production(),
                ProductionLinked = true,
                Defence = new TerritoryDefenceState
                {
                    AutoDefense = true,
                    FireControl = 2,
                    FireControlPowered = 1,
                    Target = LongName,
                    Guns = 12,
                    GunLimit = 16,
                    Turrets = 8,
                    RemoteFireAvailable = true,
                },
                CustomName = LongName,
                NamePrefix = "DSM",
                SelectedHeld = true,
                CanCommand = true,
            };
            for (var i = 0; i < 6; i++)
            {
                state.Territories.Add(new TerritorySummary
                {
                    RegionId = "region" + i,
                    Name = LongName,
                    Owner = i % 2 == 0 ? "DSM" : "NCWL",
                    Level = 3,
                    Loaded = i != 5,
                    Attacker = "NCWL",
                    Progress = 0.5f,
                    Works = 12,
                    WorksRunning = 10,
                    Stored = 99,
                });
            }

            var panel = new TerritoryConsolePanel { HorizontalExpand = true, VerticalExpand = true };
            panel.UpdateState(state);

            // same room it gets inside the mainframe
            var window = new DefaultWindow { MinSize = new Vector2(980, 620), SetSize = new Vector2(1100, 700) };
            window.Contents.AddChild(panel);
            return window;
        });
    }

    private static PersistentPoiProductionConsoleState Production()
    {
        var state = new PersistentPoiProductionConsoleState
        {
            Owner = "DSM",
            Level = 3,
            Capability = "GeneralOre",
            Factories = 3,
            FactoryLimit = 12,
            Payment = Payment(),
            OvertimeSeconds = 600,
            OvertimePrice = 123456,
            OvertimeSpeed = 1.5f,
            OvertimeMinutes = 10,
        };
        foreach (var id in new[] { "GeneralOre", "TargetedOre", "Textiles", "Materials", "TradeGoods" })
        {
            state.Capabilities.Add(new PersistentPoiCapabilityOption { Id = id, Name = LongName, Description = LongName });
        }

        for (var i = 0; i < 3; i++)
        {
            state.Machines.Add(new PersistentPoiProductionMachineState
            {
                Machine = new NetEntity(600 + i),
                Name = LongName,
                Prototype = "PersistentPoiExtractionRig",
                Enabled = true,
                Status = (PersistentPoiProductionStatus) (i * 4),
                Power = 0.5f,
                SelectedRecipe = "recipe0",
                RecipeIds = { "recipe0", "recipe1" },
                RecipeNames = { LongName, LongName },
                Progress = 0.5f,
                Stored = 3,
                MaxStored = 8,
                Output = "120x " + LongName + ", 60x " + LongName,
                RushPrice = 123456,
            });
        }

        return state;
    }

    // the mainframe's Operations and Warfront tabs, with what a live server hands them
    [Test]
    public async Task FactionOpsPanels()
    {
        FactionOpsState ops = default!;
        WarfrontState war = default!;

        await Run(() =>
        {
            var window = new DefaultWindow
            {
                Title = "Mainframe",
                MinSize = new Vector2(900, 600),
                SetSize = new Vector2(1300, 820),
            };

            var opsPanel = new FactionOpsPanel { Name = "Operations" };
            opsPanel.UpdateState(ops);
            var warPanel = new WarfrontPanel { Name = "Warfront" };
            warPanel.UpdateState(war);
            warPanel.Select("Harbin");

            // the people picker folds away, open it so it gets checked too
            foreach (var picker in Descendants(opsPanel).Concat(Descendants(warPanel)).OfType<PersonnelPicker>())
            {
                picker.Unfolded = true;
            }

            // one of our ships with the crew form open, payment buttons and all
            war.Payment = new TerritoryPaymentState
            {
                HasPersonal = true,
                PersonalBalance = 1234567,
                HasTreasury = true,
                Faction = "DSM",
                TreasuryAllowance = 1234567,
            };
            var fleetPanel = new WarfrontPanel { Name = "Fleet" };
            fleetPanel.UpdateState(war);
            var harbour = war.Sectors.First(s => s.Owner == "DSM" && s.Ships.Count > 0);
            fleetPanel.Deploy(harbour.Id, harbour.Ships[0].Id);

            // the gun list with a full order on it
            var armsPanel = new FactionOpsPanel { Name = "Arms" };
            armsPanel.UpdateState(ops);
            armsPanel.Select("ArmsShipment", new[] { "ArmsDSMMachineGun", "ArmsMarksman", "ArmsMarksman" });

            var tabs = new TabContainer { HorizontalExpand = true, VerticalExpand = true };
            tabs.AddChild(opsPanel);
            tabs.AddChild(armsPanel);
            tabs.AddChild(warPanel);
            tabs.AddChild(fleetPanel);
            window.Contents.AddChild(tabs);
            return window;
        }, async pair =>
        {
            (ops, war, _) = await FactionStates(pair);
            Assert.That(ops.Offers, Is.Not.Empty);
            Assert.That(ops.Active, Has.Count.EqualTo(3));
            Assert.That(war.Sectors, Is.Not.Empty);
        });
    }

    // the PDA program, as wide as the PDA lets it be
    [Test]
    public async Task RetinueProgram()
    {
        RetinueUiState retinue = default!;

        await Run(() =>
        {
            var window = new DefaultWindow
            {
                Title = "PDA",
                MinSize = new Vector2(520, 450),
                SetSize = new Vector2(520, 450),
            };

            var fragment = new RetinueUiFragment { HorizontalExpand = true, VerticalExpand = true };
            fragment.UpdateState(retinue);
            window.Contents.AddChild(fragment);
            return window;
        }, async pair =>
        {
            (_, _, retinue) = await FactionStates(pair);
            Assert.That(retinue.Duties, Has.Count.EqualTo(3));
        });
    }

    [Test]
    public async Task RetinuePersonalTab()
    {
        RetinueUiState retinue = default!;

        await Run(() =>
        {
            var window = new DefaultWindow
            {
                Title = "PDA",
                MinSize = new Vector2(520, 450),
                SetSize = new Vector2(520, 450),
            };

            var fragment = new RetinueUiFragment { HorizontalExpand = true, VerticalExpand = true };
            fragment.UpdateState(retinue);
            fragment.SwitchTab(true);
            window.Contents.AddChild(fragment);
            return window;
        }, async pair =>
        {
            (_, _, retinue) = await FactionStates(pair);
            Assert.That(retinue.PersonalOps, Has.Count.EqualTo(4));
        });
    }

    private static async Task<(FactionOpsState, WarfrontState, RetinueUiState)> FactionStates(TestPair pair)
    {
        var server = pair.Server;
        var entMan = server.EntMan;
        var sys = server.System<FactionOpsSystem>();
        var warfront = server.System<WarfrontSystem>();
        var protos = server.ResolveDependency<IPrototypeManager>();

        FactionOpsState ops = default!;
        WarfrontState war = default!;
        RetinueUiState retinue = default!;
        EntityUid grid = default;

        await server.WaitAssertion(() =>
        {
            warfront.ResetCampaign();
            warfront.AddSupply("DSM", 300);
            warfront.AddOre("DSM", 70);
            for (var i = 0; i < 4; i++)
            {
                warfront.ForceTurn();
            }

            grid = FactionOpsTest.SpawnGrid(server);
            var console = FactionOpsTest.SpawnConsole(entMan, "DSMMainframeConsole", grid, 0.5f);
            var leader = entMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, 1.5f, 0.5f));
            entMan.EnsureComponent<HullrotFactionComponent>(leader).Faction = "DSM";

            Assert.That(sys.TryStart(console, leader, "Reinforce", FactionOpsShared.Home, PaymentSource.Faction, 2, 3, 1000, out var error), Is.True, error);
            entMan.EnsureComponent<BankAccountComponent>(leader).Balance = 500_000;
            Assert.That(sys.TryStart(console, leader, "ArmsShipment", null, PaymentSource.Personal, 0, 1, 0, out error, null,
                new List<string> { "ArmsDSMRifle", "ArmsMarksman" }), Is.True, error);
            Assert.That(sys.TryStartInfiltration(console, leader, "Harbin", 0, 1, 0, out error), Is.True, error);

            ops = sys.BuildState(console, leader);
            war = warfront.BuildState("DSM", true);

            // nobody is really on shift in a test, so somebody to ask by name
            foreach (var members in new[] { ops.Members, war.Members })
            {
                members.Add(new FactionMemberInfo { User = "a", Name = LongName, BestLevel = 7, Free = 3 });
                members.Add(new FactionMemberInfo { User = "b", Name = LongName + " II", BestLevel = 0, Free = 0 });
            }

            ops.Active[0].Invited.Add(LongName);

            var doctrine = protos.Index<FactionDoctrinePrototype>("DSM");
            retinue = new RetinueUiState
            {
                Available = true,
                Kind = doctrine.Retinue,
                Faction = "DSM",
                Name = LongName,
                Coffers = 123456,
                Merit = 160,
                Rank = RetinueShared.RankOf(160),
                MaxNpcs = 7,
                MaxDeployed = 2,
                Roles = doctrine.Roles.Select(role => role.Id).ToList(),
                Missions = doctrine.Missions.Select(mission => mission.Id).ToList(),
                Requests = sys.GetRequests("DSM"),
                Duties = server.System<FactionDutySystem>().GetDuties("DSM", null),
                Sectors = warfront.SectorOwners("DSM"),
                Log = { LongName + " came back from a long patrol with 1500 cr and 40 xp.", LongName + " was wounded." },
                Notice = "Not enough money in your account for that.",
            };

            retinue.Requests.Add(new RetinueRequestInfo
            {
                OpId = 99,
                Operation = LongName,
                Leader = LongName,
                WantLevel = 5,
                Reward = 3000,
                SlotsLeft = 2,
                SecondsLeft = 250,
                Invited = true,
            });

            var statuses = Enum.GetValues<RetinueStatus>();
            for (var i = 0; i < statuses.Length; i++)
            {
                retinue.Npcs.Add(new RetinueNpcInfo
                {
                    Id = i + 1,
                    Name = LongName,
                    Role = retinue.Roles[i % retinue.Roles.Count],
                    Level = 1 + i * 2,
                    Xp = 50,
                    XpNext = 300,
                    Weapon = i % 4,
                    Armor = (i + 1) % 4,
                    Kit = (i + 2) % 4,
                    Status = statuses[i],
                    SecondsLeft = 1234,
                    Mission = statuses[i] == RetinueStatus.Mission ? retinue.Missions[0] : null,
                    Sector = statuses[i] == RetinueStatus.Mission ? "Harbin" : null,
                });
            }

            retinue.PersonalOps = protos.EnumeratePrototypes<PersonalOperationPrototype>().OrderBy(op => op.MinLevel).Select(op => op.ID).ToList();
            retinue.PersonalCooldowns["PersonalTheft"] = 1500;
            retinue.Targets.Add(new PersonalTargetInfo { User = "a", Name = LongName, Faction = "NCWL", Guard = 7, Dossier = 3000 });
            retinue.Targets.Add(new PersonalTargetInfo
            {
                User = "b",
                Name = LongName + " II",
                Guard = -3,
                Blocked = { ["PersonalDossier"] = "retinue-error-personal-shielded", ["PersonalSmear"] = "retinue-error-personal-no-standing" },
            });
            retinue.Npcs.Add(new RetinueNpcInfo
            {
                Id = 50,
                Name = LongName,
                Role = retinue.Roles[0],
                Level = 9,
                Status = RetinueStatus.Mission,
                SecondsLeft = 600,
                Mission = "PersonalAssassination",
                Target = LongName,
            });

            // so nothing of this is still running when another test gets the server
            server.System<CampaignClockSystem>().Skip(4000);
        });

        await server.WaitRunTicks(server.ResolveDependency<IGameTiming>().TickRate * 12);

        await server.WaitPost(() =>
        {
            server.System<CampaignClockSystem>().Skip(4000);
            warfront.ResetCampaign();
            entMan.DeleteEntity(entMan.GetComponent<TransformComponent>(grid).MapUid);
        });

        return (ops, war, retinue);
    }

    // the strings with a choice in them, in every language: both branches have to come out whole
    [Test]
    public async Task FactionTextsRender()
    {
        await using var pair = await PoolManager.GetServerClient();
        var client = pair.Client;
        var problems = new List<string>();

        foreach (var lang in ContentLocalizationManager.Languages)
        {
            await client.WaitPost(() =>
            {
                IoCManager.Resolve<ContentLocalizationManager>().SwitchLanguage(lang);
                var loc = IoCManager.Resolve<ILocalizationManager>();

                void Line(string key, string mustHave, string mustNotHave, params (string, object)[] args)
                {
                    if (!loc.TryGetString(key, out var text, args))
                    {
                        problems.Add($"{lang} {key}: missing");
                        return;
                    }

                    if (text.Contains('{') || text.Contains('}') || text.Contains(key) || text.Contains('$'))
                        problems.Add($"{lang} {key}: came out raw: {text}");
                    if (!text.Contains(mustHave))
                        problems.Add($"{lang} {key}: no '{mustHave}' in: {text}");
                    if (mustNotHave != string.Empty && text.Contains(mustNotHave))
                        problems.Add($"{lang} {key}: '{mustNotHave}' should not be in: {text}");
                }

                Line("retinue-ui-duty-reward", "6001", "7002", ("reward", 6001), ("supply", 0), ("treasury", 0), ("mine", 3));
                Line("retinue-ui-duty-reward", "7002", "", ("reward", 6001), ("supply", 7002), ("treasury", 8003), ("mine", 3));
                Line("retinue-ui-duty-reward", "8003", "", ("reward", 6001), ("supply", 7002), ("treasury", 8003), ("mine", 3));
                Line("retinue-ui-standing", "160", "/0", ("rank", 2), ("max", 4), ("merit", 160), ("next", 0), ("discount", 10));
                Line("retinue-ui-standing", "160/400", "", ("rank", 2), ("max", 4), ("merit", 160), ("next", 400), ("discount", 10));
                Line("faction-duty-done", "6001", "7002", ("duty", "X"), ("paid", 6001), ("people", 2), ("treasury", 9), ("supply", 0));
                Line("faction-duty-done", "7002", "", ("duty", "X"), ("paid", 6001), ("people", 2), ("treasury", 9), ("supply", 7002));
                Line("faction-duty-paid", "6001", "", ("duty", "X"), ("amount", 6001));
                Line("faction-duty-roundend-faction", "DSM", "", ("faction", "DSM"), ("count", 3));
                Line("faction-duty-roundend-top", "6001", "", ("name", "Somebody"), ("faction", "DSM"), ("amount", 6001));
                Line("retinue-ui-duty-title", "3/10", "", ("duty", "X"), ("progress", 3), ("goal", 10));
                Line("retinue-ui-personal-needs", "6001", "5002", ("level", 7), ("rank", 0), ("price", 6001), ("time", "15:00"));
                Line("retinue-ui-personal-needs", "5002", "", ("level", 7), ("rank", 5002), ("price", 6001), ("time", "15:00"));
                Line("faction-ops-result-arms", "3", "", ("count", 3));
                Line("faction-ops-result-arms", "1", "", ("count", 1));
                Line("faction-ops-notify-sensors", "12", "", ("territory", "Place"), ("minutes", 12));
                Line("warfront-ui-battle-row", "\n", "", ("turn", 4), ("attacker", "DSM"), ("sector", "Harbin"), ("outcome", "Won"));
                Line("warfront-ui-unit", "70", "5001", ("name", "Unit"), ("strength", 70), ("veterancy", 0));
                Line("warfront-ui-unit", "5001", "", ("name", "Unit"), ("strength", 70), ("veterancy", 5001));
                Line("warfront-ui-unit-detail", "80", "5001", ("soldiers", 80), ("ships", 0), ("equipment", "guns"));
                Line("warfront-ui-battle-force", "5001", "", ("name", "Unit"), ("before", 80), ("after", 60), ("ships", 5001), ("shipsAfter", 2), ("equipment", "guns"));

                foreach (var duty in IoCManager.Resolve<IPrototypeManager>().EnumeratePrototypes<FactionDutyPrototype>())
                {
                    Line(duty.Name, string.Empty, string.Empty);
                }
            });
        }

        await client.WaitPost(() => IoCManager.Resolve<ContentLocalizationManager>().SwitchLanguage(ContentLocalizationManager.Languages[0]));

        Assert.That(problems, Is.Empty, string.Join("\n", problems));
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task FactionPortalWindow()
    {
        await Run(() =>
        {
            var window = new FactionPortalWindow();
            window.UpdateState(new FactionPortalBuiState(true, Enumerable.Range(0, 6)
                .Select(i => new FactionPortalDestination(new NetEntity(400 + i), LongName))
                .ToList()));
            return window;
        });
    }

    [Test]
    public async Task NpcSquadWindow()
    {
        await Run(() =>
        {
            var members = Enumerable.Range(0, 4).Select(i => new NpcSquadMemberState
            {
                Entity = new NetEntity(500 + i),
                Name = LongName,
                Order = (NpcSquadOrder) (i % 2),
                Condition = (NpcSquadMemberCondition) i,
                Health = 0.4f,
                SpareMagazines = 3,
            }).ToList();

            var window = new NpcSquadWindow();
            window.UpdateState(new NpcSquadBuiState(members, 4, default, false));
            return window;
        });
    }

    private static TerritoryPaymentState Payment()
    {
        return new TerritoryPaymentState
        {
            HasPersonal = true,
            PersonalBalance = 123456789,
            Faction = "IND1",
            HasTreasury = true,
            TreasuryBalance = 123456789,
            TreasuryAllowance = 1234567,
            TreasuryShare = 0.25f,
        };
    }

    private static async Task Run(Func<BaseWindow> make, Func<TestPair, Task>? prepare = null)
    {
        await using var pair = await PoolManager.GetServerClient();
        var client = pair.Client;

        if (prepare != null)
            await prepare(pair);

        BaseWindow window = default!;
        var problems = new List<string>();

        // russian and turkish texts are longer, a window that fits in english can still spill in those
        foreach (var lang in ContentLocalizationManager.Languages)
        {
            await client.WaitPost(() =>
            {
                IoCManager.Resolve<ContentLocalizationManager>().SwitchLanguage(lang);
                window = make();
                window.OpenCentered();
            });
            await pair.RunTicksSync(5);

            // default size and the smallest the player can drag it to, every tab
            foreach (var small in new[] { false, true })
            {
                if (small)
                {
                    await client.WaitPost(() => window.SetSize = window.MinSize);
                    await pair.RunTicksSync(5);
                }

                var tabs = 1;
                await client.WaitPost(() => tabs = Math.Max(1, Tabs(window).Select(t => t.ChildCount).DefaultIfEmpty(1).Max()));

                for (var tab = 0; tab < tabs; tab++)
                {
                    var index = tab;
                    await client.WaitPost(() =>
                    {
                        foreach (var container in Tabs(window))
                        {
                            if (index < container.ChildCount)
                                container.CurrentTab = index;
                        }
                    });
                    await pair.RunTicksSync(5);

                    await client.WaitPost(() =>
                    {
                        var where = $"{lang} {window.GetType().Name} ({(small ? "min size" : "default size")}, tab {index})";
                        Check(window, where, problems);
                    });
                }
            }

            await client.WaitPost(() => window.Close());
        }

        await client.WaitPost(() => IoCManager.Resolve<ContentLocalizationManager>().SwitchLanguage(ContentLocalizationManager.Languages[0]));

        Assert.That(problems.Distinct().ToList(), Is.Empty,
            string.Join("\n", problems.Distinct().Take(60)));

        await pair.CleanReturnAsync();
    }

    private static IEnumerable<TabContainer> Tabs(Control control)
    {
        if (control is TabContainer tabs)
            yield return tabs;

        foreach (var child in control.Children)
        {
            foreach (var found in Tabs(child))
            {
                yield return found;
            }
        }
    }

    private static IEnumerable<Control> Descendants(Control control)
    {
        foreach (var child in control.Children)
        {
            yield return child;
            foreach (var found in Descendants(child))
            {
                yield return found;
            }
        }
    }

    private static string Describe(Control control)
    {
        var text = control switch
        {
            Label label => $" \"{label.Text}\"",
            Button button => $" \"{button.Text}\"",
            _ => string.Empty,
        };
        return $"{control.Name ?? control.GetType().Name}{text}";
    }

    private static void Check(Control control, string where, List<string> problems)
    {
        if (!control.Visible)
            return;

        switch (control)
        {
            case Label { ClipText: false } label when !string.IsNullOrEmpty(label.Text):
            {
                label.Measure(new Vector2(float.PositiveInfinity, float.PositiveInfinity));
                var want = label.DesiredSize - new Vector2(label.Margin.SumHorizontal, label.Margin.SumVertical);
                if (want.X > label.Width + 2f)
                    problems.Add($"{where}: text wider than its box ({want.X:0} > {label.Width:0}) in {Describe(label.Parent!)}: {Describe(label)}");
                break;
            }
            case Label { ClipText: true } label when !string.IsNullOrEmpty(label.Text) && !label.Text.Contains(LongName):
            {
                // clipped is fine for names, not for our own fixed texts
                label.ClipText = false;
                label.Measure(new Vector2(float.PositiveInfinity, float.PositiveInfinity));
                var want = label.DesiredSize.X - label.Margin.SumHorizontal;
                label.ClipText = true;
                if (want > label.Width + 2f)
                    problems.Add($"{where}: text cut off ({want:0} > {label.Width:0}) in {Describe(label.Parent!)}: {Describe(label)}");
                break;
            }
            case RichTextLabel rich:
            {
                rich.Measure(new Vector2(rich.Width + rich.Margin.SumHorizontal, float.PositiveInfinity));
                var want = rich.DesiredSize.Y - rich.Margin.SumVertical;
                if (want > rich.Height + 2f)
                    problems.Add($"{where}: wrapped text taller than its box ({want:0} > {rich.Height:0}) in {Describe(rich.Parent!)}");
                break;
            }
        }

        // a scroll container's content is meant to be bigger than it
        if (control is not ScrollContainer)
        {
            foreach (var child in control.Children)
            {
                if (!child.Visible)
                    continue;

                var rect = UIBox2.FromDimensions(child.Position, child.Size);
                if (rect.Left < -1f || rect.Top < -1f || rect.Right > control.Width + 1f || rect.Bottom > control.Height + 1f)
                {
                    problems.Add($"{where}: {Describe(child)} spills out of {Describe(control)} " +
                                 $"(child {rect.Right:0}x{rect.Bottom:0}, parent {control.Width:0}x{control.Height:0})");
                }
            }
        }

        if (control is BoxContainer or GridContainer)
        {
            var kids = control.Children.Where(c => c.Visible).ToList();
            for (var i = 0; i < kids.Count; i++)
            {
                var a = UIBox2.FromDimensions(kids[i].Position, kids[i].Size);
                for (var j = i + 1; j < kids.Count; j++)
                {
                    var b = UIBox2.FromDimensions(kids[j].Position, kids[j].Size);
                    var overlapX = Math.Min(a.Right, b.Right) - Math.Max(a.Left, b.Left);
                    var overlapY = Math.Min(a.Bottom, b.Bottom) - Math.Max(a.Top, b.Top);
                    if (overlapX > 1f && overlapY > 1f)
                        problems.Add($"{where}: {Describe(kids[i])} and {Describe(kids[j])} overlap in {Describe(control)}");
                }
            }
        }

        foreach (var child in control.Children)
        {
            Check(child, where, problems);
        }
    }
}
