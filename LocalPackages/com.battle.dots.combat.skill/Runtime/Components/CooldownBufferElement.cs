using Unity.Entities;
using Battle.Core;

namespace Battle.Combat.Skill
{
    // DynamicBuffer<CooldownBufferElement> on caster entities.
    // One entry per skill currently on cooldown.
    public struct CooldownBufferElement : IBufferElementData
    {
        public int SkillId;
        public fp  Remaining;   // seconds remaining (decremented by TickInterval each tick)
    }
}
