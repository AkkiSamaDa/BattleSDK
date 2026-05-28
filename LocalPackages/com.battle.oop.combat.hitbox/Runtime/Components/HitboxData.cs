using Battle.Core;

namespace Battle.Oop.Combat.Hitbox
{
    public sealed class HitboxData
    {
        public int OwnerId;
        public fp3 Center;
        public fp3 HalfExtents;
        public fp Damage;
        public int ValidTick;
    }
}
