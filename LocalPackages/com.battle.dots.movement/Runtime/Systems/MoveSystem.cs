using Unity.Burst;
using Unity.Entities;
using Battle.Core;

namespace Battle.ECS.Movement
{
    // Advances entity positions by one deterministic tick.
    // Reads SimulationConfigData singleton for TickInterval.
    // Runs inside BattleWorldGroup (added by MovementModule.OnInstall).
    [BurstCompile]
    [DisableAutoCreation]
    [UpdateInGroup(typeof(MovementGroup))]
    [UpdateAfter(typeof(MoveCommandSystem))]
    public partial struct MoveSystem : ISystem
    {
        [BurstCompile]
        public void OnCreate(ref SystemState state)
        {
            state.RequireForUpdate<SimulationConfigData>();
        }

        [BurstCompile]
        public void OnUpdate(ref SystemState state)
        {
            fp tickInterval = SystemAPI.GetSingleton<SimulationConfigData>().TickInterval;
            state.Dependency = new MoveJob { TickInterval = tickInterval }.ScheduleParallel(state.Dependency);
        }

        [BurstCompile]
        private partial struct MoveJob : IJobEntity
        {
            public fp TickInterval;

            public void Execute(ref TransformComponent t, in VelocityComponent v)
            {
                t.PrevPosition = t.Position;
                t.Position    += v.Value * TickInterval;
            }
        }
    }
}
