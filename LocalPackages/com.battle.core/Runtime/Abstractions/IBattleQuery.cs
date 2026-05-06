using System.Collections.Generic;
using Unity.Entities;

namespace Battle.Core
{
    // Read-only view into the current simulation state. Safe to call from main thread.
    // Passed to ITickObserver and IBattleViewBridge; never holds a reference past the callback.
    public interface IBattleQuery
    {
        int CurrentTick { get; }

        bool TryGetEntity(int entityId, out Entity entity);

        // Appends all live entity IDs into the provided list (does not clear first).
        void GetAllEntityIds(List<int> output);

        // Returns null if entity not found or has no buff buffer.
        IReadOnlyList<BuffSlotSnapshot> GetBuffs(int entityId);

        // Returns null if entity not found or has no skill state.
        SkillStateSnapshot? GetSkillState(int entityId);
    }

    // Lightweight snapshot structs returned by IBattleQuery — main-thread only, not blittable.
    public struct BuffSlotSnapshot
    {
        public int  BuffId;
        public byte StackCount;
        public fp   RemainingTime;
    }

    public struct SkillStateSnapshot
    {
        public int   ActiveSkillId;
        public int   Phase;          // matches SkillPhase enum in com.battle.combat.skill
        public fp    PhaseTimer;
    }
}
