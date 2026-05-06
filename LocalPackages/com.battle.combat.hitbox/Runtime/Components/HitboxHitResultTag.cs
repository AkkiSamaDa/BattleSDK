using Unity.Entities;

namespace Battle.Combat.Hitbox
{
    // Added to a target entity by HitDetectSystem when it receives a hit this tick.
    // Prevents the same target from being hit more than once per tick by different hitboxes.
    public struct HitboxHitResultTag : IComponentData { }
}
