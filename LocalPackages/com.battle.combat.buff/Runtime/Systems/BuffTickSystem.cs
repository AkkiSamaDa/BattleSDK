using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Battle.Core;

namespace Battle.Combat.Buff
{
    // Decrements RemainingTime on all active buffs by TickInterval each tick.
    // Removes expired slots and emits BuffRemoved events.
    [BurstCompile]
    [DisableAutoCreation]
    [UpdateInGroup(typeof(CombatBuffGroup))]
    [UpdateAfter(typeof(BuffApplySystem))]
    public partial struct BuffTickSystem : ISystem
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
            var cfg = SystemAPI.GetSingleton<SimulationConfigData>();
            state.Dependency = new BuffTickJob
            {
                Tick         = cfg.CurrentTick,
                TickInterval = cfg.TickInterval,
                EventQueue   = SystemAPI.GetSingleton<EventQueueSingleton>().Queue.AsParallelWriter(),
            }.Schedule(state.Dependency);
        }

        [BurstCompile]
        private partial struct BuffTickJob : IJobEntity
        {
            public int Tick;
            public fp  TickInterval;
            public NativeQueue<BattleEventData>.ParallelWriter EventQueue;

            public void Execute(in EntityIdentityComponent id, ref DynamicBuffer<BuffSlotElement> slots)
            {
                for (int i = slots.Length - 1; i >= 0; i--)
                {
                    var slot = slots[i];
                    slot.RemainingTime -= TickInterval;
                    if (slot.RemainingTime <= fp.Zero)
                    {
                        EventQueue.Enqueue(new BattleEventData
                        {
                            Type     = BattleEventType.BuffRemoved,
                            TargetId = id.EntityId,
                            Data1    = slot.BuffId,
                            Tick     = Tick,
                        });
                        slots.RemoveAtSwapBack(i);
                    }
                    else
                    {
                        slots[i] = slot;
                    }
                }
            }
        }
    }
}
