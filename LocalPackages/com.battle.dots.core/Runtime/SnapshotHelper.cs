using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;

namespace Battle.Core
{
    // Shared utilities for ISnapshotContributor implementations.
    public static class SnapshotHelper
    {
        // Builds an EntityId → Entity lookup from all entities that carry EntityIdentityComponent.
        // The returned dictionary is heap-allocated; caller owns its lifetime.
        public static Dictionary<int, Entity> BuildEntityMap(EntityManager em)
        {
            var query    = em.CreateEntityQuery(ComponentType.ReadOnly<EntityIdentityComponent>());
            using var es = query.ToEntityArray(Allocator.Temp);
            var map      = new Dictionary<int, Entity>(es.Length);
            foreach (var e in es)
                map[em.GetComponentData<EntityIdentityComponent>(e).EntityId] = e;
            query.Dispose();
            return map;
        }
    }
}
