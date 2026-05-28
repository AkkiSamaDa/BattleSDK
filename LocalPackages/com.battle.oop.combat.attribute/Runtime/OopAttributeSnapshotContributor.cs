using System.Collections.Generic;
using System.IO;
using Battle.Core;
using Battle.Oop.Core;

namespace Battle.Oop.Combat.Attribute
{
    public sealed class OopAttributeSnapshotContributor : ISnapshotContributor
    {
        private const string SectionKey = "OopAttribute";

        public void WriteSnapshot(IEntityStore store, BattleSnapshotWriter writer)
        {
            var ids = store.Query<AttributeData>();
            if (ids.Count == 0) return;

            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms))
            {
                bw.Write(ids.Count);
                for (int i = 0; i < ids.Count; i++)
                {
                    int id = ids[i];
                    var identity = store.HasComponent<EntityIdentityData>(id)
                        ? store.GetComponent<EntityIdentityData>(id)
                        : null;
                    int entityId = identity?.EntityId ?? id;

                    var attr = store.GetComponent<AttributeData>(id);
                    bw.Write(entityId);
                    bw.Write(attr.HP.RawValue);
                    bw.Write(attr.Shield.RawValue);

                    byte lifeState = 0;
                    if (store.HasComponent<LifeStateData>(id))
                        lifeState = (byte)store.GetComponent<LifeStateData>(id).Value;
                    bw.Write(lifeState);

                    uint stateTags = 0;
                    if (store.HasComponent<StatTagsData>(id))
                        stateTags = store.GetComponent<StatTagsData>(id).Bitmask;
                    bw.Write(stateTags);
                }

                writer.WriteSection(SectionKey, ms.ToArray());
            }
        }

        public void ReadSnapshot(BattleSnapshot snapshot, IEntityStore store)
        {
            if (!snapshot.Sections.TryGetValue(SectionKey, out var data)) return;

            var entityMap = BuildEntityMap(store);

            using (var ms = new MemoryStream(data))
            using (var br = new BinaryReader(ms))
            {
                int count = br.ReadInt32();
                for (int i = 0; i < count; i++)
                {
                    int entityId = br.ReadInt32();
                    long hpRaw = br.ReadInt64();
                    long shieldRaw = br.ReadInt64();
                    byte lifeState = br.ReadByte();
                    uint stateTags = br.ReadUInt32();

                    if (!entityMap.TryGetValue(entityId, out int storeId)) continue;

                    if (store.HasComponent<AttributeData>(storeId))
                    {
                        var attr = store.GetComponent<AttributeData>(storeId);
                        attr.HP = new fp(hpRaw);
                        attr.Shield = new fp(shieldRaw);
                    }

                    if (store.HasComponent<LifeStateData>(storeId))
                        store.GetComponent<LifeStateData>(storeId).Value = (LifeState)lifeState;

                    if (store.HasComponent<StatTagsData>(storeId))
                        store.GetComponent<StatTagsData>(storeId).Bitmask = stateTags;
                }
            }
        }

        private static Dictionary<int, int> BuildEntityMap(IEntityStore store)
        {
            var map = new Dictionary<int, int>();
            var allIds = store.GetAllEntityIds();
            for (int i = 0; i < allIds.Count; i++)
            {
                int id = allIds[i];
                if (store.HasComponent<EntityIdentityData>(id))
                    map[store.GetComponent<EntityIdentityData>(id).EntityId] = id;
            }
            return map;
        }
    }
}
