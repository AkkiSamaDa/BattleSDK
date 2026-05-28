using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Combat.Skill
{
    public sealed class OopSkillCastSystem : IOopSystem
    {
        private IEntityStore _store;
        private OopSkillConfig _config;

        public void OnCreate(OopSystemContext ctx)
        {
            _store = ctx.Store;
            _config = ctx.Config.GetExtension<OopSkillConfig>() ?? new OopSkillConfig();
        }

        public void OnUpdate(OopSystemContext ctx)
        {
            var commands = ctx.FrameCommands;
            for (int c = 0; c < commands.Count; c++)
            {
                var cmd = commands[c];
                if (cmd.Type != BattleCommandType.SkillCast) continue;

                var entities = _store.Query<SkillStateData>();
                for (int i = 0; i < entities.Count; i++)
                {
                    int id = entities[i];
                    if (!_store.HasComponent<EntityIdentityData>(id)) continue;

                    var identity = _store.GetComponent<EntityIdentityData>(id);
                    if (identity.EntityId != cmd.EntityId) continue;

                    var state = _store.GetComponent<SkillStateData>(id);
                    if (state.Phase != SkillPhase.Idle) break;
                    if (state.IsOnCooldown(cmd.SkillId)) break;

                    state.Phase = SkillPhase.Casting;
                    state.ActiveSkillId = cmd.SkillId;
                    state.PhaseTimer = _config.CastDuration;

                    ctx.EventQueue.Add(new BattleEventData
                    {
                        Type = BattleEventType.SkillStarted,
                        SourceId = identity.EntityId,
                        Tick = ctx.CurrentTick,
                        Data0 = cmd.SkillId,
                    });
                    break;
                }
            }
        }

        public void OnDestroy(OopSystemContext ctx) { }
    }
}
