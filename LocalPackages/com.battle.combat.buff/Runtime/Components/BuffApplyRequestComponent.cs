using Unity.Entities;
using Battle.Core;

namespace Battle.Combat.Buff
{
    // Written onto the TARGET entity by attackers/skills via ECB.
    // BuffApplySystem consumes and removes it each tick.
    public struct BuffApplyRequestComponent : IComponentData
    {
        public int  BuffId;
        public int  SourceEntityId;
        public byte Stacks;
        public fp   DurationSecs;
    }
}
