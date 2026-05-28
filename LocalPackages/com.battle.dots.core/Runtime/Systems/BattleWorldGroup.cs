using Unity.Entities;

namespace Battle.Core
{
    // Root system group for all deterministic simulation systems.
    // DisableAutoCreation: driven manually by BattleWorldImpl.Step() only.
    [DisableAutoCreation]
    public partial class BattleWorldGroup : ComponentSystemGroup { }

    [DisableAutoCreation]
    [UpdateInGroup(typeof(BattleWorldGroup))]
    public partial class PreSimulationGroup : ComponentSystemGroup { }

    [DisableAutoCreation]
    [UpdateInGroup(typeof(BattleWorldGroup))]
    [UpdateAfter(typeof(PreSimulationGroup))]
    public partial class MovementGroup : ComponentSystemGroup { }

    [DisableAutoCreation]
    [UpdateInGroup(typeof(BattleWorldGroup))]
    [UpdateAfter(typeof(MovementGroup))]
    public partial class CombatGroup : ComponentSystemGroup { }

    // ── CombatGroup sub-phases (cross-module execution ordering) ─────────
    // Skill → Hitbox → Damage → Buff within each tick.

    [DisableAutoCreation]
    [UpdateInGroup(typeof(CombatGroup))]
    public partial class CombatSkillGroup : ComponentSystemGroup { }

    [DisableAutoCreation]
    [UpdateInGroup(typeof(CombatGroup))]
    [UpdateAfter(typeof(CombatSkillGroup))]
    public partial class CombatHitboxGroup : ComponentSystemGroup { }

    [DisableAutoCreation]
    [UpdateInGroup(typeof(CombatGroup))]
    [UpdateAfter(typeof(CombatHitboxGroup))]
    public partial class CombatDamageGroup : ComponentSystemGroup { }

    [DisableAutoCreation]
    [UpdateInGroup(typeof(CombatGroup))]
    [UpdateAfter(typeof(CombatDamageGroup))]
    public partial class CombatBuffGroup : ComponentSystemGroup { }

    // Runs at the end of BattleWorldGroup: event collection, snapshot build.
    [DisableAutoCreation]
    [UpdateInGroup(typeof(BattleWorldGroup), OrderLast = true)]
    public partial class PostSimulationGroup : ComponentSystemGroup { }
}
