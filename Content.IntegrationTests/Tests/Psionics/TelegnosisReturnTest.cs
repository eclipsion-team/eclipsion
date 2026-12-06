using System.Linq;
using Content.Client.Actions;
using Content.Server.Abilities.Psionics;
using Content.Server.Mind;
using Content.Shared.Abilities.Psionics;
using Content.Shared.Actions;
using Content.Shared.Actions.Events;
using Content.Shared.Mind;
using Content.Shared.Psionics;
using Robust.Server.Player;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests.Psionics;

[TestFixture]
public sealed class TelegnosisReturnTest
{
    // Bug report: a latent psion took Veil Sight, projected out and could not get back into their body.
    [Test]
    public async Task ProjectionCanReturnToBody()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        var server = pair.Server;
        var client = pair.Client;
        var map = await pair.CreateTestMap();

        var entMan = server.EntMan;
        var session = server.ResolveDependency<IPlayerManager>().Sessions.Single();
        EntityUid body = default;
        EntityUid mindId = default;

        await server.WaitAssertion(() =>
        {
            var prototypes = server.ResolveDependency<IPrototypeManager>();
            var mindSys = server.System<MindSystem>();

            body = entMan.SpawnEntity("MobHuman", map.GridCoords);
            mindId = mindSys.CreateMind(session.UserId, "test");
            mindSys.TransferTo(mindId, body);

            var psionic = entMan.EnsureComponent<PsionicComponent>(body);
            server.System<PsionicAbilitiesSystem>().InitializePsionicPower(body,
                prototypes.Index<PsionicPowerPrototype>("TelegnosisPower"), psionic);

            var ev = new TelegnosisPowerActionEvent { Performer = body };
            entMan.EventBus.RaiseLocalEvent(body, ev);
            Assert.That(ev.Handled, Is.True, "telegnosis did not fire");
        });

        await pair.RunTicksSync(10);

        EntityUid projection = default;
        await server.WaitAssertion(() =>
        {
            var mind = entMan.GetComponent<MindComponent>(mindId);
            projection = mind.OwnedEntity!.Value;
            Assert.That(projection, Is.Not.EqualTo(body));
            Assert.That(session.AttachedEntity, Is.EqualTo(projection));
            Assert.That(entMan.HasComponent<TelegnosticProjectionComponent>(projection));

            // the projection must not show its own fake tree with a free point
            var projPsionic = entMan.GetComponent<PsionicComponent>(projection);
            Assert.That(projPsionic.SkillTreeAction, Is.Null);
            Assert.That(projPsionic.SkillPoints, Is.Zero);
        });

        await pair.RunSeconds(7);

        // press the return action from the client like a player would
        await client.WaitPost(() =>
        {
            var cActions = client.System<ActionsSystem>();
            var local = client.Session!.AttachedEntity!.Value;
            var ret = cActions.GetActions(local)
                .Where(a => a.Comp is InstantActionComponent { Event: MindSwapPowerReturnActionEvent })
                .ToList();
            Assert.That(ret, Has.Count.EqualTo(1), "client does not see the return action");
            cActions.TriggerAction(ret[0].Id, ret[0].Comp);
        });

        await pair.RunTicksSync(10);

        await server.WaitAssertion(() =>
        {
            var mind = entMan.GetComponent<MindComponent>(mindId);
            Assert.That(mind.OwnedEntity, Is.EqualTo(body), "mind did not return to body");
            Assert.That(entMan.HasComponent<MindSwappedComponent>(body), Is.False);
        });

        await pair.CleanReturnAsync();
    }
}
