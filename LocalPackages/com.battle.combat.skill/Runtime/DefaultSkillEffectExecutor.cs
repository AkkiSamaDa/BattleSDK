using Unity.Entities;
using Battle.Core;
using Battle.Combat.Hitbox;

namespace Battle.Combat.Skill
{
    // Default ISkillEffectExecutor: spawns a one-tick AABB hitbox centred on the caster.
    // Projects should replace this via Register<ISkillEffectExecutor> in KernelConfigurator
    // with a data-driven implementation that reads skill definitions.
    internal sealed class DefaultSkillEffectExecutor : ISkillEffectExecutor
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
