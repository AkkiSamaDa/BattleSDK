using Unity.Entities;
using Battle.Core;

namespace Battle.Combat.Attribute
{
    public enum DamageType : byte
    {
        Physical = 0,
        Magical  = 1,
        True     = 2,   // bypasses defense
    }

    // Written onto the TARGET entity (via ECB) by HitDetectSystem or other attackers.
    // DamageApplySystem consumes and removes it each tick.
    public struct DamageRequestComponent : IComponentData
    {
        public int        AttackerId;
        public fp         RawDamage;
        public DamageType Type;
    }
}
