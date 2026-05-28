using Unity.Entities;
using Battle.Core;
using Battle.Dots;

namespace Battle.Core
{
    internal sealed class CoreSnapshotContributor : IDotsSnapshotContributor
    {
        public void WriteSnapshot(EntityManager em, BattleSnapshotWriter writer)
        {
            var query = em.CreateEntityQuery(ComponentType.ReadOnly<EntityIdentityComponent>());
            using var entities = query.ToEntityArray(Unity.Collections.Allocator.Temp);
            foreach (var entity in entities)
            {
                var id = em.GetComponentData<EntityIdentityComponent>(entity);
                writer.WriteEntity(new EntitySnapshot
                {
                    EntityId = id.EntityId,
                    CampId   = id.CampId,
                });
            }
            query.Dispose();
        }

        public void ReadSnapshot(BattleSnapshot snapshot, EntityManager em)
        {
        }
    }
}
