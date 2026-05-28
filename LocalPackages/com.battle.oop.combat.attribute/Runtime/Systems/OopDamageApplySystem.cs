using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Combat.Attribute
{
    public sealed class OopDamageApplySystem : IOopSystem
    {
        private IEntityStore _store;

        public void OnCreate(OopSystemContext ctx)
        {
            _store = ctx.Store;
        }

        public void OnUpdate(OopSystemContext ctx)
        {
            var entities = _store.Query<DamageRequestData>();
            for (int i = 0; i < entities.Count; i++)
            {
                int id = entities[i];
                var req = _store.GetComponent<DamageRequestData>(id);

                // Always consume the request
                _store.RemoveComponent<DamageRequestData>(id);

                // Skip non-alive entities
                if (!_store.HasComponent<LifeStateData>(id)) continue;
                if (_store.GetComponent<LifeStateData>(id).Value != LifeState.Alive) continue;

                if (!_store.HasComponent<AttributeData>(id)) continue;
                var attr = _store.GetComponent<AttributeData>(id);

                fp damage = fpmath.Max(req.RawDamage, fp.Zero);
                attr.HP = fpmath.Max(attr.HP - damage, fp.Zero);

                // Emit event
                int entityId = id;
                if (_store.HasComponent<EntityIdentityData>(id))
                    entityId = _store.GetComponent<EntityIdentityData>(id).EntityId;

                ctx.EventQueue.Add(new BattleEventData
                {
                    Type = BattleEventType.DamageApplied,
                    SourceId = req.AttackerId,
                    TargetId = entityId,
                    Tick = ctx.CurrentTick,
                    Data0 = damage.RawValue,
                });
            }
        }

        public void OnDestroy(OopSystemContext ctx) { }
    }
}
