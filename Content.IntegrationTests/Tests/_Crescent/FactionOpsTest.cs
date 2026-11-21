using System.Collections.Generic;
using System.Linq;
using Content.Server._Crescent.FactionOps;
using Content.Server._Crescent.PoliticalMap;
using Content.Server.Preferences.Managers;
using Content.Server._Crescent.Retinue;
using Content.Server._Crescent.Taxation;
using Content.Server._Crescent.Warfront;
using Content.Shared._Crescent.Economy;
using Content.Shared._Crescent.FactionOps;
using Content.Shared._Crescent.HullrotFaction;
using Content.Shared._Crescent.Retinue;
using Content.Shared._Crescent.Territory;
using Content.Shared._Crescent.Warfront;
using Content.Shared.Bank.Components;
using Content.Shared.Damage.Systems;
using Content.Server.Storage.Components;
using Content.Shared.Maps;
using Content.Shared.Shipyard.Prototypes;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Maths;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;
using Robust.UnitTesting;

namespace Content.IntegrationTests.Tests._Crescent;

[TestFixture]
public sealed class FactionOpsTest
{
    [Test]
    public async Task OuterWarFightsOnItsOwn()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var warfront = server.System<WarfrontSystem>();
        var treasury = server.System<FactionTreasurySystem>();

        await server.WaitAssertion(() =>
        {
            var dsm = treasury.Get("DSM");
            var ncwl = treasury.Get("NCWL");
            warfront.ResetCampaign();

            warfront.GetIncome("DSM", out var credits, out var ore, out _);
            Assert.That(credits, Is.EqualTo(1450), "Seven sectors and Asterwald whole.");

            var proto = server.ResolveDependency<IPrototypeManager>();
            Assert.That(WarMath.HopsFromCrescent(proto, "Crescent"), Is.EqualTo(0));
            Assert.That(WarMath.HopsFromCrescent(proto, "AnchorVaults"), Is.EqualTo(1));
            Assert.That(WarMath.HopsFromCrescent(proto, "Edelheim"), Is.EqualTo(5));
            Assert.That(WarMath.HopsFromCrescent(proto, "Prometheus"), Is.EqualTo(4), "The headquarters lane counted as next door.");
            Assert.That(warfront.IsWarFaction("SHI") || warfront.IsWarFaction("TFSC"), Is.False, "A corporate headquarters dragged its owner into the war.");

            var raid = proto.Index<RetinueMissionPrototype>("RetinueRaid");
            var near = RetinueShared.Plan(proto, raid, "FreeholderReach");
            var far = RetinueShared.Plan(proto, raid, "Chengridz");
            Assert.That(far.Seconds, Is.GreaterThan(near.Seconds), "A capital four jumps out took no longer than next door.");
            Assert.That(far.Reward, Is.GreaterThan(near.Reward));
            Assert.That(far.Xp, Is.GreaterThan(near.Xp));
            Assert.That(far.Difficulty, Is.GreaterThan(near.Difficulty));

            var market = proto.Index<RetinueMissionPrototype>("RetinueMarket");
            Assert.That(RetinueShared.Plan(proto, market, "AnchorVaults").Reward,
                Is.GreaterThan(RetinueShared.Plan(proto, market, "TurningField").Reward), "A bank paid traders less than a mine.");
            Assert.That(RetinueShared.SiteFits(market, proto.Index<WarSectorPrototype>("Edelheim"), "DSM", "SHI"), Is.False,
                "Worked the markets in a sector without any.");
            Assert.That(ore, Is.EqualTo(4));
            Assert.That(warfront.HopsFromHome("DSM"), Is.EqualTo(3));

            var fog = warfront.BuildState("DSM", true);
            var enemy = fog.Sectors.Single(s => s.Id == "Chengridz");
            Assert.That(enemy.Known, Is.False, "The Empire looked straight into the League's capital.");
            Assert.That(enemy.Units, Is.Empty);
            Assert.That(enemy.OwnerKnown, Is.False, "The flag over a capital far off was seen without agents.");
            Assert.That(enemy.Owner, Is.Null, "The owner of a sector in the fog was sent anyway.");
            Assert.That(enemy.UnitCount, Is.EqualTo(-1));
            Assert.That(fog.Sectors.Single(s => s.Id == "Edelheim").Units, Has.Count.EqualTo(4));
            var militia = fog.Sectors.Single(s => s.Id == "Malpais");
            Assert.That(militia.Intel, Is.EqualTo(WarMath.IntelWorks), "The scouts next door should see the militia's flag and defences.");
            Assert.That(militia.Units, Is.Empty, "The militia's whole order of battle showed without agents.");
            Assert.That(warfront.BuildState("NCWL", true).Sectors.Single(s => s.Id == "Chengridz").Units, Has.Count.EqualTo(4));
            Assert.That(warfront.InfiltrateChance("Chengridz"), Is.LessThanOrEqualTo(0.05f), "A capital at home was easy to get into.");

            // intel comes in one piece at a time
            Assert.That(warfront.Infiltrated("DSM", "Chengridz"), Is.EqualTo(WarMath.IntelFlag));
            enemy = warfront.BuildState("DSM", true).Sectors.Single(s => s.Id == "Chengridz");
            Assert.That(enemy.Owner, Is.EqualTo("NCWL"));
            Assert.That(enemy.Hold, Is.Zero, "The first piece already gave away the defences.");
            Assert.That(enemy.Units, Is.Empty);

            warfront.Infiltrated("DSM", "Chengridz");
            Assert.That(warfront.Infiltrated("DSM", "Chengridz"), Is.EqualTo(WarMath.IntelCount));
            enemy = warfront.BuildState("DSM", true).Sectors.Single(s => s.Id == "Chengridz");
            Assert.That(enemy.UnitCount, Is.EqualTo(4));
            Assert.That(enemy.Units, Is.Empty);

            warfront.Infiltrated("DSM", "Chengridz");
            enemy = warfront.BuildState("DSM", true).Sectors.Single(s => s.Id == "Chengridz");
            Assert.That(enemy.Known, Is.True);
            Assert.That(enemy.Units, Has.Count.EqualTo(4));
            Assert.That(enemy.IntelTurns, Is.EqualTo(WarMath.IntelTurns));

            Assert.That(warfront.Offensive("DSM", "Edelheim", "Chengridz", 0f, 0), Is.Null, "Attacked across the whole map.");
            Assert.That(warfront.Offensive("NCWL", "RomainesBastion", "Malpais", 0f, 0), Is.Null, "Attacked out of a sector it doesn't hold.");

            var report = warfront.Offensive("DSM", "RomainesBastion", "Malpais", 0f, 0);
            Assert.That(report, Is.Not.Null);
            Assert.That(report.AttackerForces, Has.Count.EqualTo(2), "The weakest unit should stay behind.");
            Assert.That(report.DefenderForces, Has.Count.EqualTo(2));
            Assert.That(report.Captured, Is.False, "A sector fell to a single battle.");
            // even a rout only takes one hold off
            var malpais = WarMath.MaxHold(server.ResolveDependency<IPrototypeManager>().Index<WarSectorPrototype>("Malpais"));
            Assert.That(report.HoldLeft, Is.EqualTo(report.Outcome switch
            {
                WarOutcome.DecisiveVictory or WarOutcome.CloseVictory => malpais - 1,
                _ => malpais,
            }));

            for (var i = 0; i < 60; i++)
            {
                warfront.ForceTurn();
            }

            var state = warfront.BuildState("DSM", true);
            Assert.That(state.Battles.Count, Is.GreaterThan(1), "Sixty turns and the armies never met.");
            Assert.That(state.Supply, Is.InRange(0, WarfrontSystem.SupplyCap));
            Assert.That(warfront.GetOre("DSM") + warfront.GetOre("NCWL"), Is.GreaterThan(0), "Holding mines paid nothing.");

            var capital = state.Sectors.Single(s => s.Id == "Chengridz");
            Assert.That(capital.Owner == "DSM" || !capital.Known, "A report from sixty turns ago was still good.");

            foreach (var sector in state.Sectors)
            {
                if (sector.Id == "Crescent")
                {
                    Assert.That(sector.Owner, Is.Null);
                    Assert.That(sector.Units, Is.Empty);
                }

                foreach (var unit in sector.Units)
                {
                    Assert.That(unit.Strength, Is.InRange(15, 100));
                }
            }

            warfront.ResetCampaign();
            treasury.Set("DSM", dsm);
            treasury.Set("NCWL", ncwl);
        });

