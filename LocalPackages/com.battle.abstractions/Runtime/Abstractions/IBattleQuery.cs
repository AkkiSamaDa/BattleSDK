using System.Collections.Generic;

namespace Battle.Core
{
    // Clean version: no TryGetEntity(out Entity), no DOTS types.
    public interface IBattleQuery
    {
        int CurrentTick { get; }
        void GetAllEntityIds(List<int> output);
        IReadOnlyList<BuffSlotSnapshot> GetBuffs(int entityId);
        SkillStateSnapshot? GetSkillState(int entityId);
    }

    public struct BuffSlotSnapshot
    {
        public int  BuffId;
        public byte StackCount;
        public fp   RemainingTime;
    }

    public struct SkillStateSnapshot
    {
        public int ActiveSkillId;
        public int Phase;
        public fp  PhaseTimer;
    }
}
