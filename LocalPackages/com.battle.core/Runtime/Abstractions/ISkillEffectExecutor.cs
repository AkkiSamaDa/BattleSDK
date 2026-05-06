using Unity.Entities;

namespace Battle.Core
{
    public struct SkillEffectContext
    {
        public int CasterEntityId;
        public int SkillId;
        public fp3 CasterPosition;
        public int Tick;
    }

    // Extension point for skill effect execution.
    // Default implementation spawns a one-tick AABB hitbox; projects override
    // via Register<ISkillEffectExecutor> in KernelConfigurator to implement
    // data-driven skill effects.
    public interface ISkillEffectExecutor
    {
        void Execute(SkillEffectContext ctx, EntityCommandBuffer ecb);
    }
}
