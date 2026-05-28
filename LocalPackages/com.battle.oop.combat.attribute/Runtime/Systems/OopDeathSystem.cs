using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Combat.Attribute
{
    public sealed class OopDeathSystem : IOopSystem
    {
        private IEntityStore _store;

        public void OnCreate(OopSystemContext ctx)
        {
            _store = ctx.Store;
        }

        public void OnUpdate(OopSystemContext ctx)
        {
            var entities = _store.Query<AttributeData>();
            for (int i = 0; i < entities.Count; i++)
            {
                int id = entities[i];
                if (!_store.HasComponent<LifeStateData>(id)) continue;

                var life = _store.GetComponent<LifeStateData>(id);
                if (life.Value != LifeState.Alive) continue;

                var attr = _store.GetComponent<AttributeData>(id);
                if (attr.HP > fp.Zero) continue;

                life.Value = LifeState.Dead;

                int entityId = id;
                if (_store.HasComponent<EntityIdentityData>(id))
                    entityId = _store.GetComponent<EntityIdentityData>(id).EntityId;

                ctx.EventQueue.Add(new BattleEventData
                {
                    Type = BattleEventType.EntityDied,
                    SourceId = entityId,
                    TargetId = entityId,
                    Tick = ctx.CurrentTick,
                });
            }
        }

        public void OnDestroy(OopSystemContext ctx) { }
    }
}
