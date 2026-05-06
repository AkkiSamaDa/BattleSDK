using Unity.Burst;
using Unity.Entities;
using Unity.Collections;
using Battle.Core;

namespace Battle.Combat.Buff
{
    // Consumes BuffApplyRequestComponent, writes to DynamicBuffer<BuffSlotElement>,
    // emits BuffAdded event, then removes the request component.
    [BurstCompile]
    [DisableAutoCreation]
    [UpdateInGroup(typeof(CombatBuffGroup))]
    public partial struct BuffApplySystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<SimulationConfigData>();
            state.RequireForUpdate<EventQueueSingleton>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            var eventQueue = SystemAPI.GetSingleton<EventQueueSingleton>().Queue;
            var  cfg  = SystemAPI.GetSingleton<SimulationConfigData>();
            int  tick = cfg.CurrentTick;
            var  ecb  = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (reqRO, idRO, slots, entity) in
                SystemAPI.Query<
                    RefRO<BuffApplyRequestComponent>,
                    RefRO<EntityIdentityComponent>,
                    DynamicBuffer<BuffSlotElement>>()
                .WithEntityAccess())
            {
                int buffId    = reqRO.ValueRO.BuffId;
                fp  duration  = reqRO.ValueRO.DurationSecs;
                if (duration <= fp.Zero) duration = cfg.TickInterval;

                // Copy to local — foreach tuple elements are readonly in C#.
                var buf = slots;

                // Stack if same buff already present; otherwise add new slot.
                bool found = false;
                for (int i = 0; i < buf.Length; i++)
                {
                    if (buf[i].BuffId == buffId)
                    {
                        var slot         = buf[i];
                        int sum = slot.StackCount + reqRO.ValueRO.Stacks;
                        slot.StackCount    = sum > 255 ? (byte)255 : (byte)sum;
                        slot.RemainingTime = duration;
                        buf[i]           = slot;
                        found            = true;
                        break;
                    }
                }

                if (!found)
                    buf.Add(new BuffSlotElement { BuffId = buffId, StackCount = reqRO.ValueRO.Stacks, RemainingTime = duration });

                eventQueue.Enqueue(new BattleEventData
                {
                    Type     = BattleEventType.BuffAdded,
                    SourceId = reqRO.ValueRO.SourceEntityId,
                    TargetId = idRO.ValueRO.EntityId,
                    Data1    = buffId,
                    Tick     = tick,
                });

                ecb.RemoveComponent<BuffApplyRequestComponent>(entity);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
