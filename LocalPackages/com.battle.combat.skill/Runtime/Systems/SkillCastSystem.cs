using Unity.Burst;
using Unity.Entities;
using Battle.Core;

namespace Battle.Combat.Skill
{
    // Processes SkillCast commands for the current tick.
    // Reads BattleCommandElement singleton buffer (written by ApplyFrameInputs),
    // validates phase and cooldown state, then starts the cast.
    [BurstCompile]
    [DisableAutoCreation]
    [UpdateInGroup(typeof(CombatSkillGroup))]
    public partial struct SkillCastSystem : ISystem
    {
        // Cast duration in seconds. PhaseTimer counts down by TickInterval each tick.
        private static readonly fp CastDurationSecs = (fp)0.1f;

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
            var cmdBuf = SystemAPI.GetSingletonBuffer<BattleCommandElement>(isReadOnly: true);
            if (cmdBuf.Length == 0) return;

            int tick = SystemAPI.GetSingleton<SimulationConfigData>().CurrentTick;

            // TODO: O(commands × entities). Replace inner loop with an EntityId→Entity map
            //       once IEntityMapper is wired into systems via dependency injection.
            foreach (var cmd in cmdBuf)
            {
                if (cmd.Value.Type != BattleCommandType.SkillCast) continue;

                foreach (var (skillRW, cooldowns, idRO) in
                    SystemAPI.Query<
                        RefRW<SkillStateComponent>,
                        DynamicBuffer<CooldownBufferElement>,
                        RefRO<EntityIdentityComponent>>())
                {
                    if (idRO.ValueRO.EntityId != cmd.Value.EntityId) continue;
                    if (skillRW.ValueRO.Phase != SkillPhase.Idle)    continue;
                    if (IsOnCooldown(cooldowns, cmd.Value.SkillId))  continue;

                    skillRW.ValueRW.Phase         = SkillPhase.Casting;
                    skillRW.ValueRW.ActiveSkillId = cmd.Value.SkillId;
                    skillRW.ValueRW.PhaseTimer    = CastDurationSecs;

                    eventQueue.Enqueue(new BattleEventData
                    {
                        Type     = BattleEventType.SkillStarted,
                        SourceId = idRO.ValueRO.EntityId,
                        Data1    = cmd.Value.SkillId,
                        Tick     = tick,
                    });
                }
            }
        }

        private static bool IsOnCooldown(DynamicBuffer<CooldownBufferElement> buf, int skillId)
        {
            for (int i = 0; i < buf.Length; i++)
                if (buf[i].SkillId == skillId && buf[i].Remaining > fp.Zero)
                    return true;
            return false;
        }
    }
}
