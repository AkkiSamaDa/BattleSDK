using Battle.Core;

namespace Battle.Oop.Core
{
    public sealed class OopCoreSnapshotContributor : ISnapshotContributor
    {
        private readonly IEntityStore _store;

        public OopCoreSnapshotContributor(IEntityStore store)
        {
            _store = store;
        }

        public void WriteSnapshot(IEntityStore store, BattleSnapshotWriter writer)
        {
            var ids = store.GetAllEntityIds();
            for (int i = 0; i < ids.Count; i++)
            {
                int id = ids[i];
                var snap = new EntitySnapshot { EntityId = id };
                if (store.HasComponent<EntityIdentityData>(id))
                {
                    var identity = store.GetComponent<EntityIdentityData>(id);
                    snap.CampId = identity.CampId;
                }
                writer.WriteEntity(snap);
            }
        }

        public void ReadSnapshot(BattleSnapshot snapshot, IEntityStore store)
        {
            if (snapshot.Entities == null) return;

            for (int i = 0; i < snapshot.Entities.Length; i++)
            {
                var entity = snapshot.Entities[i];
                int id = entity.EntityId;

                if (!store.EntityExists(id))
                    continue;

                if (store.HasComponent<EntityIdentityData>(id))
                {
                    var identity = store.GetComponent<EntityIdentityData>(id);
                    identity.CampId = entity.CampId;
                    store.SetComponent(id, identity);
                }
            }
        }
    }
}
