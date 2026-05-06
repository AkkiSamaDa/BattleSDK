using Unity.Collections;
using Unity.Entities;
using Battle.Core;
using Battle.ECS.Movement;

namespace Battle.Combat.Skill
{
    // Advances the cast-phase timer each tick.
    // When casting completes, records the cooldown, transitions to Idle,
    // and delegates effect execution to ISkillEffectExecutor.
    [DisableAutoCreation]
    [UpdateInGroup(typeof(CombatSkillGroup))]
    [UpdateAfter(typeof(SkillCastSystem))]
    public partial class SkillPhaseSystem : SystemBase
    {
        private static readonly fp CooldownDurationSecs = fp.One;

        // Set by SkillModule.OnInstall before the first Update.
        // Static because SystemBase instance is not accessible from module code.
        // Safe for v1 (single BattleSession at a time); v2 should use per-world injection.
        internal static ISkillEffectExecutor Executor;

        protected override void OnCreate()
        {
            RequireForUpdate<SimulationConfigData>();
            RequireForUpdate<EventQueueSingleton>();
        }

        protected override void OnUpdate()
        {
            var cfg = SystemAPI.GetSingleton<SimulationConfigData>();
            int tick = cfg.CurrentTick;
            var eventQueue = SystemAPI.GetSingleton<EventQueueSingleton>().Queue;
            var ecb  = new EntityCommandBuffer(Allocator.Temp);

            foreach (var (skillRW, idRO, cooldowns, entity) in
                SystemAPI.Query<
                    RefRW<SkillStateComponent>,
                    RefRO<EntityIdentityComponent>,
                    DynamicBuffer<CooldownBufferElement>>()
                .WithEntityAccess())
            {
                if (skillRW.ValueRO.Phase != SkillPhase.Casting) continue;

                skillRW.ValueRW.PhaseTimer -= cfg.TickInterval;

                if (skillRW.ValueRO.PhaseTimer > fp.Zero) continue;

                int skillId = skillRW.ValueRO.ActiveSkillId;

                var cdBuf = cooldowns;
                bool found = false;
                for (int i = 0; i < cdBuf.Length; i++)
                {
                    if (cdBuf[i].SkillId == skillId)
                    {
                        var entry       = cdBuf[i];
                        entry.Remaining = CooldownDurationSecs;
                        cdBuf[i]        = entry;
                        found           = true;
                        break;
                    }
                }
                if (!found)
                    cdBuf.Add(new CooldownBufferElement { SkillId = skillId, Remaining = CooldownDurationSecs });

                skillRW.ValueRW.Phase         = SkillPhase.Idle;
                skillRW.ValueRW.ActiveSkillId = 0;
                skillRW.ValueRW.PhaseTimer    = fp.Zero;

                if (Executor != null && SystemAPI.HasComponent<TransformComponent>(entity))
                {
                    fp3 center = SystemAPI.GetComponent<TransformComponent>(entity).Position;
                    Executor.Execute(new SkillEffectContext
                    {
                        CasterEntityId = idRO.ValueRO.EntityId,
                        SkillId        = skillId,
                        CasterPosition = center,
                        Tick           = tick,
                    }, ecb);
                }

                eventQueue.Enqueue(new BattleEventData
                {
                    Type     = BattleEventType.SkillEnded,
                    SourceId = idRO.ValueRO.EntityId,
                    Data1    = skillId,
                    Tick     = tick,
                });
            }

            ecb.Playback(EntityManager);
            ecb.Dispose();
        }
    }
}
