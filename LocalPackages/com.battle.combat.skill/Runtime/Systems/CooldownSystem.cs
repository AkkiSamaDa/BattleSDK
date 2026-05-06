using Unity.Burst;
using Unity.Entities;
using Battle.Core;

namespace Battle.Combat.Skill
{
    // Decrements all per-skill cooldown timers by TickInterval each tick and removes expired ones.
    [BurstCompile]
    [DisableAutoCreation]
    [UpdateInGroup(typeof(CombatSkillGroup))]
    [UpdateAfter(typeof(SkillPhaseSystem))]
    public partial struct CooldownSystem : ISystem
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
            state.Dependency = new CooldownJob { TickInterval = tickInterval }.Schedule(state.Dependency);
        }

        [BurstCompile]
        [WithAll(typeof(SkillStateComponent))]
        private partial struct CooldownJob : IJobEntity
        {
            public fp TickInterval;

            public void Execute(ref DynamicBuffer<CooldownBufferElement> cooldowns)
            {
                for (int i = cooldowns.Length - 1; i >= 0; i--)
                {
                    var entry = cooldowns[i];
                    entry.Remaining -= TickInterval;
                    if (entry.Remaining <= fp.Zero)
                        cooldowns.RemoveAtSwapBack(i);
                    else
                        cooldowns[i] = entry;
                }
            }
        }
    }
}
