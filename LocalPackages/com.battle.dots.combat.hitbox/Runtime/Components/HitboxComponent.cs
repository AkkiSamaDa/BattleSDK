using Unity.Entities;
using Battle.Core;

namespace Battle.Combat.Hitbox
{
    // Axis-aligned bounding box spawned by skills.
    // Destroyed by HitboxLifetimeSystem when ValidTick < CurrentTick.
    public struct HitboxComponent : IComponentData
    {
        public int  OwnerId;        // EntityId of the attacker
        public fp3  Center;         // world-space center
        public fp3  HalfExtents;    // half-size on each axis
        public fp   Damage;         // raw damage delivered on hit
        public int  ValidTick;      // tick the hitbox was created; lives for exactly this 1 tick
    }
}
