using System.Collections.Generic;
using Unity.Collections;
using Unity.Entities;
using Battle.Core;

namespace Battle.Combat.Attribute
{
    // ORDERING: Must be registered AFTER CoreSnapshotContributor. WriteEntity does a full
    // replacement, so this contributor must be the last writer for EntitySnapshot fields.
    internal sealed class AttributeSnapshotContributor : ISnapshotContributor
    {
        public void WriteSnapshot(EntityManager em, BattleSnapshotWriter writer)
        {
            var query = em.CreateEntityQuery(
                ComponentType.ReadOnly<EntityIdentityComponent>(),
                ComponentType.ReadOnly<AttributeComponent>(),
                ComponentType.ReadOnly<LifeStateComponent>());

            using var entities = query.ToEntityArray(Allocator.Temp);
            foreach (var entity in entities)
            {
                var id   = em.GetComponentData<EntityIdentityComponent>(entity);
                var attr = em.GetComponentData<AttributeComponent>(entity);
                var life = em.GetComponentData<LifeStateComponent>(entity);
                uint bitmask = em.HasComponent<StatTagsComponent>(entity)
                    ? em.GetComponentData<StatTagsComponent>(entity).Bitmask
                    : 0u;

                writer.WriteEntity(new EntitySnapshot
                {
                    EntityId  = id.EntityId,
                    CampId    = id.CampId,
                    HPRaw     = attr.HP.RawValue,
                    ShieldRaw = attr.Shield.RawValue,
                    LifeState = (byte)life.Value,
                    StateTags = bitmask,
                });
            }
            query.Dispose();
        }

        public void ReadSnapshot(BattleSnapshot snapshot, EntityManager em)
        {
            var map = BuildEntityMap(em);
            foreach (var snap in snapshot.Entities)
            {
                if (!map.TryGetValue(snap.EntityId, out var entity)) continue;

                if (em.HasComponent<AttributeComponent>(entity))
                {
                    var attr    = em.GetComponentData<AttributeComponent>(entity);
                    attr.HP     = new fp(snap.HPRaw);
                    attr.Shield = new fp(snap.ShieldRaw);
                    em.SetComponentData(entity, attr);
                }
                if (em.HasComponent<LifeStateComponent>(entity))
                    em.SetComponentData(entity, new LifeStateComponent { Value = (LifeState)snap.LifeState });
                if (em.HasComponent<StatTagsComponent>(entity))
                    em.SetComponentData(entity, new StatTagsComponent { Bitmask = snap.StateTags });
            }
        }

        private static Dictionary<int, Entity> BuildEntityMap(EntityManager em) =>
            SnapshotHelper.BuildEntityMap(em);
    }
}
