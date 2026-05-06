using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Battle.Core;
using Battle.Combat.Buff;
using Battle.Combat.Skill;

namespace Battle.Sync.Local
{
    // IBattleQuery implementation backed by DOTS EntityManager.
    // Created once per session by LocalSyncModule; tick is updated before each OnAfterTick call.
    // Safe to read during ITickObserver callbacks; do not cache beyond the callback lifetime.
    internal sealed class BattleQueryImpl : IBattleQuery, System.IDisposable
    {
        private readonly IBattleWorld _world;
        private readonly EntityQuery  _identityQuery;
        private int _tick;

        public int CurrentTick => _tick;

        internal BattleQueryImpl(IBattleWorld world)
        {
            _world         = world;
            _identityQuery = world.GetEntityManager()
                .CreateEntityQuery(ComponentType.ReadOnly<EntityIdentityComponent>());
        }

        internal void SetTick(int tick) { _tick = tick; }

        public void Dispose()
        {
            try { _identityQuery.Dispose(); }
            catch (System.ObjectDisposedException) { }
            catch (System.NullReferenceException) { }
        }

        public bool TryGetEntity(int entityId, out Entity entity)
        {
            var em = _world.GetEntityManager();
            using var entities = _identityQuery.ToEntityArray(Allocator.Temp);
            entity = default;
            for (int i = 0; i < entities.Length; i++)
            {
                if (em.GetComponentData<EntityIdentityComponent>(entities[i]).EntityId == entityId)
                {
                    entity = entities[i];
                    return true;
                }
            }
            return false;
        }

        public void GetAllEntityIds(List<int> output)
        {
            var em = _world.GetEntityManager();
            using var entities = _identityQuery.ToEntityArray(Allocator.Temp);
            for (int i = 0; i < entities.Length; i++)
                output.Add(em.GetComponentData<EntityIdentityComponent>(entities[i]).EntityId);
        }

        public IReadOnlyList<BuffSlotSnapshot> GetBuffs(int entityId)
        {
            if (!TryGetEntity(entityId, out var entity)) return null;
            var em = _world.GetEntityManager();
            if (!em.HasComponent<BuffSlotElement>(entity)) return null;
            var buf    = em.GetBuffer<BuffSlotElement>(entity, isReadOnly: true);
            var result = new List<BuffSlotSnapshot>(buf.Length);
            for (int i = 0; i < buf.Length; i++)
                result.Add(new BuffSlotSnapshot
                {
                    BuffId         = buf[i].BuffId,
                    StackCount    = buf[i].StackCount,
                    RemainingTime = buf[i].RemainingTime,
                });
            return result;
        }

        public SkillStateSnapshot? GetSkillState(int entityId)
        {
            if (!TryGetEntity(entityId, out var entity)) return null;
            var em = _world.GetEntityManager();
            if (!em.HasComponent<SkillStateComponent>(entity)) return null;
            var s = em.GetComponentData<SkillStateComponent>(entity);
            return new SkillStateSnapshot
            {
                ActiveSkillId = s.ActiveSkillId,
                Phase         = (int)s.Phase,
                PhaseTimer    = s.PhaseTimer,
            };
        }
    }
}
