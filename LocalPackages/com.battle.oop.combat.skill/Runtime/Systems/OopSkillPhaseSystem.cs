using Battle.Core;
using Battle.Oop.Core;
using Battle.Oop.Movement;

namespace Battle.Oop.Combat.Skill
{
    public sealed class OopSkillPhaseSystem : IOopSystem
    {
        private IEntityStore _store;
        private fp _tickInterval;
        private OopSkillConfig _config;
        private ISkillEffectExecutor _executor;

        public void OnCreate(OopSystemContext ctx)
        {
            _store = ctx.Store;
            _tickInterval = ctx.Config.TickInterval;
            _config = ctx.Config.GetExtension<OopSkillConfig>() ?? new OopSkillConfig();
        }

        public void SetExecutor(ISkillEffectExecutor executor)
        {
            _executor = executor;
        }

        public void OnUpdate(OopSystemContext ctx)
        {
            var entities = _store.Query<SkillStateData>();
            for (int i = 0; i < entities.Count; i++)
            {
                int id = entities[i];
                var state = _store.GetComponent<SkillStateData>(id);
                if (state.Phase != SkillPhase.Casting) continue;

                state.PhaseTimer = state.PhaseTimer - _tickInterval;
                if (state.PhaseTimer > fp.Zero) continue;

                int skillId = state.ActiveSkillId;
                state.Cooldowns.Add(new CooldownEntry
                {
                    SkillId = skillId,
                    Remaining = _config.CooldownDuration,
                });
                state.Phase = SkillPhase.Idle;
                state.ActiveSkillId = 0;
                state.PhaseTimer = fp.Zero;

                if (_executor != null)
                {
                    int entityId = _store.HasComponent<EntityIdentityData>(id)
                        ? _store.GetComponent<EntityIdentityData>(id).EntityId
                        : id;
                    fp3 pos = _store.HasComponent<TransformData>(id)
                        ? _store.GetComponent<TransformData>(id).Position
                        : fp3.Zero;

                    _executor.Execute(new SkillEffectContext
                    {
                        CasterEntityId = entityId,
                        SkillId = skillId,
                        CasterPosition = pos,
                        Tick = ctx.CurrentTick,
                    }, _store);
                }

                ctx.EventQueue.Add(new BattleEventData
                {
                    Type = BattleEventType.SkillEnded,
                    SourceId = _store.HasComponent<EntityIdentityData>(id)
                        ? _store.GetComponent<EntityIdentityData>(id).EntityId
                        : id,
                    Tick = ctx.CurrentTick,
                    Data0 = skillId,
                });
            }
        }

        public void OnDestroy(OopSystemContext ctx) { }
    }
}
