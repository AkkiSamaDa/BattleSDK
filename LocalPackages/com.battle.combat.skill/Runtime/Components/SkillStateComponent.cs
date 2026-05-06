using Unity.Entities;
using Battle.Core;

namespace Battle.Combat.Skill
{
    public enum SkillPhase : byte
    {
        Idle     = 0,
        Casting  = 1,
        Cooldown = 2,   // reserved; see CooldownBufferElement for per-skill CD tracking
    }

    public struct SkillStateComponent : IComponentData
    {
        public int        ActiveSkillId;  // skill currently being cast (0 = none)
        public SkillPhase Phase;
        public fp         PhaseTimer;     // seconds remaining in current phase
    }
}
