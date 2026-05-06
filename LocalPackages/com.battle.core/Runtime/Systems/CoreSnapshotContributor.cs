using Unity.Entities;

namespace Battle.Core
{
    // Writes core identity fields (EntityId, CampId) into EntitySnapshot.
    // HP/Shield/LifeState/StateTags are written by AttributeSnapshotContributor
    // in com.battle.combat.attribute.
    //
    // ORDERING: BattleSnapshotWriter.WriteEntity replaces the whole EntitySnapshot entry.
    // This contributor MUST be registered before AttributeSnapshotContributor so that
    // Attribute's richer data is the last write and is not overwritten by Core's zero-value fields.
    internal sealed class CoreSnapshotContributor : ISnapshotContributor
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
            // Identity fields are immutable; no restore needed.
        }
    }
}
