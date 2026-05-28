using Battle.Core;

namespace Battle.Oop.Combat.Attribute
{
    public enum DamageType : byte
    {
        Physical = 0,
        Magical  = 1,
        True     = 2,
    }

    public sealed class DamageRequestData
    {
        public int AttackerId;
        public fp RawDamage;
        public DamageType Type;
    }
}
