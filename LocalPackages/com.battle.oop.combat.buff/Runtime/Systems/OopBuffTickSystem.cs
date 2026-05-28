using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Combat.Buff
{
    public sealed class OopBuffTickSystem : IOopSystem
    {
        private IEntityStore _store;
        private fp _tickInterval;

        public void OnCreate(OopSystemContext ctx)
        {
            _store = ctx.Store;
            _tickInterval = ctx.Config.TickInterval;
        }

        public void OnUpdate(OopSystemContext ctx)
        {
            var entities = _store.Query<BuffSlotsData>();
            for (int i = 0; i < entities.Count; i++)
            {
                int id = entities[i];
                var data = _store.GetComponent<BuffSlotsData>(id);
                var slots = data.Slots;

                for (int s = slots.Count - 1; s >= 0; s--)
                {
                    var slot = slots[s];
                    slot.RemainingTime = slot.RemainingTime - _tickInterval;

                    if (slot.RemainingTime <= fp.Zero)
                    {
                        ctx.EventQueue.Add(new BattleEventData
                        {
                            Type = BattleEventType.BuffRemoved,
                            TargetId = _store.HasComponent<EntityIdentityData>(id)
                                ? _store.GetComponent<EntityIdentityData>(id).EntityId
                                : id,
                            Tick = ctx.CurrentTick,
                            Data0 = slot.BuffId,
                        });
                        slots.RemoveAt(s);
                    }
                    else
                    {
                        slots[s] = slot;
                    }
                }
            }
        }

        public void OnDestroy(OopSystemContext ctx) { }
    }
}
