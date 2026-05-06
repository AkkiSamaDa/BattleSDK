using Unity.Burst;
using Unity.Entities;
using Unity.Collections;
using Battle.Core;

namespace Battle.Combat.Hitbox
{
    // Destroys hitbox entities whose ValidTick is older than the current tick.
    // Runs before HitDetectSystem so a hitbox lives for exactly one tick of detection.
    [BurstCompile]
    [DisableAutoCreation]
    [UpdateInGroup(typeof(CombatHitboxGroup))]
    public partial struct HitboxLifetimeSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<SimulationConfigData>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            int currentTick = SystemAPI.GetSingleton<SimulationConfigData>().CurrentTick;
            var ecb = new EntityCommandBuffer(Allocator.Temp);

            // Clear per-tick hit markers so each new tick can detect fresh hits.
            foreach (var (_, entity) in
                SystemAPI.Query<RefRO<HitboxHitResultTag>>().WithEntityAccess())
            {
                ecb.RemoveComponent<HitboxHitResultTag>(entity);
            }

            // Destroy hitboxes whose valid tick has passed.
            foreach (var (hitbox, entity) in
                SystemAPI.Query<RefRO<HitboxComponent>>().WithEntityAccess())
            {
                if (hitbox.ValueRO.ValidTick < currentTick)
                    ecb.DestroyEntity(entity);
            }

            ecb.Playback(state.EntityManager);
            ecb.Dispose();
        }
    }
}
