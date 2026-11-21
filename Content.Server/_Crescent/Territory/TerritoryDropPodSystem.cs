using System.Numerics;
using Content.Server._Crescent.NpcSquad;
using Content.Server.Storage.EntitySystems;
using Content.Shared._Crescent.Territory;
using Content.Shared.Camera;
using Robust.Server.Audio;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Spawners;
using Robust.Shared.Timing;

namespace Content.Server._Crescent.Territory;

public sealed class TerritoryDropPodSystem : EntitySystem
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly MetaDataSystem _metaData = default!;
    [Dependency] private readonly NpcMercenarySystem _mercenaries = default!;
    [Dependency] private readonly NpcSquadSystem _squad = default!;
    [Dependency] private readonly SharedCameraRecoilSystem _recoil = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly EntityStorageSystem _storage = default!;

    private static readonly EntProtoId Pod = "TerritoryDropPod";

    private const float ShakeRange = 8f;

    private readonly List<EntityUid> _landing = new();

    public EntityUid Launch(EntityCoordinates target, EntProtoId soldier, string faction, string regionId, bool escort,
        EntityUid? recruiter = null, float delay = 0f)
    {
        var uid = Spawn(Pod, target);
        var pod = Comp<TerritoryDropPodComponent>(uid);
        pod.LandAt = _timing.CurTime + TimeSpan.FromSeconds(delay + pod.FallTime);
        Dirty(uid, pod);

        var payload = EnsureComp<TerritoryDropPodPayloadComponent>(uid);
        payload.Soldier = soldier;
        payload.Faction = faction;
        payload.RegionId = regionId;
        payload.Escort = escort;
        payload.Recruiter = recruiter;
        return uid;
    }

    public EntityUid LaunchRaider(EntityCoordinates target, EntProtoId raider, string regionId, float delay)
    {
        var uid = Launch(target, raider, string.Empty, regionId, false, delay: delay);
        Comp<TerritoryDropPodPayloadComponent>(uid).Raider = true;
        return uid;
    }

    public EntityUid LaunchCargo(EntityCoordinates target, EntProtoId cargo, float delay = 0f, List<EntProtoId>? contents = null)
    {
        var uid = Launch(target, cargo, string.Empty, string.Empty, false, null, delay);
        var payload = Comp<TerritoryDropPodPayloadComponent>(uid);
        payload.Cargo = true;
        if (contents != null)
            payload.Contents = contents;

        return uid;
    }

    public EntityUid LaunchAssault(EntityCoordinates target, EntProtoId soldier, string faction, float delay = 0f)
    {
        var uid = Launch(target, soldier, faction, string.Empty, false, null, delay);
        Comp<TerritoryDropPodPayloadComponent>(uid).Assault = true;
        return uid;
    }

    public EntityUid LaunchCompanion(EntityCoordinates target, EntProtoId soldier, string faction, EntityUid recruiter,
        string owner, int npc)
    {
        var uid = Launch(target, soldier, faction, string.Empty, true, recruiter);
        var payload = Comp<TerritoryDropPodPayloadComponent>(uid);
        payload.RetinueOwner = owner;
        payload.RetinueNpc = npc;
        return uid;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<TerritoryDropPodComponent>();
        while (query.MoveNext(out var uid, out var pod))
        {
            if (!pod.Landed && now >= pod.LandAt)
                _landing.Add(uid);
        }

        foreach (var uid in _landing)
        {
            Land(uid);
        }

        _landing.Clear();
    }

    private void Land(EntityUid uid)
    {
        var pod = Comp<TerritoryDropPodComponent>(uid);
        pod.Landed = true;
        Dirty(uid, pod);
        EnsureComp<TimedDespawnComponent>(uid).Lifetime = pod.Linger;

        var coords = Transform(uid).Coordinates;
        _audio.PlayPvs(pod.LandSound, uid);
        Spawn("EffectSparks", coords);
        Shake(uid);

        if (!TryComp<TerritoryDropPodPayloadComponent>(uid, out var payload))
            return;

        var soldier = Spawn(payload.Soldier, coords);

        // off first, or this pod still counts against the recruiter's squad room below
        RemComp<TerritoryDropPodPayloadComponent>(uid);

        if (payload.Raider)
        {
            EnsureComp<TerritoryRaiderComponent>(soldier).RegionId = payload.RegionId;
            return;
        }

        if (payload.Cargo || payload.Assault || payload.RetinueOwner != null)
        {
            foreach (var item in payload.Contents)
            {
                var thing = Spawn(item, coords);
                if (!_storage.Insert(thing, soldier))
                    _transform.SetCoordinates(thing, coords);
            }

            if (payload.Assault)
                RemComp<NpcSquadRecruitableComponent>(soldier);

            if (payload.RetinueOwner is { } owner)
            {
                var recruiter = payload.Recruiter is { } who && !TerminatingOrDeleted(who) ? who : (EntityUid?) null;
                if (recruiter != null)
                    _squad.TryRecruit(recruiter.Value, soldier);

                var ev = new RetinueCompanionLandedEvent(soldier, owner, payload.RetinueNpc, recruiter);
                RaiseLocalEvent(ref ev);
            }

            return;
        }

        var marker = EnsureComp<TerritoryGarrisonSoldierComponent>(soldier);
        marker.Faction = payload.Faction;
        marker.RegionId = payload.RegionId;
        marker.Escort = payload.Escort;
        marker.Recruiter = payload.Escort ? payload.Recruiter : null;

        if (!payload.Escort)
        {
            // holds its post instead of following somebody off on a raid
            RemComp<NpcSquadRecruitableComponent>(soldier);
            _metaData.SetEntityName(soldier, Loc.GetString("territory-garrison-soldier-name", ("name", Name(soldier))));
        }
        else if (payload.Recruiter is { } recruiter && !TerminatingOrDeleted(recruiter))
        {
            if (HasComp<NpcMercenaryComponent>(soldier))
                _mercenaries.Hire(recruiter, soldier);
            else
                _squad.TryRecruit(recruiter, soldier);
        }
    }

    private void Shake(EntityUid pod)
    {
        var epicenter = _transform.GetMapCoordinates(pod);
        var players = EntityQueryEnumerator<ActorComponent, TransformComponent>();
        while (players.MoveNext(out var player, out _, out var xform))
        {
            if (xform.MapID != epicenter.MapId)
                continue;

            var delta = epicenter.Position - _transform.GetWorldPosition(xform);
            var distance = delta.Length();
            if (distance >= ShakeRange)
                continue;

            if (distance < 0.01f)
                delta = new Vector2(0.01f, 0f);

            _recoil.KickCamera(player, -delta.Normalized() * 3f * (1f - distance / ShakeRange));
        }
    }
}
