using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Combat.Skill
{
    public sealed class OopCooldownSystem : IOopSystem
    {
        private IEntityStore _store;
        private fp _tickInterval;

        public void OnCreate(OopSystemContext ctx)
        {
            _store = ctx.Store;
            _tickInterval = ctx.Config.TickInterval;
        }

        public void OnUpdate(OopSystemContext ctx)
        {
            var entities = _store.Query<SkillStateData>();
            for (int i = 0; i < entities.Count; i++)
            {
                int id = entities[i];
                var state = _store.GetComponent<SkillStateData>(id);
                var cds = state.Cooldowns;

                for (int c = cds.Count - 1; c >= 0; c--)
                {
                    var entry = cds[c];
                    entry.Remaining = entry.Remaining - _tickInterval;
                    if (entry.Remaining <= fp.Zero)
                        cds.RemoveAt(c);
                    else
                        cds[c] = entry;
                }
            }
        }

        public void OnDestroy(OopSystemContext ctx) { }
    }
}
