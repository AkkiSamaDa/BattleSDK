using Unity.Burst;
using Unity.Entities;
using Unity.Collections;
using Battle.Core;
using Battle.ECS.Movement;
using Battle.Combat.Attribute;

namespace Battle.Combat.Hitbox
{
    // O(hitboxes × targets) AABB detection; main-thread only for W4.
    // For each live hitbox, checks whether a target entity's position falls inside.
    // On hit: adds DamageRequestComponent to target and emits HitConfirmed event.
    // HitboxHitResultTag prevents the same target from being hit twice this tick.
    [BurstCompile]
    [DisableAutoCreation]
    [UpdateInGroup(typeof(CombatHitboxGroup))]
    [UpdateAfter(typeof(HitboxLifetimeSystem))]
    public partial struct HitDetectSystem : ISystem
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
            int tick = SystemAPI.GetSingleton<SimulationConfigData>().CurrentTick;
            var eventQueue = SystemAPI.GetSingleton<EventQueueSingleton>().Queue;
            var ecb  = new EntityCommandBuffer(Allocator.Temp);
            var hitThisTick = new NativeHashSet<Entity>(16, Allocator.Temp);

            foreach (var hitboxRO in SystemAPI.Query<RefRO<HitboxComponent>>())
            {
                ref readonly var hb = ref hitboxRO.ValueRO;

                foreach (var (transformRO, idRO, targetEntity) in
                    SystemAPI.Query<
                        RefRO<TransformComponent>,
                        RefRO<EntityIdentityComponent>>()
                    .WithNone<HitboxHitResultTag>()
                    .WithEntityAccess())
                {
                    if (idRO.ValueRO.EntityId == hb.OwnerId) continue;

                    fp3 diff = transformRO.ValueRO.Position - hb.Center;
                    bool inside =
                        fpmath.Abs(diff.x) <= hb.HalfExtents.x &&
                        fpmath.Abs(diff.y) <= hb.HalfExtents.y &&
                        fpmath.Abs(diff.z) <= hb.HalfExtents.z;

                    if (!inside) continue;
                    if (!hitThisTick.Add(targetEntity)) continue;

                    ecb.AddComponent(targetEntity, new DamageRequestComponent
                    {
                        AttackerId = hb.OwnerId,
                        RawDamage  = hb.Damage,
                    });
                    ecb.AddComponent<HitboxHitResultTag>(targetEntity);

                    eventQueue.Enqueue(new BattleEventData
                    {
                        Type     = BattleEventType.HitConfirmed,
                        SourceId = hb.OwnerId,
                        TargetId = idRO.ValueRO.EntityId,
                        Data0    = hb.Damage.RawValue,
                        Tick     = tick,
                    });
                }
            }

            hitThisTick.Dispose();
            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
