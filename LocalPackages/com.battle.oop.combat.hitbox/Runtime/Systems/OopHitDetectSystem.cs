using System.Collections.Generic;
using Battle.Core;
using Battle.Oop.Core;
using Battle.Oop.Movement;
using Battle.Oop.Combat.Attribute;

namespace Battle.Oop.Combat.Hitbox
{
    public sealed class OopHitDetectSystem : IOopSystem
    {
        private IEntityStore _store;
        private readonly HashSet<int> _hitThisTick = new HashSet<int>();

        public void OnCreate(OopSystemContext ctx)
        {
            _store = ctx.Store;
        }

        public void OnUpdate(OopSystemContext ctx)
        {
            var hitboxes = _store.Query<HitboxData>();
            if (hitboxes.Count == 0) return;

            var targets = _store.Query<TransformData>();
            _hitThisTick.Clear();

            for (int h = 0; h < hitboxes.Count; h++)
            {
                int hId = hitboxes[h];
                var hb = _store.GetComponent<HitboxData>(hId);

                for (int t = 0; t < targets.Count; t++)
                {
                    int tId = targets[t];
                    if (!_store.HasComponent<EntityIdentityData>(tId)) continue;
                    if (_store.HasComponent<HitboxHitResultTag>(tId)) continue;

                    var identity = _store.GetComponent<EntityIdentityData>(tId);
                    if (identity.EntityId == hb.OwnerId) continue;

                    var transform = _store.GetComponent<TransformData>(tId);
                    fp3 diff = transform.Position - hb.Center;

                    bool inside = fpmath.Abs(diff.x) <= hb.HalfExtents.x
                               && fpmath.Abs(diff.y) <= hb.HalfExtents.y
                               && fpmath.Abs(diff.z) <= hb.HalfExtents.z;

                    if (!inside) continue;
                    if (!_hitThisTick.Add(tId)) continue;

                    _store.AddComponent(tId, new DamageRequestData
                    {
                        AttackerId = hb.OwnerId,
                        RawDamage = hb.Damage,
                    });
                    _store.AddComponent(tId, new HitboxHitResultTag());

                    ctx.EventQueue.Add(new BattleEventData
                    {
                        Type = BattleEventType.HitConfirmed,
                        SourceId = hb.OwnerId,
                        TargetId = identity.EntityId,
                        Tick = ctx.CurrentTick,
                    });
                }
            }
        }

        public void OnDestroy(OopSystemContext ctx) { }
    }
}