        await pair.CleanReturnAsync();
    }

    // ships are built at a capital or yard, and fleets fight before anybody lands
    [Test]
    public async Task FleetsFightFirst()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var warfront = server.System<WarfrontSystem>();
        var protos = server.ResolveDependency<IPrototypeManager>();

        await server.WaitAssertion(() =>
        {
            warfront.ResetCampaign();
            var malpais = WarMath.MaxHold(protos.Index<WarSectorPrototype>("Malpais"));

            // a fleet over the militia, the army without ships gets nowhere
            for (var i = 0; i < 3; i++)
            {
                Assert.That(warfront.AddShip("Malpais", "Stern"), Is.True);
            }

            var report = warfront.Offensive("DSM", "RomainesBastion", "Malpais", 0f, 0);
            Assert.That(report, Is.Not.Null);
            Assert.That(report!.SpaceBattle, Is.True);
            Assert.That(report.SpaceWon, Is.False, "An army with no ships beat a fleet in orbit.");
            Assert.That(report.AttackerForces, Is.Empty, "Somebody landed under a hostile fleet.");
            Assert.That(report.HoldLeft, Is.EqualTo(malpais));

            for (var i = 0; i < WarMath.MaxShips; i++)
            {
                Assert.That(warfront.AddShip("RomainesBastion", "Suzerain"), Is.True);
            }

            Assert.That(warfront.AddShip("RomainesBastion", "Suzerain"), Is.False, "An orbit took more than its limit.");

            report = warfront.Offensive("DSM", "RomainesBastion", "Malpais", 0f, 0);
            Assert.That(report!.SpaceWon, Is.True);
            Assert.That(report.AttackerForces, Is.Not.Empty, "The fleet won but nobody landed.");
            Assert.That(warfront.BuildState(null, false).Sectors.Single(s => s.Id == "Malpais").Ships, Is.Empty,
                "A beaten militia fleet stayed in orbit.");

            // building
            warfront.ResetCampaign();
            warfront.AddSupply("DSM", 300);
            warfront.AddOre("DSM", 200);
            Assert.That(warfront.TryBuild("DSM", "KnightsMuster", "Khan", out _), Is.False, "Built a ship at a barracks.");
            Assert.That(warfront.TryBuild("DSM", "Edelheim", "Stern", out _), Is.False, "Built the other side's hull.");

            var supply = warfront.GetSupply("DSM");
            Assert.That(warfront.TryBuild("DSM", "Edelheim", "Khan", out var error), Is.True, error);
            Assert.That(warfront.GetSupply("DSM"), Is.EqualTo(supply - WarMath.ShipSupply(protos.Index<VesselPrototype>("Khan"))));
            var slip = warfront.BuildState("DSM", true).Building.Single().Id;

            var before = warfront.BuildState("DSM", true).Sectors.Single(s => s.Id == "Edelheim").ShipCount;
            warfront.ForceTurn();
            var state = warfront.BuildState("DSM", true);
            Assert.That(state.Building.Where(b => b.Id == slip), Is.Empty, "A one turn hull was still on the slip.");
            Assert.That(state.Sectors.Sum(s => s.Owner == "DSM" ? s.Ships.Count(ship => ship.Type == "Khan") : 0), Is.GreaterThan(0),
                "The finished ship went nowhere.");
            Assert.That(before, Is.GreaterThanOrEqualTo(0));

            // a capital ship takes most of what a side has, and there is only ever one
            warfront.ResetCampaign();
            warfront.AddSupply("DSM", 300);
            warfront.AddOre("DSM", 240);
            Assert.That(warfront.TryBuild("DSM", "Edelheim", "Suzerain", out error), Is.True, error);
            Assert.That(warfront.GetSupply("DSM"), Is.LessThan(100), "A Suzerain came cheap.");
            warfront.AddSupply("DSM", 300);
            warfront.AddOre("DSM", 240);
            Assert.That(warfront.TryBuild("DSM", "Edelheim", "Nemesis", out error), Is.False, "Two capital ships at once.");
            Assert.That(error, Is.EqualTo("warfront-error-flagship"));

            warfront.ResetCampaign();
        });

        await pair.CleanReturnAsync();
    }

    // a warship off the front: the order takes the ship and the soldiers, the crew comes aboard kitted, named and on air
    [Test]
    public async Task WarshipCrewComesAboard()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var crew = server.System<WarshipCrewSystem>();
        var warfront = server.System<WarfrontSystem>();
        var ops = server.System<FactionOpsSystem>();
        var minds = server.System<Content.Server.Mind.MindSystem>();
        var inventory = server.System<Content.Shared.Inventory.InventorySystem>();
        var session = server.PlayerMan.Sessions.Single();
        var tickRate = server.ResolveDependency<IGameTiming>().TickRate;

        EntityUid grid = default;
        EntityUid leader = default;
        EntityUid mindId = default;
        var bodies = new List<EntityUid>();

        await server.WaitAssertion(() =>
        {
            grid = SpawnGrid(server);
            leader = entMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, 1.5f, 0.5f));
            entMan.EnsureComponent<HullrotFactionComponent>(leader).Faction = "DSM";
            server.System<SharedGodmodeSystem>().EnableGodmode(leader);

            var character = server.ResolveDependency<IServerPreferencesManager>().GetPreferences(session.UserId).SelectedCharacter;
            server.System<MetaDataSystem>().SetEntityName(leader, character.Name);
            entMan.EnsureComponent<BankAccountComponent>(leader).Balance = 50000;
            var mind = minds.CreateMind(session.UserId, character.Name);
            mindId = mind.Owner;
            minds.TransferTo(mindId, leader);

            warfront.ResetCampaign();
            warfront.AddSupply("DSM", 100);
            var console = SpawnConsole(entMan, "DSMMainframeConsole", grid, 0.5f);
            var ship = warfront.BuildState("DSM", true).Sectors.Single(s => s.Id == "AsterwaldYards").Ships[0];
            var soldiers = warfront.SoldiersAt("DSM", "AsterwaldYards");
            var picks = new List<ShipCrewPick>
            {
                new() { Role = "Rifleman", Tier = "Elite" },
                new() { Role = "Machinegunner", Tier = "Standard" },
            };

            Assert.That(ops.TryStartDeployment(console, leader, "AsterwaldYards", ship.Id, picks.Take(1).ToList(), PaymentSource.Personal, out _),
                Is.False, "A two seat hull went out with one aboard.");
            Assert.That(ops.TryStartDeployment(console, leader, "AsterwaldYards", ship.Id, picks, PaymentSource.Personal, out var error),
                Is.True, error);
            Assert.That(warfront.GetShip("DSM", "AsterwaldYards", ship.Id), Is.Null, "The ship stayed on the front.");
            Assert.That(warfront.SoldiersAt("DSM", "AsterwaldYards"), Is.EqualTo(soldiers - picks.Count));
            // the bank goes by the profile balance, not the component
            var wealth = ((Content.Shared.Preferences.HumanoidCharacterProfile) character).BankBalance;
            Assert.That(entMan.GetComponent<BankAccountComponent>(leader).Balance, Is.EqualTo(wealth - 8000 - 3500));
            Assert.That(ops.Moves("DSM").Any(m => m.Kind == WarMoveKind.Warship), Is.True);

            // one on the way uses up a place this round, and the next has to wait
            Assert.That(ops.WarshipsLeft("DSM"), Is.EqualTo(WarMath.MaxWarshipsPerRound - 1));
            Assert.That(ops.DeployCooldown("DSM"), Is.GreaterThan(0));
            var second = warfront.BuildState("DSM", true).Sectors.Single(s => s.Id == "AsterwaldYards").Ships[0];
            Assert.That(ops.TryStartDeployment(console, leader, "AsterwaldYards", second.Id, picks, PaymentSource.Personal, out error),
                Is.False, "A second warship left straight after the first.");
            Assert.That(error, Is.EqualTo("faction-ops-error-cooldown"));
            Assert.That(warfront.GetShip("DSM", "AsterwaldYards", second.Id), Is.Not.Null, "A refused order still took the ship.");

            // past the wait the second goes, after that the round is full
            var clock = server.System<CampaignClockSystem>();
            clock.Skip(1000);
            Assert.That(ops.TryStartDeployment(console, leader, "AsterwaldYards", second.Id, picks, PaymentSource.Personal, out error),
                Is.True, error);
            clock.Skip(1000);
            Assert.That(warfront.AddShip("AsterwaldYards", ship.Type), Is.True);
            var third = warfront.BuildState("DSM", true).Sectors.Single(s => s.Id == "AsterwaldYards").Ships[0];
            Assert.That(ops.TryStartDeployment(console, leader, "AsterwaldYards", third.Id, picks, PaymentSource.Personal, out error),
                Is.False, "More warships came in than a round allows.");
            Assert.That(error, Is.EqualTo("warfront-error-warship-limit"));

            bodies = crew.SpawnCrew(grid, "DSM", session.UserId.ToString(), picks, ship.Name);
            Assert.That(bodies, Has.Count.EqualTo(2));

            foreach (var body in bodies)
            {
                var name = entMan.GetComponent<MetaDataComponent>(body).EntityName;
                Assert.That(name, Is.Not.EqualTo(entMan.GetComponent<MetaDataComponent>(body).EntityPrototype!.Name), "Crew kept the template name.");
                Assert.That(inventory.TryGetSlotEntity(body, "pocket1", out _), Is.True, "Crew without an air tank.");
                Assert.That(inventory.TryGetSlotEntity(body, "suitstorage", out var jet), Is.True, "The jetpack fell off.");
                Assert.That(entMan.GetComponent<MetaDataComponent>(jet!.Value).EntityPrototype!.ID, Is.EqualTo("JetpackSoldierAIFilled"));
            }

            Assert.That(inventory.TryGetSlotEntity(bodies[0], "outerClothing", out var suit), Is.True);
            Assert.That(entMan.GetComponent<MetaDataComponent>(suit!.Value).EntityPrototype!.ID, Is.EqualTo("ClothingOuterHardsuitImperialJuggernaut"));
            Assert.That(inventory.TryGetSlotEntity(bodies[0], "back", out var pack), Is.True);
            Assert.That(entMan.GetComponent<Robust.Shared.Containers.ContainerManagerComponent>(pack!.Value).Containers.Values
                .SelectMany(c => c.ContainedEntities)
                .Any(e => entMan.GetComponent<MetaDataComponent>(e).EntityPrototype?.ID == "SRMKhopesh"), Is.True, "The elite came without a blade.");

            // one helmet, the suit's own, and it is up
            Assert.That(inventory.TryGetSlotEntity(bodies[0], "head", out var helmet), Is.True, "The elite has no helmet up.");
            Assert.That(entMan.HasComponent<Content.Shared.Clothing.Components.AttachedClothingComponent>(helmet!.Value), Is.True,
                "A loose helmet instead of the hardsuit's own.");

            Assert.That(entMan.GetComponent<WarshipCrewComponent>(bodies[0]).Captain, Is.True, "The leader was never asked to take command.");
            Assert.That(entMan.HasComponent<Content.Server.Ghost.Roles.Components.GhostRoleComponent>(bodies[1]), Is.True);

            crew.Answer(bodies[0], true, session);
            Assert.That(session.AttachedEntity, Is.EqualTo(bodies[0]));
            Assert.That(entMan.HasComponent<Content.Shared.Bed.Sleep.SleepingComponent>(leader), Is.True, "The leader's own body stayed awake.");

            // nobody came for the other seat
            entMan.GetComponent<WarshipCrewComponent>(bodies[1]).Until = TimeSpan.Zero;
        });

        await server.WaitRunTicks(tickRate * 2);

        await server.WaitAssertion(() =>
        {
            Assert.That(entMan.HasComponent<Content.Server.Ghost.Roles.Components.GhostRoleComponent>(bodies[1]), Is.False);
            Assert.That(entMan.GetComponent<Content.Server._Crescent.NpcSquad.NpcSquadMemberComponent>(bodies[1]).Leader,
                Is.EqualTo(bodies[0]), "The crew nobody took didn't follow the captain.");

            var back = new WarshipReturnActionEvent { Performer = bodies[0] };
            entMan.EventBus.RaiseLocalEvent(bodies[0], back);
            Assert.That(session.AttachedEntity, Is.EqualTo(leader));
            Assert.That(entMan.HasComponent<Content.Shared.Bed.Sleep.SleepingComponent>(leader), Is.False);
            Assert.That(entMan.GetComponent<Content.Server._Crescent.NpcSquad.NpcSquadMemberComponent>(bodies[1]).Leader, Is.EqualTo(leader));
            Assert.That(entMan.GetComponent<Content.Server._Crescent.NpcSquad.NpcSquadMemberComponent>(bodies[0]).Leader, Is.EqualTo(leader));

            minds.TransferTo(mindId, null);
            warfront.ResetCampaign();
            entMan.DeleteEntity(entMan.GetComponent<TransformComponent>(grid).MapUid);
        });

        await pair.CleanReturnAsync();
    }

    // the real trip: a hull off the shipyard map sent to the home station, crew aboard holding its keys
    [Test]
    public async Task WarshipDocksWithKeys()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var protos = server.ResolveDependency<IPrototypeManager>();

        await server.WaitAssertion(() =>
        {
            var home = SpawnGrid(server);
            var config = protos.EnumeratePrototypes<Content.Server.Maps.GameMapPrototype>().First(map => map.Stations.Count > 0).Stations.Values.First();
            var station = server.System<Content.Server.Station.Systems.StationSystem>().InitializeNewStation(config, new[] { home });

            // the first shipyard console makes the map hulls are loaded on
            entMan.DeleteEntity(entMan.SpawnEntity("ComputerShipyard", new EntityCoordinates(home, 0.5f, 0.5f)));

            var hull = protos.Index<VesselPrototype>(server.System<WarfrontSystem>().FleetOf("DSM").First());
            Assert.That(server.System<Content.Server.Shipyard.ShipyardSystem>().TryDeliverWarship(station, hull, "DSM", "Test Warship", out var ship),
                Is.True, "The hull never left the yard.");
            Assert.That(entMan.GetComponent<MetaDataComponent>(ship!.Value).EntityName, Is.EqualTo("Test Warship"));
            Assert.That(entMan.HasComponent<Content.Shared.Shipyard.Components.ShuttleDeedComponent>(ship.Value), Is.False, "A warship came with a deed to sell it.");
            Assert.That(entMan.TryGetComponent<Content.Shared._Crescent.DynamicCodeHolderComponent>(ship.Value, out var gridCodes), Is.True, "The hull was never keyed.");

            var picks = new List<ShipCrewPick>
            {
                new() { Role = "Rifleman", Tier = "Veteran" },
                new() { Role = "Rifleman", Tier = "Standard" },
            };
            var bodies = server.System<WarshipCrewSystem>().SpawnCrew(ship.Value, "DSM", null, picks, "Test Warship");
            Assert.That(bodies, Has.Count.EqualTo(2));

            var ids = server.System<Content.Shared.Access.Systems.SharedIdCardSystem>();
            foreach (var body in bodies)
            {
                Assert.That(entMan.GetComponent<TransformComponent>(body).GridUid, Is.EqualTo(ship.Value), "Crew spawned off the ship.");
                Assert.That(ids.TryFindIdCard(body, out var card), Is.True);
                Assert.That(entMan.TryGetComponent<Content.Shared._Crescent.DynamicCodeHolderComponent>(card, out var keys) &&
                            gridCodes!.codes.IsSubsetOf(keys.codes), Is.True, "Crew can't open their own ship.");
            }

            foreach (var body in bodies)
            {
                entMan.DeleteEntity(body);
            }

            entMan.DeleteEntity(ship.Value);
            entMan.DeleteEntity(station);
            entMan.DeleteEntity(entMan.GetComponent<TransformComponent>(home).MapUid);
        });

        await pair.CleanReturnAsync();
    }

    // a corporation works the map from its headquarters outward, one network at a time
    [Test]
    public async Task CorporateAgentsSpreadFromHeadquarters()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var warfront = server.System<WarfrontSystem>();
        var protos = server.ResolveDependency<IPrototypeManager>();

        await server.WaitAssertion(() =>
        {
            warfront.ResetCampaign();
            Assert.That(warfront.IsCorporate("SHI"), Is.True);
            Assert.That(warfront.IsWarFaction("SHI"), Is.False);

            Assert.That(warfront.CanInfiltrate("SHI", "SurveyBelt", out _), Is.False, "Agents reached a sector nowhere near the headquarters.");
            Assert.That(warfront.CanInfiltrate("SHI", "CaravanAnchorage", out var error), Is.True, error);

            warfront.Infiltrated("SHI", "CaravanAnchorage");
            Assert.That(warfront.HasCell("SHI", "CaravanAnchorage"), Is.True);
            Assert.That(warfront.IntelLevel("SHI", "CaravanAnchorage"), Is.GreaterThanOrEqualTo(WarMath.IntelWorks));
            Assert.That(warfront.CanInfiltrate("SHI", "SurveyBelt", out error), Is.True, error);
            Assert.That(warfront.BuildState("DSM", true).Sectors.Single(s => s.Id == "CaravanAnchorage").Cell, Is.False,
                "Somebody else's network showed on our map.");

            // the corporate lanes are no shortcut for anybody
            Assert.That(WarMath.HopsFromCrescent(protos, "AsterwaldBelt"), Is.GreaterThan(2));
            Assert.That(warfront.HopsFromHome("DSM"), Is.LessThan(6));

            warfront.ResetCampaign();
            Assert.That(warfront.Cells("SHI"), Is.Empty);
        });

        await pair.CleanReturnAsync();
    }

    // an army a player sent off is not used by high command while it marches
    [Test]
    public async Task OrderedArmyStaysPut()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var ops = server.System<FactionOpsSystem>();
        var warfront = server.System<WarfrontSystem>();
        var clock = server.System<CampaignClockSystem>();
        var tickRate = server.ResolveDependency<IGameTiming>().TickRate;
        EntityUid grid = default;

        await server.WaitAssertion(() =>
        {
            grid = SpawnGrid(server);
            var console = SpawnConsole(entMan, "DSMMainframeConsole", grid, 0.5f);
            var leader = entMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, 1.5f, 0.5f));
            entMan.EnsureComponent<HullrotFactionComponent>(leader).Faction = "DSM";

            warfront.ResetCampaign();
            warfront.AddSupply("DSM", 300);
            Assert.That(ops.TryStartOffensive(console, leader, "RomainesBastion", "Malpais", 0, 1, 0, out var error), Is.True, error);

            for (var i = 0; i < 30; i++)
            {
                warfront.ForceTurn();
                Assert.That(warfront.BuildState("DSM", true).Battles
                    .Any(b => b.Attacker == "DSM" && b.From == "RomainesBastion"), Is.False,
                    "High command attacked with the army a player had ordered off.");
            }

            clock.Skip(4000);
        });

        await server.WaitRunTicks(tickRate * 3);

        await server.WaitAssertion(() =>
        {
            Assert.That(ops.OffensiveSources("DSM"), Is.Empty);
            warfront.ResetCampaign();
            entMan.DeleteEntity(entMan.GetComponent<TransformComponent>(grid).MapUid);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task OperationsLandAndPay()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entMan = server.EntMan;
        var ops = server.System<FactionOpsSystem>();
        var warfront = server.System<WarfrontSystem>();
        var treasury = server.System<FactionTreasurySystem>();
        var clock = server.System<CampaignClockSystem>();
        var tickRate = server.ResolveDependency<IGameTiming>().TickRate;

        EntityUid grid = default;
        Entity<TerritoryConsoleComponent> console = default;
        Entity<TerritoryConsoleComponent> office = default;
        EntityUid leader = default;
        EntityUid agent = default;
        var before = 0;

        await server.WaitAssertion(() =>
        {
            grid = SpawnGrid(server);
            console = SpawnConsole(entMan, "DSMMainframeConsole", grid, 0.5f);
            office = SpawnConsole(entMan, "SHIMainframeConsole", grid, -3.5f);

            leader = entMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, 1.5f, 0.5f));
            entMan.EnsureComponent<HullrotFactionComponent>(leader).Faction = "DSM";
            server.System<SharedGodmodeSystem>().EnableGodmode(leader);

            agent = entMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, -2.5f, 0.5f));
            entMan.EnsureComponent<HullrotFactionComponent>(agent).Faction = "SHI";
            server.System<SharedGodmodeSystem>().EnableGodmode(agent);
            entMan.EnsureComponent<BankAccountComponent>(agent).Balance = 100_000;

            warfront.ResetCampaign();
            warfront.AddSupply("DSM", 300);
            warfront.AddOre("DSM", 70);
            before = treasury.Get("DSM");

            Assert.That(ops.TryStart(console, agent, "Reinforce", FactionOpsShared.Home, PaymentSource.Faction, 0, 1, 0, out _),
                Is.False, "An outsider ordered the Empire's reinforcements.");
            Assert.That(ops.TryStart(console, leader, "TradeRun", FactionOpsShared.Independents, PaymentSource.Faction, 0, 1, 0, out _),
                Is.False, "A military faction ran a corporate operation.");

            Assert.That(ops.TryStart(console, leader, "Reinforce", FactionOpsShared.Home, PaymentSource.Faction, 0, 1, 0, out var error),
                Is.True, error);
            Assert.That(ops.TryStart(console, leader, "Reinforce", FactionOpsShared.Home, PaymentSource.Faction, 0, 1, 0, out _),
                Is.False, "No cooldown.");
            entMan.EnsureComponent<BankAccountComponent>(leader).Balance = 200_000;
            Assert.That(ops.TryStart(console, leader, "ArmsShipment", null, PaymentSource.Personal, 0, 1, 0, out _),
                Is.False, "An arms shipment went out empty.");
            Assert.That(ops.TryStart(console, leader, "ArmsShipment", null, PaymentSource.Personal, 0, 1, 0, out _, null,
                new List<string> { "ArmsDSMPistol", "ArmsDSMPistol", "ArmsDSMPistol", "ArmsDSMPistol" }), Is.False, "Four guns on one shipment.");
            Assert.That(ops.TryStart(console, leader, "ArmsShipment", null, PaymentSource.Personal, 0, 1, 0, out _, null,
                new List<string> { "ArmsNCWLHeavyMachineGun" }), Is.False, "The Empire ordered off the League's list.");
            Assert.That(ops.TryStart(console, leader, "ArmsShipment", null, PaymentSource.Personal, 0, 1, 0, out error, null,
                new List<string> { "ArmsDSMRifle", "ArmsDSMRifle", "ArmsMarksman" }), Is.True, error);
            Assert.That(entMan.GetComponent<BankAccountComponent>(leader).Balance, Is.EqualTo(200_000 - 18_000 * 2 - 70_000));
            // the marksman rifle is the slowest gun in that crate
            var armsState = ops.BuildState(console, leader);
            var armsBase = armsState.Offers.First(o => o.Id == "ArmsShipment").Duration;
            Assert.That(armsState.Active.First(o => o.Proto == "ArmsShipment").SecondsLeft,
                Is.InRange(armsBase + 150 - 2, armsBase + 150), "Heavy guns came as fast as pistols.");
            Assert.That(ops.TryStart(console, leader, "Funding", null, PaymentSource.Faction, 0, 1, 0, out error), Is.True, error);
            Assert.That(ops.TryStart(console, leader, "OreShipment", null, PaymentSource.Faction, 0, 1, 0, out error), Is.True, error);
            Assert.That(warfront.GetOre("DSM"), Is.EqualTo(10));
            Assert.That(ops.TryStartInfiltration(console, leader, "Harbin", 0, 1, 0, out error), Is.True, error);
            Assert.That(ops.TryStartInfiltration(console, leader, "Harbin", 0, 1, 0, out _), Is.False, "Two lots of agents into one sector.");
            Assert.That(warfront.GetSupply("DSM"), Is.EqualTo(300 - 25 - 20 - 40 - 10));
            Assert.That(ops.BuildState(console, leader).Active, Has.Count.EqualTo(5));
            Assert.That(warfront.BuildState("DSM", true).Infiltrating, Is.EquivalentTo(new[] { "Harbin" }));

            Assert.That(ops.TryStart(office, agent, "Embezzle", "DSM", PaymentSource.Personal, 0, 1, 0, out _),
                Is.False, "Robbed a faction with nobody on shift and no intel.");
            Assert.That(ops.TryStart(office, agent, "TradeRun", FactionOpsShared.Independents, PaymentSource.Personal, 0, 1, 0, out error),
                Is.True, error);
            Assert.That(entMan.GetComponent<BankAccountComponent>(agent).Balance, Is.EqualTo(95_000));

            clock.Skip(700);
        });

        await server.WaitRunTicks(tickRate * 12);

        await server.WaitAssertion(() =>
        {
            Assert.That(ops.BuildState(console, leader).Active, Is.Empty);
            Assert.That(ops.BuildState(office, agent).Active, Is.Empty);
            Assert.That(ops.BuildState(office, agent).Log, Has.Count.GreaterThanOrEqualTo(2));
            Assert.That(treasury.Get("DSM"), Is.EqualTo(before + 10000)
                // plus the operations duty when it happens to be up, the leader here has no account to take it
                .Or.EqualTo(before + 18000));

            var soldiers = 0;
            var query = entMan.AllEntityQueryEnumerator<TerritoryGarrisonSoldierComponent>();
            while (query.MoveNext(out _, out var soldier))
            {
                if (soldier.Faction == "DSM")
                    soldiers++;
            }

            Assert.That(soldiers, Is.EqualTo(3));

            var crates = new List<EntityUid>();
            var ore = 0;
            var metas = entMan.AllEntityQueryEnumerator<MetaDataComponent>();
            while (metas.MoveNext(out var uid, out var meta))
            {
                if (meta.EntityPrototype?.ID == "CrateFactionArms")
                    crates.Add(uid);
                else if (meta.EntityPrototype?.ID == "CrateFactionOreShipment")
                    ore++;
            }

            Assert.That(crates, Has.Count.EqualTo(1));

            // three guns and two magazines for each
            var inside = entMan.GetComponent<EntityStorageComponent>(crates[0]).Contents.ContainedEntities
                .Select(e => entMan.GetComponent<MetaDataComponent>(e).EntityPrototype?.ID)
                .ToList();
            Assert.That(inside.Count(id => id == "WeaponRifleMiller"), Is.EqualTo(2));
            Assert.That(inside.Count(id => id == "WeaponRifleHalyadMarksman"), Is.EqualTo(1));
            Assert.That(inside.Count(id => id == "MagazineLightRifle"), Is.EqualTo(4));
            Assert.That(inside.Count(id => id == "MagazineHeavyRifle"), Is.EqualTo(2));
            Assert.That(ore, Is.EqualTo(2));

            treasury.Set("DSM", before);
            clock.Skip(4000);
            warfront.ResetCampaign();
            entMan.DeleteEntity(entMan.GetComponent<TransformComponent>(grid).MapUid);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task RetinueServesBetweenMissions()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var ops = server.System<FactionOpsSystem>();
        var retinue = server.System<RetinueSystem>();
        var warfront = server.System<WarfrontSystem>();
        var clock = server.System<CampaignClockSystem>();
        var tickRate = server.ResolveDependency<IGameTiming>().TickRate;
        var session = server.PlayerMan.Sessions.Single();
        var key = $"{session.UserId}|DSM";

        EntityUid grid = default;
        Entity<TerritoryConsoleComponent> console = default;
        EntityUid noble = default;
        RetinueNpcData npc = default!;

        await server.WaitAssertion(() =>
        {
            grid = SpawnGrid(server);
            entMan.EnsureComponent<PoliticalMapStationComponent>(grid).Faction = "DSM";
            console = SpawnConsole(entMan, "DSMMainframeConsole", grid, 0.5f);

            noble = entMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, 1.5f, 0.5f));
            entMan.EnsureComponent<HullrotFactionComponent>(noble).Faction = "DSM";
            server.System<SharedGodmodeSystem>().EnableGodmode(noble);

            // the bank writes the balance to the selected character, so the body has to be that character
            var character = server.ResolveDependency<IServerPreferencesManager>().GetPreferences(session.UserId).SelectedCharacter;
            server.System<MetaDataSystem>().SetEntityName(noble, character.Name);
            entMan.EnsureComponent<BankAccountComponent>(noble).Balance = 100_000;
            server.PlayerMan.SetAttachedEntity(session, noble);

            warfront.ResetCampaign();
            warfront.AddSupply("DSM", 100);

            Assert.That(retinue.Act(noble, new RetinueUiMessageEvent(RetinueAction.Recruit, 0, "RetinueFieldAgent"), out _),
                Is.False, "A noble house hired a corporate agent.");
            Assert.That(retinue.Act(noble, new RetinueUiMessageEvent(RetinueAction.Recruit, 0, "RetinueRifleman"), out var error),
                Is.True, error);
            Assert.That(entMan.GetComponent<BankAccountComponent>(noble).Balance, Is.EqualTo(96_000));

            npc = retinue.GetData(key)!.Npcs.Single();
            Assert.That(retinue.Act(noble, new RetinueUiMessageEvent(RetinueAction.UpgradeWeapon, npc.Id), out error), Is.True, error);
            Assert.That(npc.Weapon, Is.EqualTo(1));
            Assert.That(retinue.Act(noble, new RetinueUiMessageEvent(RetinueAction.Mission, npc.Id, "RetinueRaid"), out _),
                Is.False, "A recruit went on a veteran's mission.");
            Assert.That(retinue.Act(noble, new RetinueUiMessageEvent(RetinueAction.Mission, npc.Id, "RetinuePatrol"), out _),
                Is.False, "Went on patrol nowhere.");
            Assert.That(retinue.Act(noble, new RetinueUiMessageEvent(RetinueAction.Mission, npc.Id, "RetinuePatrol", 0, "Chengridz"), out _),
                Is.False, "Patrolled the League's capital as if it were ours.");
            Assert.That(npc.Status, Is.EqualTo(RetinueStatus.Idle));
            Assert.That(retinue.Act(noble, new RetinueUiMessageEvent(RetinueAction.Mission, npc.Id, "RetinueDrill"), out error),
                Is.True, error);
            Assert.That(npc.Status, Is.EqualTo(RetinueStatus.Mission));
            Assert.That(retinue.Act(noble, new RetinueUiMessageEvent(RetinueAction.Summon, npc.Id), out _),
                Is.False, "Called in somebody who is away.");

            clock.Skip(901);
        });

        await server.WaitRunTicks(tickRate * 4);

        await server.WaitAssertion(() =>
        {
            Assert.That(npc.Status, Is.EqualTo(RetinueStatus.Idle));
            Assert.That(npc.Xp + npc.Level * 100, Is.GreaterThan(100), "The drill taught nothing.");

            // a fresh turn clock, so high command does not move before the army gets there
            warfront.ResetCampaign();
            warfront.AddSupply("DSM", 100);
            Assert.That(ops.TryStartOffensive(console, noble, "RomainesBastion", "Malpais", 1, 1, 0, out var error), Is.True, error);
            var request = ops.GetRequests("DSM").Single();
            Assert.That(retinue.Act(noble, new RetinueUiMessageEvent(RetinueAction.Lend, npc.Id, null, request.OpId), out error),
                Is.True, error);
            Assert.That(npc.Status, Is.EqualTo(RetinueStatus.Lent));
            Assert.That(ops.GetRequests("DSM"), Is.Empty, "The request stayed open with every place taken.");

            clock.Skip(FactionOpsSystem.MusterSeconds + 1);
        });

        await server.WaitRunTicks(tickRate * 3);
        await server.WaitPost(() => clock.Skip(700));
        await server.WaitRunTicks(tickRate * 3);

        await server.WaitAssertion(() =>
        {
            Assert.That(npc.Status, Is.Not.EqualTo(RetinueStatus.Lent), "The lent soldier never came home.");
            var battle = warfront.BuildState("DSM", true).Battles.First(b => b.Commanders == 1);
            Assert.That(battle.Sector, Is.EqualTo("Malpais"));

            // a lost battle may have left them wounded
            clock.Skip(2000);
        });

        await server.WaitRunTicks(tickRate * 4);

        await server.WaitAssertion(() =>
        {
            // a lost battle can kill, then somebody new takes the place
            if (!retinue.GetData(key)!.Npcs.Contains(npc))
            {
                Assert.That(retinue.Act(noble, new RetinueUiMessageEvent(RetinueAction.Recruit, 0, "RetinueRifleman"), out var hired), Is.True, hired);
                npc = retinue.GetData(key)!.Npcs.Single();
            }

            Assert.That(npc.Status, Is.EqualTo(RetinueStatus.Idle));
            Assert.That(retinue.Act(noble, new RetinueUiMessageEvent(RetinueAction.Summon, npc.Id), out var error), Is.True, error);
            Assert.That(npc.Status, Is.EqualTo(RetinueStatus.Deployed));
        });

        await server.WaitRunTicks(tickRate * 7);

        await server.WaitAssertion(() =>
        {
            var companions = new List<EntityUid>();
            var query = entMan.AllEntityQueryEnumerator<RetinueCompanionComponent>();
            while (query.MoveNext(out var uid, out _))
            {
                companions.Add(uid);
            }

            Assert.That(companions, Has.Count.EqualTo(1));
            Assert.That(entMan.GetComponent<MetaDataComponent>(companions[0]).EntityName, Does.Contain(npc.Name));

            Assert.That(retinue.Act(noble, new RetinueUiMessageEvent(RetinueAction.Recall, npc.Id), out var error), Is.True, error);
            Assert.That(npc.Status, Is.EqualTo(RetinueStatus.Recovering));

            Assert.That(retinue.Act(noble, new RetinueUiMessageEvent(RetinueAction.Dismiss, npc.Id), out error), Is.True, error);
            Assert.That(retinue.GetData(key)!.Npcs, Is.Empty);

            warfront.ResetCampaign();
            server.PlayerMan.SetAttachedEntity(session, null);
            entMan.DeleteEntity(entMan.GetComponent<TransformComponent>(grid).MapUid);
        });

        await pair.CleanReturnAsync();
    }

    // one player's spies go after another: level, standing, cooldowns, the roster cap and the money all hold up
    [Test]
    public async Task PersonalOperationsAreHard()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var retinue = server.System<RetinueSystem>();
        var clock = server.System<CampaignClockSystem>();
        var tickRate = server.ResolveDependency<IGameTiming>().TickRate;
        var victimSession = server.PlayerMan.Sessions.Single();
        var victimUser = victimSession.UserId.ToString();

        ICommonSession spySession = default!;
        EntityUid grid = default;
        EntityUid hideout = default;
        EntityUid victim = default;
        EntityUid spy = default;
        var key = string.Empty;

        bool Personal(RetinueNpcData npc, string op, string target, out string? error)
        {
            return retinue.Act(spy, new RetinueUiMessageEvent(RetinueAction.Personal, npc.Id, op, target: target), out error);
        }

        await server.WaitAssertion(() =>
        {
            grid = SpawnGrid(server);

            victim = entMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, 1.5f, 0.5f));
            entMan.EnsureComponent<HullrotFactionComponent>(victim).Faction = "DSM";
            server.System<SharedGodmodeSystem>().EnableGodmode(victim);
            var character = server.ResolveDependency<IServerPreferencesManager>().GetPreferences(victimSession.UserId).SelectedCharacter;
            server.System<MetaDataSystem>().SetEntityName(victim, character.Name);
            entMan.EnsureComponent<BankAccountComponent>(victim).Balance = 50_000;
            server.PlayerMan.SetAttachedEntity(victimSession, victim);

            hideout = SpawnGrid(server);
            spySession = server.PlayerMan.CreateAndAddSession(new NetUserId(Guid.NewGuid()), "spymaster");
            spy = entMan.SpawnEntity("MobHuman", new EntityCoordinates(hideout, 0.5f, 0.5f));
            entMan.EnsureComponent<HullrotFactionComponent>(spy).Faction = "SHI";
            server.System<SharedGodmodeSystem>().EnableGodmode(spy);
            entMan.EnsureComponent<BankAccountComponent>(spy).Balance = 100_000;
            server.PlayerMan.SetAttachedEntity(spySession, spy);
            key = $"{spySession.UserId}|SHI";

            Assert.That(retinue.Act(spy, new RetinueUiMessageEvent(RetinueAction.Recruit, 0, "RetinueSleeper"), out var error), Is.True, error);
            Assert.That(retinue.Act(spy, new RetinueUiMessageEvent(RetinueAction.Recruit, 0, "RetinueAnalyst"), out error), Is.True, error);
            Assert.That(retinue.Act(spy, new RetinueUiMessageEvent(RetinueAction.Recruit, 0, "RetinueAnalyst"), out _),
                Is.False, "A third person on the roster.");

            var data = retinue.GetData(key)!;
            var sleeper = data.Npcs[0];
            var analyst = data.Npcs[1];

            Assert.That(Personal(sleeper, "PersonalDossier", victimUser, out _), Is.False, "A raw recruit ran surveillance.");
            sleeper.Level = analyst.Level = 10;
            sleeper.Kit = analyst.Kit = 3;
            Assert.That(Personal(sleeper, "PersonalAssassination", victimUser, out _), Is.False, "Murder with no standing.");
            Assert.That(Personal(sleeper, "PersonalDossier", spySession.UserId.ToString(), out _), Is.False, "Spied on themselves.");

            data.Merit = 1000;
            Assert.That(Personal(sleeper, "PersonalDossier", victimUser, out error), Is.True, error);
            Assert.That(Personal(analyst, "PersonalDossier", victimUser, out _), Is.False, "No cooldown.");
            Assert.That(Personal(analyst, "PersonalTheft", victimUser, out error), Is.True, error);
            Assert.That(sleeper.Status, Is.EqualTo(RetinueStatus.Mission));
            Assert.That(entMan.GetComponent<BankAccountComponent>(spy).Balance, Is.EqualTo(100_000 - 8000 - 4500 - 1500 - 5000));

            // a made up session has no connection, the server trips over it while ticking. and a body somebody
            // left still changes owner-only state, which the test client then gets as an empty entity state
            server.PlayerMan.SetAttachedEntity(spySession, null);
            server.PlayerMan.RemoveSession(spySession);
            entMan.DeleteEntity(spy);

            clock.Skip(800);
        });

        await server.WaitRunTicks(tickRate * 4);

        await server.WaitAssertion(() =>
        {
            var data = retinue.GetData(key)!;
            Assert.That(data.Npcs.All(n => n.Status != RetinueStatus.Mission), "Somebody never came back.");

            // whatever the dice said, the money adds up: a tenth of the account or nothing
            Assert.That(data.Coffers, Is.EqualTo(0).Or.EqualTo(5000));
            Assert.That(entMan.GetComponent<BankAccountComponent>(victim).Balance + data.Coffers, Is.EqualTo(50_000));

            // tried once, the victim is on guard for a while whoever comes next
            spySession = server.PlayerMan.CreateAndAddSession(spySession.UserId, "spymaster");
            spy = entMan.SpawnEntity("MobHuman", new EntityCoordinates(hideout, 0.5f, 0.5f));
            entMan.EnsureComponent<HullrotFactionComponent>(spy).Faction = "SHI";
            server.PlayerMan.SetAttachedEntity(spySession, spy);
            data.Cooldowns.Clear();
            if (data.Npcs.FirstOrDefault(n => n.Status == RetinueStatus.Idle) is { } free)
            {
                Assert.That(Personal(free, "PersonalTheft", victimUser, out var error), Is.False);
                Assert.That(error, Is.EqualTo("retinue-error-personal-shielded"));
            }

            server.PlayerMan.SetAttachedEntity(victimSession, null);
            server.PlayerMan.SetAttachedEntity(spySession, null);
            server.PlayerMan.RemoveSession(spySession);
            entMan.DeleteEntity(entMan.GetComponent<TransformComponent>(grid).MapUid);
            entMan.DeleteEntity(entMan.GetComponent<TransformComponent>(hideout).MapUid);
        });

        await pair.CleanReturnAsync();
    }

    // a player and their retinue do the work, the pay, the standing and the round end list follow
    [Test]
    public async Task DutiesPayWhoDidThem()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entMan = server.EntMan;
        var duties = server.System<FactionDutySystem>();
        var retinue = server.System<RetinueSystem>();
        var warfront = server.System<WarfrontSystem>();
        var treasury = server.System<FactionTreasurySystem>();
        var mobState = server.System<Content.Shared.Mobs.Systems.MobStateSystem>();
        var session = server.PlayerMan.Sessions.Single();
        var key = $"{session.UserId}|DSM";

        await server.WaitAssertion(() =>
        {
            var grid = SpawnGrid(server);
            var noble = entMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, 1.5f, 0.5f));
            entMan.EnsureComponent<HullrotFactionComponent>(noble).Faction = "DSM";
            server.System<SharedGodmodeSystem>().EnableGodmode(noble);

            var character = server.ResolveDependency<IServerPreferencesManager>().GetPreferences(session.UserId).SelectedCharacter;
            server.System<MetaDataSystem>().SetEntityName(noble, character.Name);
            var bank = entMan.EnsureComponent<BankAccountComponent>(noble);
            bank.Balance = 1000;
            server.PlayerMan.SetAttachedEntity(session, noble);

            warfront.ResetCampaign();
            var before = treasury.Get("DSM");
            var supply = warfront.GetSupply("DSM");

            Assert.That(duties.Assign("DSM", "NoSuchDuty"), Is.False);
            Assert.That(duties.Assign("Nobody", "DutyHunt"), Is.False);
            Assert.That(duties.Assign("DSM", "DutyHunt"), Is.True);
            Assert.That(duties.GetDuties("DSM", session.UserId), Has.Count.EqualTo(3));

            // one of ours dying is no kill for the duty
            var friend = entMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, 0.5f, 1.5f));
            mobState.ChangeMobState(friend, Content.Shared.Mobs.MobState.Dead, origin: noble);
            Assert.That(duties.GetDuties("DSM", session.UserId).First(d => d.Proto == "DutyHunt").Progress, Is.EqualTo(0));

            // nor is a mouse
            var mouse = entMan.SpawnEntity("MobMouse", new EntityCoordinates(grid, 0.5f, -1.5f));
            mobState.ChangeMobState(mouse, Content.Shared.Mobs.MobState.Dead, origin: noble);
            Assert.That(duties.GetDuties("DSM", session.UserId).First(d => d.Proto == "DutyHunt").Progress, Is.EqualTo(0));

            var companion = entMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, 2.5f, 0.5f));
            var owned = entMan.EnsureComponent<RetinueCompanionComponent>(companion);
            owned.OwnerKey = key;
            owned.Npc = 1;

            for (var i = 0; i < 10; i++)
            {
                var hunter = entMan.SpawnEntity("MobSoldierAIDerelictHunter", new EntityCoordinates(grid, -2.5f, 0.5f));
                // the last few are the retinue's
                mobState.ChangeMobState(hunter, Content.Shared.Mobs.MobState.Dead, origin: i < 7 ? noble : companion);

                if (i == 4)
                {
                    var mine = duties.GetDuties("DSM", session.UserId).First(d => d.Proto == "DutyHunt");
                    Assert.That(mine.Progress, Is.EqualTo(5));
                    Assert.That(mine.Mine, Is.EqualTo(5));
                    // dead twice is still one kill
                    mobState.ChangeMobState(hunter, Content.Shared.Mobs.MobState.Dead, origin: noble);
                    Assert.That(duties.GetDuties("DSM", session.UserId).First(d => d.Proto == "DutyHunt").Progress, Is.EqualTo(5));
                }
            }

            Assert.That(duties.GetDuties("DSM", session.UserId).Any(d => d.Proto == "DutyHunt"), Is.False, "a finished duty stayed on the list");
            Assert.That(bank.Balance, Is.EqualTo(1000 + 6000));
            Assert.That(treasury.Get("DSM"), Is.EqualTo(before + 2000));
            Assert.That(warfront.GetSupply("DSM"), Is.EqualTo(Math.Min(300, supply + 15)));
            Assert.That(retinue.GetData(key)!.Merit, Is.EqualTo(60));

            Assert.That(duties.Assign("DSM", "DutyTrade"), Is.True);
            var sold = new TradeGoodSoldEvent(noble, 5000);
            entMan.EventBus.RaiseEvent(EventSource.Local, ref sold);
            Assert.That(bank.Balance, Is.EqualTo(7000), "paid before the goal");
            sold = new TradeGoodSoldEvent(noble, 5000);
            entMan.EventBus.RaiseEvent(EventSource.Local, ref sold);
            Assert.That(bank.Balance, Is.EqualTo(7000 + 4000));
            Assert.That(retinue.GetData(key)!.Merit, Is.EqualTo(100));
            Assert.That(RetinueShared.RankOf(retinue.GetData(key)!.Merit), Is.EqualTo(1));

            var purse = treasury.Get("DSM");
            Assert.That(duties.Assign("DSM", "DutyDepot"), Is.True);
            duties.Advance("DSM", FactionDutyKind.DepotSales, null, 4000);
            Assert.That(treasury.Get("DSM"), Is.EqualTo(purse + 4000));

            var end = new Content.Server.GameTicking.RoundEndTextAppendEvent();
            entMan.EventBus.RaiseEvent(EventSource.Local, end);
            Assert.That(end.Text, Does.Contain("DSM: 3"));
            Assert.That(end.Text, Does.Contain(character.Name));
            Assert.That(end.Text, Does.Contain("10000"));

            retinue.GetData(key)!.Merit = 0;
            treasury.Set("DSM", before);
            warfront.ResetCampaign();
            server.PlayerMan.SetAttachedEntity(session, null);
            entMan.DeleteEntity(entMan.GetComponent<TransformComponent>(grid).MapUid);
        });

        await pair.CleanReturnAsync();
    }

    internal static EntityUid SpawnGrid(RobustIntegrationTest.ServerIntegrationInstance server)
    {
        var mapSystem = server.System<SharedMapSystem>();
        var plating = server.ResolveDependency<ITileDefinitionManager>()["Plating"];

        mapSystem.CreateMap(out var mapId);
        var grid = mapSystem.CreateGridEntity(mapId);
        for (var x = -6; x <= 6; x++)
        {
            for (var y = -6; y <= 6; y++)
            {
                mapSystem.SetTile(grid, new Vector2i(x, y), new Tile(plating.TileId));
            }
        }

        return grid.Owner;
    }

    // everybody of the faction may command it, the test mobs carry no ID
    [Test]
    public async Task DutiesPayTheFaction()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var duties = server.System<FactionDutySystem>();
        var treasury = server.System<FactionTreasurySystem>();
        var protos = server.ResolveDependency<Robust.Shared.Prototypes.IPrototypeManager>();

        await server.WaitAssertion(() =>
        {
            Assert.That(duties.GetDuties("Nobody", null), Is.Empty);

            var list = duties.GetDuties("DSM", null);
            Assert.That(list, Has.Count.EqualTo(3));
            Assert.That(list.Select(duty => duty.Proto).Distinct().Count(), Is.EqualTo(3));

            var proto = protos.Index<Content.Shared._Crescent.FactionOps.FactionDutyPrototype>(list[0].Proto);
            var before = treasury.Get("DSM");

            duties.Advance("DSM", proto.Kind, null, proto.Goal - 1);

            Assert.That(duties.GetDuties("DSM", null).First(duty => duty.Proto == proto.ID).Progress, Is.EqualTo(proto.Goal - 1));
            duties.Advance("DSM", proto.Kind, null);

            // nobody to pay, so the whole purse goes to the faction
            Assert.That(treasury.Get("DSM"), Is.GreaterThanOrEqualTo(before + proto.Reward + proto.Treasury));
            Assert.That(duties.GetDuties("DSM", null), Has.Count.EqualTo(3));

            Assert.That(Content.Shared._Crescent.Retinue.RetinueShared.RankOf(149), Is.EqualTo(1));
            Assert.That(Content.Shared._Crescent.Retinue.RetinueShared.RankOf(5000), Is.EqualTo(4));
            Assert.That(Content.Shared._Crescent.Retinue.RetinueShared.Price(5000, 4), Is.EqualTo(4000));

            treasury.Set("DSM", before);
            server.System<WarfrontSystem>().ResetCampaign();
        });

        await pair.CleanReturnAsync();
    }

    internal static Entity<TerritoryConsoleComponent> SpawnConsole(IEntityManager entMan, string proto, EntityUid grid, float x)
    {
        var uid = entMan.SpawnEntity(proto, new EntityCoordinates(grid, x, 3.5f));
        var console = entMan.GetComponent<TerritoryConsoleComponent>(uid);
        console.CommandAccess.Clear();
        return (uid, console);
    }
}
