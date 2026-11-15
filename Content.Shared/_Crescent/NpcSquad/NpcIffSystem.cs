using Content.Shared._Crescent.HullrotFaction;
using Content.Shared.Mech.Components;
using Content.Shared.Mobs.Components;
using Content.Shared.NPC.Components;
using Content.Shared.NPC.Systems;

namespace Content.Shared._Crescent.NpcSquad;

/// <inheritdoc cref="NpcIffComponent"/>
public sealed class NpcIffSystem : EntitySystem
{
    [Dependency] private readonly NpcFactionSystem _npcFaction = default!;

    private EntityQuery<NpcIffComponent> _iffQuery;
    private EntityQuery<MobStateComponent> _mobQuery;
    private EntityQuery<MechComponent> _mechQuery;
    private EntityQuery<NpcFactionMemberComponent> _factionQuery;
    private EntityQuery<HullrotFactionComponent> _hullrotQuery;
    private EntityQuery<FactionExceptionComponent> _exceptionQuery;

    public override void Initialize()
    {
        base.Initialize();

        _iffQuery = GetEntityQuery<NpcIffComponent>();
        _mobQuery = GetEntityQuery<MobStateComponent>();
        _mechQuery = GetEntityQuery<MechComponent>();
        _factionQuery = GetEntityQuery<NpcFactionMemberComponent>();
        _hullrotQuery = GetEntityQuery<HullrotFactionComponent>();
        _exceptionQuery = GetEntityQuery<FactionExceptionComponent>();
    }

    /// <summary>
    /// Whether a round fired by <paramref name="shooter"/> should fly through <paramref name="other"/>.
    /// </summary>
    /// <remarks>
    /// Called for every projectile contact, so it bails out on the cheap checks first. Only mobs and mechs
    /// are ever let through: walls, windows and cover still stop a friendly round exactly as they would anyone's.
    /// </remarks>
    public bool ShouldPassThrough(EntityUid? shooter, EntityUid other)
    {
        if (shooter is not { } npc || npc == other)
            return false;

        if (!_iffQuery.TryComp(npc, out var iff) || !_mobQuery.HasComp(other) && !_mechQuery.HasComp(other))
            return false;

        if (iff.HitsOnlyHostiles && !IsHostile(npc, other))
            return true;

        return IsFriendly((npc, iff), other);
    }

    private bool IsHostile(EntityUid npc, EntityUid other)
    {
        if (_mechQuery.TryComp(other, out var mech) && !_factionQuery.HasComp(other))
            return mech.PilotSlot?.ContainedEntity is { } pilot && IsHostile(npc, pilot);

        if (_exceptionQuery.TryComp(npc, out var exception) && _npcFaction.GetHostiles((npc, exception)).Contains(other))
            return true;

        return _factionQuery.TryComp(npc, out var own) && _npcFaction.IsMemberOfAny(other, own.HostileFactions);
    }

    /// <summary>
    /// Whether <paramref name="other"/> is on the same side as <paramref name="npc"/>: its squad, its NPC
    /// factions, or a player whose Hullrot faction is one of them - unless the NPC has been set on them
    /// specifically, as it is on a friend who shot it (NpcFriendlyFireRetaliation).
    /// </summary>
    public bool IsFriendly(Entity<NpcIffComponent?> npc, EntityUid other)
    {
        if (npc.Owner == other)
            return true;

        if (_exceptionQuery.TryComp(npc, out var exception)
            && _npcFaction.GetHostiles((npc.Owner, exception)).Contains(other))
        {
            return false;
        }

        // An ordinary mech is only a vehicle: it is on whichever side its pilot is, and on nobody's when empty.
        // Faction combat mechs carry an NPC faction of their own and are judged on that like anyone else.
        if (_mechQuery.TryComp(other, out var mech) && !_factionQuery.HasComp(other))
            return mech.PilotSlot?.ContainedEntity is { } pilot && IsFriendly(npc, pilot);

        if (_iffQuery.Resolve(npc, ref npc.Comp, false) && npc.Comp.SquadLeader is { } leader)
        {
            if (other == leader)
                return true;

            if (_iffQuery.TryComp(other, out var otherIff) && otherIff.SquadLeader == leader)
                return true;
        }

        // HullrotFaction is the authoritative player allegiance and the NPC faction is only a mirror of it,
        // so check it directly too - same reasoning as the anti-boarder targeting in NPCUtilitySystem.
        if (_hullrotQuery.TryComp(other, out var hullrot)
            && !string.IsNullOrWhiteSpace(hullrot.Faction)
            && _npcFaction.IsMember(npc.Owner, hullrot.Faction.Trim()))
        {
            return true;
        }

        return _npcFaction.IsEntityFriendly(npc.Owner, other);
    }
}
