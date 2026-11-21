using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Server._Crescent.PoliticalMap;
using Content.Server._Crescent.Taxation;
using Content.Server._Crescent.Territory;
using Content.Server.Power.EntitySystems;
using Content.Server.Shuttles.Components;
using Content.Server.VendingMachines;
using Content.Shared._Crescent.HullrotFaction;
using Content.Shared._Crescent.PoliticalMap;
using Content.Shared._Crescent.Territory;
using Content.Shared.Interaction;
using Content.Shared.Maps;
using Content.Shared.Stacks;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._Crescent;

[TestFixture]
public sealed class TerritoryInfrastructureTest
{
    private static readonly (string Recipe, string Entity)[] FloorRecipes =
    [
        ("PersistentPoiHydroponicsTray", "HydroponicsTrayPersistentPoi"),
        ("PersistentPoiWaterTank", "WaterTankPersistentPoi"),
        ("PersistentPoiSeedExtractor", "SeedExtractorPersistentPoi"),
        ("PersistentPoiSeedVendor", "VendingMachineSeedsPersistentPoi"),
        ("PersistentPoiNutriVendor", "VendingMachineNutriPersistentPoi"),
        ("PersistentPoiChefVend", "VendingMachineChefvendPersistentPoi"),
        ("PersistentPoiMicrowave", "KitchenMicrowavePersistentPoi"),
        ("PersistentPoiReagentGrinder", "KitchenReagentGrinderPersistentPoi"),
        ("PersistentPoiMedVendor", "VendingMachineMedicalPersistentPoi"),
        ("PersistentPoiStasisBed", "StasisBedPersistentPoi"),
        ("PersistentPoiBlastDoor", "BlastDoorPersistentPoi"),
        ("PersistentPoiShutters", "ShuttersNormalPersistentPoi"),
        ("PersistentPoiFirelock", "FirelockPersistentPoi"),
        ("PersistentPoiFirelockGlass", "FirelockGlassPersistentPoi"),
        ("PersistentPoiOxygenCanister", "OxygenCanisterPersistentPoi"),
        ("PersistentPoiNitrogenCanister", "NitrogenCanisterPersistentPoi"),
        ("PersistentPoiGasMixer", "GasMixerPersistentPoi"),
        ("PersistentPoiGasFilter", "GasFilterPersistentPoi"),
        ("PersistentPoiGasPressurePump", "GasPressurePumpPersistentPoi"),
        ("PersistentPoiSupplyDepot", "TerritorySupplyDepot"),
        ("PersistentPoiSensorArray", "TerritorySensorArray"),
    ];

    [Test]
    public async Task EveryNewWorkGoesUpFromTheSilo()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var mapSystem = server.System<SharedMapSystem>();
        var silos = server.System<PersistentPoiSiloSystem>();
        var plating = server.ResolveDependency<ITileDefinitionManager>()["Plating"];

        EntityUid grid = default;
        EntityUid depot = default;

        await server.WaitAssertion(() =>
        {
            var gridEnt = mapSystem.CreateGridEntity(map.MapId);
            grid = gridEnt.Owner;
            for (var x = 0; x < 26; x++)
            {
                for (var y = 0; y < 3; y++)
                {
                    mapSystem.SetTile(gridEnt, new Vector2i(x, y), new Tile(plating.TileId));
                }
            }

            var territory = entMan.EnsureComponent<PersistentPoiGridComponent>(grid);
            territory.Owner = "DSM";
            territory.Level = 3;
            territory.ProtectedCenter = new Vector2(0.5f, 0.5f);
            territory.ProtectedRadius = 0.6f;

            var user = entMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, 12.5f, 2.5f));
            entMan.EnsureComponent<HullrotFactionComponent>(user).Faction = "DSM";
            entMan.EnsureComponent<PersistentPoiBuilderComponent>(user);

            var silo = entMan.SpawnEntity("PersistentPoiMaterialSilo", new EntityCoordinates(grid, 13.5f, 2.5f));
            for (var i = 0; i < 8; i++)
            {
                Load(entMan, user, silo, "SheetSteel", 30);
            }

