using System.Collections.Generic;
using Battle.Core;

namespace Battle.Oop.Core
{
    public static class OopSnapshotHelper
    {
        public static BattleSnapshot Export(IEntityStore store, int tick, IReadOnlyList<ISnapshotContributor> contributors)
        {
            var entities = new Dictionary<int, EntitySnapshot>();
            var sections = new Dictionary<string, byte[]>();
            var writer = new BattleSnapshotWriter(entities, sections);

            var allIds = store.GetAllEntityIds();
            for (int i = 0; i < allIds.Count; i++)
            {
                int id = allIds[i];
                var snap = new EntitySnapshot { EntityId = id };
                if (store.HasComponent<EntityIdentityData>(id))
                    snap.CampId = store.GetComponent<EntityIdentityData>(id).CampId;
                writer.WriteEntity(snap);
            }

            for (int i = 0; i < contributors.Count; i++)
                contributors[i].WriteSnapshot(store, writer);

            return writer.Build(tick);
        }

        public static void Import(BattleSnapshot snapshot, IEntityStore store, IReadOnlyList<ISnapshotContributor> contributors)
        {
            if (snapshot == null) return;

            for (int i = 0; i < contributors.Count; i++)
                contributors[i].ReadSnapshot(snapshot, store);
        }
    }
}
