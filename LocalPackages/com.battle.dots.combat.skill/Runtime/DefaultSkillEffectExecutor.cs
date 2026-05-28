using Unity.Entities;
using Battle.Core;
using Battle.Dots;
using Battle.Combat.Hitbox;

namespace Battle.Combat.Skill
{
    internal sealed class DefaultSkillEffectExecutor : IDotsSkillEffectExecutor
    {
        private static readonly fp Damage     = (fp)20;
        private static readonly fp HalfExtent = (fp)6;

        public void Execute(SkillEffectContext ctx, EntityCommandBuffer ecb)
        {
            var entity = ecb.CreateEntity();
            ecb.AddComponent(entity, new HitboxComponent
            {
                OwnerId     = ctx.CasterEntityId,
                Center      = ctx.CasterPosition,
                HalfExtents = new fp3(HalfExtent, HalfExtent, HalfExtent),
                Damage      = Damage,
                ValidTick   = ctx.Tick,
            });
        }
    }
}