            Load(entMan, user, silo, "SheetGlass", 30);
            Load(entMan, user, silo, "CableApcStack", 30);
            Load(entMan, user, silo, "CableApcStack", 30);
            Load(entMan, user, silo, "IngotSilver", 20);
            Load(entMan, user, silo, "SheetPlasteel", 30);

            for (var i = 0; i < FloorRecipes.Length; i++)
            {
                Assert.That(silos.TryBuild(user, FloorRecipes[i].Recipe, new EntityCoordinates(grid, 1.5f + i, 0.5f), Direction.South),
                    Is.True, $"the silo would not start {FloorRecipes[i].Recipe}");
            }
        });

        await server.WaitRunTicks(600);

        await server.WaitAssertion(() =>
        {
            for (var i = 0; i < FloorRecipes.Length; i++)
            {
                var built = AnchoredAt(entMan, mapSystem, grid, new Vector2i(1 + i, 0), FloorRecipes[i].Entity);
                Assert.That(built, Is.Not.EqualTo(EntityUid.Invalid), $"{FloorRecipes[i].Entity} never went up");
            }

            // the wall-mounted two need a wall for the menu, so only check they spawn cleanly
            foreach (var proto in new[] { "SignalButtonPersistentPoi", "VendingMachineWallMedicalPersistentPoi" })
            {
                var spawned = entMan.SpawnEntity(proto, new EntityCoordinates(grid, 5.5f, 2.5f));
                Assert.That(entMan.HasComponent<PersistentPoiStructureComponent>(spawned), Is.True);
                entMan.DeleteEntity(spawned);
            }

            depot = AnchoredAt(entMan, mapSystem, grid, new Vector2i(1 + FloorRecipes.Length - 2, 0), "TerritorySupplyDepot");

            // what the depot takes goes to the holder
            var treasury = server.System<FactionTreasurySystem>();
            var before = treasury.Get("DSM");
            var paid = new VendingMachinePaidEvent(EntityUid.Invalid, 250);
            entMan.EventBus.RaiseLocalEvent(depot, ref paid);
            Assert.That(treasury.Get("DSM"), Is.EqualTo(before + 250));
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task SensorsAndNetworkReadTheHexes()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var mapSystem = server.System<SharedMapSystem>();
        var xforms = server.System<SharedTransformSystem>();
        var politicalMap = server.System<PoliticalMapSystem>();
        var plating = server.ResolveDependency<ITileDefinitionManager>()["Plating"];
        var regionId = $"integration-test-{Guid.NewGuid():N}";
        var campaign = $"InfraTest{Guid.NewGuid():N}";

        EntityUid grid = default;

        await server.WaitPost(() => server.System<TerritoryProfileSystem>().SetProfile(campaign, null));
        await server.WaitAssertion(() =>
        {
            var layout = politicalMap.GetData().Layout;
            var center = layout.CenterOf(0, 0);

            var gridEnt = mapSystem.CreateGridEntity(map.MapId);
            grid = gridEnt.Owner;
            xforms.SetWorldPosition(grid, center);
            for (var x = -3; x <= 3; x++)
            {
                for (var y = -3; y <= 3; y++)
                {
                    mapSystem.SetTile(gridEnt, new Vector2i(x, y), new Tile(plating.TileId));
                }
            }

            var flag = entMan.CreateEntityUninitialized("PersistentCaptureRegionFlag", new EntityCoordinates(grid, 0.5f, 0.5f));
            entMan.GetComponent<PersistentCaptureRegionComponent>(flag).RegionId = regionId;
            entMan.InitializeAndStartEntity(flag);

            // two neighbouring hexes DSM rules through a station, one NCWL
            var neighbours = PoliticalHexLayout.Neighbours(0, 0).ToList();
            Station(entMan, mapSystem, xforms, map.MapId, layout.CenterOf(neighbours[0].Q, neighbours[0].R), "DSM");
            Station(entMan, mapSystem, xforms, map.MapId, layout.CenterOf(neighbours[3].Q, neighbours[3].R), "DSM");
            Station(entMan, mapSystem, xforms, map.MapId, layout.CenterOf(neighbours[4].Q, neighbours[4].R), "NCWL");

            // a ship close by in the same hex, and one two hexes away
            Ship(entMan, mapSystem, xforms, map.MapId, center + new Vector2(300f, 0f), "Close Ship");
            Ship(entMan, mapSystem, xforms, map.MapId, layout.CenterOf(2, 0), "Far Ship");

            var sensor = entMan.SpawnEntity("TerritorySensorArray", new EntityCoordinates(grid, 2.5f, 2.5f));
            server.System<PowerReceiverSystem>().SetNeedsPower(sensor, false);
        });

        await server.WaitRunTicks(2);
        await server.WaitAssertion(() =>
            Assert.That(server.System<PersistentCaptureRegionSystem>().SetOwner(regionId, "DSM"), Is.True));

        // power nets only settle every half second
        await server.WaitRunTicks(60);

        await server.WaitAssertion(() =>
        {
            politicalMap.Refresh();

            Assert.That(politicalMap.CountNetworkHexes(grid, "DSM"), Is.EqualTo(2));
            Assert.That(server.System<PersistentPoiProductionSystem>().GetNetworkHexes(grid), Is.EqualTo(2));

            var contacts = server.System<TerritorySensorArraySystem>().Scan();
            Assert.That(contacts.ContainsKey("DSM"), Is.True, "the sensor array did not count for its holder");
            Assert.That(contacts["DSM"].Select(c => c.Name), Is.EquivalentTo(new[] { "Close Ship" }));
            Assert.That(contacts.ContainsKey("NCWL"), Is.False);
            Assert.That(server.System<TerritorySensorArraySystem>().HasWorkingSensor(grid), Is.True);
            Assert.That(server.System<TerritorySensorArraySystem>().HasWorkingSensor(map.Grid), Is.False);

            server.System<TerritoryProfileSystem>().ArchiveProfile(campaign);
            server.System<TerritoryProfileSystem>().SetProfile(TerritoryProfileSystem.DefaultProfile, null);
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task RaidDropsAndPaysWhenBeatenOff()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var mapSystem = server.System<SharedMapSystem>();
        var raids = server.System<TerritoryRaidSystem>();
        var plating = server.ResolveDependency<ITileDefinitionManager>()["Plating"];
        var regionId = $"integration-test-{Guid.NewGuid():N}";
        var campaign = $"RaidTest{Guid.NewGuid():N}";

        EntityUid grid = default;
        var before = 0;

        await server.WaitPost(() => server.System<TerritoryProfileSystem>().SetProfile(campaign, null));
        await server.WaitAssertion(() =>
        {
            var gridEnt = mapSystem.CreateGridEntity(map.MapId);
            grid = gridEnt.Owner;
            for (var x = -6; x <= 6; x++)
            {
                for (var y = -6; y <= 6; y++)
                {
                    mapSystem.SetTile(gridEnt, new Vector2i(x, y), new Tile(plating.TileId));
                }
            }

            var flag = entMan.CreateEntityUninitialized("PersistentCaptureRegionFlag", new EntityCoordinates(grid, 0.5f, 0.5f));
            entMan.GetComponent<PersistentCaptureRegionComponent>(flag).RegionId = regionId;
            entMan.InitializeAndStartEntity(flag);
        });

        await server.WaitRunTicks(2);

        await server.WaitAssertion(() =>
        {
            Assert.That(raids.TryStartRaid(grid), Is.EqualTo(0), "unheld ground got raided");

            Assert.That(server.System<PersistentCaptureRegionSystem>().SetOwner(regionId, "DSM"), Is.True);
            server.System<PersistentPoiProgressionSystem>().SetLevel(regionId, 2);
            Assert.That(raids.TryStartRaid(grid), Is.EqualTo(3));
            Assert.That(raids.TryStartRaid(grid), Is.EqualTo(0), "a second raid stacked on the first");
            Assert.That(raids.CountRaiders(regionId), Is.EqualTo(3), "pods in the air should count");
            before = server.System<FactionTreasurySystem>().Get("DSM");
        });

        var tickRate = server.ResolveDependency<IGameTiming>().TickRate;
        await server.WaitRunTicks((int) (tickRate * (TerritoryRaidSystem.FallDelay + 8)));

        await server.WaitAssertion(() =>
        {
            var raiders = new List<EntityUid>();
            var query = entMan.AllEntityQueryEnumerator<TerritoryRaiderComponent, TransformComponent>();
            while (query.MoveNext(out var uid, out _, out var xform))
            {
                Assert.That(xform.MapUid, Is.EqualTo(entMan.GetComponent<TransformComponent>(grid).MapUid));
                Assert.That(entMan.HasComponent<TerritoryGarrisonSoldierComponent>(uid), Is.False, "a raider joined the garrison");
                raiders.Add(uid);
            }

            Assert.That(raiders, Has.Count.EqualTo(3));

            raids.CheckActive();
            Assert.That(raids.IsRaided(grid), Is.True, "the raid ended with the raiders still standing");

            // two get blown off into space, they dont hold the raid open
            var mapUid = entMan.GetComponent<TransformComponent>(grid).MapUid!.Value;
            var xforms = server.System<SharedTransformSystem>();
            xforms.SetCoordinates(raiders[0], new EntityCoordinates(mapUid, 200f, 200f));
            xforms.SetCoordinates(raiders[1], new EntityCoordinates(mapUid, -200f, 200f));
            raids.CheckActive();
            Assert.That(raids.IsRaided(grid), Is.True, "the raid ended with one raider still on the ground");

            entMan.DeleteEntity(raiders[2]);

            raids.CheckActive();
            Assert.That(raids.IsRaided(grid), Is.False);
            Assert.That(server.System<FactionTreasurySystem>().Get("DSM"),
                Is.EqualTo(before + 3 * TerritoryRaidSystem.BountyPerRaider)
                    // the repel duty may be up too, and with nobody online its purse goes to the faction
                    .Or.EqualTo(before + 3 * TerritoryRaidSystem.BountyPerRaider + 8000));

            server.System<TerritoryProfileSystem>().ArchiveProfile(campaign);
            server.System<TerritoryProfileSystem>().SetProfile(TerritoryProfileSystem.DefaultProfile, null);
        });

        await pair.CleanReturnAsync();
    }

    private static void Station(IEntityManager entMan, SharedMapSystem maps, SharedTransformSystem xforms, MapId map,
        Vector2 position, string faction)
    {
        var grid = maps.CreateGridEntity(map);
        xforms.SetWorldPosition(grid, position);
        maps.SetTile(grid, Vector2i.Zero, new Tile(1));
        entMan.EnsureComponent<PoliticalMapStationComponent>(grid).Faction = faction;
    }

    private static void Ship(IEntityManager entMan, SharedMapSystem maps, SharedTransformSystem xforms, MapId map,
        Vector2 position, string name)
    {
        var grid = maps.CreateGridEntity(map);
        xforms.SetWorldPosition(grid, position);
        maps.SetTile(grid, Vector2i.Zero, new Tile(1));
        entMan.System<MetaDataSystem>().SetEntityName(grid, name);
        var shuttle = entMan.EnsureComponent<ShuttleComponent>(grid);
        shuttle.Enabled = true;
        shuttle.ThrustDirections = DirectionFlag.North;
    }

    private static void Load(IEntityManager entMan, EntityUid user, EntityUid silo, string stack, int count)
    {
        var item = entMan.SpawnEntity(stack, entMan.GetComponent<TransformComponent>(user).Coordinates);
        entMan.System<SharedStackSystem>().SetCount(item, count);
        var ev = new InteractUsingEvent(user, item, silo, entMan.GetComponent<TransformComponent>(silo).Coordinates);
        entMan.EventBus.RaiseLocalEvent(silo, ev);
    }

    private static EntityUid AnchoredAt(IEntityManager entMan, SharedMapSystem maps, EntityUid grid, Vector2i tile, string proto)
    {
        var mapGrid = entMan.GetComponent<MapGridComponent>(grid);
        return maps.GetAnchoredEntities(grid, mapGrid, tile)
            .FirstOrDefault(e => entMan.GetComponent<MetaDataComponent>(e).EntityPrototype?.ID == proto);
    }
}
