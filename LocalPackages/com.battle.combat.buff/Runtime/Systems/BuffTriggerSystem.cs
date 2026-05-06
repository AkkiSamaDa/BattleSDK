using Unity.Burst;
using Unity.Entities;
using Battle.Core;

namespace Battle.Combat.Buff
{
    // Placeholder for W4. IBuffTrigger hook points (OnBuffApplied / OnDamageTaken / etc.)
    // will be wired in a later milestone.
    [BurstCompile]
    [DisableAutoCreation]
    [UpdateInGroup(typeof(CombatBuffGroup))]
    [UpdateAfter(typeof(BuffTickSystem))]
    public partial struct BuffTriggerSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<SimulationConfigData>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state) { }
    }
}
