using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Content.Server._Crescent.Territory;
using Content.Server.Solar.Components;
using Content.Server.Solar.EntitySystems;
using Content.Shared._Crescent.HullrotFaction;
using Content.Shared._Crescent.Territory;
using Content.Shared.Interaction;
using Content.Shared.Maps;
using Content.Shared.Solar;
using Content.Shared.Stacks;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;

namespace Content.IntegrationTests.Tests._Crescent;

[TestFixture]
public sealed class PersistentPoiSolarTest
{
    [Test]
    public async Task SolarsBuildAndTrackOnTheirOwnGrid()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var map = await pair.CreateTestMap();
        var entMan = server.EntMan;
        var mapSystem = server.System<SharedMapSystem>();
        var silos = server.System<PersistentPoiSiloSystem>();
        var solar = server.System<PowerSolarSystem>();
        var plating = server.ResolveDependency<ITileDefinitionManager>()["Plating"];

        EntityUid grid = default;
        EntityUid other = default;
        EntityUid otherPanel = default;
        EntityUid console = default;

        await server.WaitAssertion(() =>
        {
            var gridEnt = mapSystem.CreateGridEntity(map.MapId);
            grid = gridEnt.Owner;
            for (var x = 0; x < 12; x++)
            {
                for (var y = 0; y < 3; y++)
                {
                    mapSystem.SetTile(gridEnt, new Vector2i(x, y), new Tile(plating.TileId));
                }
            }

            var territory = entMan.EnsureComponent<PersistentPoiGridComponent>(grid);
            territory.Owner = "DSM";
            territory.Level = 1;
            territory.ProtectedCenter = new Vector2(6.5f, 0.5f);
            territory.ProtectedRadius = 0.6f;

            var user = entMan.SpawnEntity("MobHuman", new EntityCoordinates(grid, 6.5f, 1.5f));
            entMan.EnsureComponent<HullrotFactionComponent>(user).Faction = "DSM";
            entMan.EnsureComponent<PersistentPoiBuilderComponent>(user);

            var silo = entMan.SpawnEntity("PersistentPoiMaterialSilo", new EntityCoordinates(grid, 1.5f, 1.5f));
            Load(entMan, user, silo, "SheetSteel", 30);
            Load(entMan, user, silo, "SheetGlass", 30);
            Load(entMan, user, silo, "SheetUGlass", 10);
            Load(entMan, user, silo, "CableApcStack", 30);

            var stored = entMan.GetComponent<PersistentPoiMaterialSiloComponent>(silo).Stored;
            Assert.That(stored.GetValueOrDefault("UraniumGlass"), Is.EqualTo(10), "the silo refused uranium glass");

            Assert.That(silos.TryBuild(user, "PersistentPoiSolarPanelUranium", new EntityCoordinates(grid, 3.5f, 0.5f), Direction.South), Is.True);
            Assert.That(silos.TryBuild(user, "PersistentPoiSolarTracker", new EntityCoordinates(grid, 5.5f, 0.5f), Direction.South), Is.True);
            Assert.That(silos.TryBuild(user, "PersistentPoiCableTerminal", new EntityCoordinates(grid, 8.5f, 0.5f), Direction.East), Is.True);
            Assert.That(silos.TryBuild(user, "PersistentPoiSolarConsole", new EntityCoordinates(grid, 10.5f, 0.5f), Direction.South), Is.True);

            // a second grid nobody has a console or tracker on
            var otherEnt = mapSystem.CreateGridEntity(map.MapId);
            other = otherEnt.Owner;
            entMan.System<SharedTransformSystem>().SetWorldPosition(other, new Vector2(0, 50));
            mapSystem.SetTile(otherEnt, Vector2i.Zero, new Tile(plating.TileId));
            otherPanel = entMan.SpawnEntity("SolarPanel", new EntityCoordinates(other, 0.5f, 0.5f));
        });

        await server.WaitRunTicks(300);

        await server.WaitAssertion(() =>
        {
            var panel = AnchoredAt(entMan, mapSystem, grid, new Vector2i(3, 0), "SolarPanelUraniumPersistentPoi");
            Assert.That(panel, Is.Not.EqualTo(EntityUid.Invalid), "no uranium panel");
            Assert.That(AnchoredAt(entMan, mapSystem, grid, new Vector2i(5, 0), "SolarTrackerPersistentPoi"), Is.Not.EqualTo(EntityUid.Invalid), "no tracker");
            Assert.That(AnchoredAt(entMan, mapSystem, grid, new Vector2i(8, 0), "CableTerminalPersistentPoi"), Is.Not.EqualTo(EntityUid.Invalid), "no terminal");
            console = AnchoredAt(entMan, mapSystem, grid, new Vector2i(10, 0), "ComputerSolarControlPersistentPoi");
            Assert.That(console, Is.Not.EqualTo(EntityUid.Invalid), "no solar console");

            var solarGrid = entMan.GetComponent<SolarGridComponent>(grid);
            Assert.That(solarGrid.Tracking, Is.True);
            var off = (entMan.GetComponent<TransformComponent>(panel).WorldRotation - solar.TowardsSun).Reduced();
            Assert.That(Math.Abs(off.Theta), Is.LessThan(0.1), "the tracker did not turn the panel to the sun");

            Assert.That(entMan.HasComponent<SolarGridComponent>(other), Is.False, "the other grid picked up the tracker");

            // the tracker wins over the console
            entMan.EventBus.RaiseLocalEvent(console, new SolarControlConsoleAdjustMessage { Rotation = Angle.FromDegrees(90), AngularVelocity = Angle.Zero });
            Assert.That(solarGrid.TargetVelocity, Is.EqualTo(solar.SunAngularVelocity));

            var tracker = AnchoredAt(entMan, mapSystem, grid, new Vector2i(5, 0), "SolarTrackerPersistentPoi");
            entMan.DeleteEntity(tracker);
        });

        await server.WaitRunTicks(300);

        await server.WaitAssertion(() =>
        {
            var solarGrid = entMan.GetComponent<SolarGridComponent>(grid);
            Assert.That(solarGrid.Tracking, Is.False);

            var before = entMan.GetComponent<TransformComponent>(otherPanel).WorldRotation;
            entMan.EventBus.RaiseLocalEvent(console, new SolarControlConsoleAdjustMessage { Rotation = Angle.FromDegrees(90), AngularVelocity = Angle.Zero });
            Assert.That(solarGrid.TargetRotation.Degrees, Is.EqualTo(90).Within(0.01));
            Assert.That(solar.TargetPanelRotation, Is.EqualTo(Angle.Zero), "the console turned the global panels");
            Assert.That(entMan.GetComponent<TransformComponent>(otherPanel).WorldRotation, Is.EqualTo(before));
        });

        await pair.CleanReturnAsync();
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
