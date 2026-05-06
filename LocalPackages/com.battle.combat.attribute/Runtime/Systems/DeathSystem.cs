using Unity.Burst;
using Unity.Entities;
using Battle.Core;

namespace Battle.Combat.Attribute
{
    // Transitions Alive → Dead when HP reaches 0, emitting EntityDied event.
    // Runs after DamageApplySystem inside BattleWorldGroup.
    [BurstCompile]
    [DisableAutoCreation]
    [UpdateInGroup(typeof(CombatDamageGroup))]
    [UpdateAfter(typeof(DamageApplySystem))]
    public partial struct DeathSystem : ISystem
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
            int tick = SystemAPI.GetSingleton<SimulationConfigData>().CurrentTick;

            foreach (var (attrRO, lifeRW, idRO) in
                SystemAPI.Query<
                    RefRO<AttributeComponent>,
                    RefRW<LifeStateComponent>,
                    RefRO<EntityIdentityComponent>>())
            {
                if (attrRO.ValueRO.HP <= fp.Zero && lifeRW.ValueRO.Value == LifeState.Alive)
                {
                    lifeRW.ValueRW.Value = LifeState.Dead;

                    eventQueue.Enqueue(new BattleEventData
                    {
                        Type     = BattleEventType.EntityDied,
                        SourceId = idRO.ValueRO.EntityId,
                        TargetId = idRO.ValueRO.EntityId,
                        Tick     = tick,
                    });
                }
            }
        }
    }
}
