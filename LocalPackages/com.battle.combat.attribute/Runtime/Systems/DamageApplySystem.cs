using Unity.Burst;
using Unity.Entities;
using Unity.Collections;
using Battle.Core;

namespace Battle.Combat.Attribute
{
    // Consumes DamageRequestComponent from target entities, subtracts HP,
    // emits DamageAppliedEvent, and removes the request component.
    // Runs after MoveSystem inside BattleWorldGroup.
    [BurstCompile]
    [DisableAutoCreation]
    [UpdateInGroup(typeof(CombatDamageGroup))]
    public partial struct DamageApplySystem : ISystem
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
            var ecb  = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (attrRW, reqRO, idRO, lifeRO, entity) in
                SystemAPI.Query<
                    RefRW<AttributeComponent>,
                    RefRO<DamageRequestComponent>,
                    RefRO<EntityIdentityComponent>,
                    RefRO<LifeStateComponent>>()
                .WithEntityAccess())
            {
                // Always clean up the request component, even for dead targets.
                ecb.RemoveComponent<DamageRequestComponent>(entity);

                if (lifeRO.ValueRO.Value != LifeState.Alive) continue;

                fp damage = reqRO.ValueRO.RawDamage;
                if (damage < fp.Zero) damage = fp.Zero;

                ref var attr = ref attrRW.ValueRW;
                attr.HP -= damage;
                if (attr.HP < fp.Zero) attr.HP = fp.Zero;

                eventQueue.Enqueue(new BattleEventData
                {
                    Type     = BattleEventType.DamageApplied,
                    SourceId = reqRO.ValueRO.AttackerId,
                    TargetId = idRO.ValueRO.EntityId,
                    Tick     = tick,
                    Data0    = damage.RawValue,
                });
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
