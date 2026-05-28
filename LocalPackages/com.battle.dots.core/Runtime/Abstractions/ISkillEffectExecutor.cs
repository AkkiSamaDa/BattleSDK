using Unity.Entities;
using Battle.Core;

namespace Battle.Dots
{
    public interface IDotsSkillEffectExecutor
    {
        void Execute(SkillEffectContext ctx, EntityCommandBuffer ecb);
    }
}
