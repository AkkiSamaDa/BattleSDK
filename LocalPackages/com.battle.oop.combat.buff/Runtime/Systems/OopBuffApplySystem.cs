using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Combat.Buff
{
    public sealed class OopBuffApplySystem : IOopSystem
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
            var entities = _store.Query<BuffApplyRequestData>();
            for (int i = 0; i < entities.Count; i++)
            {
                int id = entities[i];
                if (!_store.HasComponent<BuffSlotsData>(id))
                {
                    _store.RemoveComponent<BuffApplyRequestData>(id);
                    continue;
                }

                var req = _store.GetComponent<BuffApplyRequestData>(id);
                var slots = _store.GetComponent<BuffSlotsData>(id);

                fp duration = req.DurationSecs > fp.Zero ? req.DurationSecs : _tickInterval;

                int existingIdx = -1;
                for (int s = 0; s < slots.Slots.Count; s++)
                {
                    if (slots.Slots[s].BuffId == req.BuffId)
                    {
                        existingIdx = s;
                        break;
                    }
                }

                if (existingIdx >= 0)
                {
                    var slot = slots.Slots[existingIdx];
                    int newStacks = slot.StackCount + req.Stacks;
                    slot.StackCount = (byte)(newStacks > 255 ? 255 : newStacks);
                    slot.RemainingTime = duration;
                    slots.Slots[existingIdx] = slot;
                }
                else
                {
                    slots.Slots.Add(new BuffSlot
                    {
                        BuffId = req.BuffId,
                        StackCount = req.Stacks,
                        RemainingTime = duration,
                    });
                }

                ctx.EventQueue.Add(new BattleEventData
                {
                    Type = BattleEventType.BuffAdded,
                    SourceId = req.SourceEntityId,
                    TargetId = _store.HasComponent<EntityIdentityData>(id)
                        ? _store.GetComponent<EntityIdentityData>(id).EntityId
                        : id,
                    Tick = ctx.CurrentTick,
                    Data0 = req.BuffId,
                });

                _store.RemoveComponent<BuffApplyRequestData>(id);
            }
        }

        public void OnDestroy(OopSystemContext ctx) { }
    }
}
