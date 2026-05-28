using Battle.Core;
using Battle.Oop.Combat.Hitbox;

namespace Battle.Oop.Combat.Skill
{
    public sealed class DefaultOopSkillEffectExecutor : ISkillEffectExecutor
    {
        private static readonly fp3 DefaultHalfExtents = new fp3((fp)6, (fp)6, (fp)6);
        private static readonly fp DefaultDamage = (fp)20;

        public void Execute(SkillEffectContext ctx, IEntityStore store)
        {
            int hbId = store.CreateEntity();
            store.AddComponent(hbId, new HitboxData
            {
                OwnerId = ctx.CasterEntityId,
                Center = ctx.CasterPosition,
                HalfExtents = DefaultHalfExtents,
                Damage = DefaultDamage,
                ValidTick = ctx.Tick,
            });
        }
    }
}
