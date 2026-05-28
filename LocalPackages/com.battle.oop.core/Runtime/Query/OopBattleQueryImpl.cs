using System.Collections.Generic;
using Battle.Core;

namespace Battle.Oop.Core
{
    public sealed class OopBattleQueryImpl : IBattleQuery
    {
        private readonly OopSystemContext _ctx;

        public int CurrentTick => _ctx.CurrentTick;

        private System.Func<int, IReadOnlyList<BuffSlotSnapshot>> _buffProvider;
        private System.Func<int, SkillStateSnapshot?> _skillProvider;

        public OopBattleQueryImpl(OopSystemContext ctx)
        {
            _ctx = ctx;
        }

        public void SetBuffProvider(System.Func<int, IReadOnlyList<BuffSlotSnapshot>> provider)
        {
            _buffProvider = provider;
        }

        public void SetSkillProvider(System.Func<int, SkillStateSnapshot?> provider)
        {
            _skillProvider = provider;
        }

        public void GetAllEntityIds(List<int> output)
        {
            output.Clear();
            var ids = _ctx.Store.GetAllEntityIds();
            for (int i = 0; i < ids.Count; i++)
                output.Add(ids[i]);
        }

        public IReadOnlyList<BuffSlotSnapshot> GetBuffs(int entityId)
        {
            return _buffProvider?.Invoke(entityId) ?? System.Array.Empty<BuffSlotSnapshot>();
        }

        public SkillStateSnapshot? GetSkillState(int entityId)
        {
            return _skillProvider?.Invoke(entityId);
        }
    }
}
