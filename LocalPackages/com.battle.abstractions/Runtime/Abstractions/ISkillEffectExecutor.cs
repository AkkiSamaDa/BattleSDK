namespace Battle.Core
{
    public struct SkillEffectContext
    {
        public int CasterEntityId;
        public int SkillId;
        public fp3 CasterPosition;
        public int Tick;
    }

    // Clean version: parameter changed from EntityCommandBuffer to IEntityStore.
    public interface ISkillEffectExecutor
    {
        void Execute(SkillEffectContext ctx, IEntityStore store);
    }
}
